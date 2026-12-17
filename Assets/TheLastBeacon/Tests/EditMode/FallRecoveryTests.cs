using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class FallRecoveryTests
    {
        [Test]
        public void TryBegin_IgnoresASecondRequestUntilFinish()
        {
            var recovery = new FallRecovery();

            Assert.IsTrue(recovery.TryBegin());
            Assert.IsTrue(recovery.IsHandling);
            Assert.IsFalse(recovery.TryBegin());

            recovery.Finish();

            Assert.IsFalse(recovery.IsHandling);
            Assert.IsTrue(recovery.TryBegin());
        }

        [Test]
        public void RestoreVitals_FillsPoolsAndClearsDeath()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.ReceiveHit(actor.Health.Maximum + 10f);
            Assert.IsTrue(actor.IsDead);

            actor.RestoreVitals();

            Assert.IsFalse(actor.IsDead);
            Assert.AreEqual(actor.Health.Maximum, actor.Health.Current, 0.0001d);
            Assert.AreEqual(actor.Stamina.Maximum, actor.Stamina.Current, 0.0001d);
            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.IsFalse(actor.IsStunned);
        }
    }
}
