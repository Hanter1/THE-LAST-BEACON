namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// One enemy a bonfire can put back to the state it had at the start of the level.
    /// Presentation supplies the body. This contract has no engine types.
    /// </summary>
    public interface IEncounterMember
    {
        /// <summary>
        /// Stable id for this encounter. A second registration of the same id is ignored.
        /// </summary>
        int Id { get; }

        /// <summary>
        /// False when the body is gone. A rest skips that member.
        /// </summary>
        bool IsPresent { get; }

        /// <summary>
        /// Fills health, clears the swing and the aggression, and returns the body home.
        /// A call that arrives while this member is already restoring does nothing.
        /// </summary>
        void RestoreAfterRest();
    }
}
