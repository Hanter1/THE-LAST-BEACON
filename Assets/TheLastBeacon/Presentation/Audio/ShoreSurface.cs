using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    /// <summary>
    /// Points the scene at its surface map. A scene without one steps on earth everywhere.
    /// </summary>
    public sealed class ShoreSurface : MonoBehaviour
    {
        [SerializeField] ShoreSurfaceMap _map;

        public ShoreSurfaceMap Map
        {
            get { return _map; }
        }
    }
}
