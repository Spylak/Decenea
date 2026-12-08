namespace Decenea.Domain.Common;

public abstract record DomainEvent : IDomainEvent
{
    public string Id { get; init; } = Ulid.NewUlid().ToString();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
