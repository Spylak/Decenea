using System.Net.Http.Headers;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Test;
using Decenea.Common.Requests.User;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests: a remembered session can renew its access token.</summary>
[Collection(ApiCollection.Name)]
public sealed class TokenRefreshTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Refresh_issues_new_tokens_that_work()
    {
        // Member, so the new token can be checked against an endpoint that requires a role.
        var session = await ApiSession.CreateAsync(factory, UserRole.Member);
        var access = session.Http.DefaultRequestHeaders.Authorization!.Parameter!;

        // The web app calls refresh through the anonymous auth client, without a bearer header.
        var anonymous = ApiSession.CreateClient(factory);
        var auth = Refit.RestService.ForGenerated<Common.Apis.IAuthApi>(anonymous, ApiSession.RefitSettings);
        var refreshed = await auth.RefreshToken(new RegenerateAuthTokensRequest(session.RefreshToken!, access));

        refreshed.IsError.ShouldBeFalse(string.Join(", ", refreshed.Messages.Values));
        refreshed.Data!.AccessToken.ShouldNotBeNullOrEmpty();
        refreshed.Data.RefreshToken.ShouldNotBe(session.RefreshToken);

        session.Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.Data.AccessToken);
        (await session.Tests.Get(new GetManyTestsRequest())).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task A_used_refresh_token_cannot_be_used_again()
    {
        var session = await ApiSession.CreateAsync(factory);
        var access = session.Http.DefaultRequestHeaders.Authorization!.Parameter!;
        var first = await session.Auth.RefreshToken(new RegenerateAuthTokensRequest(session.RefreshToken!, access));
        first.IsError.ShouldBeFalse(string.Join(", ", first.Messages.Values));

        var replay = await session.Auth.RefreshToken(new RegenerateAuthTokensRequest(session.RefreshToken!, access));

        replay.IsError.ShouldBeTrue();
    }
}
