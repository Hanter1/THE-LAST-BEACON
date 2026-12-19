using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// A flask with a few sips. A sip starts only when the actor is idle, alive and not
    /// stunned, and spends a charge at once. Health comes back partway through the sip;
    /// a wound before that point wastes it. Refill puts every charge back and drops any
    /// sip in progress.
    /// </summary>
    public sealed class HealingFlask
    {
        public const float DrinkSeconds = 1.1f;
        public const float HealAtSeconds = 0.65f;

        readonly float _healShare;
        int _hitsAtStart;
        bool _healed;

        public HealingFlask(int charges, float healShare)
        {
            if (charges <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(charges), charges, "A flask needs at least one charge.");
            }

            if (healShare <= 0f || healShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(healShare), healShare, "Heal share must be in (0, 1].");
            }

            MaxCharges = charges;
            Charges = charges;
            _healShare = healShare;
        }

        public int MaxCharges { get; private set; }

        public int Charges { get; private set; }

        public bool IsDrinking { get; private set; }

        public float DrinkTime { get; private set; }

        /// <summary>Sips that reached the point where health came back.</summary>
        public int HealCount { get; private set; }

        public bool TryBegin(CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (IsDrinking || Charges <= 0 || actor.IsDead || actor.IsStunned || actor.Phase != CombatPhase.Idle)
            {
                return false;
            }

            Charges -= 1;
            IsDrinking = true;
            DrinkTime = 0f;
            _healed = false;
            _hitsAtStart = actor.ReceivedHitCount;
            return true;
        }

        public void Tick(float deltaTime, CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            CombatNumbers.RequireNonNegative(deltaTime, nameof(deltaTime));
            if (!IsDrinking)
            {
                return;
            }

            if (actor.IsDead || (actor.ReceivedHitCount != _hitsAtStart && actor.LastDamage.HealthLost > 0f))
            {
                IsDrinking = false;
                return;
            }

            _hitsAtStart = actor.ReceivedHitCount;
            DrinkTime += deltaTime;
            if (!_healed && DrinkTime >= HealAtSeconds)
            {
                actor.Health.Heal(actor.Health.Maximum * _healShare);
                _healed = true;
                HealCount += 1;
            }

            if (DrinkTime >= DrinkSeconds)
            {
                IsDrinking = false;
            }
        }

        /// <summary>One more sip, already filled.</summary>
        public void AddCharge()
        {
            MaxCharges += 1;
            Charges += 1;
        }

        public void Refill()
        {
            Charges = MaxCharges;
            IsDrinking = false;
        }
    }
}
