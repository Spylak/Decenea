using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;

namespace Decenea.Application.Features.User.Commands.RegenerateAuthTokens;

/// <summary>
/// Rotates a refresh token: the presented token is revoked and a new one issued in the same session family.
/// Presenting a token that was already revoked means it was copied, so the whole session is revoked.
/// </summary>
public class RegenerateAuthTokensCommandHandler : ICommandHandler<RegenerateAuthTokensCommand, ErrorOr<AuthTokensResponse>>
{
    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized(code: "Auth.InvalidRefreshToken", description: "Invalid refresh token.");

    private readonly IDeceneaDbContext _dbContext;
    private readonly AuthOptions _authOptions;

    public RegenerateAuthTokensCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    {
        _dbContext = dbContext;
        _authOptions = authOptions.Value;
    }

    public async Task<ErrorOr<AuthTokensResponse>> ExecuteAsync(RegenerateAuthTokensCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return InvalidRefreshToken;

        var now = DateTime.UtcNow;
        var hash = RefreshToken.Hash(command.RefreshToken);
        var current = await _dbContext.Set<RefreshToken>()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (current?.User is null)
            return InvalidRefreshToken;

        // Refresh is anonymous (the access token may have expired), so no middleware sets the modifier.
        _dbContext.ModifiedBy = current.UserId;

        if (current.RevokedAt is not null)
        {
            Log.Warning("Refresh token reuse for user {UserId}; revoking session {FamilyId}", current.UserId, current.FamilyId);
            var family = await _dbContext.Set<RefreshToken>()
                .Where(t => t.FamilyId == current.FamilyId && t.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in family)
                token.Revoke(now, "Reuse detected");
            await _dbContext.SaveChangesAsync(cancellationToken);
            return InvalidRefreshToken;
        }

        if (!current.IsActiveAt(now))
            return InvalidRefreshToken;

        var user = current.User;
        if (user.IsLockedOut(now))
            return Error.Forbidden(description: "User is locked.");

        var (jwtToken, accessTokenExpiryTime) = AccessTokenFactory.Create(user, _authOptions.JWTSigningKey);
        var (next, nextToken) = RefreshToken.Issue(user.Id, command.Device ?? current.Device, now, current.FamilyId);
        current.Revoke(now, "Rotated", next.Id);
        await _dbContext.Set<RefreshToken>().AddAsync(next, cancellationToken);

        // A concurrent refresh with the same token loses on the version check and gets a conflict.
        var result = await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.IsError)
            return result.Errors;

        return new AuthTokensResponse
        {
            AccessToken = jwtToken,
            RefreshToken = nextToken,
            RefreshTokenExpiryTime = next.ExpiresAt,
            AccessTokenExpiryTime = accessTokenExpiryTime
        };
    }
}
