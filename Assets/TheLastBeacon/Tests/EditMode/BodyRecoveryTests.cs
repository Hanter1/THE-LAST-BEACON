using NUnit.Framework;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class BodyRecoveryTests
    {
        [Test]
        public void TryBegin_RejectsASecondCauseUntilFinish()
        {
            var recovery = new BodyRecovery();

            Assert.IsTrue(recovery.TryBegin(RecoveryCause.CombatDeath));
            Assert.IsTrue(recovery.IsBusy);
            Assert.AreEqual(RecoveryCause.CombatDeath, recovery.Cause);
            Assert.IsFalse(recovery.TryBegin(RecoveryCause.Fall));
            Assert.IsFalse(recovery.TryBegin(RecoveryCause.CombatDeath));

            recovery.Finish(RecoveryCause.Fall);
            Assert.AreEqual(RecoveryCause.CombatDeath, recovery.Cause);

            recovery.Finish(RecoveryCause.CombatDeath);
            Assert.IsFalse(recovery.IsBusy);
            Assert.IsTrue(recovery.TryBegin(RecoveryCause.Fall));
            Assert.IsFalse(recovery.TryBegin(RecoveryCause.CombatDeath));
        }

        [Test]
        public void TryBegin_RejectsNone()
        {
            var recovery = new BodyRecovery();

            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => recovery.TryBegin(RecoveryCause.None));
        }
    }
}
