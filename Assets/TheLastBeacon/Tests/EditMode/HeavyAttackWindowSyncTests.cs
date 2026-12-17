using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    /// <summary>
    /// Locks the Heavy Attack window to the Active slice of the action.
    /// State length is the action because playback speed is clip length divided by
    /// the action, so normalized time is elapsed divided by the action.
    /// Reading it as elapsed times that speed puts Active's start next to the
    /// close bound and looks like a window that barely overlaps the swing.
    /// </summary>
    public sealed class HeavyAttackWindowSyncTests
    {
        const float ClipLength = 1.533f;

        [Test]
        public void Window_CoversTheWholeActivePhase_NotTheSpeedTimesTimeReading()
        {
            ActionProfile heavy = CombatTuning.CreateDefault().HeavyAttack;
            float action = heavy.Startup + heavy.Active + heavy.Recovery;
            float open = heavy.Startup / action;
            float close = (heavy.Startup + heavy.Active) / action;
            float speed = ClipLength / action;
            float stateLength = ClipLength / speed;

            Assert.AreEqual(1.07f, action, 0.0001d);
            Assert.AreEqual(0.3271028f, open, 0.0001d);
            Assert.AreEqual(0.5327103f, close, 0.0001d);
            Assert.AreEqual(action, stateLength, 0.0001d);

            float activeStart = heavy.Startup / stateLength;
            float activeEnd = (heavy.Startup + heavy.Active) / stateLength;
            Assert.AreEqual(open, activeStart, 0.0001d);
            Assert.AreEqual(close, activeEnd, 0.0001d);
            Assert.AreEqual(heavy.Active, (activeEnd - activeStart) * stateLength, 0.0001d);

            float misreadActiveStart = heavy.Startup * speed;
            Assert.Greater(misreadActiveStart, close - 0.04f);
            Assert.Less(activeStart, 0.40f);
        }
    }
}
