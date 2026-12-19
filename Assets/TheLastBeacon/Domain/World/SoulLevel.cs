using System;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// Levels bought with souls at a bonfire. The price follows the overall level, whichever
    /// stat a level goes into. Vigor lifts maximum health; endurance lifts maximum stamina.
    /// </summary>
    public sealed class SoulLevel
    {
        public const int MaxLevel = 10;
        public const int BasePrice = 200;
        public const int PriceStep = 100;
        public const float HealthPerVigor = 10f;
        public const float StaminaPerEndurance = 10f;

        public int Level { get; private set; }

        public int Vigor { get; private set; }

        public int Endurance { get; private set; }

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
            return TryBuy(purse, actor, AddVigor);
        }

        public bool TryBuyEndurance(SoulPurse purse, CombatActor actor)
        {
            return TryBuy(purse, actor, AddEndurance);
        }

        /// <summary>Puts back vigor kept from an earlier run, without spending souls.</summary>
        public void RestoreVigor(int vigor, CombatActor actor)
        {
            Restore(vigor, actor, () => Vigor, AddVigor);
        }

        /// <summary>Puts back endurance kept from an earlier run, without spending souls.</summary>
        public void RestoreEndurance(int endurance, CombatActor actor)
        {
            Restore(endurance, actor, () => Endurance, AddEndurance);
        }

        bool TryBuy(SoulPurse purse, CombatActor actor, Action<CombatActor> add)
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

            add(actor);
            return true;
        }

        void Restore(int points, CombatActor actor, Func<int> current, Action<CombatActor> add)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            while (current() < points && !IsMaxed)
            {
                add(actor);
            }
        }

        void AddVigor(CombatActor actor)
        {
            Vigor += 1;
            Level += 1;
            actor.Health.Raise(HealthPerVigor);
        }

        void AddEndurance(CombatActor actor)
        {
            Endurance += 1;
            Level += 1;
            actor.Stamina.Raise(StaminaPerEndurance);
        }
    }
}
