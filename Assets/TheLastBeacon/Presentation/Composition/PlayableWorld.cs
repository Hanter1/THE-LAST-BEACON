using System;
using TheLastBeacon.Presentation.Player;
using UnityEngine;

namespace TheLastBeacon.Presentation.Composition
{
    /// <summary>
    /// Objects the composition root created because no scene asset exists yet.
    /// </summary>
    public sealed class PlayableWorld
    {
        public PlayableWorld(
            GameObject root,
            ThirdPersonPlayer player,
            GameObject createdCamera,
            GameObject createdLight)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            Root = root;
            Player = player;
            CreatedCamera = createdCamera;
            CreatedLight = createdLight;
        }

        public GameObject Root { get; }

        public ThirdPersonPlayer Player { get; }

        public GameObject CreatedCamera { get; }

        public GameObject CreatedLight { get; }

        public void DestroyCreatedObjects()
        {
            if (Root != null)
            {
                UnityEngine.Object.Destroy(Root);
            }

            if (CreatedCamera != null)
            {
                UnityEngine.Object.Destroy(CreatedCamera);
            }

            if (CreatedLight != null)
            {
                UnityEngine.Object.Destroy(CreatedLight);
            }
        }
    }
}
