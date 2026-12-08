using System.Security.Cryptography;
using System.Text;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

/// <summary>
/// A refresh token for one device session. Only its SHA-256 hash is stored. Tokens rotate on every use;
/// all tokens descended from one login share a <see cref="FamilyId"/>, so replaying a used token revokes the session.
/// </summary>
public class RefreshToken : AuditableEntity
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);
    public const int MaxDeviceLength = 200;

    public required string UserId { get; set; }
    public User? User { get; set; }
    public required string TokenHash { get; set; }
    public required string FamilyId { get; set; }
    public string? Device { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
    public string? ReplacedByTokenId { get; set; }

    public bool IsActiveAt(DateTime nowUtc) => RevokedAt is null && ExpiresAt > nowUtc;

    /// <summary>Creates a token; the plaintext value is returned once and never stored.</summary>
    public static (RefreshToken Entity, string Token) Issue(string userId, string? device, DateTime nowUtc, string? familyId = null)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(token),
            FamilyId = familyId ?? string.Empty,
            Device = device is { Length: > MaxDeviceLength } ? device[..MaxDeviceLength] : device,
            ExpiresAt = nowUtc.Add(Lifetime)
        };
        // A new login starts its own family, named after its first token.
        if (familyId is null)
            entity.FamilyId = entity.Id;
        return (entity, token);
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public void Revoke(DateTime nowUtc, string reason, string? replacedByTokenId = null)
    {
        if (RevokedAt is not null)
            return;

        RevokedAt = nowUtc;
        RevokedReason = reason;
        ReplacedByTokenId = replacedByTokenId;
    }
}
