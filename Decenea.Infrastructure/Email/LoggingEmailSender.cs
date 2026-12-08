using Decenea.Application.Abstractions.Email;
using Microsoft.Extensions.Options;
using Serilog;

namespace Decenea.Infrastructure.Email;

/// <summary>Used when no SMTP host is configured: records that an email would have been sent.</summary>
internal sealed class LoggingEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (options.Value.LogBodies)
            Log.Information("Email (not sent, no SMTP host) to {To}: {Subject}\n{Body}", message.To, message.Subject, message.TextBody);
        else
            Log.Warning("Email (not sent, no SMTP host configured) to {To}: {Subject}", message.To, message.Subject);

        return Task.CompletedTask;
    }
}
