using System.Net;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Test;
using Decenea.Common.Requests.User;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #30: verification, password reset, profile and roles.</summary>
[Collection(ApiCollection.Name)]
public sealed class AccountTests(DeceneaApiFactory factory)
{
    private const string NewPassword = "N3w-Passw0rd!";

    private async Task<UserRole> RoleAsync(ApiSession session) => (await session.Users.GetMe()).Data!.Role;

    [Fact]
    public async Task Verifying_the_email_promotes_a_guest_to_member()
    {
        var session = await ApiSession.CreateAsync(factory);
        (await RoleAsync(session)).ShouldBe(UserRole.Guest);

        var (userId, token) = await factory.Emails.WaitForLinkAsync(session.Email, "Confirm");
        userId.ShouldBe(session.UserId);
        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, token))).IsError.ShouldBeFalse();

        var me = (await session.Users.GetMe()).Data!;
        me.EmailConfirmed.ShouldBeTrue();
        me.Role.ShouldBe(UserRole.Member);

        await session.LoginAsync();
        (await session.Tests.Get(new GetManyTestsRequest())).IsError.ShouldBeFalse("members can use author features after logging in again");
    }

    [Fact]
    public async Task Verification_links_work_once()
    {
        var session = await ApiSession.CreateAsync(factory);
        var (userId, token) = await factory.Emails.WaitForLinkAsync(session.Email, "Confirm");

        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, token))).IsError.ShouldBeFalse();
        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, token))).Messages.Keys.ShouldContain("Account.InvalidToken");
        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, "made-up"))).Messages.Keys.ShouldContain("Account.InvalidToken");
    }

    [Fact]
    public async Task Resending_replaces_the_earlier_link()
    {
        var session = await ApiSession.CreateAsync(factory);
        var (userId, first) = await factory.Emails.WaitForLinkAsync(session.Email, "Confirm");

        (await session.Auth.ResendVerification(new EmailRequest(session.Email))).IsError.ShouldBeFalse();
        var (_, second) = await factory.Emails.WaitForLinkAsync(session.Email, "Confirm", count: 2);

        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, first))).IsError.ShouldBeTrue();
        (await session.Auth.VerifyEmail(new VerifyEmailRequest(userId, second))).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Password_reset_requests_reveal_nothing_about_unknown_emails()
    {
        var session = await ApiSession.CreateAsync(factory);
        var unknown = $"nobody-{Guid.NewGuid():N}@decenea.test";

        (await session.Auth.ForgotPassword(new EmailRequest(unknown))).IsError.ShouldBeFalse();

        await Task.Delay(2000, TestContext.Current.CancellationToken);
        factory.Emails.To(unknown).ShouldBeEmpty();
    }

    [Fact]
    public async Task Resetting_the_password_signs_out_everywhere()
    {
        var session = await ApiSession.CreateAsync(factory);
        var oldRefresh = session.RefreshToken!;
        (await session.Auth.ForgotPassword(new EmailRequest(session.Email))).IsError.ShouldBeFalse();
        var (userId, token) = await factory.Emails.WaitForLinkAsync(session.Email, "Reset");

        (await session.Auth.ResetPassword(new ResetPasswordRequest(userId, token, "weak"))).IsError.ShouldBeTrue();
        (await session.Auth.ResetPassword(new ResetPasswordRequest(userId, token, NewPassword))).IsError.ShouldBeFalse();

        (await session.Auth.ResetPassword(new ResetPasswordRequest(userId, token, NewPassword))).Messages.Keys.ShouldContain("Account.InvalidToken");
        (await session.Auth.RefreshToken(new RegenerateAuthTokensRequest(oldRefresh))).IsError.ShouldBeTrue();
        (await session.Auth.Login(new LoginUserRequest { Email = session.Email, Password = ApiSession.Password })).IsError.ShouldBeTrue();
        await session.LoginAsync(NewPassword);
    }

    [Fact]
    public async Task Changing_the_password_needs_the_current_one()
    {
        var session = await ApiSession.CreateAsync(factory);

        (await session.Users.ChangePassword(new ChangePasswordRequest("Wrong-passw0rd", NewPassword)))
            .Messages.Keys.ShouldContain("Account.WrongPassword");
        (await session.Users.ChangePassword(new ChangePasswordRequest(ApiSession.Password, NewPassword))).IsError.ShouldBeFalse();

        await session.LoginAsync(NewPassword);
    }

    [Fact]
    public async Task Users_edit_only_their_own_profile()
    {
        var session = await ApiSession.CreateAsync(factory);
        var before = (await session.Users.GetMe()).Data!;

        var updated = await session.Users.UpdateMe(new UpdateProfileRequest
        {
            Version = before.Version,
            FirstName = "Ada",
            LastName = "Lovelace",
            PhoneNumber = "123"
        });

        updated.IsError.ShouldBeFalse(string.Join(", ", updated.Messages.Values));
        var me = (await session.Users.GetMe()).Data!;
        (me.FirstName, me.LastName, me.PhoneNumber, me.Email).ShouldBe(("Ada", "Lovelace", "123", session.Email));
    }

    [Fact]
    public async Task Admins_manage_member_roles_within_their_rights()
    {
        var admin = await ApiSession.CreateAsync(factory, UserRole.Admin);
        var guest = await ApiSession.CreateAsync(factory);

        (await admin.Users.GetMany()).Data!.ShouldContain(u => u.Id == guest.UserId);
        (await admin.Users.ChangeRole(new ChangeUserRoleRequest(guest.UserId, UserRole.Member))).Data!.Role.ShouldBe(UserRole.Member);
        (await admin.Users.ChangeRole(new ChangeUserRoleRequest(guest.UserId, UserRole.Admin))).Messages.Keys.ShouldContain("Roles.NotAllowed");
        (await admin.Users.ChangeRole(new ChangeUserRoleRequest(admin.UserId, UserRole.SuperAdmin))).Messages.Keys.ShouldContain("Roles.Self");
    }

    [Fact]
    public async Task Members_cannot_manage_roles()
    {
        var member = await ApiSession.CreateAsync(factory, UserRole.Member);

        var response = await member.Http.GetAsync("api/users/get-many", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_bootstrap_address_becomes_super_admin_when_verified()
    {
        var root = await ApiSession.CreateAsync(factory, email: DeceneaApiFactory.BootstrapSuperAdminEmail);
        var (userId, token) = await factory.Emails.WaitForLinkAsync(root.Email, "Confirm");

        (await root.Auth.VerifyEmail(new VerifyEmailRequest(userId, token))).IsError.ShouldBeFalse();

        (await RoleAsync(root)).ShouldBe(UserRole.SuperAdmin);
    }
}
