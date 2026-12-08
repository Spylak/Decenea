using System.Collections.Concurrent;
using Decenea.Application.Abstractions.Messaging;
using Decenea.Domain.Aggregates.UserAggregate;

namespace Decenea.IntegrationTests.Infrastructure;

/// <summary>Records UserRegistered events delivered by the outbox, keyed by email.</summary>
public sealed class CapturingUserRegisteredHandler : IDomainEventHandler<UserRegistered>
{
    public static readonly ConcurrentDictionary<string, UserRegistered> Received = new();

    public Task HandleAsync(UserRegistered domainEvent, CancellationToken cancellationToken)
    {
        Received[domainEvent.Email] = domainEvent;
        return Task.CompletedTask;
    }
}
