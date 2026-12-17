using System;
using System.Collections;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Animation;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Composition;
using TheLastBeacon.Presentation.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TheLastBeacon.PlayModeTests
{
    /// <summary>
    /// Drives the composed player with scripted keys and reads the animator.
    /// It does not walk the level by hand.
    /// </summary>
    public sealed class PlayerAnimationPlayModeTests
    {
        [UnityTest]
        public IEnumerator Actions_PlayTheMatchingClips_AndReturnToLocomotion()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            yield return null;

            ThirdPersonPlayer player = bootstrap.World.Player;
            Animator animator = player.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator);
            Assert.IsFalse(animator.applyRootMotion);
            Assert.AreEqual("BeaconPlayerAnimator", animator.runtimeAnimatorController.name);
            Assert.AreEqual(1, player.GetComponentsInChildren<Animator>().Length);
            Assert.AreEqual(1, player.GetComponentsInChildren<WeaponSocket>().Length);
            Assert.AreEqual(1, player.GetComponents<CharacterVisualMount>().Length);

            yield return Hold(keyboard, 0.15f);
            AssertState(animator, "Locomotion");

            Vector3 walkStart = player.transform.position;
            yield return Hold(keyboard, 0.55f, Key.W);
            float walked = Vector3.Distance(
                new Vector3(walkStart.x, 0f, walkStart.z),
                new Vector3(player.transform.position.x, 0f, player.transform.position.z));
            Assert.Greater(
                animator.GetFloat("Speed"),
                3f,
                "speed=" + animator.GetFloat("Speed")
                + " elapsed=" + _elapsed.ToString("F3")
                + " frames=" + _frames
                + " maxDt=" + _maxDelta.ToString("F4")
                + " moved=" + walked.ToString("F3"));
            AssertState(animator, "Locomotion");

            yield return Hold(keyboard, 0.45f, Key.W, Key.LeftShift);
            Assert.Greater(animator.GetFloat("Speed"), 6f);
            AssertState(animator, "Locomotion");

            yield return Hold(keyboard, 0.7f);
            Assert.Less(animator.GetFloat("Speed"), 0.5f);
            AssertState(animator, "Locomotion");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            bool saw = false;
            yield return Seen(animator, 500, value => saw = value, "Jump", "Fall");
            Assert.IsTrue(saw, "Jump or Fall");
            yield return Seen(animator, 2000, value => saw = value, "Landing", "Locomotion");
            Assert.IsTrue(saw, "Landing or Locomotion");
            yield return Seen(animator, 2500, value => saw = value, "Locomotion");
            Assert.IsTrue(saw, "Locomotion after landing");

            yield return Click(mouse, MouseButton.Left);
            yield return Seen(animator, 300, value => saw = value, "LightAttack");
            Assert.IsTrue(saw, "LightAttack");
            WeaponSocket socket = player.GetComponentInChildren<WeaponSocket>();
            Assert.AreEqual("hand_r", socket.transform.parent.name);
            yield return Seen(animator, 1200, value => saw = value, "Locomotion");
            Assert.IsTrue(saw, "Locomotion after light attack");

            yield return Hold(keyboard, 0.25f);
            yield return Pulse(mouse, MouseButton.Right, 0.45f);
            yield return Seen(animator, 800, value => saw = value, "HeavyAttack");
            CombatActor heavyActor = player.GetComponent<Hurtbox>().Actor;
            Assert.IsTrue(
                saw,
                "HeavyAttack kind=" + heavyActor.Kind
                + " phase=" + heavyActor.Phase
                + " stamina=" + heavyActor.Stamina.Current.ToString("F1")
                + " cooldown=" + heavyActor.AttackCooldownRemaining.ToString("F2")
                + " attack=" + animator.GetInteger("AttackType")
                + " state=" + Describe(animator));
            yield return Seen(animator, 2000, value => saw = value, "Locomotion");
            Assert.IsTrue(saw, "Locomotion after heavy attack");

            yield return Hold(keyboard, 0.25f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftAlt));
            yield return null;
            yield return Seen(animator, 300, value => saw = value, "DodgeForward");
            Assert.IsTrue(saw, "DodgeForward");
            yield return Seen(animator, 1200, value => saw = value, "Locomotion");
            Assert.IsTrue(saw, "Locomotion after dodge");

            yield return Hold(keyboard, 0.35f, Key.Q);
            AssertState(animator, "Block");
            yield return Hold(keyboard, 0.4f);
            AssertState(animator, "Locomotion");

            CombatActor actor = player.GetComponent<Hurtbox>().Actor;
            actor.ReceiveHit(10f);
            yield return null;
            yield return Seen(animator, 200, value => saw = value, "Stunned");
            Assert.IsTrue(saw, "Stunned");
            yield return Seen(animator, 800, value => saw = value, "Locomotion");
            Assert.IsTrue(saw, "Locomotion after stun");
            Assert.IsFalse(animator.GetBool("IsStunned"));

            actor.ReceiveHit(1000f);
            yield return null;
            yield return Seen(animator, 200, value => saw = value, "Death");
            Assert.IsTrue(saw, "Death");
            yield return Hold(keyboard, 0.2f, Key.W);
            AssertState(animator, "Death");

            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            ArenaPlayModeHost.Destroy(bootstrap);
            yield return null;

            bootstrap = ArenaPlayModeHost.Create();
            yield return null;
            player = bootstrap.World.Player;
            Assert.AreEqual(1, player.GetComponentsInChildren<Animator>().Length);
            Assert.AreEqual(1, player.GetComponentsInChildren<WeaponSocket>().Length);
            ArenaPlayModeHost.Destroy(bootstrap);
        }

        float _elapsed;
        int _frames;
        float _maxDelta;

        IEnumerator Hold(Keyboard keyboard, float seconds, params Key[] keys)
        {
            _elapsed = 0f;
            _frames = 0;
            _maxDelta = 0f;
            var state = new KeyboardState(keys);
            while (_elapsed < seconds && _frames < 4000)
            {
                _frames++;
                InputSystem.QueueStateEvent(keyboard, state);
                yield return null;
                _maxDelta = Mathf.Max(_maxDelta, Time.deltaTime);
                _elapsed += Time.deltaTime;
            }
        }

        static IEnumerator Click(Mouse mouse, MouseButton button)
        {
            var pressed = new MouseState { buttons = (ushort)(1 << (int)button) };
            InputSystem.QueueStateEvent(mouse, pressed);
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }

        static IEnumerator Pulse(Mouse mouse, MouseButton button, float seconds)
        {
            ushort bit = (ushort)(1 << (int)button);
            float elapsed = 0f;
            int frames = 0;
            bool down = false;
            while (elapsed < seconds && frames < 2000)
            {
                frames++;
                down = !down;
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = down ? bit : (ushort)0 });
                yield return null;
                elapsed += Time.deltaTime;
            }

            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }

        static IEnumerator Seen(Animator animator, int frames, Action<bool> report, params string[] names)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                if (IsAny(animator, names))
                {
                    report(true);
                    yield break;
                }

                yield return null;
            }

            report(false);
        }

        static void AssertState(Animator animator, string name)
        {
            Assert.IsTrue(
                animator.GetCurrentAnimatorStateInfo(0).IsName(name),
                "Expected " + name + ".");
        }

        static bool IsAny(Animator animator, string[] names)
        {
            return Matches(animator.GetCurrentAnimatorStateInfo(0), names);
        }

        static bool Matches(AnimatorStateInfo info, string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (info.IsName(names[i]))
                {
                    return true;
                }
            }

            return false;
        }

        static string Describe(Animator animator)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            string[] names =
            {
                "Locomotion", "LightAttack", "HeavyAttack", "DodgeForward", "Block",
                "Jump", "Fall", "Landing", "Stunned", "Death", "HitReaction"
            };
            for (int i = 0; i < names.Length; i++)
            {
                if (info.IsName(names[i]))
                {
                    return names[i];
                }
            }

            return "other";
        }
    }
}
