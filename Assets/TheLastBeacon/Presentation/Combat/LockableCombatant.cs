using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Presents one <see cref="CombatActor"/> as a lock-on target.
    /// The point is a metre above the transform, around chest height.
    /// </summary>
    public sealed class LockableCombatant : MonoBehaviour, ILockableTarget
    {
        CombatActor _actor;
        bool _ready;

        public int TargetId
        {
            get { return _ready ? _actor.Id : 0; }
        }

        public bool IsAlive
        {
            get { return _ready && !_actor.IsDead && isActiveAndEnabled; }
        }

        public WorldPoint Position
        {
            get
            {
                Vector3 point = transform.position + (Vector3.up * 1f);
                return new WorldPoint(point.x, point.y, point.z);
            }
        }

        public void Initialize(CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            _actor = actor;
            _ready = true;
        }
    }
}
