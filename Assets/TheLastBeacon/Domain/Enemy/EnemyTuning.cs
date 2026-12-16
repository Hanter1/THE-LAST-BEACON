using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Enemy
{
    /// <summary>
    /// Perception and stun. The swing itself is the enemy <see cref="CombatTuning"/> light profile.
    /// </summary>
    public sealed class EnemyTuning
    {
        public EnemyTuning(
            float detectRange,
            float loseRange,
            float attackRange,
            float stunDuration,
            float attackStaminaCost)
        {
            CombatNumbers.RequirePositive(detectRange, nameof(detectRange));
            CombatNumbers.RequireNonNegative(loseRange, nameof(loseRange));
            CombatNumbers.RequirePositive(attackRange, nameof(attackRange));
            CombatNumbers.RequireNonNegative(stunDuration, nameof(stunDuration));
            CombatNumbers.RequireNonNegative(attackStaminaCost, nameof(attackStaminaCost));
            if (loseRange < detectRange)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(loseRange),
                    loseRange,
                    "Lose range cannot be shorter than detect range.");
            }

            if (attackRange >= detectRange)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(attackRange),
                    attackRange,
                    "Attack range must sit inside the detect range so the enemy can chase.");
            }

            DetectRange = detectRange;
            LoseRange = loseRange;
            AttackRange = attackRange;
            StunDuration = stunDuration;
            AttackStaminaCost = attackStaminaCost;
        }

        public float DetectRange { get; }

        public float LoseRange { get; }

        public float AttackRange { get; }

        public float StunDuration { get; }

        public float AttackStaminaCost { get; }

        public static EnemyTuning CreateDefault()
        {
            return new EnemyTuning(8f, 10f, 1.65f, 0.55f, 8f);
        }
    }
}
