namespace Decenea.Application.Options;

/// <summary>
/// Secrets used for signing tokens and hashing passwords.
/// Never commit real values: use user-secrets locally and environment variables
/// (Auth__JWTSigningKey, Auth__Pepper) or a secret store in deployments.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";
    public const int MinimumSigningKeyLength = 32;

    public string JWTSigningKey { get; set; } = string.Empty;

    /// <summary>Base64-encoded pepper appended to passwords before hashing.</summary>
    public string Pepper { get; set; } = string.Empty;

    public byte[] PepperBytes => Convert.FromBase64String(Pepper);

    public static IEnumerable<string> Validate(AuthOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.JWTSigningKey))
            yield return $"{SectionName}:JWTSigningKey is missing.";
        else if (options.JWTSigningKey.Length < MinimumSigningKeyLength)
            yield return $"{SectionName}:JWTSigningKey must be at least {MinimumSigningKeyLength} characters.";

        if (string.IsNullOrWhiteSpace(options.Pepper))
            yield return $"{SectionName}:Pepper is missing.";
        else if (!IsBase64(options.Pepper))
            yield return $"{SectionName}:Pepper must be a base64 string.";
    }

    private static bool IsBase64(string value)
    {
        var buffer = new Span<byte>(new byte[value.Length]);
        return Convert.TryFromBase64String(value, buffer, out var written) && written > 0;
    }
}
