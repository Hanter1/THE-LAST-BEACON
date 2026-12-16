using System;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>
    /// Agent speed and where the test enemy starts. Ranges live on
    /// <see cref="TheLastBeacon.Domain.Enemy.EnemyTuning"/>.
    /// </summary>
    public sealed class EnemyMotionSettings
    {
        public EnemyMotionSettings()
            : this(3.25f, 16f, 480f, 1.25f, 4.5f)
        {
        }

        public EnemyMotionSettings(
            float speed,
            float acceleration,
            float angularSpeed,
            float stoppingDistance,
            float spawnForward)
        {
            RequirePositive(speed, nameof(speed));
            RequirePositive(acceleration, nameof(acceleration));
            RequirePositive(angularSpeed, nameof(angularSpeed));
            RequireNonNegative(stoppingDistance, nameof(stoppingDistance));
            RequireNonNegative(spawnForward, nameof(spawnForward));
            Speed = speed;
            Acceleration = acceleration;
            AngularSpeed = angularSpeed;
            StoppingDistance = stoppingDistance;
            SpawnForward = spawnForward;
        }

        public float Speed { get; }

        public float Acceleration { get; }

        public float AngularSpeed { get; }

        public float StoppingDistance { get; }

        public float SpawnForward { get; }

        static void RequirePositive(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive finite number.");
            }
        }

        static void RequireNonNegative(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a non-negative finite number.");
            }
        }
    }
}
