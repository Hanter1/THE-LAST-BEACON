using System;
using TheLastBeacon.Domain.Events;

namespace TheLastBeacon.Application.Events
{
    /// <summary>
    /// Inbound port for domain facts. Handlers run on the thread that publishes.
    /// </summary>
    public interface IDomainEventSubscriber
    {
        void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class, IDomainEvent;

        void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : class, IDomainEvent;
    }
}
