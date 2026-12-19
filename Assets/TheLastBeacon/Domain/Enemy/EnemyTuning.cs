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
            float attackStaminaCost,
            float telegraphDuration = 0.30f,
            float heavyCommitRange = 1.20f,
            float heavyStaminaCost = 14f,
            float anchorRadius = 0.8f)
        {
            CombatNumbers.RequirePositive(detectRange, nameof(detectRange));
            CombatNumbers.RequireNonNegative(loseRange, nameof(loseRange));
            CombatNumbers.RequirePositive(attackRange, nameof(attackRange));
            CombatNumbers.RequireNonNegative(stunDuration, nameof(stunDuration));
            CombatNumbers.RequireNonNegative(attackStaminaCost, nameof(attackStaminaCost));
            CombatNumbers.RequireNonNegative(telegraphDuration, nameof(telegraphDuration));
            CombatNumbers.RequirePositive(heavyCommitRange, nameof(heavyCommitRange));
            CombatNumbers.RequireNonNegative(heavyStaminaCost, nameof(heavyStaminaCost));
            CombatNumbers.RequirePositive(anchorRadius, nameof(anchorRadius));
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

            if (heavyCommitRange >= attackRange)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(heavyCommitRange),
                    heavyCommitRange,
                    "The heavy swing starts inside the attack range, past the light commit.");
            }

            DetectRange = detectRange;
            LoseRange = loseRange;
            AttackRange = attackRange;
            StunDuration = stunDuration;
            AttackStaminaCost = attackStaminaCost;
            TelegraphDuration = telegraphDuration;
            HeavyCommitRange = heavyCommitRange;
            HeavyStaminaCost = heavyStaminaCost;
            AnchorRadius = anchorRadius;
        }

        public float DetectRange { get; }

        public float LoseRange { get; }

        public float AttackRange { get; }

        public float StunDuration { get; }

        public float AttackStaminaCost { get; }

        public float TelegraphDuration { get; }

        public float HeavyCommitRange { get; }

        public float HeavyStaminaCost { get; }

        public float AnchorRadius { get; }

        public static EnemyTuning CreateDefault()
        {
            return new EnemyTuning(8f, 10f, 1.25f, 0.55f, 8f, 0.30f, 1.05f);
        }

        /// <summary>A lesser foe notices later and gives up sooner than the guard.</summary>
        public static EnemyTuning CreateMinion()
        {
            return new EnemyTuning(6f, 9f, 1.25f, 0.55f, 8f, 0.30f, 1.05f);
        }

        /// <summary>A heavy lesser foe: a telegraph stretched to its tempo and barely any stagger.</summary>
        public static EnemyTuning CreateBrute()
        {
            return new EnemyTuning(6f, 9f, 1.25f, 0.15f, 8f, 0.30f / CombatTuning.BruteTempo, 1.05f);
        }
    }
}
