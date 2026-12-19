using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class HealingFlaskTests
    {
        [Test]
        public void Sip_SpendsAChargeAtOnce_AndHealsAtTheHealPoint()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Health.ApplyDamage(70f);
            var flask = new HealingFlask(3, 0.4f);

            Assert.IsTrue(flask.TryBegin(actor));
            Assert.AreEqual(2, flask.Charges);
            flask.Tick(HealingFlask.HealAtSeconds - 0.05f, actor);
            Assert.AreEqual(30f, actor.Health.Current, 0.0001d);

            flask.Tick(0.1f, actor);
            Assert.AreEqual(70f, actor.Health.Current, 0.0001d);
            Assert.AreEqual(1, flask.HealCount);
            Assert.IsTrue(flask.IsDrinking);

            flask.Tick(HealingFlask.DrinkSeconds, actor);
            Assert.IsFalse(flask.IsDrinking);
            Assert.AreEqual(70f, actor.Health.Current, 0.0001d);
        }

        [Test]
        public void Wound_BeforeTheHealPoint_WastesTheSip()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Health.ApplyDamage(50f);
            var flask = new HealingFlask(3, 0.4f);

            flask.TryBegin(actor);
            flask.Tick(0.2f, actor);
            actor.ReceiveHit(10f);
            flask.Tick(1f, actor);

            Assert.IsFalse(flask.IsDrinking);
            Assert.AreEqual(0, flask.HealCount);
            Assert.AreEqual(2, flask.Charges);
            Assert.Less(actor.Health.Current, 50f);
        }

        [Test]
        public void Heal_StopsAtMaximum()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Health.ApplyDamage(10f);
            var flask = new HealingFlask(3, 0.4f);

            flask.TryBegin(actor);
            flask.Tick(HealingFlask.DrinkSeconds, actor);

            Assert.AreEqual(actor.Health.Maximum, actor.Health.Current, 0.0001d);
        }

        [Test]
        public void TryBegin_RefusesWhenEmptyBusyOrDead()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var flask = new HealingFlask(1, 0.4f);

            Assert.IsTrue(flask.TryBegin(actor));
            Assert.IsFalse(flask.TryBegin(actor));
            flask.Tick(HealingFlask.DrinkSeconds, actor);
            Assert.IsFalse(flask.TryBegin(actor));

            flask.Refill();
            actor.Tick(0.016f, new CombatIntent(true, false, false, false));
            Assert.AreNotEqual(CombatPhase.Idle, actor.Phase);
            Assert.IsFalse(flask.TryBegin(actor));

            var dead = new CombatActor(2, CombatTuning.CreateDefault());
            dead.Health.ApplyDamage(dead.Health.Maximum);
            Assert.IsFalse(flask.TryBegin(dead));
            Assert.AreEqual(1, flask.Charges);
        }

        [Test]
        public void Refill_RestoresEveryCharge_AndDropsTheSip()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            var flask = new HealingFlask(3, 0.4f);
            flask.TryBegin(actor);
            flask.Tick(HealingFlask.DrinkSeconds, actor);
            flask.TryBegin(actor);

            flask.Refill();

            Assert.AreEqual(3, flask.Charges);
            Assert.IsFalse(flask.IsDrinking);
        }

        [Test]
        public void Constructor_RejectsBadNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealingFlask(0, 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealingFlask(3, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealingFlask(3, 1.5f));
        }

        [Test]
        public void HealthHeal_ReturnsTheGain_AndLeavesTheDeadAlone()
        {
            var health = new Health(80f);
            health.ApplyDamage(30f);

            Assert.AreEqual(30f, health.Heal(50f), 0.0001d);
            Assert.AreEqual(80f, health.Current, 0.0001d);

            health.ApplyDamage(80f);
            Assert.AreEqual(0f, health.Heal(20f), 0.0001d);
            Assert.IsTrue(health.IsDead);
        }
    }
}
