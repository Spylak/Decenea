using Decenea.Common.Requests.User;
using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #6: failed logins are counted and lock the account.</summary>
[Collection(ApiCollection.Name)]
public sealed class LoginLockoutTests(DeceneaApiFactory factory)
{
    private static Task<Common.Common.ApiResponseResult<Common.DataTransferObjects.Auth.LoginUserResponse>> LoginAsync(
        ApiSession session, string password) =>
        session.Auth.Login(new LoginUserRequest { Email = session.Email, Password = password });

    [Fact]
    public async Task Correct_password_is_refused_once_the_account_is_locked()
    {
        var session = await ApiSession.CreateAsync(factory);

        for (var i = 0; i < User.MaxFailedAccessAttempts; i++)
            (await LoginAsync(session, "Wrong-passw0rd")).IsError.ShouldBeTrue();

        var locked = await LoginAsync(session, ApiSession.Password);

        locked.IsError.ShouldBeTrue();
        locked.Data.ShouldBeNull();
    }

    [Fact]
    public async Task Successful_login_resets_failed_attempts()
    {
        var session = await ApiSession.CreateAsync(factory);

        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < User.MaxFailedAccessAttempts - 1; i++)
                (await LoginAsync(session, "Wrong-passw0rd")).IsError.ShouldBeTrue();

            var ok = await LoginAsync(session, ApiSession.Password);
            ok.IsError.ShouldBeFalse(string.Join(", ", ok.Messages.Values));
        }
    }

    [Fact]
    public async Task Login_works_again_after_the_lockout_expires()
    {
        var session = await ApiSession.CreateAsync(factory);
        for (var i = 0; i < User.MaxFailedAccessAttempts; i++)
            await LoginAsync(session, "Wrong-passw0rd");

        await factory.QueryAsync(db => db.Set<User>()
            .Where(u => u.Email == session.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, DateTime.UtcNow.AddSeconds(-1))));

        (await LoginAsync(session, ApiSession.Password)).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task A_new_account_is_not_locked()
    {
        // Before the fix, an account with LockoutEnabled = true could never log in.
        var session = await ApiSession.CreateAsync(factory);

        (await LoginAsync(session, ApiSession.Password)).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Locked_accounts_cannot_refresh_tokens()
    {
        var session = await ApiSession.CreateAsync(factory);
        var access = session.Http.DefaultRequestHeaders.Authorization!.Parameter!;
        for (var i = 0; i < User.MaxFailedAccessAttempts; i++)
            await LoginAsync(session, "Wrong-passw0rd");

        var refreshed = await session.Auth.RefreshToken(new RegenerateAuthTokensRequest(session.RefreshToken!, access));

        refreshed.IsError.ShouldBeTrue();
        refreshed.Messages.Keys.ShouldContain("General.Forbidden");
    }
}
