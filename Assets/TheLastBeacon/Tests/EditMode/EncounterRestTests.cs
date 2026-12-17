using System;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class EncounterRestTests
    {
        [Test]
        public void Rest_RefillsEnemyHealth()
        {
            EnemyBrain brain = HurtBrain(out CombatActor combat);
            combat.ReceiveHit(combat.Health.Maximum + 5f);
            brain.Tick(0.05f, new EnemySense(true, 5f));
            Assert.IsTrue(combat.IsDead);

            brain.RestoreToStart();

            Assert.AreEqual(combat.Health.Maximum, combat.Health.Current, 0.0001d);
            Assert.AreEqual(combat.Stamina.Maximum, combat.Stamina.Current, 0.0001d);
            Assert.IsFalse(combat.IsDead);
        }

        [Test]
        public void Rest_ClearsTheSwingStunAndCooldown()
        {
            EnemyBrain brain = HurtBrain(out CombatActor combat);
            var close = new EnemySense(true, 1.0f);
            brain.Tick(0.05f, close);
            brain.Tick(0.31f, close);
            Assert.AreEqual(EnemyMode.Attack, brain.Mode);
            combat.ReceiveHit(20f);
            brain.Tick(0.05f, close);
            Assert.AreEqual(EnemyMode.Stunned, brain.Mode);

            brain.RestoreToStart();

            Assert.AreEqual(EnemyMode.Idle, brain.Mode);
            Assert.IsFalse(brain.WantsChase);
            Assert.IsFalse(brain.WantsReturn);
            Assert.IsFalse(brain.HeavySwing);
            Assert.AreEqual(CombatPhase.Idle, combat.Phase);
            Assert.AreEqual(CombatKind.None, combat.Kind);
            Assert.IsFalse(combat.IsStunned);
            Assert.AreEqual(0f, combat.AttackCooldownRemaining, 0.0001d);
            Assert.IsFalse(combat.CanConnectHits);
            Assert.AreEqual(0f, combat.StunRemaining, 0.0001d);
        }

        [Test]
        public void Rest_ReturnsTheBrainToTheStartingMode_AndItCanDetectAgain()
        {
            EnemyBrain brain = HurtBrain(out CombatActor combat);
            brain.Tick(0.05f, new EnemySense(true, 5f));
            Assert.AreEqual(EnemyMode.Chase, brain.Mode);
            combat.ReceiveHit(combat.Health.Maximum + 5f);
            brain.Tick(0.05f, new EnemySense(true, 5f));
            Assert.AreEqual(EnemyMode.Dead, brain.Mode);

            brain.RestoreToStart();
            brain.Tick(0.05f, new EnemySense(false, 0f, true));
            Assert.AreEqual(EnemyMode.Idle, brain.Mode);
            Assert.IsFalse(brain.WantsChase);

            brain.Tick(0.05f, new EnemySense(true, 5f));
            Assert.AreEqual(EnemyMode.Chase, brain.Mode);
        }

        [Test]
        public void Rest_Again_LeavesTheEnemyFullAndIdle()
        {
            EnemyBrain brain = HurtBrain(out CombatActor combat);
            var roster = new EncounterRoster();
            roster.Register(new BrainMember(combat.Id, brain));
            var site = new RespawnSite();
            var player = new CombatActor(1, CombatTuning.CreateDefault());

            BonfireRest.Apply(site, 1, player, roster);
            combat.ReceiveHit(15f);
            brain.Tick(0.05f, new EnemySense(true, 5f));
            BonfireRest.Apply(site, 1, player, roster);

            Assert.AreEqual(EnemyMode.Idle, brain.Mode);
            Assert.AreEqual(combat.Health.Maximum, combat.Health.Current, 0.0001d);
            Assert.AreEqual(1, site.BonfireId);
            Assert.AreEqual(player.Health.Maximum, player.Health.Current, 0.0001d);
        }

        [Test]
        public void Rest_RestoresEveryRegisteredEnemy()
        {
            EnemyBrain first = HurtBrain(out CombatActor firstCombat);
            var secondCombat = new CombatActor(3, CombatTuning.CreateEnemy());
            var second = new EnemyBrain(secondCombat, EnemyTuning.CreateDefault());
            firstCombat.ReceiveHit(12f);
            secondCombat.ReceiveHit(secondCombat.Health.Maximum);
            second.Tick(0.05f, new EnemySense(true, 4f));
            var roster = new EncounterRoster();
            roster.Register(new BrainMember(firstCombat.Id, first));
            roster.Register(new BrainMember(secondCombat.Id, second));
            var outsider = new CombatActor(8, CombatTuning.CreateEnemy());
            outsider.ReceiveHit(9f);

            BonfireRest.Apply(new RespawnSite(), 1, new CombatActor(1, CombatTuning.CreateDefault()), roster);

            Assert.AreEqual(firstCombat.Health.Maximum, firstCombat.Health.Current, 0.0001d);
            Assert.AreEqual(secondCombat.Health.Maximum, secondCombat.Health.Current, 0.0001d);
            Assert.AreEqual(EnemyMode.Idle, first.Mode);
            Assert.AreEqual(EnemyMode.Idle, second.Mode);
            Assert.IsFalse(secondCombat.IsDead);
            Assert.Less(outsider.Health.Current, outsider.Health.Maximum);
        }

        [Test]
        public void Rest_WithNoEnemies_DoesNotThrow()
        {
            var roster = new EncounterRoster();
            var player = new CombatActor(1, CombatTuning.CreateDefault());
            player.ReceiveHit(25f);

            Assert.DoesNotThrow(() => BonfireRest.Apply(new RespawnSite(), 1, player, roster));

            Assert.AreEqual(0, roster.Count);
            Assert.AreEqual(player.Health.Maximum, player.Health.Current, 0.0001d);
        }

        [Test]
        public void Rest_SkipsAMissingEnemy()
        {
            EnemyBrain brain = HurtBrain(out CombatActor combat);
            combat.ReceiveHit(10f);
            var roster = new EncounterRoster();
            var gone = new CountingMember(4, false);
            roster.Register(gone);
            roster.Register(new BrainMember(combat.Id, brain));

            Assert.DoesNotThrow(() => roster.RestoreAll());

            Assert.AreEqual(0, gone.Calls);
            Assert.AreEqual(combat.Health.Maximum, combat.Health.Current, 0.0001d);
            Assert.AreEqual(EnemyMode.Idle, brain.Mode);
        }

        [Test]
        public void Register_SameIdTwice_RestoresThatEnemyOnce()
        {
            var roster = new EncounterRoster();
            var first = new CountingMember(2, true);
            var duplicate = new CountingMember(2, true);
            roster.Register(first);
            roster.Register(first);
            roster.Register(duplicate);

            roster.RestoreAll();

            Assert.AreEqual(1, roster.Count);
            Assert.AreEqual(1, first.Calls);
            Assert.AreEqual(0, duplicate.Calls);
        }

        [Test]
        public void RestoreAll_EnteredAgainFromAMember_DoesNotWalkTheListTwice()
        {
            var roster = new EncounterRoster();
            var reentering = new ReenteringMember(4);
            var second = new CountingMember(5, true);
            reentering.Roster = roster;
            roster.Register(reentering);
            roster.Register(second);

            roster.RestoreAll();

            Assert.AreEqual(1, reentering.Calls);
            Assert.AreEqual(1, second.Calls);
        }

        static EnemyBrain HurtBrain(out CombatActor combat)
        {
            combat = new CombatActor(2, CombatTuning.CreateEnemy());
            return new EnemyBrain(combat, EnemyTuning.CreateDefault());
        }

        sealed class BrainMember : IEncounterMember
        {
            readonly EnemyBrain _brain;

            public BrainMember(int id, EnemyBrain brain)
            {
                Id = id;
                _brain = brain;
            }

            public int Id { get; }

            public bool IsPresent
            {
                get { return true; }
            }

            public void RestoreAfterRest()
            {
                _brain.RestoreToStart();
            }
        }

        sealed class CountingMember : IEncounterMember
        {
            readonly bool _present;

            public CountingMember(int id, bool present)
            {
                Id = id;
                _present = present;
            }

            public int Id { get; }

            public int Calls { get; private set; }

            public bool IsPresent
            {
                get { return _present; }
            }

            public void RestoreAfterRest()
            {
                Calls += 1;
            }
        }

        sealed class ReenteringMember : IEncounterMember
        {
            public ReenteringMember(int id)
            {
                Id = id;
            }

            public int Id { get; }

            public int Calls { get; private set; }

            public EncounterRoster Roster { get; set; }

            public bool IsPresent
            {
                get { return true; }
            }

            public void RestoreAfterRest()
            {
                Calls += 1;
                if (Roster == null)
                {
                    throw new InvalidOperationException("Roster was not assigned.");
                }

                Roster.RestoreAll();
            }
        }
    }
}
