using System.Net;
using Decenea.Application.Abstractions.Email;
using Decenea.Application.Abstractions.Messaging;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account;

/// <summary>
/// Sends verification and password reset emails from outbox events. Tokens are created here, after commit,
/// so their plaintext never reaches the database; a retried send issues a fresh token.
/// </summary>
public sealed class AccountEmails(IDeceneaDbContext dbContext, IEmailSender emailSender, IOptions<AccountOptions> options) :
    IDomainEventHandler<UserRegistered>,
    IDomainEventHandler<EmailVerificationRequested>,
    IDomainEventHandler<PasswordResetRequested>,
    IDomainEventHandler<RegistrationAttemptedForExistingAccount>
{
    public const string ModifiedBy = "accounts";

    public Task HandleAsync(UserRegistered domainEvent, CancellationToken cancellationToken) =>
        SendVerificationAsync(domainEvent.UserId, cancellationToken);

    public Task HandleAsync(EmailVerificationRequested domainEvent, CancellationToken cancellationToken) =>
        SendVerificationAsync(domainEvent.UserId, cancellationToken);

    public async Task HandleAsync(PasswordResetRequested domainEvent, CancellationToken cancellationToken)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Id == domainEvent.UserId, cancellationToken);
        if (user is null)
            return;

        var token = await IssueAsync(user.Id, AccountTokenPurpose.PasswordReset,
            TimeSpan.FromMinutes(options.Value.PasswordResetTokenMinutes), cancellationToken);
        var link = options.Value.Link("reset-password", user.Id, token);

        await emailSender.SendAsync(Compose(user.Email, "Reset your Decenea password",
            $"Someone asked to reset the password for {user.Email}. Use this link within {options.Value.PasswordResetTokenMinutes} minutes:",
            link, "If it wasn't you, ignore this email; your password stays the same."), cancellationToken);
    }

    public async Task HandleAsync(RegistrationAttemptedForExistingAccount domainEvent, CancellationToken cancellationToken)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Id == domainEvent.UserId, cancellationToken);
        if (user is null)
            return;

        var link = $"{options.Value.WebAppBaseUrl.TrimEnd('/')}/forgot-password";
        await emailSender.SendAsync(Compose(user.Email, "Someone tried to create a Decenea account with your email",
            $"Someone tried to register a new account with {user.Email}, which already has one. If that was you, sign in or reset your password here:",
            link, "If it wasn't you, you can ignore this email; nothing has changed."), cancellationToken);
    }

    private async Task SendVerificationAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || user.EmailConfirmed)
            return;

        var token = await IssueAsync(user.Id, AccountTokenPurpose.EmailVerification,
            TimeSpan.FromHours(options.Value.VerificationTokenHours), cancellationToken);
        var link = options.Value.Link("verify-email", user.Id, token);

        await emailSender.SendAsync(Compose(user.Email, "Confirm your Decenea email address",
            "Confirm your email address to finish setting up your account:",
            link, "If you didn't create an account, you can ignore this email."), cancellationToken);
    }

    /// <summary>Issues a token and invalidates earlier ones for the same purpose, so only the newest link works.</summary>
    private async Task<string> IssueAsync(string userId, AccountTokenPurpose purpose, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var previous = await dbContext.Set<AccountToken>()
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var old in previous)
            old.MarkUsed(now);

        var (entity, token) = AccountToken.Issue(userId, purpose, now, lifetime);
        await dbContext.Set<AccountToken>().AddAsync(entity, cancellationToken);

        dbContext.ModifiedBy = ModifiedBy;
        var saved = await dbContext.SaveChangesAsync(cancellationToken);
        if (saved.IsError)
            throw new InvalidOperationException($"Saving the {purpose} token failed: {saved.FirstError.Description}");

        return token;
    }

    private static EmailMessage Compose(string to, string subject, string intro, string link, string footer)
    {
        var text = $"{intro}\n\n{link}\n\n{footer}\n";
        var html = $"<p>{WebUtility.HtmlEncode(intro)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">{WebUtility.HtmlEncode(link)}</a></p><p>{WebUtility.HtmlEncode(footer)}</p>";
        return new EmailMessage(to, subject, text, html);
    }
}
