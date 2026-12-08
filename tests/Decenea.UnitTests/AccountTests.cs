using Decenea.Application.Options;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.UserAggregate;

namespace Decenea.UnitTests;

public sealed class AccountTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static User NewUser() => User.Create("F", "u@x.test", "u", "L", "M", "0", "hash").Value;

    [Fact]
    public void Confirming_the_email_promotes_guests_only()
    {
        var guest = NewUser();
        guest.ConfirmEmail(Now);
        guest.Role.ShouldBe(UserRole.Member);
        guest.EmailConfirmed.ShouldBeTrue();

        var admin = NewUser();
        admin.Role = UserRole.Admin;
        admin.ConfirmEmail(Now);
        admin.Role.ShouldBe(UserRole.Admin);
    }

    [Fact]
    public void Bootstrap_addresses_become_super_admins()
    {
        var user = NewUser();
        user.ConfirmEmail(Now, isBootstrapSuperAdmin: true);
        user.Role.ShouldBe(UserRole.SuperAdmin);

        new AccountOptions { SuperAdminEmails = [" ROOT@x.test "] }.IsBootstrapSuperAdmin("root@x.test").ShouldBeTrue();
    }

    [Fact]
    public void Account_tokens_are_hashed_url_safe_and_single_use()
    {
        var (entity, token) = AccountToken.Issue("u", AccountTokenPurpose.PasswordReset, Now, TimeSpan.FromHours(1));

        token.ShouldNotContain('+');
        token.ShouldNotContain('/');
        entity.TokenHash.ShouldBe(RefreshToken.Hash(token));
        entity.IsValidAt(Now.AddMinutes(59)).ShouldBeTrue();
        entity.IsValidAt(Now.AddHours(1)).ShouldBeFalse();

        entity.MarkUsed(Now);
        entity.IsValidAt(Now).ShouldBeFalse();
    }

    [Fact]
    public void Setting_a_password_clears_the_lockout()
    {
        var user = NewUser();
        for (var i = 0; i < User.MaxFailedAccessAttempts; i++)
            user.RegisterFailedLogin(Now);

        user.SetPassword("new-hash");

        user.IsLockedOut(Now).ShouldBeFalse();
        user.AccessFailedCount.ShouldBe(0);
    }

    [Fact]
    public void Links_carry_the_user_and_an_escaped_token()
    {
        new AccountOptions { WebAppBaseUrl = "https://app.test/" }.Link("verify-email", "u1", "a+b")
            .ShouldBe("https://app.test/verify-email?userId=u1&token=a%2Bb");
    }
}
