using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class AttackAimTests
    {
        [Test]
        public void FreeAim_UsesTheMotorYawAndIgnoresANearbyHeading()
        {
            AttackAimStep step = AttackAim.Advance(10f, 25f, 90f, false, false, false, 0f, 140f);

            Assert.AreEqual(25f, step.FacingYaw, 0.001f);
            Assert.IsFalse(step.Latched);
        }

        [Test]
        public void Lock_TurnsAtMostOneStepTowardTheTarget()
        {
            AttackAimStep step = AttackAim.Advance(0f, 0f, 90f, true, false, false, 0f, 10f);

            Assert.AreEqual(10f, step.FacingYaw, 0.001f);
            Assert.IsFalse(step.Latched);
        }

        [Test]
        public void Swing_LatchesTheFacingAndHoldsItWhenTheTargetMoves()
        {
            AttackAimStep started = AttackAim.Advance(0f, 40f, 90f, true, true, false, 0f, 10f);
            AttackAimStep held = AttackAim.Advance(started.FacingYaw, 40f, 180f, true, true, started.Latched, started.LatchedYaw, 10f);

            Assert.IsTrue(started.Latched);
            Assert.AreEqual(10f, started.FacingYaw, 0.001f);
            Assert.AreEqual(10f, held.FacingYaw, 0.001f);
            Assert.AreEqual(started.LatchedYaw, held.LatchedYaw, 0.001f);
        }

        [Test]
        public void SwingWithoutLock_KeepsTheBodyYaw()
        {
            AttackAimStep step = AttackAim.Advance(15f, 80f, 90f, false, true, false, 0f, 140f);

            Assert.AreEqual(15f, step.FacingYaw, 0.001f);
            Assert.IsTrue(step.Latched);
        }

        [Test]
        public void AfterTheSwing_TrackingResumesAndTheLatchClears()
        {
            AttackAimStep step = AttackAim.Advance(10f, 10f, 40f, true, false, true, 10f, 10f);

            Assert.IsFalse(step.Latched);
            Assert.AreEqual(20f, step.FacingYaw, 0.001f);
        }
    }
}
