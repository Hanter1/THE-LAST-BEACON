using System.Collections;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Composition;
using TheLastBeacon.Presentation.Enemy;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TheLastBeacon.PlayModeTests
{
    /// <summary>
    /// Drives a composed player with a lethal hit and the real checkpoint.
    /// It does not walk the shore by hand.
    /// </summary>
    public sealed class PlayerDeathPlayModeTests
    {
        [UnityTest]
        public IEnumerator CombatDeath_ReturnsToSpawnThenBonfire()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            GameObject entranceObject = null;
            GameObject bonfireObject = null;
            yield return null;
            yield return null;

            ThirdPersonPlayer player = bootstrap.World.Player;
            Transform entrance;
            Transform bonfire;
            if (player.GetComponent<PlayerDeathReturn>() == null)
            {
                entranceObject = new GameObject("DeathTestSpawn");
                entranceObject.transform.position = new Vector3(2f, 0.05f, 1f);
                entranceObject.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
                bonfireObject = new GameObject("DeathTestBonfire");
                bonfireObject.transform.position = new Vector3(-4f, 0.05f, 5f);
                bonfireObject.transform.rotation = Quaternion.Euler(0f, 80f, 0f);
                bonfireObject.AddComponent<BonfireMarker>();
                entrance = entranceObject.transform;
                bonfire = bonfireObject.transform;
                player.EnsureDeathWatch(entrance);
            }
            else
            {
                entrance = GameObject.Find("PlayerSpawn").transform;
                bonfire = BonfireMarker.Find(BonfireMarker.ShoreId).transform;
            }

            TestEnemy enemyView = bootstrap.World.Root.GetComponentInChildren<TestEnemy>();
            CombatActor enemy = enemyView.GetComponentInChildren<Hurtbox>().Actor;
            enemy.ReceiveHit(12f);
            float enemyHealth = enemy.Health.Current;
            Assert.Less(enemyHealth, enemy.Health.Maximum);

            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left, true));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            Assert.Less(player.Combat.Stamina.Current, player.Combat.Stamina.Maximum);

            TargetLockOnController lockOn = player.GetComponent<TargetLockOnController>();
            ThirdPersonCameraRig camera = player.GetComponentInChildren<ThirdPersonCameraRig>();
            Transform enemyBody = enemyView.transform;
            Vector3 beside = enemyBody.position + new Vector3(4f, 0f, 0f);
            Place(player, beside);
            Vector3 aim = enemyBody.position - player.transform.position;
            aim.y = 0f;
            camera.SetYaw(Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg);
            bool locked = false;
            for (int frame = 0; frame < 20 && !locked; frame++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Middle, true));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                locked = lockOn.IsLocked;
            }

            Assert.IsTrue(locked, "Lock-on did not acquire the guard.");
            float diedAt = Time.time;
            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            yield return null;

            Assert.IsTrue(player.Combat.IsDead);
            Assert.IsFalse(lockOn.IsLocked);
            Assert.AreEqual(CombatPhase.Idle, player.Combat.Phase);
            Assert.AreEqual(CombatKind.None, player.Combat.Kind);
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
            Vector3 held = player.transform.position;
            for (int frame = 0; frame < 6; frame++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return null;
            }

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Assert.Less(Vector3.Distance(player.transform.position, held), 0.08f);
            Animator animator = player.GetComponentInChildren<Animator>();
            float animStart = Time.time;
            bool sawDeath = false;
            while (Time.time - animStart < 0.6f)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName("Death"))
                {
                    sawDeath = true;
                    break;
                }

                yield return null;
            }

            Assert.IsTrue(sawDeath, "Death clip did not start.");
            Assert.IsTrue(player.Combat.IsDead);

            while (player.Combat.IsDead && Time.time - diedAt < 6.5f)
            {
                yield return null;
            }

            float elapsed = Time.time - diedAt;
            Assert.IsFalse(player.Combat.IsDead, "still dead after the clip");
            Assert.GreaterOrEqual(elapsed, PlayerDeathReturn.RespawnDelay - 0.1f);
            AssertNear(player, entrance);
            Assert.Greater(Vector3.Distance(player.transform.position, bonfire.position), 2f);
            AssertFull(player);
            Assert.AreEqual(CombatPhase.Idle, player.Combat.Phase);
            Assert.IsFalse(lockOn.IsLocked, "lock-on stayed on after death");
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
            AssertYaw(player, camera, entrance);
            Assert.AreEqual(enemyHealth, enemy.Health.Current, 0.01f);
            Assert.AreEqual(1, player.RecoveryCount);
            yield return null;
            Assert.IsFalse(
                player.RecoveryInProgress,
                "recovery still " + player.ActiveRecovery);

            player.RestAtBonfire(BonfireMarker.ShoreId);
            Assert.AreEqual(enemy.Health.Maximum, enemy.Health.Current, 0.01f);
            Place(player, bonfire.position + new Vector3(5f, 0f, 1f));
            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            diedAt = Time.time;
            while (player.Combat.IsDead && Time.time - diedAt < 6.5f)
            {
                yield return null;
            }

            Assert.IsFalse(player.Combat.IsDead);
            Assert.GreaterOrEqual(Time.time - diedAt, PlayerDeathReturn.RespawnDelay - 0.1f);
            AssertNear(player, bonfire);
            Assert.Greater(Vector3.Distance(player.transform.position, entrance.position), 2f);
            AssertFull(player);
            Assert.AreEqual(CombatPhase.Idle, player.Combat.Phase);
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
            AssertYaw(player, camera, bonfire);
            Assert.AreEqual(2, player.RecoveryCount);
            Assert.AreEqual(enemy.Health.Maximum, enemy.Health.Current, 0.01f);

            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            if (entranceObject != null)
            {
                Object.Destroy(entranceObject);
            }

            if (bonfireObject != null)
            {
                Object.Destroy(bonfireObject);
            }

            ArenaPlayModeHost.Destroy(bootstrap);
        }

        [UnityTest]
        public IEnumerator FallAndDeath_RecoverOnce_AndFallStillWorks()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            yield return null;
            yield return null;

            ThirdPersonPlayer player = bootstrap.World.Player;
            GameObject entranceObject = null;
            Transform entrance;
            if (player.GetComponent<PlayerDeathReturn>() == null)
            {
                entranceObject = new GameObject("DeathTestSpawn");
                entranceObject.transform.position = new Vector3(2f, 0.05f, 1f);
                entranceObject.transform.rotation = Quaternion.Euler(0f, 15f, 0f);
                entrance = entranceObject.transform;
                player.EnsureDeathWatch(entrance);
            }
            else
            {
                entrance = GameObject.Find("PlayerSpawn").transform;
            }

            var zoneObject = new GameObject("DeathFallOverlap");
            BoxCollider box = zoneObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 3f, 3f);
            zoneObject.transform.position = entrance.position + new Vector3(8f, 0f, 0f);
            zoneObject.AddComponent<FallZone>().Watch(player, new RespawnSite(), entrance);
            Place(player, zoneObject.transform.position);
            int before = player.RecoveryCount;
            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            float started = Time.time;
            while (player.Combat.IsDead && Time.time - started < 1.2f)
            {
                yield return null;
            }

            Assert.IsFalse(player.Combat.IsDead);
            Assert.Less(Time.time - started, 0.75f);
            Assert.AreEqual(before + 1, player.RecoveryCount);
            AssertNear(player, entrance);
            AssertFull(player);
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
            yield return null;
            Assert.AreEqual(before + 1, player.RecoveryCount);
            Assert.IsFalse(player.RecoveryInProgress);
            Object.Destroy(zoneObject);
            yield return null;

            player.ReleaseFall();
            player.ReleaseDeath();
            Vector3 deathPoint = entrance.position + new Vector3(1.5f, 0f, 0f);
            Vector3 fallPoint = entrance.position + new Vector3(-1.5f, 0f, 2f);
            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            Assert.IsTrue(player.RecoverFromDeath(deathPoint, 25f));
            Assert.IsFalse(player.RecoverFromFall(fallPoint, 70f));
            Assert.AreEqual(before + 2, player.RecoveryCount);
            Assert.AreEqual(RecoveryCause.CombatDeath, player.ActiveRecovery);
            AssertNearPoint(player, deathPoint);
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
            AssertFull(player);
            player.ReleaseDeath();
            Assert.IsFalse(player.RecoveryInProgress);

            Assert.IsTrue(player.RecoverFromFall(fallPoint, 50f));
            Assert.IsFalse(player.RecoverFromFall(entrance.position, 0f));
            Assert.AreEqual(before + 3, player.RecoveryCount);
            Assert.AreEqual(RecoveryCause.Fall, player.ActiveRecovery);
            AssertNearPoint(player, fallPoint);
            player.ReleaseFall();
            Assert.IsTrue(player.RecoverFromFall(entrance.position, entrance.eulerAngles.y));
            player.ReleaseFall();
            Assert.IsFalse(player.RecoveryInProgress);

            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            Assert.IsTrue(player.RecoverFromDeath(deathPoint, 25f));
            player.ReleaseDeath();
            player.Combat.ReceiveHit(player.Combat.Health.Maximum + 10f);
            Assert.IsTrue(player.RecoverFromDeath(fallPoint, 5f));
            player.ReleaseDeath();
            Assert.AreEqual(before + 6, player.RecoveryCount);
            Assert.IsFalse(player.Combat.IsDead);

            if (entranceObject != null)
            {
                Object.Destroy(entranceObject);
            }

            ArenaPlayModeHost.Destroy(bootstrap);
        }

        static void Place(ThirdPersonPlayer player, Vector3 position)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
        }

        static void AssertNear(ThirdPersonPlayer player, Transform point)
        {
            Assert.Less(Vector3.Distance(player.transform.position, point.position), 0.4f);
        }

        static void AssertNearPoint(ThirdPersonPlayer player, Vector3 point)
        {
            Assert.Less(Vector3.Distance(player.transform.position, point), 0.4f);
        }

        static void AssertFull(ThirdPersonPlayer player)
        {
            Assert.AreEqual(player.Combat.Health.Maximum, player.Combat.Health.Current, 0.01f);
            Assert.AreEqual(player.Combat.Stamina.Maximum, player.Combat.Stamina.Current, 0.01f);
            Assert.IsFalse(player.Combat.IsDead);
            Assert.IsFalse(player.Combat.IsStunned);
        }

        static void AssertYaw(ThirdPersonPlayer player, ThirdPersonCameraRig camera, Transform point)
        {
            float yaw = point.eulerAngles.y;
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, yaw)), 2f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(camera.YawDegrees, yaw)), 2f);
        }
    }
}
