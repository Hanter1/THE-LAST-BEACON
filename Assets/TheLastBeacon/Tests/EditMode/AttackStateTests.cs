using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class AttackStateTests
    {
        [Test]
        public void LightAttack_OpensOneHitWindowDuringActive()
        {
            var actor = new CombatActor(1, Tuning());

            actor.Tick(0.05f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatPhase.Startup, actor.Phase);
            Assert.AreEqual(CombatKind.LightAttack, actor.Kind);
            Assert.IsFalse(actor.CanConnectHits);
            Assert.IsFalse(actor.TryMarkTarget(2));
            Assert.AreEqual(88f, actor.Stamina.Current, 0.0001d);

            actor.Tick(0.05f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.IsTrue(actor.CanConnectHits);
            Assert.AreEqual(15f, actor.StrikeDamage, 0.0001d);
            Assert.IsTrue(actor.TryMarkTarget(2));
            Assert.IsFalse(actor.TryMarkTarget(2));
            Assert.IsFalse(actor.TryMarkTarget(actor.Id));
            Assert.IsTrue(actor.TryMarkTarget(3));
        }

        [Test]
        public void LightAttack_RecoveryThenCooldown_BlocksTheNextSwing()
        {
            var actor = new CombatActor(1, Tuning());
            actor.Tick(0.05f, new CombatIntent(true, false, false, false));
            actor.Tick(0.05f, new CombatIntent(false, false, false, false));
            Assert.IsTrue(actor.TryMarkTarget(2));

            actor.Tick(0.2f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Recovery, actor.Phase);

            actor.Tick(0.1f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.AreEqual(CombatKind.None, actor.Kind);
            Assert.Greater(actor.AttackCooldownRemaining, 0f);

            actor.Tick(0.05f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.AreEqual(88f, actor.Stamina.Current, 0.0001d);
        }

        [Test]
        public void LaterSwing_CanMarkTheSameTargetAgain()
        {
            var actor = new CombatActor(1, Tuning());
            actor.Tick(0.1f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.IsTrue(actor.TryMarkTarget(2));

            actor.Tick(0.2f, new CombatIntent(false, false, false, false));
            actor.Tick(0.1f, new CombatIntent(false, false, false, false));
            actor.Tick(0.3f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(0f, actor.AttackCooldownRemaining, 0.0001d);

            actor.Tick(0.1f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.AreEqual(2, actor.SwingId);
            Assert.IsTrue(actor.TryMarkTarget(2));
            Assert.IsFalse(actor.TryMarkTarget(2));
        }

        [Test]
        public void HeavyAttack_UsesTheHeavyDamageDuringActive()
        {
            var actor = new CombatActor(1, Tuning());

            actor.Tick(0.2f, new CombatIntent(false, true, false, false));

            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.AreEqual(CombatKind.HeavyAttack, actor.Kind);
            Assert.AreEqual(35f, actor.StrikeDamage, 0.0001d);
            Assert.AreEqual(72f, actor.Stamina.Current, 0.0001d);
            Assert.IsTrue(actor.CanConnectHits);
        }

        static CombatTuning Tuning()
        {
            var light = new ActionProfile(0.1f, 0.2f, 0.1f, 15f, 12f, false);
            var heavy = new ActionProfile(0.2f, 0.2f, 0.2f, 35f, 28f, false);
            var dodge = new ActionProfile(0.1f, 0.4f, 0.1f, 0f, 5f, false);
            var block = new ActionProfile(0f, 0f, 0f, 0f, 0f, false);
            return new CombatTuning(
                light,
                heavy,
                dodge,
                block,
                0.3f,
                0f,
                100f,
                100f,
                0f,
                0f);
        }
    }
}
