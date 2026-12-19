using System;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// Levels bought with souls at a bonfire. The price follows the overall level, whichever
    /// stat a level goes into. Vigor is the only stat for now: each point lifts maximum health.
    /// </summary>
    public sealed class SoulLevel
    {
        public const int MaxLevel = 10;
        public const int BasePrice = 200;
        public const int PriceStep = 100;
        public const float HealthPerVigor = 10f;

        public int Level { get; private set; }

        public int Vigor { get; private set; }

        public bool IsMaxed
        {
            get { return Level >= MaxLevel; }
        }

        public int Price
        {
            get { return BasePrice + (PriceStep * Level); }
        }

        public bool TryBuyVigor(SoulPurse purse, CombatActor actor)
        {
            if (purse == null)
            {
                throw new ArgumentNullException(nameof(purse));
            }

            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (IsMaxed || !purse.TrySpend(Price))
            {
                return false;
            }

            AddVigor(actor);
            return true;
        }

        /// <summary>Puts back vigor kept from an earlier run, without spending souls.</summary>
        public void RestoreVigor(int vigor, CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            while (Vigor < vigor && !IsMaxed)
            {
                AddVigor(actor);
            }
        }

        void AddVigor(CombatActor actor)
        {
            Vigor += 1;
            Level += 1;
            actor.Health.Raise(HealthPerVigor);
        }
    }
}
