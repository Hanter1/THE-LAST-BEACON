using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// A pool that actions spend. Regeneration waits after a successful spend.
    /// </summary>
    public sealed class Stamina
    {
        float _regenDelayRemaining;

        public Stamina(float maximum, float regenPerSecond, float regenDelay)
        {
            CombatNumbers.RequirePositive(maximum, nameof(maximum));
            CombatNumbers.RequireNonNegative(regenPerSecond, nameof(regenPerSecond));
            CombatNumbers.RequireNonNegative(regenDelay, nameof(regenDelay));
            Maximum = maximum;
            Current = maximum;
            RegenPerSecond = regenPerSecond;
            RegenDelay = regenDelay;
        }

        public float Current { get; private set; }

        public float Maximum { get; private set; }

        public float RegenPerSecond { get; }

        public float RegenDelay { get; }

        /// <summary>
        /// Spends the full cost, or leaves the pool unchanged when it is short.
        /// A zero cost succeeds and does not delay regeneration.
        /// </summary>
        internal bool TrySpend(float cost)
        {
            CombatNumbers.RequireNonNegative(cost, nameof(cost));
            if (cost == 0f)
            {
                return true;
            }

            if (Current < cost)
            {
                return false;
            }

            Current -= cost;
            _regenDelayRemaining = RegenDelay;
            return true;
        }

        internal void Restore()
        {
            Current = Maximum;
            _regenDelayRemaining = 0f;
        }

        /// <summary>Lifts the maximum; the pool gains the same amount now.</summary>
        internal void Raise(float amount)
        {
            CombatNumbers.RequirePositive(amount, nameof(amount));
            Maximum += amount;
            Current += amount;
        }

        internal void Tick(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            if (deltaTime == 0f)
            {
                return;
            }

            float regenTime = deltaTime;
            if (_regenDelayRemaining > 0f)
            {
                if (_regenDelayRemaining >= deltaTime)
                {
                    _regenDelayRemaining -= deltaTime;
                    return;
                }

                regenTime = deltaTime - _regenDelayRemaining;
                _regenDelayRemaining = 0f;
            }

            if (RegenPerSecond <= 0f || Current >= Maximum)
            {
                return;
            }

            Current += RegenPerSecond * regenTime;
            if (Current > Maximum)
            {
                Current = Maximum;
            }
        }
    }
}
