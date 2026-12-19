using System;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// What the bonfire sells: one more flask charge, up to a cap. Each charge bought
    /// costs one step more than the last.
    /// </summary>
    public sealed class FlaskStrengthening
    {
        public const int PriceStep = 250;
        public const int MaxCharges = 5;

        readonly int _baseCharges;

        public FlaskStrengthening(int baseCharges)
        {
            if (baseCharges <= 0 || baseCharges > MaxCharges)
            {
                throw new ArgumentOutOfRangeException(nameof(baseCharges), baseCharges, "Base charges must be in [1, MaxCharges].");
            }

            _baseCharges = baseCharges;
        }

        public bool IsMaxed(HealingFlask flask)
        {
            return Require(flask).MaxCharges >= MaxCharges;
        }

        public int Price(HealingFlask flask)
        {
            int bought = Math.Max(0, Require(flask).MaxCharges - _baseCharges);
            return PriceStep * (bought + 1);
        }

        public bool TryBuy(SoulPurse purse, HealingFlask flask)
        {
            if (purse == null)
            {
                throw new ArgumentNullException(nameof(purse));
            }

            if (IsMaxed(flask) || !purse.TrySpend(Price(flask)))
            {
                return false;
            }

            flask.AddCharge();
            return true;
        }

        static HealingFlask Require(HealingFlask flask)
        {
            return flask ?? throw new ArgumentNullException(nameof(flask));
        }
    }
}
