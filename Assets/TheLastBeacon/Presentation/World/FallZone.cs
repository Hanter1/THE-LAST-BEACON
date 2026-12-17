using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Volume under the playable shore. The feet are tested directly because a
    /// CharacterController does not send trigger messages without a Rigidbody.
    /// There is no wall on the cliff edge. Before a bonfire is lit the body
    /// returns to the level entrance. After that it returns to the lit marker.
    /// </summary>
    public sealed class FallZone : MonoBehaviour
    {
        [SerializeField]
        [FormerlySerializedAs("_respawn")]
        Transform _spawn;
        ThirdPersonPlayer _player;
        RespawnSite _site;

        public void Bind(Transform spawn)
        {
            _spawn = spawn;
        }

        public void Watch(ThirdPersonPlayer player, RespawnSite site, Transform spawn)
        {
            _player = player;
            _site = site;
            if (spawn != null)
            {
                _spawn = spawn;
            }
        }

        public static FallZone FindActive()
        {
            return UnityEngine.Object.FindAnyObjectByType<FallZone>();
        }

        void LateUpdate()
        {
            if (_player == null)
            {
                return;
            }

            Transform point = Resolve();
            if (point == null)
            {
                return;
            }

            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null || !box.isTrigger)
            {
                return;
            }

            if (box.bounds.Contains(_player.transform.position))
            {
                _player.RecoverFromFall(point.position, point.eulerAngles.y);
            }
            else
            {
                _player.ReleaseFall();
            }
        }

        Transform Resolve()
        {
            if (_site == null || _site.UsesPlayerSpawn)
            {
                return _spawn;
            }

            BonfireMarker marker = BonfireMarker.Find(_site.BonfireId);
            if (marker == null)
            {
                return _spawn;
            }

            return marker.transform;
        }

        void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            Gizmos.color = new Color(0.75f, 0.25f, 0.22f, 0.18f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
