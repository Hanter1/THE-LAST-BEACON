using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class HealthTests
    {
        [Test]
        public void NewPool_StartsFull()
        {
            var health = new Health(80f);

            Assert.AreEqual(80f, health.Maximum, 0.0001d);
            Assert.AreEqual(80f, health.Current, 0.0001d);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void ApplyDamage_SubtractsAndReturnsTheLoss()
        {
            var health = new Health(80f);

            float lost = health.ApplyDamage(25f);

            Assert.AreEqual(25f, lost, 0.0001d);
            Assert.AreEqual(55f, health.Current, 0.0001d);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void ApplyDamage_ClampsAtZero()
        {
            var health = new Health(40f);

            float lost = health.ApplyDamage(100f);

            Assert.AreEqual(40f, lost, 0.0001d);
            Assert.AreEqual(0f, health.Current, 0.0001d);
            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(0f, health.ApplyDamage(10f), 0.0001d);
        }

        [Test]
        public void ApplyDamage_Zero_ChangesNothing()
        {
            var health = new Health(40f);

            Assert.AreEqual(0f, health.ApplyDamage(0f), 0.0001d);
            Assert.AreEqual(40f, health.Current, 0.0001d);
        }

        [Test]
        public void Constructor_RejectsNonPositiveMaximum()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(-1f));
        }

        [Test]
        public void ApplyDamage_RejectsNegativeAmount()
        {
            var health = new Health(40f);

            Assert.Throws<ArgumentOutOfRangeException>(() => health.ApplyDamage(-1f));
            Assert.AreEqual(40f, health.Current, 0.0001d);
        }
    }
}
