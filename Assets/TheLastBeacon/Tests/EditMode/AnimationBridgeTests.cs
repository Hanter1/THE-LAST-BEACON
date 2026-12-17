using NUnit.Framework;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.EditModeTests
{
    public sealed class AnimationBridgeTests
    {
        [Test]
        public void IdleWalkAndRun_FollowTheSpeedThresholds()
        {
            var bridge = new AnimationStateBridge(AnimationConfiguration.CreatePlayer());
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            AnimationPose idle = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);
            AnimationPose walk = bridge.Advance(actor, 4.5f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);
            AnimationPose run = bridge.Advance(actor, 7.5f, -2f, true, DodgeDirection.Forward, true, false, 0.02f);

            Assert.AreEqual(LocomotionMode.Idle, idle.Locomotion);
            Assert.AreEqual(0, idle.AttackType);
            Assert.IsFalse(idle.IsLockedOn);
            Assert.AreEqual(LocomotionMode.Walk, walk.Locomotion);
            Assert.AreEqual(LocomotionMode.Run, run.Locomotion);
            Assert.IsTrue(run.IsLockedOn);
            Assert.AreEqual(7.5f, run.Speed, 0.0001d);
        }

        [Test]
        public void Airborne_UsesJumpThenFallThenLanding()
        {
            var bridge = new AnimationStateBridge(AnimationConfiguration.CreatePlayer());
            var actor = new CombatActor(1, CombatTuning.CreateDefault());

            bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);
            AnimationPose jump = bridge.Advance(actor, 0f, 6.5f, false, DodgeDirection.Forward, false, false, 0.02f);
            AnimationPose fall = bridge.Advance(actor, 0f, -8f, false, DodgeDirection.Forward, false, false, 0.02f);
            AnimationPose landing = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);

            Assert.AreEqual(LocomotionMode.Jump, jump.Locomotion);
            Assert.AreEqual(6.5f, jump.VerticalSpeed, 0.0001d);
            Assert.AreEqual(LocomotionMode.Fall, fall.Locomotion);
            Assert.IsTrue(landing.JustLanded);
            Assert.AreEqual(LocomotionMode.Landing, landing.Locomotion);
        }

        [Test]
        public void LightAttackAndStunAndDeath_ComeFromTheActor()
        {
            var bridge = new AnimationStateBridge(AnimationConfiguration.CreatePlayer());
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Tick(0.12f, new CombatIntent(true, false, false, false));

            AnimationPose attack = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Left, false, false, 0.02f);
            actor.ReceiveHit(10f);
            AnimationPose stunned = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Left, false, true, 0.02f);
            actor.Tick(0.5f, new CombatIntent(false, false, false, false));
            actor.ReceiveHit(1000f);
            AnimationPose dead = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Left, false, true, 0.02f);

            Assert.AreEqual(1, attack.AttackType);
            Assert.AreEqual(DodgeDirection.Left, attack.DodgeDirection);
            Assert.IsTrue(stunned.IsStunned);
            Assert.AreEqual(0, stunned.AttackType);
            Assert.IsTrue(stunned.HitPulse);
            Assert.IsTrue(dead.IsDead);
            Assert.IsFalse(dead.HitPulse);
            Assert.AreEqual(0, dead.AttackType);
        }

        [Test]
        public void BlockWithoutStartOrEndClips_GoesStraightToLoopAndClears()
        {
            var bridge = new AnimationStateBridge(AnimationConfiguration.CreatePlayer());
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Tick(0.1f, new CombatIntent(false, false, false, true));

            AnimationPose blocking = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);
            actor.Tick(0.4f, new CombatIntent(false, false, false, false));
            AnimationPose released = bridge.Advance(actor, 0f, -2f, true, DodgeDirection.Forward, false, false, 0.02f);

            Assert.AreEqual(BlockPhase.Loop, blocking.BlockPhase);
            Assert.IsTrue(blocking.IsBlocking);
            Assert.AreEqual(BlockPhase.None, released.BlockPhase);
            Assert.IsFalse(released.IsBlocking);
        }

        [Test]
        public void BlockStartAndEnd_HoldForTheConfiguredSeconds()
        {
            var configuration = new AnimationConfiguration(
                "model",
                "controller",
                0.2f,
                4.5f,
                7.5f,
                1f,
                0f,
                0.75f,
                0.1f,
                0.2f,
                new AnimationClipBinding[0],
                new WeaponGrip[0],
                new[] { "hand_r" });
            var bridge = new AnimationStateBridge(configuration);
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.Tick(0.1f, new CombatIntent(false, false, false, true));

            AnimationPose start = bridge.Advance(actor, 0f, 0f, true, DodgeDirection.Forward, false, false, 0.05f);
            AnimationPose loop = bridge.Advance(actor, 0f, 0f, true, DodgeDirection.Forward, false, false, 0.1f);
            actor.Tick(0.4f, new CombatIntent(false, false, false, false));
            AnimationPose end = bridge.Advance(actor, 0f, 0f, true, DodgeDirection.Forward, false, false, 0.05f);
            AnimationPose clear = bridge.Advance(actor, 0f, 0f, true, DodgeDirection.Forward, false, false, 0.2f);

            Assert.AreEqual(BlockPhase.Start, start.BlockPhase);
            Assert.AreEqual(BlockPhase.Loop, loop.BlockPhase);
            Assert.AreEqual(BlockPhase.End, end.BlockPhase);
            Assert.AreEqual(BlockPhase.None, clear.BlockPhase);
        }

        [Test]
        public void ConnectedClips_AreOnlyTheNamedQuaterniusTakes()
        {
            var allowed = new[]
            {
                "Idle_Loop",
                "Walk_Loop",
                "Sprint_Loop",
                "Jump_Start",
                "Jump_Loop",
                "Jump_Land",
                "Sword_Regular_A",
                "Sword_Attack",
                "Sword_Regular_C",
                "Sword_Block",
                "Roll",
                "Hit_Chest",
                "Death01"
            };
            AssertClips(AnimationConfiguration.CreatePlayer(), allowed);
            AssertClips(AnimationConfiguration.CreateEnemy(), allowed);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.Stunned).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.BlockStart).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.BlockEnd).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.DodgeBackward).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.DodgeLeft).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.DodgeRight).IsAssigned);
            Assert.IsFalse(AnimationConfiguration.CreateEnemy().Find(AnimationClipRole.Stunned).IsAssigned);
        }

        [Test]
        public void AttackWindows_FitInsideTheConnectedClips_AndDoNotMatchTheFullAction()
        {
            var player = AnimationConfiguration.CreatePlayer();
            var enemy = AnimationConfiguration.CreateEnemy();
            CombatTuning playerTuning = CombatTuning.CreateDefault();
            CombatTuning enemyTuning = CombatTuning.CreateEnemy();

            AttackTimingReport light = AttackTimingCheck.Compare(
                playerTuning.LightAttack,
                player.Find(AnimationClipRole.LightAttack));
            AttackTimingReport heavy = AttackTimingCheck.Compare(
                playerTuning.HeavyAttack,
                player.Find(AnimationClipRole.HeavyAttack));
            AttackTimingReport dodge = AttackTimingCheck.Compare(
                playerTuning.Dodge,
                player.Find(AnimationClipRole.DodgeForward));
            AttackTimingReport enemyLight = AttackTimingCheck.Compare(
                enemyTuning.LightAttack,
                enemy.Find(AnimationClipRole.LightAttack));
            AttackTimingReport enemyHeavy = AttackTimingCheck.Compare(
                enemyTuning.HeavyAttack,
                enemy.Find(AnimationClipRole.HeavyAttack));
            AttackTimingReport missing = AttackTimingCheck.Compare(
                playerTuning.Dodge,
                player.Find(AnimationClipRole.DodgeBackward));

            Assert.IsTrue(light.CoversActiveWindow);
            Assert.AreEqual(0.12f / 0.433f, light.OpenNormalized, 0.0001d);
            Assert.AreEqual(0.30f / 0.433f, light.CloseNormalized, 0.0001d);
            Assert.AreNotEqual(light.ProfileTotal, light.ClipLength);
            Assert.IsTrue(heavy.CoversActiveWindow);
            Assert.AreEqual(0.35f / 1.533f, heavy.OpenNormalized, 0.0001d);
            Assert.AreEqual(0.57f / 1.533f, heavy.CloseNormalized, 0.0001d);
            Assert.IsTrue(dodge.CoversActiveWindow);
            Assert.AreEqual("Roll", player.Find(AnimationClipRole.DodgeForward).ClipName);
            Assert.IsTrue(enemyLight.CoversActiveWindow);
            Assert.IsTrue(enemyHeavy.CoversActiveWindow);
            Assert.IsFalse(missing.ClipAssigned);
            Assert.IsFalse(missing.CoversActiveWindow);
            Assert.AreEqual(2, player.Weapons.Count);
            Assert.AreEqual("practice", player.Weapons[0].Id);
            Assert.AreEqual("practice-long", player.FindWeapon("practice-long").Id);
        }

        static void AssertClips(AnimationConfiguration configuration, string[] allowed)
        {
            for (int i = 0; i < configuration.Clips.Count; i++)
            {
                AnimationClipBinding binding = configuration.Clips[i];
                if (!binding.IsAssigned)
                {
                    continue;
                }

                bool found = false;
                for (int n = 0; n < allowed.Length; n++)
                {
                    if (allowed[n] == binding.ClipName)
                    {
                        found = true;
                        break;
                    }
                }

                Assert.IsTrue(found, binding.ClipName);
            }
        }
    }
}
