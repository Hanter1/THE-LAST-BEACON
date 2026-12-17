using System.Collections.Generic;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Writes an <see cref="AnimationPose"/> into an animator. It does not choose the pose.
    /// </summary>
    public sealed class PlayerAnimatorController : MonoBehaviour
    {
        const float SpeedBlendSeconds = 0.12f;

        readonly HashSet<string> _parameters = new HashSet<string>();
        Animator _animator;

        public bool HasController
        {
            get { return _animator != null && _animator.runtimeAnimatorController != null; }
        }

        public void Bind(Animator animator)
        {
            _animator = animator;
            _parameters.Clear();
            if (animator == null)
            {
                return;
            }

            animator.applyRootMotion = false;
            if (animator.runtimeAnimatorController == null || animator.parameters == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                _parameters.Add(parameters[i].name);
            }
        }

        public void Apply(AnimationPose pose)
        {
            if (!HasController)
            {
                return;
            }

            SetDampedFloat(CombatAnimationParameters.Speed, pose.Speed, SpeedBlendSeconds);
            SetFloat(CombatAnimationParameters.VerticalSpeed, pose.VerticalSpeed);
            SetBool(CombatAnimationParameters.IsGrounded, pose.IsGrounded);
            SetBool(CombatAnimationParameters.IsBlocking, pose.IsBlocking);
            SetBool(CombatAnimationParameters.IsDodging, pose.IsDodging);
            SetBool(CombatAnimationParameters.IsLockedOn, pose.IsLockedOn);
            SetBool(CombatAnimationParameters.IsDead, pose.IsDead);
            SetBool(CombatAnimationParameters.IsStunned, pose.IsStunned);
            SetInt(CombatAnimationParameters.AttackType, pose.AttackType);
            SetInt(CombatAnimationParameters.DodgeDirection, (int)pose.DodgeDirection);
            SetInt(CombatAnimationParameters.Locomotion, (int)pose.Locomotion);
            SetInt(CombatAnimationParameters.BlockPhase, (int)pose.BlockPhase);
            if (pose.HitPulse)
            {
                SetTrigger(CombatAnimationParameters.HitReaction);
            }

            if (pose.JustLanded)
            {
                SetTrigger(CombatAnimationParameters.JustLanded);
            }
        }

        void SetFloat(string name, float value)
        {
            if (_parameters.Contains(name))
            {
                _animator.SetFloat(name, value);
            }
        }

        void SetDampedFloat(string name, float value, float dampSeconds)
        {
            if (_parameters.Contains(name))
            {
                _animator.SetFloat(name, value, dampSeconds, Time.deltaTime);
            }
        }

        void SetBool(string name, bool value)
        {
            if (_parameters.Contains(name))
            {
                _animator.SetBool(name, value);
            }
        }

        void SetInt(string name, int value)
        {
            if (_parameters.Contains(name))
            {
                _animator.SetInteger(name, value);
            }
        }

        void SetTrigger(string name)
        {
            if (_parameters.Contains(name))
            {
                _animator.SetTrigger(name);
            }
        }
    }
}
