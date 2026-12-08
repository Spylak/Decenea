using System.Net;
using System.Net.Http.Json;
using Decenea.Common.Apis;
using Decenea.Common.Requests.User;
using Decenea.IntegrationTests.Infrastructure;
using Refit;

namespace Decenea.IntegrationTests;

public sealed class RateLimitedApiFactory : DeceneaApiFactory
{
    public const int Limit = 3;
    protected override int AuthPermitLimit => Limit;
}

/// <summary>Regression tests for #11: authentication endpoints are throttled per client.</summary>
public sealed class RateLimitingTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    // One test: every request in this class shares the same client address and limiter window.
    [Fact]
    public async Task Auth_endpoints_are_throttled_after_the_limit()
    {
        var http = ApiSession.CreateClient(factory);
        var login = new LoginUserRequest { Email = "someone@decenea.test", Password = "Wrong-passw0rd" };

        for (var i = 0; i < RateLimitedApiFactory.Limit; i++)
        {
            var allowed = await http.PutAsJsonAsync("api/auth/login", login, cancellationToken: TestContext.Current.CancellationToken);
            allowed.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        var throttled = await http.PutAsJsonAsync("api/auth/regenerate-auth-tokens", new { refreshToken = "x", accessToken = "y" }, cancellationToken: TestContext.Current.CancellationToken);
        throttled.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        throttled.Headers.RetryAfter.ShouldNotBeNull();
        throttled.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        // The web app reads the same body as an ordinary error result.
        var auth = RestService.ForGenerated<IAuthApi>(http, ApiSession.RefitSettings);
        var viaClient = await auth.Login(login);
        viaClient.IsError.ShouldBeTrue();
        viaClient.Messages.Keys.ShouldContain("Auth.TooManyRequests");
    }

    [Fact]
    public async Task Non_auth_endpoints_are_not_throttled()
    {
        var http = ApiSession.CreateClient(factory);

        for (var i = 0; i < RateLimitedApiFactory.Limit * 3; i++)
            (await http.GetAsync("api/tests/get-many", TestContext.Current.CancellationToken)).StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }
}
