using Decenea.Domain.Aggregates.UserAggregate;

namespace Decenea.UnitTests;

public sealed class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Only_the_hash_is_stored()
    {
        var (entity, token) = RefreshToken.Issue("user", "Firefox", Now);

        entity.TokenHash.ShouldBe(RefreshToken.Hash(token));
        entity.TokenHash.ShouldNotContain(token);
        entity.TokenHash.Length.ShouldBe(64);
    }

    [Fact]
    public void A_login_starts_a_family_and_rotations_stay_in_it()
    {
        var (first, _) = RefreshToken.Issue("user", null, Now);
        var (rotated, _) = RefreshToken.Issue("user", null, Now, first.FamilyId);

        first.FamilyId.ShouldBe(first.Id);
        rotated.FamilyId.ShouldBe(first.FamilyId);
    }

    [Fact]
    public void Tokens_are_active_until_expired_or_revoked()
    {
        var (token, _) = RefreshToken.Issue("user", null, Now);

        token.IsActiveAt(Now).ShouldBeTrue();
        token.IsActiveAt(Now.Add(RefreshToken.Lifetime)).ShouldBeFalse();

        token.Revoke(Now, "Logged out");
        token.IsActiveAt(Now).ShouldBeFalse();
    }

    [Fact]
    public void Revoking_twice_keeps_the_first_reason()
    {
        var (token, _) = RefreshToken.Issue("user", null, Now);

        token.Revoke(Now, "Rotated", "next");
        token.Revoke(Now.AddMinutes(1), "Reuse detected");

        token.RevokedReason.ShouldBe("Rotated");
        token.ReplacedByTokenId.ShouldBe("next");
        token.RevokedAt.ShouldBe(Now);
    }

    [Fact]
    public void Long_device_names_are_truncated()
    {
        var (token, _) = RefreshToken.Issue("user", new string('x', 500), Now);

        token.Device!.Length.ShouldBe(RefreshToken.MaxDeviceLength);
    }
}
