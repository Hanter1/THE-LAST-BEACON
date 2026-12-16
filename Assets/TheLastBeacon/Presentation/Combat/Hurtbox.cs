using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// A collider the melee query can strike. This component has no AI.
    /// </summary>
    public sealed class Hurtbox : MonoBehaviour
    {
        CombatActor _actor;

        public CombatActor Actor
        {
            get { return _actor; }
        }

        public void Initialize(CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            _actor = actor;
        }
    }
}
