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

        public float Maximum { get; private set; }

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

        /// <summary>Lifts the maximum; the living gain the same amount now. The dead stay dead.</summary>
        internal void Raise(float amount)
        {
            CombatNumbers.RequirePositive(amount, nameof(amount));
            Maximum += amount;
            if (Current > 0f)
            {
                Current += amount;
            }
        }

        /// <summary>
        /// Adds up to the missing health. Returns the amount actually gained. The dead stay dead.
        /// </summary>
        internal float Heal(float amount)
        {
            CombatNumbers.RequireNonNegative(amount, nameof(amount));
            if (Current <= 0f)
            {
                return 0f;
            }

            float gained = Math.Min(amount, Maximum - Current);
            Current += gained;
            return gained;
        }
    }
}
