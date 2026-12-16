using NUnit.Framework;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class LockOnSelectorTests
    {
        static LockOnTuning Tuning()
        {
            return new LockOnTuning(12f, 0.75f, 70f, 6f);
        }

        static LockOnCandidate Target(int id, float distance, float angle, bool alive = true, bool visible = true)
        {
            return new LockOnCandidate(id, alive, visible, distance, angle);
        }

        [Test]
        public void Acquire_PicksTheNearestVisibleTargetInsideTheCone()
        {
            var candidates = new[]
            {
                Target(2, 8f, 10f),
                Target(3, 4f, -20f),
                Target(4, 3f, 80f),
                Target(5, 2f, 0f, visible: false)
            };

            int id = LockOnSelector.Evaluate(Tuning(), 0, true, false, 0, candidates);

            Assert.AreEqual(3, id);
        }

        [Test]
        public void Acquire_RejectsTargetsOutsideDistance()
        {
            var candidates = new[]
            {
                Target(2, 0.2f, 0f),
                Target(3, 20f, 0f)
            };

            int id = LockOnSelector.Evaluate(Tuning(), 0, true, false, 0, candidates);

            Assert.AreEqual(0, id);
        }

        [Test]
        public void Switch_MovesToTheNeighbourOnThatSide()
        {
            var candidates = new[]
            {
                Target(2, 5f, -40f),
                Target(3, 5f, 0f),
                Target(4, 5f, 25f)
            };

            int right = LockOnSelector.Evaluate(Tuning(), 3, false, false, 1, candidates);
            int left = LockOnSelector.Evaluate(Tuning(), 3, false, false, -1, candidates);

            Assert.AreEqual(4, right);
            Assert.AreEqual(2, left);
        }

        [Test]
        public void Death_ClearsTheLock()
        {
            var candidates = new[] { Target(2, 4f, 0f, alive: false) };

            int id = LockOnSelector.Evaluate(Tuning(), 2, false, false, 0, candidates);

            Assert.AreEqual(0, id);
        }

        [Test]
        public void OutOfRange_ClearsTheLock()
        {
            var candidates = new[] { Target(2, 12.5f, 0f) };

            int id = LockOnSelector.Evaluate(Tuning(), 2, false, false, 0, candidates);

            Assert.AreEqual(0, id);
        }

        [Test]
        public void ManualRelease_ClearsAValidLock()
        {
            var candidates = new[] { Target(2, 4f, 0f) };

            int id = LockOnSelector.Evaluate(Tuning(), 2, false, true, 0, candidates);

            Assert.AreEqual(0, id);
        }
    }
}
