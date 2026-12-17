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
    /// A Heavy Attack from Locomotion opens its hit window at the start of Active.
    /// The same swing does not hit in Startup or Recovery, and a second body in
    /// that swing is not required: one target is marked once.
    /// </summary>
    public sealed class HeavyAttackWindowPlayModeTests
    {
        const float HeavyDamage = 35f;
        const float LightDamage = 15f;
        const float HeavyCost = 28f;
        const float LightCost = 12f;

        GameBootstrap _bootstrap;
        Mouse _mouse;
        List<GameObject> _hidden = new List<GameObject>();

        [UnityTest]
        public IEnumerator HeavyWindow_HitsDuringActive_AndMissesOutsideReachOrFacing()
        {
            _bootstrap = ArenaPlayModeHost.Create();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            yield return null;

            ThirdPersonPlayer player = _bootstrap.World.Player;
            TestEnemy enemyView = _bootstrap.World.Root.GetComponentInChildren<TestEnemy>();
            _hidden = HideOtherFighters(player, enemyView);
            CombatActor enemy = enemyView.GetComponentInChildren<Hurtbox>().Actor;
            Animator animator = player.GetComponentInChildren<Animator>();
            yield return Until(player, animator, "Locomotion", 2f);

            yield return Swing(player, animator, enemyView, enemy, 1.5f, true, false, HeavyDamage, HeavyCost);
            yield return Swing(player, animator, enemyView, enemy, 2.0f, true, false, HeavyDamage, HeavyCost);
            yield return Swing(player, animator, enemyView, enemy, 2.4f, true, false, 0f, HeavyCost);
            yield return Swing(player, animator, enemyView, enemy, 1.5f, false, false, 0f, HeavyCost);
            yield return Swing(player, animator, enemyView, enemy, 1.5f, true, true, LightDamage, LightCost);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            for (int i = 0; i < _hidden.Count; i++)
            {
                if (_hidden[i] != null)
                {
                    _hidden[i].SetActive(true);
                }
            }

            ArenaPlayModeHost.Destroy(_bootstrap);
            _bootstrap = null;
            yield return null;
        }

        IEnumerator Swing(
            ThirdPersonPlayer player,
            Animator animator,
            TestEnemy enemyView,
            CombatActor enemy,
            float distance,
            bool facing,
            bool light,
            float expectedLoss,
            float expectedCost)
        {
            string label = (light ? "light " : "heavy ") + (facing ? "front " : "back ") + distance.ToString("0.0");
            enemyView.enabled = true;
            enemyView.RestoreAfterRest();
            Place(enemyView.transform, player.transform.position + (Flat(player.transform.forward) * (facing ? distance : -distance)));
            enemyView.enabled = false;
            NavMeshAgent agent = enemyView.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }

            yield return UntilStamina(player, expectedCost + 4f);
            float cooldown = Time.time;
            while (player.Combat.AttackCooldownRemaining > 0f && Time.time - cooldown < 2f)
            {
                yield return null;
            }

            float health = enemy.Health.Current;
            float stamina = player.Combat.Stamina.Current;
            bool sawStartup = false;
            bool sawActive = false;
            bool sawWindow = false;
            bool damagedInStartup = false;
            float damageNorm = -1f;
            float firstActiveNorm = -1f;
            float staminaAtStart = stamina;
            string clipState = light ? "LightAttack" : "HeavyAttack";

            yield return Press(_mouse, light ? MouseButton.Left : MouseButton.Right);

            float limit = Time.time + 2.4f;
            while (Time.time < limit)
            {
                float lost = health - enemy.Health.Current;
                CombatPhase phase = player.Combat.Phase;
                if (!sawStartup && phase == CombatPhase.Startup)
                {
                    sawStartup = true;
                    staminaAtStart = player.Combat.Stamina.Current;
                }

                if (phase == CombatPhase.Startup && lost > 0.5f)
                {
                    damagedInStartup = true;
                }

                if (phase == CombatPhase.Active)
                {
                    sawActive = true;
                    float normalized = Normalized(animator, clipState);
                    if (firstActiveNorm < 0f && normalized >= 0f)
                    {
                        firstActiveNorm = normalized;
                    }

                    if (normalized >= 0.30f && normalized < 0.53f)
                    {
                        sawWindow = true;
                    }

                    if (expectedLoss > 0f && lost > 0.5f && damageNorm < 0f)
                    {
                        damageNorm = normalized;
                    }
                }

                if (sawStartup && player.Combat.Kind == CombatKind.None)
                {
                    break;
                }

                yield return null;
            }

            float finalLoss = health - enemy.Health.Current;
            Assert.IsTrue(sawStartup, label + " did not enter Startup.");
            Assert.IsTrue(sawActive, label + " did not enter Active.");
            Assert.IsFalse(damagedInStartup, label + " dealt damage during Startup.");
            Assert.AreEqual(expectedLoss, finalLoss, 0.05f, label);
            Assert.AreEqual(stamina - expectedCost, staminaAtStart, 2f, label + " stamina");
            Assert.IsTrue(sawWindow, label + " never crossed the authored Active window.");
            if (!light && expectedLoss > 0f)
            {
                Assert.Greater(firstActiveNorm, 0.25f, label + " Active started late.");
                Assert.Less(firstActiveNorm, 0.40f, label + " Active started after the window open.");
                Assert.Greater(damageNorm, 0.30f, label + " hit before the window.");
                Assert.Less(damageNorm, 0.45f, label + " hit at the misread speed*time point.");
            }

            yield return Until(player, animator, "Locomotion", 1.2f);
            Assert.AreEqual(health - expectedLoss, enemy.Health.Current, 0.05f, label + " after locomotion");
        }

        static IEnumerator UntilStamina(ThirdPersonPlayer player, float minimum)
        {
            float start = Time.time;
            while (player.Combat.Stamina.Current < minimum && Time.time - start < 4f)
            {
                yield return null;
            }

            Assert.GreaterOrEqual(player.Combat.Stamina.Current, minimum);
        }

        static IEnumerator Until(ThirdPersonPlayer player, Animator animator, string state, float seconds)
        {
            float start = Time.time;
            while (Time.time - start < seconds)
            {
                if (player.Combat.Kind == CombatKind.None
                    && !animator.IsInTransition(0)
                    && animator.GetCurrentAnimatorStateInfo(0).IsName(state))
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("Animator did not reach " + state + ".");
        }

        static float Normalized(Animator animator, string state)
        {
            if (animator.IsInTransition(0))
            {
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
                if (next.IsName(state))
                {
                    return next.normalizedTime;
                }
            }

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            return current.IsName(state) ? current.normalizedTime : -1f;
        }

        static IEnumerator Press(Mouse mouse, MouseButton button)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(button, true));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }

        static void Place(Transform body, Vector3 position)
        {
            NavMeshAgent agent = body.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                agent.Warp(position);
            }

            body.position = position;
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
    }
}
