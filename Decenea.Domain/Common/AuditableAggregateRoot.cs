namespace Decenea.Domain.Common;

public abstract class AuditableAggregateRoot : AuditableEntity, IHasDomainEvents
{
    protected AuditableAggregateRoot() { }

    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>Records an event; it is written to the outbox in the same transaction as this aggregate.</summary>
    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
