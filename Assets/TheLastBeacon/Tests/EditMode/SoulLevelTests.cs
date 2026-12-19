using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class SoulLevelTests
    {
        [Test]
        public void BuyingVigor_SpendsTheRisingPrice_AndLiftsHealth()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            var purse = new SoulPurse();
            purse.Gain(1000);
            Assert.AreEqual(200, level.Price);
            Assert.IsTrue(level.TryBuyVigor(purse, actor));
            Assert.AreEqual(800, purse.Carried);
            Assert.AreEqual(1, level.Level);
            Assert.AreEqual(1, level.Vigor);
            Assert.AreEqual(110f, actor.Health.Maximum);
            Assert.AreEqual(110f, actor.Health.Current);
            Assert.AreEqual(300, level.Price);
        }

        [Test]
        public void BuyingVigor_WithTooFewSouls_ChangesNothing()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            var purse = new SoulPurse();
            purse.Gain(150);
            Assert.IsFalse(level.TryBuyVigor(purse, actor));
            Assert.AreEqual(150, purse.Carried);
            Assert.AreEqual(0, level.Level);
            Assert.AreEqual(100f, actor.Health.Maximum);
        }

        [Test]
        public void Vigor_StopsAtTheLevelCap()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            var purse = new SoulPurse();
            purse.Gain(100000);
            while (level.TryBuyVigor(purse, actor))
            {
            }

            Assert.IsTrue(level.IsMaxed);
            Assert.AreEqual(SoulLevel.MaxLevel, level.Vigor);
            Assert.AreEqual(100f + (SoulLevel.MaxLevel * SoulLevel.HealthPerVigor), actor.Health.Maximum);
            int left = purse.Carried;
            Assert.IsFalse(level.TryBuyVigor(purse, actor));
            Assert.AreEqual(left, purse.Carried);
        }

        [Test]
        public void RaisedHealth_IsWhatARestFillsTo_AndRestoringVigorIsFree()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            level.RestoreVigor(3, actor);
            Assert.AreEqual(3, level.Level);
            Assert.AreEqual(130f, actor.Health.Maximum);
            actor.ReceiveHit(50f);
            actor.RestoreVitals();
            Assert.AreEqual(130f, actor.Health.Current);
            Assert.AreEqual(500, level.Price);
        }

        [Test]
        public void BuyingEndurance_LiftsStamina_AndSharesThePriceWithVigor()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            var purse = new SoulPurse();
            purse.Gain(1000);
            Assert.IsTrue(level.TryBuyVigor(purse, actor));
            Assert.IsTrue(level.TryBuyEndurance(purse, actor));
            Assert.AreEqual(500, purse.Carried);
            Assert.AreEqual(2, level.Level);
            Assert.AreEqual(1, level.Endurance);
            Assert.AreEqual(110f, actor.Stamina.Maximum);
            Assert.AreEqual(110f, actor.Stamina.Current);
            Assert.AreEqual(110f, actor.Health.Maximum);
            Assert.AreEqual(400, level.Price);
        }

        [Test]
        public void RestoringBothStats_IsFree_AndARestFillsTheRaisedStamina()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var level = new SoulLevel();
            level.RestoreVigor(2, actor);
            level.RestoreEndurance(3, actor);
            Assert.AreEqual(5, level.Level);
            Assert.AreEqual(130f, actor.Stamina.Maximum);
            Assert.IsTrue(actor.Stamina.TrySpend(60f));
            actor.RestoreVitals();
            Assert.AreEqual(130f, actor.Stamina.Current);
        }
    }
}
