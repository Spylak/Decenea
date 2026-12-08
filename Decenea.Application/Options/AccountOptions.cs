namespace Decenea.Application.Options;

public sealed class AccountOptions
{
    public const string SectionName = "Accounts";

    /// <summary>Where the web app is served; links in emails point here.</summary>
    public string WebAppBaseUrl { get; set; } = "http://localhost:5120";

    /// <summary>Addresses that become super admins when they verify, to bootstrap administration.</summary>
    public string[] SuperAdminEmails { get; set; } = [];

    public int VerificationTokenHours { get; set; } = 48;
    public int PasswordResetTokenMinutes { get; set; } = 60;

    public bool IsBootstrapSuperAdmin(string email) =>
        SuperAdminEmails.Any(e => string.Equals(e.Trim(), email, StringComparison.OrdinalIgnoreCase));

    public string Link(string path, string userId, string token) =>
        $"{WebAppBaseUrl.TrimEnd('/')}/{path}?userId={Uri.EscapeDataString(userId)}&token={Uri.EscapeDataString(token)}";
}
