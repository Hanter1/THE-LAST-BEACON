using System;

namespace TheLastBeacon.Domain.Combat
{
    static class CombatNumbers
    {
        public static void RequireNonNegative(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    name,
                    value,
                    "Must be a non-negative finite number.");
            }
        }

        public static void RequirePositive(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    name,
                    value,
                    "Must be a positive finite number.");
            }
        }
    }
}
