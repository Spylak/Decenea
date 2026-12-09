namespace Decenea.WebApp.Helpers;

/// <summary>Where the API lives, for links to API-served resources such as uploaded images.</summary>
public sealed record ApiEndpoint(Uri BaseUrl)
{
    /// <summary>The API's origin (scheme, host, port), e.g. http://localhost:5080.</summary>
    public string Origin => BaseUrl.GetLeftPart(UriPartial.Authority);
}

public static class ApiConfiguration
{
    public const string DefaultBaseUrl = "/api";

    /// <summary>
    /// Resolves the API base address from configuration. Absolute URLs are used as-is; relative ones
    /// (the default "/api") are resolved against the address the web app is served from.
    /// </summary>
    public static Uri ResolveBaseUrl(string? configured, string hostBaseAddress)
    {
        var value = string.IsNullOrWhiteSpace(configured) ? DefaultBaseUrl : configured.Trim();
        var uri = Uri.TryCreate(value, UriKind.Absolute, out var absolute) && absolute.Scheme.StartsWith("http")
            ? absolute
            : new Uri(new Uri(hostBaseAddress), value);

        // Refit appends routes that start with "/" to the base path, so keep the base without a trailing slash.
        return new Uri(uri.ToString().TrimEnd('/'));
    }
}
