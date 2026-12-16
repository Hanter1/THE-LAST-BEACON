using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class DodgeDirectionTests
    {
        [Test]
        public void Read_UsesTheDominantAxisAndDefaultsToForward()
        {
            Assert.AreEqual(DodgeDirection.Forward, DodgeDirectionReader.Read(0f, 0f));
            Assert.AreEqual(DodgeDirection.Forward, DodgeDirectionReader.Read(0f, 1f));
            Assert.AreEqual(DodgeDirection.Backward, DodgeDirectionReader.Read(0f, -1f));
            Assert.AreEqual(DodgeDirection.Left, DodgeDirectionReader.Read(-1f, 0.2f));
            Assert.AreEqual(DodgeDirection.Right, DodgeDirectionReader.Read(1f, 0.2f));
        }

        [Test]
        public void TravelYaw_OffsetsFromTheReference()
        {
            Assert.AreEqual(0f, DodgeTravel.YawDegrees(0f, DodgeDirection.Forward), 0.001f);
            Assert.AreEqual(180f, DodgeTravel.YawDegrees(0f, DodgeDirection.Backward), 0.001f);
            Assert.AreEqual(-90f, DodgeTravel.YawDegrees(0f, DodgeDirection.Left), 0.001f);
            Assert.AreEqual(90f, DodgeTravel.YawDegrees(0f, DodgeDirection.Right), 0.001f);
        }

        [Test]
        public void Toward_UsesTheFlatDirectionToTheTarget()
        {
            float yaw = DodgeTravel.Toward(new WorldPoint(0f, 0f, 0f), new WorldPoint(0f, 2f, 4f), 30f);
            float lockedBack = DodgeTravel.YawDegrees(yaw, DodgeDirection.Backward);

            Assert.AreEqual(0f, yaw, 0.001f);
            Assert.AreEqual(180f, lockedBack, 0.001f);
        }
    }
}
