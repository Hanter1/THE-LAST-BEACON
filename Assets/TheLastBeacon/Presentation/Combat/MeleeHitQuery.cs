using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Overlaps a sphere in front of the body while a swing is open.
    /// Each target id is passed to <see cref="CombatActor.TryMarkTarget"/> before damage.
    /// </summary>
    public sealed class MeleeHitQuery : MonoBehaviour
    {
        readonly Collider[] _hits = new Collider[32];
        CombatActor _attacker;
        AttackWindow _gate;
        float _radius;
        float _forward;
        float _height;
        bool _ready;

        public void Initialize(CombatActor attacker, CombatMotionSettings motion)
        {
            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            _attacker = attacker;
            _radius = motion.HitRadius;
            _forward = motion.HitForward;
            _height = motion.HitHeight;
            _ready = true;
        }

        /// <summary>
        /// Optional. While the gate requires animator events, a swing deals damage
        /// only after <see cref="AttackWindowRelay"/> opens that swing id.
        /// </summary>
        public void SetGate(AttackWindow gate)
        {
            _gate = gate;
        }

        public void Resolve()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("MeleeHitQuery is not initialized.");
            }

            if (!_attacker.CanConnectHits)
            {
                return;
            }

            if (_gate != null
                && _gate.RequiresAnimatorEvents
                && !_gate.IsOpenFor(_attacker.SwingId))
            {
                return;
            }

            Vector3 center = transform.position
                + (transform.forward * _forward)
                + (Vector3.up * _height);
            int count = Physics.OverlapSphereNonAlloc(
                center,
                _radius,
                _hits,
                Physics.AllLayers,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i];
                _hits[i] = null;
                if (collider == null)
                {
                    continue;
                }

                Hurtbox hurtbox = collider.GetComponent<Hurtbox>();
                if (hurtbox == null || hurtbox.Actor == null)
                {
                    continue;
                }

                if (!_attacker.TryMarkTarget(hurtbox.Actor.Id))
                {
                    continue;
                }

                hurtbox.Actor.ReceiveHit(_attacker.StrikeDamage);
            }
        }
    }
}
