using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Hit points. Gameplay removes them only through <see cref="DamageCalculator"/>.
    /// </summary>
    public sealed class Health
    {
        public Health(float maximum)
        {
            CombatNumbers.RequirePositive(maximum, nameof(maximum));
            Maximum = maximum;
            Current = maximum;
        }

        public float Current { get; private set; }

        public float Maximum { get; }

        public bool IsDead
        {
            get { return Current <= 0f; }
        }

        /// <summary>
        /// Subtracts up to the remaining health. Returns the amount actually lost.
        /// Callers outside Domain go through <see cref="DamageCalculator"/>.
        /// </summary>
        internal float ApplyDamage(float amount)
        {
            CombatNumbers.RequireNonNegative(amount, nameof(amount));
            if (amount == 0f || Current <= 0f)
            {
                return 0f;
            }

            float lost = amount;
            if (lost > Current)
            {
                lost = Current;
            }

            Current -= lost;
            return lost;
        }

        internal void Restore()
        {
            Current = Maximum;
        }
    }
}
