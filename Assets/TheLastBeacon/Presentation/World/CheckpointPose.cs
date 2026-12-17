using TheLastBeacon.Domain.World;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// The standing point a fall and a combat death share. Id 0 is the level
    /// entrance. A lit bonfire replaces it. A missing marker falls back to the entrance.
    /// </summary>
    public static class CheckpointPose
    {
        public static Transform Resolve(RespawnSite site, Transform entrance)
        {
            if (site == null || site.UsesPlayerSpawn)
            {
                return entrance;
            }

            BonfireMarker marker = BonfireMarker.Find(site.BonfireId);
            if (marker == null)
            {
                return entrance;
            }

            return marker.transform;
        }
    }
}
