using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Web;
using Decenea.Application.Abstractions.Email;

namespace Decenea.IntegrationTests.Infrastructure;

/// <summary>Collects outgoing email instead of sending it.</summary>
public sealed partial class CapturingEmailSender : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> To(string email) => Sent.Where(m => m.To == email).ToList();

    /// <summary>Waits for the <paramref name="count"/>-th email to <paramref name="email"/> whose subject contains <paramref name="subject"/> and returns its link.</summary>
    public async Task<(string UserId, string Token)> WaitForLinkAsync(string email, string subject, int count = 1)
    {
        var messages = await Eventually.GetAsync(
            () => Task.FromResult(To(email).Where(m => m.Subject.Contains(subject)).ToList()),
            m => m.Count >= count);
        var url = Link().Match(messages[count - 1].TextBody).Value;
        var query = HttpUtility.ParseQueryString(new Uri(url).Query);
        return (query["userId"]!, query["token"]!);
    }

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex Link();
}
