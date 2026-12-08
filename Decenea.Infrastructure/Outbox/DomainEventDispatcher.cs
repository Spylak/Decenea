using System.Collections.Concurrent;
using System.Reflection;
using Decenea.Application.Abstractions.Messaging;
using Decenea.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Decenea.Infrastructure.Outbox;

/// <summary>Invokes every registered <see cref="IDomainEventHandler{TEvent}"/> for an event's runtime type.</summary>
internal static class DomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, MethodInfo Handle)> Cache = new();

    public static async Task DispatchAsync(IServiceProvider services, IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var (handlerType, handle) = Cache.GetOrAdd(domainEvent.GetType(), eventType =>
        {
            var type = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
            return (type, type.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!);
        });

        foreach (var handler in services.GetServices(handlerType))
            await (Task)handle.Invoke(handler, [domainEvent, cancellationToken])!;
    }
}
