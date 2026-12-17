using System;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// An authored level. When one is loaded, the composition root places the
    /// existing player, enemy, camera, and vitals here and bakes a NavMesh on
    /// <see cref="WalkableRoot"/> instead of building the prototype arena.
    /// A scene without this component is unchanged.
    /// </summary>
    public sealed class BlockoutPlaySpace : MonoBehaviour
    {
        [SerializeField] Transform _playerSpawn;
        [SerializeField] Transform _enemySpawn;
        [SerializeField] Transform _lookTarget;
        [SerializeField] GameObject _walkableRoot;
        [SerializeField] float _cameraPitchDegrees = -8f;

        public Transform PlayerSpawn
        {
            get { return _playerSpawn; }
        }

        public Transform EnemySpawn
        {
            get { return _enemySpawn; }
        }

        public Transform LookTarget
        {
            get { return _lookTarget; }
        }

        public GameObject WalkableRoot
        {
            get { return _walkableRoot; }
        }

        public float CameraPitchDegrees
        {
            get { return _cameraPitchDegrees; }
        }

        public float LookYawDegrees
        {
            get
            {
                if (_playerSpawn == null)
                {
                    return 0f;
                }

                if (_lookTarget == null)
                {
                    return _playerSpawn.eulerAngles.y;
                }

                Vector3 toTarget = _lookTarget.position - _playerSpawn.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude < 0.0001f)
                {
                    return _playerSpawn.eulerAngles.y;
                }

                return Quaternion.LookRotation(toTarget, Vector3.up).eulerAngles.y;
            }
        }

        public void Bind(
            Transform playerSpawn,
            Transform enemySpawn,
            Transform lookTarget,
            GameObject walkableRoot,
            float cameraPitchDegrees)
        {
            _playerSpawn = playerSpawn;
            _enemySpawn = enemySpawn;
            _lookTarget = lookTarget;
            _walkableRoot = walkableRoot;
            _cameraPitchDegrees = cameraPitchDegrees;
        }

        public void Validate()
        {
            if (_playerSpawn == null || _enemySpawn == null || _walkableRoot == null)
            {
                throw new InvalidOperationException(
                    "BlockoutPlaySpace needs a player spawn, an enemy spawn, and a walkable root.");
            }
        }

        public static BlockoutPlaySpace FindActive()
        {
            return UnityEngine.Object.FindAnyObjectByType<BlockoutPlaySpace>();
        }

        void OnDrawGizmos()
        {
            if (_playerSpawn != null)
            {
                Gizmos.color = new Color(0.45f, 0.72f, 0.95f);
                Gizmos.DrawWireSphere(_playerSpawn.position + (Vector3.up * 0.9f), 0.45f);
                Gizmos.DrawRay(_playerSpawn.position + (Vector3.up * 1.2f), _playerSpawn.forward * 2f);
            }

            if (_enemySpawn != null)
            {
                Gizmos.color = new Color(0.85f, 0.35f, 0.3f);
                Gizmos.DrawWireSphere(_enemySpawn.position + (Vector3.up * 0.9f), 0.45f);
            }
        }
    }
}
