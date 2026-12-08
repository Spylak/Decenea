using Decenea.WebApp.Helpers;

namespace Decenea.WebApp.Tests;

public sealed class ApiConfigurationTests
{
    private const string Host = "https://app.decenea.test/";

    [Theory]
    [InlineData("http://localhost:5080/api", "http://localhost:5080/api")]
    [InlineData("https://api.decenea.test/api/", "https://api.decenea.test/api")]
    [InlineData("/api", "https://app.decenea.test/api")]
    [InlineData(null, "https://app.decenea.test/api")]
    [InlineData("  ", "https://app.decenea.test/api")]
    public void Resolves_the_configured_base_url(string? configured, string expected)
    {
        ApiConfiguration.ResolveBaseUrl(configured, Host).ToString().ShouldBe(expected);
    }
}
