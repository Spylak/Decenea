using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

public sealed record UserRegistered(string UserId, string Email) : DomainEvent;
