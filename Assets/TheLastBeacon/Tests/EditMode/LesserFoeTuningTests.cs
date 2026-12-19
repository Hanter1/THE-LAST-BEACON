using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;

namespace TheLastBeacon.EditModeTests
{
    public sealed class LesserFoeTuningTests
    {
        const float BruteSlowdown = 1f / CombatTuning.BruteTempo;

        [Test]
        public void Brute_StretchesEveryMinionPhaseByItsTempo_SoItsSlowedClipsStillLineUp()
        {
            CombatTuning minion = CombatTuning.CreateMinion();
            CombatTuning brute = CombatTuning.CreateBrute();
            AssertStretched(minion.LightAttack, brute.LightAttack);
            AssertStretched(minion.HeavyAttack, brute.HeavyAttack);
            Assert.AreEqual(minion.AttackCooldown * BruteSlowdown, brute.AttackCooldown, 0.0001f);
            Assert.AreEqual(
                EnemyTuning.CreateMinion().TelegraphDuration * BruteSlowdown,
                EnemyTuning.CreateBrute().TelegraphDuration,
                0.0001f);
        }

        [Test]
        public void Brute_HitsHarderAndLastsLonger_ButStaysUnderTheGuard()
        {
            CombatTuning minion = CombatTuning.CreateMinion();
            CombatTuning brute = CombatTuning.CreateBrute();
            CombatTuning guard = CombatTuning.CreateEnemy();
            Assert.Greater(brute.LightAttack.Damage, minion.LightAttack.Damage);
            Assert.Greater(brute.HeavyAttack.Damage, minion.HeavyAttack.Damage);
            Assert.Greater(brute.MaximumHealth, minion.MaximumHealth);
            Assert.Less(EnemyTuning.CreateBrute().StunDuration, EnemyTuning.CreateMinion().StunDuration);
            Assert.AreEqual(minion.LightAttack.StaminaCost, brute.LightAttack.StaminaCost);
            Assert.AreEqual(minion.HeavyAttack.StaminaCost, brute.HeavyAttack.StaminaCost);
            Assert.Less(brute.MaximumHealth, guard.MaximumHealth);
            Assert.Less(brute.LightAttack.Damage, guard.LightAttack.Damage);
            Assert.Less(brute.HeavyAttack.Damage, guard.HeavyAttack.Damage);
        }

        static void AssertStretched(ActionProfile minion, ActionProfile brute)
        {
            Assert.AreEqual(minion.Startup * BruteSlowdown, brute.Startup, 0.0001f);
            Assert.AreEqual(minion.Active * BruteSlowdown, brute.Active, 0.0001f);
            Assert.AreEqual(minion.Recovery * BruteSlowdown, brute.Recovery, 0.0001f);
        }
    }
}
