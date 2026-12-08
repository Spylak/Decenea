using System.Text.Json;
using Decenea.Domain.Common;

namespace Decenea.Infrastructure.Outbox;

/// <summary>A domain event waiting to be published after the transaction that raised it committed.</summary>
public sealed class OutboxMessage : Entity
{
    public const int MaxAttempts = 5;

    public required string CreatedBy { get; init; }
    public DateTime OccurredOnUtc { get; init; }

    /// <summary>"Namespace.Type, Assembly" of the event, used to deserialize it.</summary>
    public required string Type { get; init; }

    public required string DomainEvent { get; init; }
    public DateTime? ProcessedOnUtc { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }

    public static OutboxMessage From(IDomainEvent domainEvent, string createdBy)
    {
        var type = domainEvent.GetType();
        return new OutboxMessage
        {
            CreatedBy = createdBy,
            OccurredOnUtc = domainEvent.OccurredOnUtc,
            Type = $"{type.FullName}, {type.Assembly.GetName().Name}",
            DomainEvent = JsonSerializer.Serialize(domainEvent, type)
        };
    }

    public IDomainEvent ToDomainEvent()
    {
        var type = System.Type.GetType(Type, throwOnError: true)!;
        return (IDomainEvent)(JsonSerializer.Deserialize(DomainEvent, type)
                              ?? throw new InvalidOperationException($"Outbox message {Id} has no event content."));
    }

    public void MarkPublished(DateTime nowUtc)
    {
        Attempts++;
        ProcessedOnUtc = nowUtc;
        Error = null;
    }

    /// <summary>Records a failure; after <see cref="MaxAttempts"/> the message is parked with its last error.</summary>
    public void MarkFailed(DateTime nowUtc, string error)
    {
        Attempts++;
        Error = error.Length > 2000 ? error[..2000] : error;
        if (Attempts >= MaxAttempts)
            ProcessedOnUtc = nowUtc;
    }
}
