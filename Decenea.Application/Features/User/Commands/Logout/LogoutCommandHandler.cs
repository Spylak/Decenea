using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.User.Commands.Logout;

/// <summary>Ends the session of the device holding the refresh token. Unknown tokens succeed too, revealing nothing.</summary>
public class LogoutCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<LogoutCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return Result.Success;

        var hash = RefreshToken.Hash(command.RefreshToken);
        var token = await dbContext.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (token is null || token.RevokedAt is not null)
            return Result.Success;

        dbContext.ModifiedBy = token.UserId;
        token.Revoke(DateTime.UtcNow, "Logged out");
        var result = await dbContext.SaveChangesAsync(cancellationToken);
        return result.IsError ? result.Errors : Result.Success;
    }
}
