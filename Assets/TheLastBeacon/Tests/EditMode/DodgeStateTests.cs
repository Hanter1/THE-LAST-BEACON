using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class DodgeStateTests
    {
        [Test]
        public void DefaultDodge_ActiveWindow_IgnoresHits()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            actor.Tick(0.03f, new CombatIntent(false, false, true, false));
            Assert.AreEqual(CombatPhase.Startup, actor.Phase);
            Assert.AreEqual(CombatKind.Dodge, actor.Kind);
            Assert.IsFalse(actor.IsInvulnerable);

            actor.Tick(0.03f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.IsTrue(actor.IsInvulnerable);
            Assert.AreEqual(0.25f, actor.DodgeActiveDuration, 0.0001d);

            DamageResult hit = actor.ReceiveHit(50f);
            Assert.IsTrue(hit.Ignored);
            Assert.AreEqual(0f, hit.HealthLost, 0.0001d);
            Assert.AreEqual(100f, actor.Health.Current, 0.0001d);
            Assert.AreEqual(80f, actor.Stamina.Current, 0.0001d);
        }

        [Test]
        public void Dodge_MovesThroughStartupActiveAndRecovery()
        {
            var actor = new CombatActor(1, Tuning());

            actor.Tick(0.05f, new CombatIntent(false, false, true, false));
            Assert.AreEqual(CombatPhase.Startup, actor.Phase);
            Assert.IsFalse(actor.IsInvulnerable);
            Assert.AreEqual(95f, actor.Stamina.Current, 0.0001d);

            actor.Tick(0.05f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Active, actor.Phase);
            Assert.IsTrue(actor.IsInvulnerable);
            Assert.IsTrue(actor.DodgeBurst);

            actor.Tick(0.4f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Recovery, actor.Phase);

            actor.Tick(0f, new CombatIntent(false, false, false, false));
            Assert.AreEqual(CombatPhase.Recovery, actor.Phase);
            Assert.IsFalse(actor.IsInvulnerable);
            Assert.IsFalse(actor.DodgeBurst);

            DamageResult hit = actor.ReceiveHit(15f);
            Assert.AreEqual(15f, hit.HealthLost, 0.0001d);
            Assert.AreEqual(85f, actor.Health.Current, 0.0001d);
        }

        [Test]
        public void Dodge_WithoutEnoughStamina_StaysIdle()
        {
            var actor = new CombatActor(1, Tuning(4f));

            actor.Tick(0.05f, new CombatIntent(false, false, true, false));

            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.AreEqual(CombatKind.None, actor.Kind);
            Assert.AreEqual(4f, actor.Stamina.Current, 0.0001d);
            Assert.IsFalse(actor.IsInvulnerable);
        }

        static CombatTuning Tuning()
        {
            return Tuning(100f);
        }

        static CombatTuning Tuning(float stamina)
        {
            var unused = new ActionProfile(0.2f, 0.2f, 0.2f, 10f, 0f, false);
            var dodge = new ActionProfile(0.1f, 0.4f, 0.1f, 0f, 5f, false);
            var block = new ActionProfile(0f, 0f, 0f, 0f, 0f, false);
            return new CombatTuning(
                unused,
                unused,
                dodge,
                block,
                0f,
                0f,
                100f,
                stamina,
                0f,
                0f);
        }
    }
}
