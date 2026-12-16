namespace TheLastBeacon.Application.Events
{
    /// <summary>
    /// Both sides of the in-process event channel. The composition root passes one
    /// instance wherever either side is required.
    /// </summary>
    public interface IDomainEventBus : IDomainEventPublisher, IDomainEventSubscriber
    {
    }
}
