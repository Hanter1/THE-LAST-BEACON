namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Something the lock-on selector may acquire. Presentation supplies the
    /// position and whether a ray can see it. The selector does not search the scene.
    /// </summary>
    public interface ILockableTarget
    {
        int TargetId { get; }

        bool IsAlive { get; }

        WorldPoint Position { get; }
    }
}
