using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

public sealed record EmailVerificationRequested(string UserId) : DomainEvent;

public sealed record PasswordResetRequested(string UserId) : DomainEvent;

/// <summary>Someone tried to register with an address that already has an account.</summary>
public sealed record RegistrationAttemptedForExistingAccount(string UserId) : DomainEvent;
