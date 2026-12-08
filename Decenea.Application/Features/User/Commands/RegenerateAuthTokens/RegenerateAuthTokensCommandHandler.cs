using System.Security.Claims;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Common.Extensions;
using Decenea.Domain.Helpers;
using FastEndpoints;
using FastEndpoints.Security;
using Microsoft.EntityFrameworkCore;
using Decenea.Application.Options;
using Microsoft.Extensions.Options;
using Serilog;

namespace Decenea.Application.Features.User.Commands.RegenerateAuthTokens;

public class RegenerateAuthTokensCommandHandler : ICommandHandler<RegenerateAuthTokensCommand, ErrorOr<AuthTokensResponse>>
{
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
        var claims = command.AccessToken.GetTokenClaimJwts();

        if (claims.IsError)
        {
            return claims.Errors;
        }

        var email = claims.Value?.GetEmailClaimValue();

        if (email is null)
        {
            return Error.NotFound(description: "Email not found.");
        }

        try
        {
            var user = await _dbContext.Set<Domain.Aggregates.UserAggregate.User>()
                .FirstOrDefaultAsync(i => i.Email == email, cancellationToken);

            if (user is null)
                return Error.NotFound(description: "User not found.");

            if (user.LockoutEnabled)
                return Error.Forbidden(description: "User is locked.");

            if (user.RefreshToken != command.RefreshToken)
                return Error.Unauthorized(description: "Invalid refresh token.");

            if (user.RefreshTokenExpiryTime < DateTime.UtcNow)
                return Error.Failure(description: "Expired refresh token.");
            
            var (jwtToken, accessTokenExpiryTime) = AccessTokenFactory.Create(user, _authOptions.JWTSigningKey);

            var refreshToken = AuthTokenHelper.GenerateRefreshToken();
            user.RefreshToken = refreshToken.RefreshToken;
            user.RefreshTokenExpiryTime = refreshToken.RefreshTokenExpiryTime;

            var result = await _dbContext.SaveChangesAsync(cancellationToken);

            if (result.IsError)
                return result.Errors;

            return new AuthTokensResponse()
            {
                AccessToken = jwtToken,
                RefreshToken = refreshToken.RefreshToken,
                RefreshTokenExpiryTime = refreshToken.RefreshTokenExpiryTime,
                AccessTokenExpiryTime = accessTokenExpiryTime
            };
        }
        catch (Exception e)
        {
            Log.Error("Failed to RegenerateAuthTokens for {user}, with error : {ex}", email, e);
            return Error.Unexpected(description: $"Didn't manage to RegenerateAuthTokens user: {email}");
        }
    }
}