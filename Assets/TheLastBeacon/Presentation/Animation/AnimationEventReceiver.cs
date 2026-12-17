using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Clip events and attack-state callbacks enter here. The methods open or close
    /// <see cref="AttackWindow"/> and do not change health.
    /// </summary>
    public sealed class AnimationEventReceiver : MonoBehaviour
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
            TryOpenWindow();
        }

        /// <summary>
        /// Opens the current swing when the actor can connect.
        /// A frame that arrives before the active phase returns false so the
        /// attack state can try again while the window is still due.
        /// </summary>
        public bool TryOpenWindow()
        {
            if (!_ready || !_actor.CanConnectHits)
            {
                return false;
            }

            return _window.TryOpen(_actor.SwingId);
        }

        public void OnAttackWindowClosed()
        {
            if (!_ready)
            {
                return;
            }

            _window.Close(_actor.SwingId);
        }

        public void OnAttackInterrupted()
        {
            if (!_ready)
            {
                return;
            }

            _window.Cancel();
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
