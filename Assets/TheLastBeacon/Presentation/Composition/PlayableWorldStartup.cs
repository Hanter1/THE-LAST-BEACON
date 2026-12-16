using UnityEngine;

namespace TheLastBeacon.Presentation.Composition
{
    /// <summary>
    /// Starts play when the open scene has no <see cref="GameBootstrap"/>.
    /// A scene that already has one is left alone.
    /// </summary>
    public static class PlayableWorldStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureBootstrap()
        {
            if (UnityEngine.Object.FindAnyObjectByType<GameBootstrap>() != null)
            {
                return;
            }

            var host = new GameObject("GameBootstrap");
            host.AddComponent<GameBootstrap>();
        }
    }
}
