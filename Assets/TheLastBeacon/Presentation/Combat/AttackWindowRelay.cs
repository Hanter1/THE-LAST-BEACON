using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Animation-event receiver. Clip events call <see cref="OnAttackWindowOpened"/>
    /// and <see cref="OnAttackWindowClosed"/>. A second open for the same swing does nothing.
    /// An event outside the actor's active window does nothing. Disabling the behaviour
    /// closes the window without letting that swing open again.
    /// </summary>
    public sealed class AttackWindowRelay : MonoBehaviour
    {
        AttackWindow _window;
        CombatActor _actor;
        bool _ready;

        public void Initialize(AttackWindow window, CombatActor actor)
        {
            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            _window = window;
            _actor = actor;
            _ready = true;
        }

        public void OnAttackWindowOpened()
        {
            if (!_ready || !_actor.CanConnectHits)
            {
                return;
            }

            _window.TryOpen(_actor.SwingId);
        }

        public void OnAttackWindowClosed()
        {
            if (!_ready)
            {
                return;
            }

            _window.Close(_actor.SwingId);
        }

        void OnDisable()
        {
            if (_ready)
            {
                _window.Cancel();
            }
        }
    }
}
