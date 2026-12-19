using System;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// The souls the player carries. A death leaves them all behind as one stain and
    /// empties the purse; dying again before reaching it loses that stain for good.
    /// Recovering the stain puts its souls back in the purse.
    /// </summary>
    public sealed class SoulPurse
    {
        public int Carried { get; private set; }

        public bool HasStain { get; private set; }

        public int StainAmount { get; private set; }

        /// <summary>Counts deaths that left a new stain, so a view knows when to move it.</summary>
        public int StainsLeft { get; private set; }

        public void Gain(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Souls gained must be positive.");
            }

            Carried += amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Souls spent must be positive.");
            }

            if (Carried < amount)
            {
                return false;
            }

            Carried -= amount;
            return true;
        }

        /// <summary>Returns the souls of an older stain this death wiped out.</summary>
        public int Drop()
        {
            int lost = HasStain ? StainAmount : 0;
            HasStain = Carried > 0;
            StainAmount = Carried;
            Carried = 0;
            if (HasStain)
            {
                StainsLeft += 1;
            }

            return lost;
        }

        /// <summary>Puts back a stain kept from an earlier run; the carried souls are untouched.</summary>
        public void RestoreStain(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "A stain must hold souls.");
            }

            HasStain = true;
            StainAmount = amount;
            StainsLeft += 1;
        }

        public int Recover()
        {
            if (!HasStain)
            {
                return 0;
            }

            int amount = StainAmount;
            Carried += amount;
            StainAmount = 0;
            HasStain = false;
            return amount;
        }
    }
}
