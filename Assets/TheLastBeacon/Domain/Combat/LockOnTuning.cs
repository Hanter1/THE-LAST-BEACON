using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Distances are metres. Field of view and angles are degrees.
    /// SwitchSensitivity is the look magnitude, in the same units as
    /// <c>IPlayerInput.Look</c>, that cycles to the next target.
    /// </summary>
    public sealed class LockOnTuning
    {
        public LockOnTuning(
            float maximumDistance,
            float minimumDistance,
            float fieldOfViewDegrees,
            float switchSensitivity)
        {
            CombatNumbers.RequirePositive(maximumDistance, nameof(maximumDistance));
            CombatNumbers.RequireNonNegative(minimumDistance, nameof(minimumDistance));
            CombatNumbers.RequirePositive(fieldOfViewDegrees, nameof(fieldOfViewDegrees));
            CombatNumbers.RequireNonNegative(switchSensitivity, nameof(switchSensitivity));
            if (minimumDistance >= maximumDistance)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minimumDistance),
                    minimumDistance,
                    "Minimum lock distance must be shorter than the maximum.");
            }

            if (fieldOfViewDegrees > 180f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fieldOfViewDegrees),
                    fieldOfViewDegrees,
                    "Field of view cannot exceed 180 degrees.");
            }

            MaximumDistance = maximumDistance;
            MinimumDistance = minimumDistance;
            FieldOfViewDegrees = fieldOfViewDegrees;
            SwitchSensitivity = switchSensitivity;
        }

        public float MaximumDistance { get; }

        public float MinimumDistance { get; }

        public float FieldOfViewDegrees { get; }

        public float SwitchSensitivity { get; }

        public static LockOnTuning CreateDefault()
        {
            return new LockOnTuning(12f, 0.75f, 70f, 6f);
        }
    }
}
