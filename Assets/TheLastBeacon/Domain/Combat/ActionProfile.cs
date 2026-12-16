namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Startup, active, and recovery times, plus the damage and stamina numbers
    /// for one action. Block uses <see cref="SustainWhileHeld"/> so active lasts
    /// until the button is released. Block damage is the chip taken while guarding.
    /// </summary>
    public sealed class ActionProfile
    {
        public ActionProfile(
            float startup,
            float active,
            float recovery,
            float damage,
            float staminaCost,
            bool sustainWhileHeld)
        {
            CombatNumbers.RequireNonNegative(startup, nameof(startup));
            CombatNumbers.RequireNonNegative(active, nameof(active));
            CombatNumbers.RequireNonNegative(recovery, nameof(recovery));
            CombatNumbers.RequireNonNegative(damage, nameof(damage));
            CombatNumbers.RequireNonNegative(staminaCost, nameof(staminaCost));
            Startup = startup;
            Active = active;
            Recovery = recovery;
            Damage = damage;
            StaminaCost = staminaCost;
            SustainWhileHeld = sustainWhileHeld;
        }

        public float Startup { get; }

        public float Active { get; }

        public float Recovery { get; }

        public float Damage { get; }

        public float StaminaCost { get; }

        public bool SustainWhileHeld { get; }
    }
}
