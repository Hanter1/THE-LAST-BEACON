using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class AttackWindowTests
    {
        [Test]
        public void TryOpen_AllowsOneOpenPerSwing()
        {
            var window = new AttackWindow();

            Assert.IsTrue(window.TryOpen(1));
            Assert.IsTrue(window.IsOpenFor(1));
            Assert.IsFalse(window.TryOpen(1));
            window.Close(1);
            Assert.IsFalse(window.IsOpen);
            Assert.IsFalse(window.TryOpen(1));
        }

        [Test]
        public void Cancel_ClosesTheWindowWithoutReopeningThatSwing()
        {
            var window = new AttackWindow();
            window.UseAnimatorEvents();
            window.TryOpen(4);

            window.Cancel();

            Assert.IsFalse(window.IsOpenFor(4));
            Assert.IsFalse(window.TryOpen(4));
            Assert.IsTrue(window.RequiresAnimatorEvents);
            Assert.IsTrue(window.TryOpen(5));
        }

        [Test]
        public void CancelIfNot_KeepsTheCurrentSwingOpen()
        {
            var window = new AttackWindow();
            window.TryOpen(2);

            window.CancelIfNot(2);
            Assert.IsTrue(window.IsOpenFor(2));

            window.CancelIfNot(3);
            Assert.IsFalse(window.IsOpen);
        }

        [Test]
        public void CloseWhenSwingCannotConnect_CancelsWithoutChangingTheSwingId()
        {
            var window = new AttackWindow();
            window.TryOpen(3);

            window.CloseWhenSwingCannotConnect(true);
            Assert.IsTrue(window.IsOpenFor(3));

            window.CloseWhenSwingCannotConnect(false);

            Assert.IsFalse(window.IsOpen);
            Assert.IsFalse(window.TryOpen(3));
            Assert.IsTrue(window.TryOpen(4));
        }
    }
}
