using TheLastBeacon.Application.Sessions;
using UnityEngine;

namespace TheLastBeacon.Presentation.Composition
{
    /// <summary>
    /// Scene entry point. Awake composes the session and builds the arena.
    /// The only Inspector setting is whether to open on the title screen.
    /// Other behaviours receive <see cref="Session"/> through a serialized
    /// reference to this component. Do not look it up globally.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Open on the title screen. Off for bootstraps created by tests.")]
        bool _showTitle;

        GameSession _session;
        PlayableWorld _world;

        public GameSession Session
        {
            get { return _session; }
        }

        public PlayableWorld World
        {
            get { return _world; }
        }

        void Awake()
        {
            _session = GameComposer.Compose();
            _world = GameComposer.BuildPlayable(_session, _showTitle);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            if (_session == null)
            {
                return;
            }

            _session.Tick(Time.deltaTime);
        }

        void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_world != null)
            {
                _world.DestroyCreatedObjects();
                _world = null;
            }

            if (_session != null)
            {
                _session.Dispose();
                _session = null;
            }
        }
    }
}
