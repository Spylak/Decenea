namespace Decenea.Domain.Common;

/// <summary>Something that happened in the domain, delivered after commit through the outbox.</summary>
public interface IDomainEvent
{
    string Id { get; init; }
    DateTime OccurredOnUtc { get; init; }
}
