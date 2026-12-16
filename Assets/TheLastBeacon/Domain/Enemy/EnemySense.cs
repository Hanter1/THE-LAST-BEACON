using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Enemy
{
    /// <summary>
    /// What the enemy knows about its target this tick. Distance is horizontal.
    /// </summary>
    public struct EnemySense
    {
        public EnemySense(bool hasLivingTarget, float distance)
        {
            CombatNumbers.RequireNonNegative(distance, nameof(distance));
            HasLivingTarget = hasLivingTarget;
            Distance = distance;
        }

        public bool HasLivingTarget { get; }

        public float Distance { get; }
    }
}
