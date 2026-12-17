using System;
using System.Collections.Generic;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// One fighter. Phases advance inside <see cref="Tick"/>, which the shared
    /// <c>StateMachine</c> does not allow. Each damaging active window records
    /// a target id once.
    /// </summary>
    public sealed class CombatActor
    {
        readonly CombatTuning _tuning;
        readonly HashSet<int> _hitTargets = new HashSet<int>();
        ActionProfile _profile;
        float _attackCooldown;
        float _hurtRemaining;
        bool _connectHits;
        bool _dodgeInvulnerable;
        float _dodgeActiveDuration;
        float _latchedDamage;
        float _stunRemaining;

        public CombatActor(int id, CombatTuning tuning)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "Combat id must be positive.");
            }

            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            Id = id;
            _tuning = tuning;
            Health = new Health(tuning.MaximumHealth);
            Stamina = new Stamina(
                tuning.MaximumStamina,
                tuning.StaminaRegenPerSecond,
                tuning.StaminaRegenDelay);
        }

        public int Id { get; }

        public Health Health { get; }

        public Stamina Stamina { get; }

        public CombatPhase Phase { get; private set; }

        public CombatKind Kind { get; private set; }

        public float PhaseTime { get; private set; }

        public float AttackCooldownRemaining
        {
            get { return _attackCooldown; }
        }

        public int SwingId { get; private set; }

        public ActionProfile CurrentProfile
        {
            get { return _profile; }
        }

        public bool IsDead
        {
            get { return Health.IsDead; }
        }

        public bool IsStunned
        {
            get { return _stunRemaining > 0f; }
        }

        public float StunRemaining
        {
            get { return _stunRemaining; }
        }

        public int ReceivedHitCount { get; private set; }

        public DamageResult LastDamage { get; private set; }

        /// <summary>
        /// True during a dodge active window that occurred this tick, and while
        /// hurt invulnerability remains.
        /// </summary>
        public bool IsInvulnerable
        {
            get
            {
                return _hurtRemaining > 0f
                    || _dodgeInvulnerable
                    || (Kind == CombatKind.Dodge && Phase == CombatPhase.Active);
            }
        }

        public bool IsBlocking
        {
            get { return Kind == CombatKind.Block && Phase == CombatPhase.Active; }
        }

        /// <summary>
        /// True when this tick included a light or heavy active window.
        /// </summary>
        public bool CanConnectHits
        {
            get { return _connectHits; }
        }

        public float StrikeDamage
        {
            get { return _latchedDamage; }
        }

        /// <summary>
        /// True when this tick included the dodge active window.
        /// </summary>
        public bool DodgeBurst
        {
            get { return _dodgeInvulnerable; }
        }

        public float DodgeActiveDuration
        {
            get { return _dodgeActiveDuration; }
        }

        /// <summary>
        /// Drops the current swing. Health, stamina, and hurt invulnerability stay.
        /// </summary>
        public void Interrupt()
        {
            _connectHits = false;
            _latchedDamage = 0f;
            _dodgeInvulnerable = false;
            _dodgeActiveDuration = 0f;
            ClearAction();
        }

        /// <summary>
        /// Clears the swing, the stun, and the hurt timer, then fills health and stamina.
        /// Used when a fall puts the body back on the spawn.
        /// </summary>
        public void RestoreVitals()
        {
            Interrupt();
            _stunRemaining = 0f;
            _hurtRemaining = 0f;
            _attackCooldown = 0f;
            _hitTargets.Clear();
            Health.Restore();
            Stamina.Restore();
        }

        public void Tick(float deltaTime, CombatIntent intent)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            _connectHits = false;
            _latchedDamage = 0f;
            _dodgeInvulnerable = false;
            _dodgeActiveDuration = 0f;

            if (IsDead)
            {
                ClearAction();
                _stunRemaining = 0f;
                return;
            }

            if (Phase == CombatPhase.Active && IsDamaging(Kind))
            {
                ArmSwing(_profile.Damage);
            }

            if (Phase == CombatPhase.Active && Kind == CombatKind.Dodge)
            {
                ArmDodge(_profile.Active);
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown -= deltaTime;
                if (_attackCooldown < 0f)
                {
                    _attackCooldown = 0f;
                }
            }

            if (_hurtRemaining > 0f)
            {
                _hurtRemaining -= deltaTime;
                if (_hurtRemaining < 0f)
                {
                    _hurtRemaining = 0f;
                }
            }

            if (_stunRemaining > 0f)
            {
                _stunRemaining -= deltaTime;
                if (_stunRemaining < 0f)
                {
                    _stunRemaining = 0f;
                }
            }

            if (deltaTime == 0f)
            {
                return;
            }

            if (_stunRemaining > 0f)
            {
                Stamina.Tick(deltaTime);
                return;
            }

            if (Phase == CombatPhase.Idle)
            {
                TryStart(intent);
            }

            float remaining = deltaTime;
            int steps = 0;
            while (remaining > 0f && Phase != CombatPhase.Idle)
            {
                steps++;
                if (steps > 8)
                {
                    throw new InvalidOperationException("Combat phase did not advance.");
                }

                float limit = PhaseLimit(intent);
                if (float.IsPositiveInfinity(limit))
                {
                    PhaseTime += remaining;
                    break;
                }

                float need = limit - PhaseTime;
                if (need <= 0f)
                {
                    AdvancePhase(remaining);
                    continue;
                }

                if (remaining < need)
                {
                    PhaseTime += remaining;
                    break;
                }

                remaining -= need;
                AdvancePhase(remaining);
            }

            Stamina.Tick(deltaTime);
        }

        /// <summary>
        /// Records a target for the swing that is open this tick.
        /// The same id returns false until the next damaging active window.
        /// </summary>
        public bool TryMarkTarget(int targetId)
        {
            if (!_connectHits || targetId == Id)
            {
                return false;
            }

            return _hitTargets.Add(targetId);
        }

        public DamageResult ReceiveHit(float incomingDamage)
        {
            if (IsDead)
            {
                return new DamageResult(0f, false, true, true);
            }

            var result = DamageCalculator.Resolve(
                incomingDamage,
                IsInvulnerable,
                IsBlocking,
                _tuning.Block.Damage,
                Health);

            if (result.HealthLost > 0f)
            {
                _hurtRemaining = _tuning.HurtInvulnerability;
            }

            if (result.Killed)
            {
                ClearAction();
                _connectHits = false;
                _latchedDamage = 0f;
                _dodgeInvulnerable = false;
                _stunRemaining = 0f;
            }
            else if (result.HealthLost > 0f && !result.Blocked && _tuning.StunDuration > 0f)
            {
                Interrupt();
                _stunRemaining = _tuning.StunDuration;
            }

            LastDamage = result;
            ReceivedHitCount += 1;
            return result;
        }

        void TryStart(CombatIntent intent)
        {
            if (intent.Dodge && TryBegin(_tuning.Dodge, CombatKind.Dodge, false))
            {
                return;
            }

            if (intent.LightAttack && TryBegin(_tuning.LightAttack, CombatKind.LightAttack, true))
            {
                return;
            }

            if (intent.HeavyAttack && TryBegin(_tuning.HeavyAttack, CombatKind.HeavyAttack, true))
            {
                return;
            }

            if (intent.BlockHeld)
            {
                TryBegin(_tuning.Block, CombatKind.Block, false);
            }
        }

        bool TryBegin(ActionProfile profile, CombatKind kind, bool requiresAttackReady)
        {
            if (requiresAttackReady && _attackCooldown > 0f)
            {
                return false;
            }

            if (!Stamina.TrySpend(profile.StaminaCost))
            {
                return false;
            }

            _profile = profile;
            Kind = kind;
            Phase = CombatPhase.Startup;
            PhaseTime = 0f;
            return true;
        }

        float PhaseLimit(CombatIntent intent)
        {
            if (Phase == CombatPhase.Startup)
            {
                return _profile.Startup;
            }

            if (Phase == CombatPhase.Recovery)
            {
                return _profile.Recovery;
            }

            if (_profile.SustainWhileHeld)
            {
                return intent.BlockHeld ? float.PositiveInfinity : 0f;
            }

            return _profile.Active;
        }

        void AdvancePhase(float leftover)
        {
            if (Phase == CombatPhase.Startup)
            {
                EnterActive();
                return;
            }

            if (Phase == CombatPhase.Active)
            {
                Phase = CombatPhase.Recovery;
                PhaseTime = 0f;
                return;
            }

            if (IsDamaging(Kind))
            {
                _attackCooldown = _tuning.AttackCooldown - leftover;
                if (_attackCooldown < 0f)
                {
                    _attackCooldown = 0f;
                }
            }

            ClearAction();
        }

        void EnterActive()
        {
            Phase = CombatPhase.Active;
            PhaseTime = 0f;
            _hitTargets.Clear();
            SwingId += 1;
            if (IsDamaging(Kind))
            {
                ArmSwing(_profile.Damage);
            }

            if (Kind == CombatKind.Dodge)
            {
                ArmDodge(_profile.Active);
            }
        }

        void ArmDodge(float activeDuration)
        {
            _dodgeInvulnerable = true;
            _dodgeActiveDuration = activeDuration;
        }

        void ArmSwing(float damage)
        {
            _connectHits = true;
            _latchedDamage = damage;
        }

        void ClearAction()
        {
            Phase = CombatPhase.Idle;
            Kind = CombatKind.None;
            _profile = null;
            PhaseTime = 0f;
        }

        static bool IsDamaging(CombatKind kind)
        {
            return kind == CombatKind.LightAttack || kind == CombatKind.HeavyAttack;
        }
    }
}
