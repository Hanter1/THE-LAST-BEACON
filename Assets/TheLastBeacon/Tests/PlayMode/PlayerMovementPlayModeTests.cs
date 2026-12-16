using System.Collections;
using NUnit.Framework;
using TheLastBeacon.Presentation.Composition;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TheLastBeacon.PlayModeTests
{
    /// <summary>
    /// Holds W on a keyboard device and expects the composed player to move on the ground plane.
    /// </summary>
    public sealed class PlayerMovementPlayModeTests
    {
        [UnityTest]
        public IEnumerator HoldingForward_MovesThePlayerOnTheGroundPlane()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;

            Vector3 start = bootstrap.World.Player.transform.position;
            for (int frame = 0; frame < 60; frame++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return null;
            }

            Vector3 delta = bootstrap.World.Player.transform.position - start;
            delta.y = 0f;
            Assert.Greater(delta.magnitude, 0.25f);

            InputSystem.RemoveDevice(keyboard);
            ArenaPlayModeHost.Destroy(bootstrap);
        }
    }
}
