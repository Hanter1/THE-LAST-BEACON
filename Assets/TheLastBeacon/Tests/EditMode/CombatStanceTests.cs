using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class CombatStanceTests
    {
        [Test]
        public void LightAttack_ReportsTheLightStanceUntilRecoveryEnds()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            actor.Tick(0.05f, new CombatIntent(true, false, false, false));

            Assert.AreEqual(CombatStance.LightAttack, CombatStanceView.Read(actor));
            Assert.AreEqual(88f, actor.Stamina.Current, 0.0001d);
        }

        [Test]
        public void Hit_StunsAndBlocksTheNextAttackUntilTheTimerEnds()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            DamageResult hit = actor.ReceiveHit(10f);

            Assert.AreEqual(10f, hit.HealthLost, 0.0001d);
            Assert.IsTrue(actor.IsStunned);
            Assert.AreEqual(CombatStance.Stunned, CombatStanceView.Read(actor));

            actor.Tick(0.2f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.AreEqual(100f, actor.Stamina.Current, 0.0001d);

            actor.Tick(0.2f, new CombatIntent(true, false, false, false));
            Assert.AreEqual(CombatKind.LightAttack, actor.Kind);
            Assert.GreaterOrEqual(actor.Stamina.Current, 0f);
        }

        [Test]
        public void BlockedChip_DoesNotStun()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Tick(0.11f, new CombatIntent(false, false, false, true));
            Assert.IsTrue(actor.IsBlocking);

            DamageResult hit = actor.ReceiveHit(20f);

            Assert.IsTrue(hit.Blocked);
            Assert.IsFalse(actor.IsStunned);
            Assert.AreEqual(CombatStance.Blocking, CombatStanceView.Read(actor));
            Assert.GreaterOrEqual(actor.Stamina.Current, 0f);
        }

        [Test]
        public void LethalHit_ReportsDead()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            actor.ReceiveHit(100f);

            Assert.AreEqual(CombatStance.Dead, CombatStanceView.Read(actor));
            Assert.IsFalse(actor.IsStunned);
        }
    }
}
