using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #9: only configured origins may call the API from a browser.</summary>
[Collection(ApiCollection.Name)]
public sealed class CorsTests(DeceneaApiFactory factory)
{
    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "PUT");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Configured_origin_is_allowed_without_credentials()
    {
        var response = await PreflightAsync(DeceneaApiFactory.WebAppOrigin);

        response.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe([DeceneaApiFactory.WebAppOrigin]);
        response.Headers.Contains("Access-Control-Allow-Credentials").ShouldBeFalse();
    }

    [Fact]
    public async Task Other_origins_are_not_allowed()
    {
        var response = await PreflightAsync("https://evil.example");

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }
}
