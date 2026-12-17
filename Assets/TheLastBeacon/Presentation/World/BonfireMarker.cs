using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// One checkpoint. The transform is the standing point outside the ring,
    /// facing the fire. It does not read input or draw the prompt.
    /// </summary>
    public sealed class BonfireMarker : MonoBehaviour
    {
        public const int ShoreId = 1;

        [SerializeField] int _id = ShoreId;

        public int Id
        {
            get { return _id; }
        }

        public static BonfireMarker Find(int id)
        {
            BonfireMarker[] markers = FindObjectsByType<BonfireMarker>(FindObjectsSortMode.None);
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null && markers[i].Id == id)
                {
                    return markers[i];
                }
            }

            return null;
        }
    }
}
