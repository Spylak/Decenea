using Decenea.Domain.Common;

namespace Decenea.Application.Abstractions.Messaging;

/// <summary>
/// Handles a domain event after the transaction that raised it has committed. Handlers are registered in DI
/// automatically and run in their own scope by the outbox job; a failure is retried with the whole message.
/// </summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
