using NUnit.Framework;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class ShoreQuestProgressTests
    {
        [Test]
        public void RestoringTheEncounterDoesNotReopenTheCompletedGuardObjective()
        {
            var quest = new ShoreQuestProgress();
            Assert.IsFalse(quest.TryTakeOil());
            quest.ObserveGuard(true);
            quest.ObserveGuard(false);
            Assert.IsTrue(quest.GuardDefeated);
            Assert.IsTrue(quest.TryTakeOil());
            Assert.IsFalse(quest.TryTakeOil());
        }

        [TestCase(true, true, false, true, true)]
        [TestCase(false, false, true, true, true)]
        [TestCase(false, true, false, false, false)]
        [TestCase(false, false, false, false, false)]
        public void RestoredObjectivesMatchSaveMilestones(bool guard, bool oil, bool lit, bool cleared, bool hasOil)
        {
            var quest = new ShoreQuestProgress();
            quest.Restore(guard, oil, lit);
            Assert.AreEqual(cleared, quest.GuardDefeated);
            Assert.AreEqual(hasOil, quest.HasLanternOil);
        }
    }
}
