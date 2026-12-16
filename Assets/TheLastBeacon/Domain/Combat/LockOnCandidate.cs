namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// One possible target already measured from the player's view.
    /// SignedAngleDegrees is negative to the left of forward and positive to the right.
    /// </summary>
    public struct LockOnCandidate
    {
        public LockOnCandidate(
            int id,
            bool isAlive,
            bool isVisible,
            float distance,
            float signedAngleDegrees)
        {
            CombatNumbers.RequireNonNegative(distance, nameof(distance));
            Id = id;
            IsAlive = isAlive;
            IsVisible = isVisible;
            Distance = distance;
            SignedAngleDegrees = signedAngleDegrees;
        }

        public int Id { get; }

        public bool IsAlive { get; }

        public bool IsVisible { get; }

        public float Distance { get; }

        public float SignedAngleDegrees { get; }
    }
}
