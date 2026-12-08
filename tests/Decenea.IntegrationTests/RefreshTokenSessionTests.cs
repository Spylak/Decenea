using Decenea.Common.Apis;
using Decenea.Common.Requests.User;
using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Refit;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #12: per-device hashed refresh tokens with rotation and reuse detection.</summary>
[Collection(ApiCollection.Name)]
public sealed class RefreshTokenSessionTests(DeceneaApiFactory factory)
{
    private IAuthApi AnonymousAuth() => RestService.ForGenerated<IAuthApi>(ApiSession.CreateClient(factory), ApiSession.RefitSettings);

    private async Task<string> LoginOnAnotherDeviceAsync(ApiSession session)
    {
        var login = await AnonymousAuth().Login(new LoginUserRequest { Email = session.Email, Password = ApiSession.Password, RememberMe = true });
        login.IsError.ShouldBeFalse();
        return login.Data!.AuthTokensResponse.RefreshToken!;
    }

    private async Task<string?> RefreshAsync(string refreshToken)
    {
        var result = await AnonymousAuth().RefreshToken(new RegenerateAuthTokensRequest(refreshToken));
        return result.IsError ? null : result.Data!.RefreshToken;
    }

    [Fact]
    public async Task Logging_in_on_a_second_device_keeps_the_first_session()
    {
        var session = await ApiSession.CreateAsync(factory);
        var secondDevice = await LoginOnAnotherDeviceAsync(session);

        (await RefreshAsync(session.RefreshToken!)).ShouldNotBeNull();
        (await RefreshAsync(secondDevice)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Refresh_rotates_the_token()
    {
        var session = await ApiSession.CreateAsync(factory);

        var rotated = await RefreshAsync(session.RefreshToken!);

        rotated.ShouldNotBeNull().ShouldNotBe(session.RefreshToken);
        (await RefreshAsync(rotated)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Replaying_a_used_token_revokes_the_whole_session_only()
    {
        var session = await ApiSession.CreateAsync(factory);
        var otherDevice = await LoginOnAnotherDeviceAsync(session);
        var rotated = await RefreshAsync(session.RefreshToken!);

        (await RefreshAsync(session.RefreshToken!)).ShouldBeNull("the used token was replayed");

        (await RefreshAsync(rotated!)).ShouldBeNull("the session the replayed token belonged to is revoked");
        (await RefreshAsync(otherDevice)).ShouldNotBeNull("other devices are unaffected");
    }

    [Fact]
    public async Task Logout_revokes_this_device_only()
    {
        var session = await ApiSession.CreateAsync(factory);
        var otherDevice = await LoginOnAnotherDeviceAsync(session);

        var logout = await AnonymousAuth().Logout(new LogoutRequest(session.RefreshToken!));

        logout.IsError.ShouldBeFalse();
        (await RefreshAsync(session.RefreshToken!)).ShouldBeNull();
        (await RefreshAsync(otherDevice)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Logout_with_an_unknown_token_reveals_nothing()
    {
        (await AnonymousAuth().Logout(new LogoutRequest("not-a-token"))).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Tokens_are_stored_hashed_with_the_device()
    {
        var session = await ApiSession.CreateAsync(factory);

        var stored = await factory.QueryAsync(db => db.Set<RefreshToken>().AsNoTracking()
            .SingleAsync(t => t.UserId == session.UserId));

        stored.TokenHash.ShouldBe(RefreshToken.Hash(session.RefreshToken!));
        stored.TokenHash.ShouldNotBe(session.RefreshToken);
    }
}
