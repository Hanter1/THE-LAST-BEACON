using System;

namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// Local pose of a weapon on the hand socket. Units are metres and degrees.
    /// The numbers are a starting grip, not a measured fit on a particular mesh.
    /// </summary>
    public sealed class WeaponGrip
    {
        public WeaponGrip(
            string id,
            float localX,
            float localY,
            float localZ,
            float eulerX,
            float eulerY,
            float eulerZ,
            float scaleX,
            float scaleY,
            float scaleZ)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Weapon id is required.", nameof(id));
            }

            RequireFinite(localX, nameof(localX));
            RequireFinite(localY, nameof(localY));
            RequireFinite(localZ, nameof(localZ));
            RequireFinite(eulerX, nameof(eulerX));
            RequireFinite(eulerY, nameof(eulerY));
            RequireFinite(eulerZ, nameof(eulerZ));
            RequirePositive(scaleX, nameof(scaleX));
            RequirePositive(scaleY, nameof(scaleY));
            RequirePositive(scaleZ, nameof(scaleZ));

            Id = id;
            LocalX = localX;
            LocalY = localY;
            LocalZ = localZ;
            EulerX = eulerX;
            EulerY = eulerY;
            EulerZ = eulerZ;
            ScaleX = scaleX;
            ScaleY = scaleY;
            ScaleZ = scaleZ;
        }

        public string Id { get; }

        public float LocalX { get; }

        public float LocalY { get; }

        public float LocalZ { get; }

        public float EulerX { get; }

        public float EulerY { get; }

        public float EulerZ { get; }

        public float ScaleX { get; }

        public float ScaleY { get; }

        public float ScaleZ { get; }

        /// <summary>
        /// Short placeholder blade. There is no authored sword mesh in the repository.
        /// </summary>
        public static WeaponGrip CreatePractice()
        {
            return new WeaponGrip("practice", 0f, 0.02f, 0.08f, 0f, 90f, 90f, 0.04f, 0.04f, 0.55f);
        }

        /// <summary>
        /// Same placeholder mesh with a longer scale and a shifted grip, so a swap is visible.
        /// </summary>
        public static WeaponGrip CreatePracticeLong()
        {
            return new WeaponGrip("practice-long", 0f, 0.04f, 0.1f, 0f, 90f, 70f, 0.035f, 0.035f, 0.85f);
        }

        static void RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a finite number.");
            }
        }

        static void RequirePositive(float value, string name)
        {
            RequireFinite(value, name);
            if (value <= 0f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive.");
            }
        }
    }
}
