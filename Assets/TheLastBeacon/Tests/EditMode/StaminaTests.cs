using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class StaminaTests
    {
        [Test]
        public void TrySpend_TakesTheFullCost()
        {
            var stamina = new Stamina(100f, 10f, 0.5f);

            Assert.IsTrue(stamina.TrySpend(30f));
            Assert.AreEqual(70f, stamina.Current, 0.0001d);
        }

        [Test]
        public void TrySpend_LeavesThePoolWhenShort()
        {
            var stamina = new Stamina(100f, 10f, 0.5f);
            stamina.TrySpend(80f);

            Assert.IsFalse(stamina.TrySpend(30f));
            Assert.AreEqual(20f, stamina.Current, 0.0001d);
        }

        [Test]
        public void TrySpend_Zero_SucceedsAndDoesNotResetRegenDelay()
        {
            var stamina = new Stamina(100f, 10f, 1f);
            Assert.IsTrue(stamina.TrySpend(10f));
            stamina.Tick(0.6f);
            Assert.AreEqual(90f, stamina.Current, 0.0001d);

            Assert.IsTrue(stamina.TrySpend(0f));
            Assert.AreEqual(90f, stamina.Current, 0.0001d);

            stamina.Tick(0.5f);
            Assert.AreEqual(91f, stamina.Current, 0.0001d);
        }

        [Test]
        public void Tick_WaitsOutTheDelayThenRegeneratesAndCaps()
        {
            var stamina = new Stamina(100f, 10f, 0.5f);
            stamina.TrySpend(20f);

            stamina.Tick(0.5f);
            Assert.AreEqual(80f, stamina.Current, 0.0001d);

            stamina.Tick(1f);
            Assert.AreEqual(90f, stamina.Current, 0.0001d);

            stamina.Tick(5f);
            Assert.AreEqual(100f, stamina.Current, 0.0001d);
        }

        [Test]
        public void Tick_RejectsNegativeTime()
        {
            var stamina = new Stamina(100f, 10f, 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => stamina.Tick(-0.1f));
        }

        [Test]
        public void Constructor_RejectsInvalidNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Stamina(0f, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Stamina(10f, -1f, 0f));
        }
    }
}
