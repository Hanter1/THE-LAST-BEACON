using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class DamageCalculatorTests
    {
        [Test]
        public void Resolve_RemovesIncomingHealth()
        {
            var health = new Health(100f);

            DamageResult result = DamageCalculator.Resolve(20f, false, false, 0f, health);

            Assert.AreEqual(20f, result.HealthLost, 0.0001d);
            Assert.IsFalse(result.Blocked);
            Assert.IsFalse(result.Ignored);
            Assert.IsFalse(result.Killed);
            Assert.AreEqual(80f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_Invulnerability_IgnoresTheHit()
        {
            var health = new Health(100f);

            DamageResult result = DamageCalculator.Resolve(50f, true, false, 3f, health);

            Assert.IsTrue(result.Ignored);
            Assert.AreEqual(0f, result.HealthLost, 0.0001d);
            Assert.AreEqual(100f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_Block_DealsChipDamage()
        {
            var health = new Health(100f);

            DamageResult result = DamageCalculator.Resolve(20f, false, true, 3f, health);

            Assert.IsTrue(result.Blocked);
            Assert.IsFalse(result.Ignored);
            Assert.AreEqual(3f, result.HealthLost, 0.0001d);
            Assert.AreEqual(97f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_Block_NeverDealsMoreThanTheIncomingHit()
        {
            var health = new Health(100f);

            DamageResult result = DamageCalculator.Resolve(4f, false, true, 9f, health);

            Assert.AreEqual(4f, result.HealthLost, 0.0001d);
            Assert.AreEqual(96f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_ZeroIncoming_IsIgnored()
        {
            var health = new Health(100f);

            DamageResult result = DamageCalculator.Resolve(0f, false, false, 3f, health);

            Assert.IsTrue(result.Ignored);
            Assert.AreEqual(100f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_LethalHit_ClampsAndReportsDeath()
        {
            var health = new Health(10f);

            DamageResult result = DamageCalculator.Resolve(40f, false, false, 0f, health);

            Assert.AreEqual(10f, result.HealthLost, 0.0001d);
            Assert.IsTrue(result.Killed);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Resolve_OnADeadPool_DoesNotChangeHealth()
        {
            var health = new Health(10f);
            DamageCalculator.Resolve(10f, false, false, 0f, health);

            DamageResult result = DamageCalculator.Resolve(5f, false, false, 0f, health);

            Assert.IsTrue(result.Ignored);
            Assert.IsTrue(result.Killed);
            Assert.AreEqual(0f, result.HealthLost, 0.0001d);
            Assert.AreEqual(0f, health.Current, 0.0001d);
        }

        [Test]
        public void Resolve_RejectsNullHealthAndNegativeDamage()
        {
            var health = new Health(10f);

            Assert.Throws<ArgumentNullException>(() =>
                DamageCalculator.Resolve(1f, false, false, 0f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DamageCalculator.Resolve(-1f, false, false, 0f, health));
            Assert.AreEqual(10f, health.Current, 0.0001d);
        }
    }
}
