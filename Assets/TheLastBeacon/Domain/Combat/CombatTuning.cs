using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Separated action profiles plus the pools, the attack cooldown, and hurt i-frames.
    /// </summary>
    public sealed class CombatTuning
    {
        public CombatTuning(
            ActionProfile lightAttack,
            ActionProfile heavyAttack,
            ActionProfile dodge,
            ActionProfile block,
            float attackCooldown,
            float hurtInvulnerability,
            float maximumHealth,
            float maximumStamina,
            float staminaRegenPerSecond,
            float staminaRegenDelay,
            float stunDuration = 0f)
        {
            if (lightAttack == null)
            {
                throw new ArgumentNullException(nameof(lightAttack));
            }

            if (heavyAttack == null)
            {
                throw new ArgumentNullException(nameof(heavyAttack));
            }

            if (dodge == null)
            {
                throw new ArgumentNullException(nameof(dodge));
            }

            if (block == null)
            {
                throw new ArgumentNullException(nameof(block));
            }

            CombatNumbers.RequireNonNegative(attackCooldown, nameof(attackCooldown));
            CombatNumbers.RequireNonNegative(hurtInvulnerability, nameof(hurtInvulnerability));
            CombatNumbers.RequirePositive(maximumHealth, nameof(maximumHealth));
            CombatNumbers.RequirePositive(maximumStamina, nameof(maximumStamina));
            CombatNumbers.RequireNonNegative(staminaRegenPerSecond, nameof(staminaRegenPerSecond));
            CombatNumbers.RequireNonNegative(staminaRegenDelay, nameof(staminaRegenDelay));
            CombatNumbers.RequireNonNegative(stunDuration, nameof(stunDuration));

            LightAttack = lightAttack;
            HeavyAttack = heavyAttack;
            Dodge = dodge;
            Block = block;
            AttackCooldown = attackCooldown;
            HurtInvulnerability = hurtInvulnerability;
            MaximumHealth = maximumHealth;
            MaximumStamina = maximumStamina;
            StaminaRegenPerSecond = staminaRegenPerSecond;
            StaminaRegenDelay = staminaRegenDelay;
            StunDuration = stunDuration;
        }

        public ActionProfile LightAttack { get; }

        public ActionProfile HeavyAttack { get; }

        public ActionProfile Dodge { get; }

        public ActionProfile Block { get; }

        public float AttackCooldown { get; }

        public float HurtInvulnerability { get; }

        public float MaximumHealth { get; }

        public float MaximumStamina { get; }

        public float StaminaRegenPerSecond { get; }

        public float StaminaRegenDelay { get; }

        /// <summary>
        /// How long a lost health point that was not blocked locks the actor.
        /// Zero keeps the previous behaviour: the swing is not interrupted.
        /// </summary>
        public float StunDuration { get; }

        /// <summary>
        /// The test enemy's light swing is the close attack. Heavy is the slower
        /// swing used past the light commit range. Dodge and block are unused.
        /// </summary>
        public static CombatTuning CreateEnemy()
        {
            var light = new ActionProfile(0.40f, 0.22f, 0.48f, 12f, 8f, false);
            var heavy = new ActionProfile(0.55f, 0.28f, 0.62f, 18f, 14f, false);
            return new CombatTuning(
                light,
                heavy,
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                0.45f,
                0.35f,
                50f,
                100f,
                20f,
                0.40f);
        }

        /// <summary>A lesser foe: the guard's swing timings, softer blows, less health.</summary>
        public static CombatTuning CreateMinion()
        {
            var light = new ActionProfile(0.40f, 0.22f, 0.48f, 8f, 8f, false);
            var heavy = new ActionProfile(0.55f, 0.28f, 0.62f, 12f, 14f, false);
            return new CombatTuning(
                light,
                heavy,
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                0.45f,
                0.35f,
                30f,
                100f,
                20f,
                0.40f);
        }

        /// <summary>
        /// The brute's body animates at this speed, so each of its phases is the minion's divided by it.
        /// </summary>
        public const float BruteTempo = 0.9f;

        /// <summary>
        /// A heavy lesser foe: every minion phase stretched by <see cref="BruteTempo"/>,
        /// harder blows and more health than a minion, still short of the guard.
        /// </summary>
        public static CombatTuning CreateBrute()
        {
            var light = new ActionProfile(0.40f / BruteTempo, 0.22f / BruteTempo, 0.48f / BruteTempo, 11.5f, 8f, false);
            var heavy = new ActionProfile(0.55f / BruteTempo, 0.28f / BruteTempo, 0.62f / BruteTempo, 17f, 14f, false);
            return new CombatTuning(
                light,
                heavy,
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                new ActionProfile(0f, 0f, 0f, 0f, 0f, false),
                0.45f / BruteTempo,
                0.35f,
                48f,
                100f,
                20f,
                0.40f);
        }

        public static CombatTuning CreateDefault()
        {
            return new CombatTuning(
                new ActionProfile(0.12f, 0.18f, 0.28f, 15f, 12f, false),
                new ActionProfile(0.35f, 0.22f, 0.50f, 35f, 28f, false),
                new ActionProfile(0.06f, 0.25f, 0.20f, 0f, 20f, false),
                new ActionProfile(0.10f, 0f, 0.22f, 3f, 8f, true),
                0.15f,
                0.40f,
                100f,
                100f,
                25f,
                0.70f,
                0.35f);
        }
    }
}
