using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.UserAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Account;

public static class AccountTokens
{
    public static readonly Error Invalid = Error.Validation("Account.InvalidToken", "This link is invalid or has expired.");

    /// <summary>Finds a valid, unused token of the given purpose for the user, with the user loaded.</summary>
    public static async Task<AccountToken?> FindValidAsync(this IDeceneaDbContext dbContext, string? userId, string? token,
        AccountTokenPurpose purpose, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            return null;

        var hash = RefreshToken.Hash(token);
        var found = await dbContext.Set<AccountToken>()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.UserId == userId && t.TokenHash == hash && t.Purpose == purpose, cancellationToken);

        return found is { User: not null } && found.IsValidAt(DateTime.UtcNow) ? found : null;
    }
}
