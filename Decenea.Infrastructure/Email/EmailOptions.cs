namespace Decenea.Infrastructure.Email;

/// <summary>SMTP settings. Any provider that accepts SMTP works; without a Host, emails are only logged.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;

    /// <summary>Use STARTTLS when the server offers it (or TLS on port 465). Off for local catchers like Mailpit.</summary>
    public bool UseTls { get; set; } = true;

    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@decenea.local";
    public string FromName { get; set; } = "Decenea";

    /// <summary>Log full message bodies when no SMTP host is set (development only: they contain links with tokens).</summary>
    public bool LogBodies { get; set; }
}
