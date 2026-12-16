using TheLastBeacon.Presentation.Composition;
using UnityEngine;

namespace TheLastBeacon.PlayModeTests
{
    static class ArenaPlayModeHost
    {
        public static GameBootstrap Create()
        {
            var host = new GameObject("PlayModeBootstrap");
            return host.AddComponent<GameBootstrap>();
        }

        public static void Destroy(GameBootstrap bootstrap)
        {
            if (bootstrap != null)
            {
                UnityEngine.Object.Destroy(bootstrap.gameObject);
            }
        }
    }
}
