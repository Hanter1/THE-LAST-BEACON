using TheLastBeacon.Domain.Enemy;
using UnityEngine;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>Reflective armor cues for the Forgotten Shore encounter.</summary>
    public sealed class GuardReadability : MonoBehaviour
    {
        static readonly int CueId = Shader.PropertyToID("_GuardReadability");
        MaterialPropertyBlock _block;
        Renderer[] _armor;
        TestEnemy _guard;
        float _windup;

        public static void Attach(TestEnemy guard)
        {
            var cue = guard.gameObject.AddComponent<GuardReadability>();
            cue._guard = guard;
            cue._block = new MaterialPropertyBlock();
            cue._armor = System.Array.FindAll(guard.GetComponentsInChildren<Renderer>(),
                renderer => System.Array.Exists(renderer.sharedMaterials, material =>
                    material != null && material.HasProperty(CueId)));
        }

        void LateUpdate()
        {
            if (_guard == null || _armor == null)
                return;

            bool alive = !_guard.IsDefeated;
            bool windingUp = alive && _guard.Brain.Mode == EnemyMode.Telegraph;
            _windup = Mathf.MoveTowards(_windup, windingUp ? 1f : 0f, Time.deltaTime * (windingUp ? 10f : 15f));
            Apply(alive ? 1f : 0f, alive ? _windup : 0f);
        }

        void OnDisable()
        {
            if (_armor != null)
                Apply(0f, 0f);
        }

        void Apply(float silhouette, float windup)
        {
            foreach (Renderer piece in _armor)
            {
                if (piece == null)
                    continue;

                piece.GetPropertyBlock(_block);
                _block.SetVector(CueId, new Vector4(silhouette, windup, 0f, 0f));
                piece.SetPropertyBlock(_block);
            }
        }
    }
}
