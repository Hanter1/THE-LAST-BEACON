using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Writes combat pose into an <see cref="Animator"/> when one is present.
    /// With no animator the component does not invent motion and does not block hits.
    /// </summary>
    public sealed class CombatAnimationDriver : MonoBehaviour
    {
        Animator _animator;
        CombatActor _actor;
        AttackWindow _window;
        int _seenSwing;
        int _seenHits;
        bool _ready;

        public bool HasAnimator
        {
            get { return _animator != null; }
        }

        public void Initialize(CombatActor actor, AttackWindow window)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            _actor = actor;
            _window = window;
            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            _seenSwing = actor.SwingId;
            _seenHits = actor.ReceivedHitCount;
            _ready = true;
        }

        public void Present(float speed, bool grounded, bool lockedOn)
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

            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            CombatStance stance = CombatStanceView.Read(_actor);
            int attack = CombatAnimationParameters.AttackNone;
            if (stance == CombatStance.LightAttack)
            {
                attack = CombatAnimationParameters.AttackLight;
            }
            else if (stance == CombatStance.HeavyAttack)
            {
                attack = CombatAnimationParameters.AttackHeavy;
            }

            _animator.SetFloat(CombatAnimationParameters.Speed, speed);
            _animator.SetBool(CombatAnimationParameters.IsGrounded, grounded);
            _animator.SetBool(CombatAnimationParameters.IsBlocking, stance == CombatStance.Blocking);
            _animator.SetBool(CombatAnimationParameters.IsDodging, stance == CombatStance.Dodging);
            _animator.SetBool(CombatAnimationParameters.IsLockedOn, lockedOn);
            _animator.SetInteger(CombatAnimationParameters.AttackType, attack);
            _animator.SetBool(CombatAnimationParameters.IsDead, stance == CombatStance.Dead);

            if (_actor.ReceivedHitCount != _seenHits)
            {
                DamageResult hit = _actor.LastDamage;
                if (hit.HealthLost > 0f || hit.Blocked)
                {
                    _animator.SetTrigger(CombatAnimationParameters.HitReaction);
                }

                _seenHits = _actor.ReceivedHitCount;
            }
        }
    }
}
