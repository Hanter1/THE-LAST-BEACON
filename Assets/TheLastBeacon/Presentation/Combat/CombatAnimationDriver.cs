using System;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Animation;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Asks <see cref="AnimationStateBridge"/> for a pose and writes it when an animator exists.
    /// With no animator the component does not invent motion and does not block hits.
    /// </summary>
    public sealed class CombatAnimationDriver : MonoBehaviour
    {
        Animator _animator;
        CombatActor _actor;
        AttackWindow _window;
        AnimationStateBridge _bridge;
        PlayerAnimatorController _presenter;
        int _seenSwing;
        int _seenHits;
        bool _ready;

        public bool HasAnimator
        {
            get { return _animator != null || (_presenter != null && _presenter.HasController); }
        }

        public void Initialize(CombatActor actor, AttackWindow window, AnimationConfiguration configuration)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _actor = actor;
            _window = window;
            _bridge = new AnimationStateBridge(configuration);
            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            _seenSwing = actor.SwingId;
            _seenHits = actor.ReceivedHitCount;
            _ready = true;
        }

        public void BindPresenter(PlayerAnimatorController presenter)
        {
            _presenter = presenter;
        }

        public void Present(float speed, bool grounded, bool lockedOn)
        {
            Present(speed, grounded, lockedOn, 0f, DodgeDirection.Forward);
        }

        public void Present(
            float speed,
            bool grounded,
            bool lockedOn,
            float verticalSpeed,
            DodgeDirection dodgeDirection)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Combat animation driver is not initialized.");
            }

            if (_actor.SwingId != _seenSwing)
            {
                _window.CancelIfNot(_actor.SwingId);
                _seenSwing = _actor.SwingId;
            }

            _window.CloseWhenSwingCannotConnect(_actor.CanConnectHits);

            bool hitPulse = false;
            if (_actor.ReceivedHitCount != _seenHits)
            {
                DamageResult hit = _actor.LastDamage;
                hitPulse = hit.HealthLost > 0f || hit.Blocked;
                _seenHits = _actor.ReceivedHitCount;
            }

            AnimationPose pose = _bridge.Advance(
                _actor,
                speed,
                verticalSpeed,
                grounded,
                dodgeDirection,
                lockedOn,
                hitPulse,
                Time.deltaTime);

            if (_presenter != null && _presenter.HasController)
            {
                _presenter.Apply(pose);
                return;
            }

            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            _animator.SetFloat(CombatAnimationParameters.Speed, pose.Speed, 0.12f, Time.deltaTime);
            _animator.SetFloat(CombatAnimationParameters.VerticalSpeed, pose.VerticalSpeed);
            _animator.SetBool(CombatAnimationParameters.IsGrounded, pose.IsGrounded);
            _animator.SetBool(CombatAnimationParameters.IsBlocking, pose.IsBlocking);
            _animator.SetBool(CombatAnimationParameters.IsDodging, pose.IsDodging);
            _animator.SetBool(CombatAnimationParameters.IsLockedOn, pose.IsLockedOn);
            _animator.SetInteger(CombatAnimationParameters.AttackType, pose.AttackType);
            _animator.SetInteger(CombatAnimationParameters.DodgeDirection, (int)pose.DodgeDirection);
            _animator.SetInteger(CombatAnimationParameters.Locomotion, (int)pose.Locomotion);
            _animator.SetInteger(CombatAnimationParameters.BlockPhase, (int)pose.BlockPhase);
            _animator.SetBool(CombatAnimationParameters.IsStunned, pose.IsStunned);
            _animator.SetBool(CombatAnimationParameters.IsDead, pose.IsDead);
            if (pose.HitPulse)
            {
                _animator.SetTrigger(CombatAnimationParameters.HitReaction);
            }

            if (pose.JustLanded)
            {
                _animator.SetTrigger(CombatAnimationParameters.JustLanded);
            }
        }
    }
}
