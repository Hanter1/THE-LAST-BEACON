using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Enemy
{
    /// <summary>
    /// What the enemy knows about its target this tick. Distance is horizontal.
    /// </summary>
    public struct EnemySense
    {
        public EnemySense(bool hasLivingTarget, float distance, bool atAnchor = false)
        {
            CombatNumbers.RequireNonNegative(distance, nameof(distance));
            HasLivingTarget = hasLivingTarget;
            Distance = distance;
            AtAnchor = atAnchor;
        }

        public bool HasLivingTarget { get; }

        public float Distance { get; }

        /// <summary>
        /// True when the body is close enough to the spot it started from.
        /// Patrol uses this to go back to idle.
        /// </summary>
        public bool AtAnchor { get; }
    }
}
