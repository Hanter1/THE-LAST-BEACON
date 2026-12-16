using TheLastBeacon.Domain.Events;

namespace TheLastBeacon.Application.Events
{
    /// <summary>
    /// Outbound port for domain facts. Callers depend on this, not on a concrete bus.
    /// </summary>
    public interface IDomainEventPublisher
    {
        void Publish<TEvent>(TEvent domainEvent) where TEvent : class, IDomainEvent;
    }
}
