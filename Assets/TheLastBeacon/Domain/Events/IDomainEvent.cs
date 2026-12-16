namespace TheLastBeacon.Domain.Events
{
    /// <summary>
    /// Marker for a fact that already happened inside the domain.
    /// Implementations stay in Domain and must not mention Unity.
    /// </summary>
    public interface IDomainEvent
    {
    }
}
