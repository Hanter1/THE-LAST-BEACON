using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class FlaskStrengtheningTests
    {
        [Test]
        public void Buy_SpendsTheRisingPriceAndAddsAFilledCharge()
        {
            var flask = new HealingFlask(3, 0.4f);
            var shop = new FlaskStrengthening(3);
            var purse = new SoulPurse();
            purse.Gain(1000);
            Assert.AreEqual(250, shop.Price(flask));
            Assert.IsTrue(shop.TryBuy(purse, flask));
            Assert.AreEqual(750, purse.Carried);
            Assert.AreEqual(4, flask.MaxCharges);
            Assert.AreEqual(4, flask.Charges);
            Assert.AreEqual(500, shop.Price(flask));
            Assert.IsTrue(shop.TryBuy(purse, flask));
            Assert.AreEqual(250, purse.Carried);
            Assert.AreEqual(5, flask.MaxCharges);
        }

        [Test]
        public void Buy_StopsAtTheCap()
        {
            var flask = new HealingFlask(3, 0.4f);
            var shop = new FlaskStrengthening(3);
            var purse = new SoulPurse();
            purse.Gain(5000);
            shop.TryBuy(purse, flask);
            shop.TryBuy(purse, flask);
            Assert.IsTrue(shop.IsMaxed(flask));
            int left = purse.Carried;
            Assert.IsFalse(shop.TryBuy(purse, flask));
            Assert.AreEqual(left, purse.Carried);
            Assert.AreEqual(FlaskStrengthening.MaxCharges, flask.MaxCharges);
        }

        [Test]
        public void Buy_WithoutEnoughSouls_ChangesNothing()
        {
            var flask = new HealingFlask(3, 0.4f);
            var shop = new FlaskStrengthening(3);
            var purse = new SoulPurse();
            purse.Gain(200);
            Assert.IsFalse(shop.TryBuy(purse, flask));
            Assert.AreEqual(200, purse.Carried);
            Assert.AreEqual(3, flask.MaxCharges);
        }

        [Test]
        public void SpentCharges_StayEmptyAfterTheBuyUntilARefill()
        {
            var flask = new HealingFlask(3, 0.4f);
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            flask.TryBegin(actor);
            var shop = new FlaskStrengthening(3);
            var purse = new SoulPurse();
            purse.Gain(250);
            Assert.IsTrue(shop.TryBuy(purse, flask));
            Assert.AreEqual(3, flask.Charges);
            flask.Refill();
            Assert.AreEqual(4, flask.Charges);
        }

        [Test]
        public void Constructor_And_Spend_RejectBadNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlaskStrengthening(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlaskStrengthening(6));
            var purse = new SoulPurse();
            Assert.Throws<ArgumentOutOfRangeException>(() => purse.TrySpend(0));
            Assert.IsFalse(purse.TrySpend(1));
        }
    }
}
