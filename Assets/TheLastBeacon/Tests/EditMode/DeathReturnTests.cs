using NUnit.Framework;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class DeathReturnTests
    {
        [Test]
        public void TryBegin_OneReturnPerDeath()
        {
            var death = new DeathReturn();

            Assert.IsFalse(death.TryBegin(false));
            Assert.IsFalse(death.HasReturned);

            Assert.IsTrue(death.TryBegin(true));
            Assert.IsTrue(death.HasReturned);
            Assert.IsFalse(death.TryBegin(true));

            Assert.IsFalse(death.TryBegin(false));
            Assert.IsFalse(death.HasReturned);
            Assert.IsTrue(death.TryBegin(true));
        }
    }
}
