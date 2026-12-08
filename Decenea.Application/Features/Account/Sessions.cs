using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.UserAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Account;

public static class Sessions
{
    /// <summary>Revokes every active refresh token of the user (saved with the caller's changes).</summary>
    public static async Task RevokeSessionsAsync(this IDeceneaDbContext dbContext, string userId, DateTime nowUtc, CancellationToken ct)
    {
        var active = await dbContext.Set<RefreshToken>()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var token in active)
            token.Revoke(nowUtc, "Password changed");
    }
}
