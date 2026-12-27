using DDD.Core.Domain.Abstractions.Entities;
using DDD.Core.Domain.Abstractions.Events;

namespace DDD.Core.Domain.Models.Entities;

public abstract class AggregateRoot<TPrimaryKey> : Entity<TPrimaryKey>, IAggregateRoot
       where TPrimaryKey : struct
{
    private readonly List<IDomainEvent> _domainEvents;

    public virtual IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    protected AggregateRoot()
    {
        _domainEvents = new List<IDomainEvent>();
    }
    public IEnumerable<IDomainEvent> GetEvents() => _domainEvents.AsEnumerable();

    public virtual void AddDomainEvent(IDomainEvent newEvent)
    {
        ArgumentNullException.ThrowIfNull(newEvent);
        _domainEvents.Add(newEvent);
    }

    public virtual void RemoveDomainEvent(IDomainEvent eventItem)
    {
        ArgumentNullException.ThrowIfNull(eventItem);
        _domainEvents.Remove(eventItem);
    }

    public virtual void ClearEvents()
    {
        _domainEvents.Clear();
    }
}

public abstract class AggregateRoot : AggregateRoot<long>
{

}
