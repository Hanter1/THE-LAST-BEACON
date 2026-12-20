namespace TheLastBeacon.Domain.World
{
    /// <summary>Quest milestones survive encounter resets and can be restored from a save.</summary>
    public sealed class ShoreQuestProgress
    {
        public bool GuardDefeated { get; private set; }
        public bool HasLanternOil { get; private set; }

        public void ObserveGuard(bool defeated)
        {
            GuardDefeated |= defeated;
        }

        public bool TryTakeOil()
        {
            if (!GuardDefeated || HasLanternOil)
                return false;

            HasLanternOil = true;
            return true;
        }

        public void Restore(bool guardDefeated, bool hasLanternOil, bool beaconLit)
        {
            // A lit beacon is also a valid migration from older saves without an oil flag.
            GuardDefeated = guardDefeated || beaconLit;
            HasLanternOil = GuardDefeated && (hasLanternOil || beaconLit);
        }
    }
}
