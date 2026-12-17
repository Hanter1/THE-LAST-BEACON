using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;

namespace TheLastBeacon.EditModeTests
{
    public sealed class EnemyPatternTests
    {
        [Test]
        public void InRange_TelegraphsBeforeTheSwing_AndDoesNotHitDuringTheTelegraph()
        {
            var combat = new CombatActor(2, CombatTuning.CreateEnemy());
            var brain = new EnemyBrain(combat, EnemyTuning.CreateDefault());

            brain.Tick(0.05f, new EnemySense(true, 5f));
            Assert.AreEqual(EnemyMode.Chase, brain.Mode);

            brain.Tick(0.05f, new EnemySense(true, 1.15f));
            Assert.AreEqual(EnemyMode.Telegraph, brain.Mode);
            Assert.IsTrue(brain.HeavySwing);
            Assert.IsFalse(combat.CanConnectHits);
            Assert.AreEqual(CombatPhase.Idle, combat.Phase);

            brain.Tick(0.31f, new EnemySense(true, 1.15f));
            Assert.AreEqual(EnemyMode.Attack, brain.Mode);
            Assert.AreEqual(CombatKind.HeavyAttack, combat.Kind);
        }

        [Test]
        public void CloseRange_UsesTheLightSwing()
        {
            var combat = new CombatActor(2, CombatTuning.CreateEnemy());
            var brain = new EnemyBrain(combat, EnemyTuning.CreateDefault());

            brain.Tick(0.05f, new EnemySense(true, 1.0f));
            Assert.AreEqual(EnemyMode.Telegraph, brain.Mode);
            Assert.IsFalse(brain.HeavySwing);

            brain.Tick(0.31f, new EnemySense(true, 1.0f));
            Assert.AreEqual(CombatKind.LightAttack, combat.Kind);
        }

        [Test]
        public void AfterTheSwing_RecoveryHoldsUntilTheCooldownAllowsAnotherAttack()
        {
            var combat = new CombatActor(2, CombatTuning.CreateEnemy());
            var brain = new EnemyBrain(combat, EnemyTuning.CreateDefault());
            var sense = new EnemySense(true, 1.0f);
            brain.Tick(0.05f, sense);
            brain.Tick(0.31f, sense);
            brain.Tick(1.20f, sense);
            brain.Tick(0.05f, sense);

            Assert.AreEqual(EnemyMode.Recovery, brain.Mode);
            Assert.AreEqual(CombatPhase.Idle, combat.Phase);
            Assert.IsFalse(combat.CanConnectHits);
        }

        [Test]
        public void LostTarget_ReturnsToTheAnchor_ThenIdles()
        {
            var combat = new CombatActor(2, CombatTuning.CreateEnemy());
            var brain = new EnemyBrain(combat, EnemyTuning.CreateDefault());
            brain.Tick(0.05f, new EnemySense(true, 5f));

            brain.Tick(0.05f, new EnemySense(false, 0f, false));
            Assert.AreEqual(EnemyMode.Patrol, brain.Mode);
            Assert.IsTrue(brain.WantsReturn);

            brain.Tick(0.05f, new EnemySense(false, 0f, true));
            Assert.AreEqual(EnemyMode.Idle, brain.Mode);
            Assert.IsFalse(brain.WantsReturn);
        }
    }
}
