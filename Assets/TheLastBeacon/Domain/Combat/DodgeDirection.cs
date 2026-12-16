using System;

namespace TheLastBeacon.Domain.Combat
{
    public enum DodgeDirection
    {
        Forward = 0,
        Backward = 1,
        Left = 2,
        Right = 3
    }

    /// <summary>
    /// Maps a stick into one dodge heading. A near-zero stick dodges forward.
    /// The larger axis wins, so a diagonal does not produce a fifth direction.
    /// </summary>
    public static class DodgeDirectionReader
    {
        public const float DeadZone = 0.2f;

        public static DodgeDirection Read(float moveX, float moveY)
        {
            if (float.IsNaN(moveX) || float.IsNaN(moveY))
            {
                throw new ArgumentOutOfRangeException(nameof(moveX), "Move axes must be numbers.");
            }

            float absX = moveX < 0f ? -moveX : moveX;
            float absY = moveY < 0f ? -moveY : moveY;
            if (absX < DeadZone && absY < DeadZone)
            {
                return DodgeDirection.Forward;
            }

            if (absX > absY)
            {
                return moveX < 0f ? DodgeDirection.Left : DodgeDirection.Right;
            }

            return moveY < 0f ? DodgeDirection.Backward : DodgeDirection.Forward;
        }
    }

    /// <summary>
    /// Turns a dodge direction into a world yaw. The reference yaw is the camera
    /// when free, and the yaw toward the locked target when locked on.
    /// </summary>
    public static class DodgeTravel
    {
        public static float YawDegrees(float referenceYawDegrees, DodgeDirection direction)
        {
            if (float.IsNaN(referenceYawDegrees) || float.IsInfinity(referenceYawDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(referenceYawDegrees),
                    referenceYawDegrees,
                    "Reference yaw must be a finite number.");
            }

            float offset = 0f;
            if (direction == DodgeDirection.Backward)
            {
                offset = 180f;
            }
            else if (direction == DodgeDirection.Left)
            {
                offset = -90f;
            }
            else if (direction == DodgeDirection.Right)
            {
                offset = 90f;
            }

            return Normalize(referenceYawDegrees + offset);
        }

        public static float Toward(WorldPoint from, WorldPoint to, float fallbackYaw)
        {
            float x = to.X - from.X;
            float z = to.Z - from.Z;
            if ((x * x) + (z * z) < 0.0001f)
            {
                return fallbackYaw;
            }

            return Normalize((float)(Math.Atan2(x, z) * (180d / Math.PI)));
        }

        static float Normalize(float yaw)
        {
            while (yaw > 180f)
            {
                yaw -= 360f;
            }

            while (yaw < -180f)
            {
                yaw += 360f;
            }

            return yaw;
        }
    }
}
