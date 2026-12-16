using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// The only place a hit becomes lost health. Invulnerability ignores the hit.
    /// A block deals chip damage, and never more than the incoming hit.
    /// </summary>
    public static class DamageCalculator
    {
        public static DamageResult Resolve(
            float incomingDamage,
            bool invulnerable,
            bool blocking,
            float chipDamage,
            Health health)
        {
            if (health == null)
            {
                throw new ArgumentNullException(nameof(health));
            }

            CombatNumbers.RequireNonNegative(incomingDamage, nameof(incomingDamage));
            CombatNumbers.RequireNonNegative(chipDamage, nameof(chipDamage));

            if (health.IsDead)
            {
                return new DamageResult(0f, false, true, true);
            }

            if (invulnerable || incomingDamage == 0f)
            {
                return new DamageResult(0f, false, true, false);
            }

            float dealt = incomingDamage;
            if (blocking)
            {
                dealt = chipDamage;
                if (dealt > incomingDamage)
                {
                    dealt = incomingDamage;
                }
            }

            float lost = health.ApplyDamage(dealt);
            return new DamageResult(lost, blocking, false, health.IsDead);
        }
    }
}
