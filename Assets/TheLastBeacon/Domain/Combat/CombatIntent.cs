namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// One frame of combat buttons. Attacks and dodge are presses. Block is held.
    /// </summary>
    public struct CombatIntent
    {
        public CombatIntent(bool lightAttack, bool heavyAttack, bool dodge, bool blockHeld)
        {
            LightAttack = lightAttack;
            HeavyAttack = heavyAttack;
            Dodge = dodge;
            BlockHeld = blockHeld;
        }

        public bool LightAttack { get; }

        public bool HeavyAttack { get; }

        public bool Dodge { get; }

        public bool BlockHeld { get; }
    }
}
