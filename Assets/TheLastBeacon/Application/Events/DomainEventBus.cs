using System;
using System.Collections.Generic;
using TheLastBeacon.Domain.Events;

namespace TheLastBeacon.Application.Events
{
    /// <summary>
    /// Synchronous in-memory bus. Not thread-safe. Publish invokes the handlers
    /// registered at the start of the call. A handler that throws stops the rest.
    /// </summary>
    public sealed class DomainEventBus : IDomainEventBus
    {
        readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public void Publish<TEvent>(TEvent domainEvent) where TEvent : class, IDomainEvent
        {
            if (domainEvent == null)
            {
                throw new ArgumentNullException(nameof(domainEvent));
            }

            List<Delegate> handlers;
            if (!_handlers.TryGetValue(typeof(TEvent), out handlers) || handlers.Count == 0)
            {
                return;
            }

            var snapshot = new Delegate[handlers.Count];
            handlers.CopyTo(snapshot);
            for (var i = 0; i < snapshot.Length; i++)
            {
                ((Action<TEvent>)snapshot[i]).Invoke(domainEvent);
            }
        }

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class, IDomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            List<Delegate> handlers;
            if (!_handlers.TryGetValue(typeof(TEvent), out handlers))
            {
                handlers = new List<Delegate>();
                _handlers.Add(typeof(TEvent), handlers);
            }

            handlers.Add(handler);
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : class, IDomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            List<Delegate> handlers;
            if (!_handlers.TryGetValue(typeof(TEvent), out handlers))
            {
                return;
            }

            handlers.Remove(handler);
        }
    }
}
