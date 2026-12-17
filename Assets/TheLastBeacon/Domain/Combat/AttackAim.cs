using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// The yaw a swing keeps. Lock tracking is a limited turn toward a target
    /// the caller already accepted. A swing latches that yaw and does not follow
    /// a moving target, the camera, or a nearest body.
    /// </summary>
    public readonly struct AttackAimStep
    {
        public AttackAimStep(float facingYaw, bool latched, float latchedYaw)
        {
            FacingYaw = facingYaw;
            Latched = latched;
            LatchedYaw = latchedYaw;
        }

        public float FacingYaw { get; }

        public bool Latched { get; }

        public float LatchedYaw { get; }
    }

    public static class AttackAim
    {
        public static AttackAimStep Advance(
            float currentYaw,
            float motorYaw,
            float lockYaw,
            bool trackLock,
            bool swinging,
            bool latched,
            float latchedYaw,
            float maxStep)
        {
            if (float.IsNaN(maxStep) || float.IsInfinity(maxStep) || maxStep < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxStep),
                    maxStep,
                    "Turn step cannot be negative.");
            }

            if (swinging)
            {
                float yaw = latched
                    ? latchedYaw
                    : (trackLock ? Turn(currentYaw, lockYaw, maxStep) : currentYaw);
                return new AttackAimStep(yaw, true, yaw);
            }

            float facing = trackLock ? Turn(currentYaw, lockYaw, maxStep) : motorYaw;
            return new AttackAimStep(facing, false, facing);
        }

        public static float Turn(float current, float desired, float maxStep)
        {
            float delta = desired - current;
            delta %= 360f;
            if (delta > 180f)
            {
                delta -= 360f;
            }

            if (delta < -180f)
            {
                delta += 360f;
            }

            if (delta > maxStep)
            {
                delta = maxStep;
            }
            else if (delta < -maxStep)
            {
                delta = -maxStep;
            }

            return current + delta;
        }
    }
}
