namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// What one call to <see cref="DamageCalculator"/> did to a health pool.
    /// </summary>
    public struct DamageResult
    {
        public DamageResult(float healthLost, bool blocked, bool ignored, bool killed)
        {
            HealthLost = healthLost;
            Blocked = blocked;
            Ignored = ignored;
            Killed = killed;
        }

        public float HealthLost { get; }

        public bool Blocked { get; }

        public bool Ignored { get; }

        public bool Killed { get; }
    }
}
