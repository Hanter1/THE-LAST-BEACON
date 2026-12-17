using System;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// Reads the combat actor and the body sample. It does not change health, stamina, or phase.
    /// </summary>
    public sealed class AnimationStateBridge
    {
        readonly AnimationConfiguration _configuration;
        bool _wasGrounded = true;
        bool _blocking;
        float _landingRemaining;
        float _blockTime;
        BlockPhase _blockPhase;

        public AnimationStateBridge(AnimationConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _configuration = configuration;
        }

        public AnimationPose Advance(
            CombatActor actor,
            float planarSpeed,
            float verticalSpeed,
            bool grounded,
            DodgeDirection dodgeDirection,
            bool lockedOn,
            bool hitPulse,
            float deltaTime)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (deltaTime < 0f || float.IsNaN(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "Delta time cannot be negative.");
            }

            if (float.IsNaN(planarSpeed) || float.IsInfinity(planarSpeed) || planarSpeed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(planarSpeed), planarSpeed, "Planar speed cannot be negative.");
            }

            if (float.IsNaN(verticalSpeed) || float.IsInfinity(verticalSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(verticalSpeed), verticalSpeed, "Vertical speed must be finite.");
            }

            CombatStance stance = CombatStanceView.Read(actor);
            bool becameGrounded = grounded && !_wasGrounded && stance != CombatStance.Dead;
            if (becameGrounded && _configuration.LandingHoldSeconds > 0f)
            {
                _landingRemaining = _configuration.LandingHoldSeconds;
            }

            if (!grounded || planarSpeed >= _configuration.LandingMoveSpeed)
            {
                _landingRemaining = 0f;
            }
            else if (_landingRemaining > 0f)
            {
                _landingRemaining -= deltaTime;
                if (_landingRemaining < 0f)
                {
                    _landingRemaining = 0f;
                }
            }

            AdvanceBlock(stance == CombatStance.Blocking, deltaTime);
            _wasGrounded = grounded;

            int attack = 0;
            if (stance == CombatStance.LightAttack)
            {
                attack = 1;
            }
            else if (stance == CombatStance.HeavyAttack)
            {
                attack = 2;
            }

            return new AnimationPose(
                planarSpeed,
                verticalSpeed,
                grounded,
                stance == CombatStance.Blocking,
                stance == CombatStance.Dodging,
                lockedOn,
                attack,
                stance == CombatStance.Dead,
                stance == CombatStance.Stunned,
                hitPulse && stance != CombatStance.Dead,
                dodgeDirection,
                ReadLocomotion(planarSpeed, verticalSpeed, grounded, stance),
                _blockPhase,
                becameGrounded);
        }

        void AdvanceBlock(bool blocking, float deltaTime)
        {
            if (blocking)
            {
                if (!_blocking)
                {
                    _blockPhase = _configuration.BlockStartSeconds > 0f ? BlockPhase.Start : BlockPhase.Loop;
                    _blockTime = 0f;
                }
                else if (_blockPhase == BlockPhase.Start)
                {
                    _blockTime += deltaTime;
                    if (_blockTime >= _configuration.BlockStartSeconds)
                    {
                        _blockPhase = BlockPhase.Loop;
                    }
                }

                _blocking = true;
                return;
            }

            if (_blocking)
            {
                _blocking = false;
                if (_configuration.BlockEndSeconds > 0f)
                {
                    _blockPhase = BlockPhase.End;
                    _blockTime = 0f;
                    return;
                }

                _blockPhase = BlockPhase.None;
                return;
            }

            if (_blockPhase == BlockPhase.End)
            {
                _blockTime += deltaTime;
                if (_blockTime >= _configuration.BlockEndSeconds)
                {
                    _blockPhase = BlockPhase.None;
                }
            }
        }

        LocomotionMode ReadLocomotion(
            float planarSpeed,
            float verticalSpeed,
            bool grounded,
            CombatStance stance)
        {
            if (stance == CombatStance.Dead)
            {
                return LocomotionMode.Idle;
            }

            if (!grounded && verticalSpeed > _configuration.JumpVerticalSpeed)
            {
                return LocomotionMode.Jump;
            }

            if (!grounded)
            {
                return LocomotionMode.Fall;
            }

            if (_landingRemaining > 0f)
            {
                return LocomotionMode.Landing;
            }

            if (planarSpeed <= _configuration.IdleMaxSpeed)
            {
                return LocomotionMode.Idle;
            }

            float midpoint = (_configuration.WalkSpeed + _configuration.RunSpeed) * 0.5f;
            if (planarSpeed < midpoint)
            {
                return LocomotionMode.Walk;
            }

            return LocomotionMode.Run;
        }
    }
}
