using System;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// How far a dodge travels, and where the melee sphere sits on the body.
    /// Action timing and damage stay on <see cref="TheLastBeacon.Domain.Combat.CombatTuning"/>.
    /// </summary>
    public sealed class CombatMotionSettings
    {
        public CombatMotionSettings()
            : this(3.2f, 0.7f, 1.15f, 1f)
        {
        }

        public CombatMotionSettings(float dodgeDistance, float hitRadius, float hitForward, float hitHeight)
        {
            if (float.IsNaN(dodgeDistance) || float.IsInfinity(dodgeDistance) || dodgeDistance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(dodgeDistance));
            }

            if (float.IsNaN(hitRadius) || float.IsInfinity(hitRadius) || hitRadius <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(hitRadius));
            }

            if (float.IsNaN(hitForward) || float.IsInfinity(hitForward) || hitForward < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(hitForward));
            }

            if (float.IsNaN(hitHeight) || float.IsInfinity(hitHeight) || hitHeight < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(hitHeight));
            }

            DodgeDistance = dodgeDistance;
            HitRadius = hitRadius;
            HitForward = hitForward;
            HitHeight = hitHeight;
        }

        public float DodgeDistance { get; }

        public float HitRadius { get; }

        public float HitForward { get; }

        public float HitHeight { get; }
    }
}
