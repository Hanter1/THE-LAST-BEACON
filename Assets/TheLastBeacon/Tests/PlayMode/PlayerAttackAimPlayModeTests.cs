using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Composition;
using TheLastBeacon.Presentation.Enemy;
using TheLastBeacon.Presentation.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TheLastBeacon.PlayModeTests
{
    /// <summary>
    /// Faces the composed player with the camera and stick, then swings.
    /// It does not play the shore by hand.
    /// </summary>
    public sealed class PlayerAttackAimPlayModeTests
    {
        const float LightDamage = 15f;
        const float HeavyDamage = 35f;

        [UnityTest]
        public IEnumerator Swing_FollowsTheBody_AndLockDoesNotSnapOrSeek()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            GameObject wall = null;
            yield return null;
            yield return null;

            ThirdPersonPlayer player = bootstrap.World.Player;
            TestEnemy enemyView = bootstrap.World.Root.GetComponentInChildren<TestEnemy>();
            List<GameObject> hidden = HideOtherFighters(player, enemyView);
            CombatActor enemy = enemyView.GetComponentInChildren<Hurtbox>().Actor;
            NavMeshAgent agent = enemyView.GetComponent<NavMeshAgent>();
            agent.speed = 0f;
            ThirdPersonCameraRig camera = player.GetComponentInChildren<ThirdPersonCameraRig>();
            TargetLockOnController lockOn = player.GetComponent<TargetLockOnController>();

            float clearYaw = camera.YawDegrees;
            yield return TurnTo(player, camera, keyboard, clearYaw);
            Place(enemyView.transform, player.transform.position + (player.transform.forward * 1.35f));
            float before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Left, before, enemy, LightDamage, "light-front");
            Assert.AreEqual(before - LightDamage, enemy.Health.Current, 0.01f, "light-front");
            yield return WaitIdle(player);

            enemyView.RestoreAfterRest();
            yield return null;
            Assert.AreEqual(enemy.Health.Maximum, enemy.Health.Current, 0.01f);
            Place(enemyView.transform, player.transform.position + (player.transform.forward * 1.35f));
            before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Right, before, enemy, HeavyDamage, "heavy-front");
            Assert.AreEqual(before - HeavyDamage, enemy.Health.Current, 0.01f, "heavy-front");
            yield return WaitIdle(player);

            enemyView.RestoreAfterRest();
            yield return null;
            Vector3 forward = Flat(player.transform.forward);
            Place(enemyView.transform, player.transform.position - (forward * 1.4f));
            before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Left, before, enemy, 0f, "behind");
            Assert.AreEqual(before, enemy.Health.Current, 0.01f);
            yield return WaitIdle(player);

            Place(enemyView.transform, player.transform.position + (player.transform.right * 2.4f));
            before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Left, before, enemy, 0f, "side");
            Assert.AreEqual(before, enemy.Health.Current, 0.01f);
            yield return WaitIdle(player);

            Place(enemyView.transform, player.transform.position + (forward * 3.2f));
            yield return Press(mouse, MouseButton.Middle);
            Assert.IsTrue(lockOn.IsLocked, "Lock-on did not acquire the guard in front.");
            float lockedYaw = player.transform.eulerAngles.y;
            yield return null;
            float frameTurn = Mathf.Abs(Mathf.DeltaAngle(lockedYaw, player.transform.eulerAngles.y));
            Assert.Less(frameTurn, (camera.LockMaxYawDegreesPerSecond * Time.deltaTime) + 2f);

            enemyView.RestoreAfterRest();
            yield return null;
            Place(enemyView.transform, player.transform.position + (Flat(player.transform.forward) * 1.35f));
            before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Left, before, enemy, LightDamage, "lock-front");
            Assert.AreEqual(before - LightDamage, enemy.Health.Current, 0.01f);
            Assert.IsTrue(lockOn.IsLocked);
            yield return WaitIdle(player);

            yield return Press(mouse, MouseButton.Middle);
            Assert.IsFalse(lockOn.IsLocked);
            float away = camera.YawDegrees + 180f;
            yield return TurnTo(player, camera, keyboard, away);
            Place(enemyView.transform, player.transform.position - (Flat(player.transform.forward) * 1.4f));
            before = enemy.Health.Current;
            yield return Swing(mouse, MouseButton.Left, before, enemy, 0f, "unlocked-behind");
            Assert.AreEqual(before, enemy.Health.Current, 0.01f);
            yield return WaitIdle(player);

            yield return TurnTo(player, camera, keyboard, clearYaw);
            Place(enemyView.transform, player.transform.position + (Flat(player.transform.forward) * 3.2f));
            yield return Press(mouse, MouseButton.Middle);
            Assert.IsTrue(lockOn.IsLocked, "Lock did not acquire the guard on the clear heading.");
            enemy.ReceiveHit(enemy.Health.Maximum);
            yield return null;
            yield return null;
            Assert.IsFalse(lockOn.IsLocked, "Lock stayed on a dead guard.");
            float afterDeath = player.transform.eulerAngles.y;
            yield return Hold(keyboard, 0.25f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(afterDeath, player.transform.eulerAngles.y)), 8f);

            enemyView.RestoreAfterRest();
            yield return null;
            Place(enemyView.transform, player.transform.position + (Flat(player.transform.forward) * 3.2f));
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = player.transform.position + (Flat(player.transform.forward) * 1.6f) + (Vector3.up * 1f);
            wall.transform.localScale = new Vector3(2.4f, 2.4f, 0.6f);
            float blockedYaw = player.transform.eulerAngles.y;
            yield return Press(mouse, MouseButton.Middle);
            Assert.IsFalse(lockOn.IsLocked, "Lock acquired through a wall.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(blockedYaw, player.transform.eulerAngles.y)), 8f);

            float blockStart = Time.time;
            while (Time.time - blockStart < 0.25f)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
            }

            Assert.AreEqual(CombatKind.Block, player.Combat.Kind);
            float health = player.Combat.Health.Current;
            player.Combat.ReceiveHit(12f);
            Assert.AreEqual(health - 3f, player.Combat.Health.Current, 0.01f);
            yield return Hold(keyboard, 0.45f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftAlt));
            yield return null;
            yield return null;
            Assert.AreEqual(CombatKind.Dodge, player.Combat.Kind);

            Object.Destroy(wall);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            RestoreHidden(hidden);
            ArenaPlayModeHost.Destroy(bootstrap);
        }

        static List<GameObject> HideOtherFighters(ThirdPersonPlayer player, TestEnemy enemy)
        {
            var hidden = new List<GameObject>();
            ThirdPersonPlayer[] players = Object.FindObjectsByType<ThirdPersonPlayer>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != player)
                {
                    players[i].gameObject.SetActive(false);
                    hidden.Add(players[i].gameObject);
                }
            }

            TestEnemy[] enemies = Object.FindObjectsByType<TestEnemy>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != enemy)
                {
                    enemies[i].gameObject.SetActive(false);
                    hidden.Add(enemies[i].gameObject);
                }
            }

            return hidden;
        }

        static void RestoreHidden(List<GameObject> hidden)
        {
            for (int i = 0; i < hidden.Count; i++)
            {
                if (hidden[i] != null)
                {
                    hidden[i].SetActive(true);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator RestoreSceneFighters()
        {
            ThirdPersonPlayer[] players = Object.FindObjectsByType<ThirdPersonPlayer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null)
                {
                    players[i].gameObject.SetActive(true);
                }
            }

            TestEnemy[] enemies = Object.FindObjectsByType<TestEnemy>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null)
                {
                    enemies[i].gameObject.SetActive(true);
                }
            }

            yield return null;
        }

        static IEnumerator TurnTo(
            ThirdPersonPlayer player,
            ThirdPersonCameraRig camera,
            Keyboard keyboard,
            float yaw)
        {
            camera.SetYaw(yaw);
            float start = Time.time;
            while (Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, yaw)) > 8f && Time.time - start < 1.2f)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return null;
            }

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, yaw)), 12f);
        }

        static IEnumerator Swing(
            Mouse mouse,
            MouseButton button,
            float healthBefore,
            CombatActor enemy,
            float expectedLoss,
            string label)
        {
            yield return Press(mouse, button);
            float started = Time.time;
            while (Time.time - started < 0.06f)
            {
                yield return null;
            }

            Assert.AreEqual(healthBefore, enemy.Health.Current, 0.01f, label + " startup");
            float limit = expectedLoss <= 0f ? 1.2f : 1.6f;
            while (Time.time - started < limit)
            {
                if (expectedLoss > 0f
                    && Mathf.Abs((healthBefore - enemy.Health.Current) - expectedLoss) <= 0.05f)
                {
                    break;
                }

                yield return null;
            }
        }

        static IEnumerator WaitIdle(ThirdPersonPlayer player)
        {
            float start = Time.time;
            while (player.Combat.Phase != CombatPhase.Idle && Time.time - start < 2f)
            {
                yield return null;
            }

            float cooldown = Time.time;
            while (Time.time - cooldown < 0.25f)
            {
                yield return null;
            }
        }

        static IEnumerator Press(Mouse mouse, MouseButton button)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(button, true));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }

        static IEnumerator Hold(Keyboard keyboard, float seconds, params Key[] keys)
        {
            float start = Time.time;
            while (Time.time - start < seconds)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
            }

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static void Place(Transform body, Vector3 position)
        {
            NavMeshAgent agent = body.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }

            body.position = position;
            if (agent != null)
            {
                agent.enabled = true;
                agent.speed = 0f;
                agent.updatePosition = false;
                agent.Warp(position);
                agent.velocity = Vector3.zero;
            }
        }

        static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return direction.normalized;
        }
    }
}
