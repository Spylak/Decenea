using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

public sealed record EmailVerificationRequested(string UserId) : DomainEvent;

public sealed record PasswordResetRequested(string UserId) : DomainEvent;
