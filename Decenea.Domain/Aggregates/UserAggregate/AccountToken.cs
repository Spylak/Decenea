using System.Buffers.Text;
using System.Security.Cryptography;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

public enum AccountTokenPurpose
{
    EmailVerification = 1,
    PasswordReset = 2
}

/// <summary>A single-use token sent by email. Only its hash is stored.</summary>
public class AccountToken : AuditableEntity
{
    public required string UserId { get; set; }
    public User? User { get; set; }
    public AccountTokenPurpose Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public bool IsValidAt(DateTime nowUtc) => UsedAt is null && ExpiresAt > nowUtc;

    public static (AccountToken Entity, string Token) Issue(string userId, AccountTokenPurpose purpose, DateTime nowUtc, TimeSpan lifetime)
    {
        // URL-safe, since it travels in a link.
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (new AccountToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = RefreshToken.Hash(token),
            ExpiresAt = nowUtc.Add(lifetime)
        }, token);
    }

    public void MarkUsed(DateTime nowUtc) => UsedAt ??= nowUtc;
}
