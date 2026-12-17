using System;
using TheLastBeacon.Application.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastBeacon.Infrastructure.Input
{
    /// <summary>
    /// Reads <c>PlayerInputActions</c> from Resources. Bindings live in that asset:
    /// WASD, mouse delta, Space, both Shift keys, left mouse, right mouse, both Alt
    /// keys, Q, E, and the middle mouse button. This type is constructed only from <c>GameComposer</c>.
    /// </summary>
    public sealed class PlayerInputAdapter : IPlayerInput, IDisposable
    {
        public const string ResourceName = "PlayerInputActions";
        public const string MapName = "Player";

        readonly InputActionAsset _asset;
        readonly InputActionMap _map;
        readonly InputAction _move;
        readonly InputAction _look;
        readonly InputAction _jump;
        readonly InputAction _sprint;
        readonly InputAction _lightAttack;
        readonly InputAction _heavyAttack;
        readonly InputAction _dodge;
        readonly InputAction _block;
        readonly InputAction _lockOn;
        readonly InputAction _interact;
        bool _disposed;

        public PlayerInputAdapter()
        {
            var loaded = Resources.Load<InputActionAsset>(ResourceName);
            if (loaded == null)
            {
                throw new InvalidOperationException(
                    "Input actions asset '" + ResourceName + "' was not found in a Resources folder.");
            }

            _asset = UnityEngine.Object.Instantiate(loaded);
            _map = _asset.FindActionMap(MapName, true);
            _move = _map.FindAction("Move", true);
            _look = _map.FindAction("Look", true);
            _jump = _map.FindAction("Jump", true);
            _sprint = _map.FindAction("Sprint", true);
            _lightAttack = _map.FindAction("LightAttack", true);
            _heavyAttack = _map.FindAction("HeavyAttack", true);
            _dodge = _map.FindAction("Dodge", true);
            _block = _map.FindAction("Block", true);
            _lockOn = _map.FindAction("LockOn", true);
            _interact = _map.FindAction("Interact", true);
            _map.Enable();
        }

        public InputVector2 Move
        {
            get { return ReadAxes(_move); }
        }

        public InputVector2 Look
        {
            get { return ReadAxes(_look); }
        }

        public bool JumpPressed
        {
            get { return WasPressed(_jump); }
        }

        public bool SprintHeld
        {
            get { return IsHeld(_sprint); }
        }

        public bool LightAttackPressed
        {
            get { return WasPressed(_lightAttack); }
        }

        public bool HeavyAttackPressed
        {
            get { return WasPressed(_heavyAttack); }
        }

        public bool DodgePressed
        {
            get { return WasPressed(_dodge); }
        }

        public bool BlockHeld
        {
            get { return IsHeld(_block); }
        }

        public bool LockOnPressed
        {
            get { return WasPressed(_lockOn); }
        }

        public bool InteractPressed
        {
            get { return WasPressed(_interact); }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _map.Disable();
            UnityEngine.Object.Destroy(_asset);
        }

        InputVector2 ReadAxes(InputAction action)
        {
            ThrowIfDisposed();
            var value = action.ReadValue<Vector2>();
            return new InputVector2(value.x, value.y);
        }

        bool WasPressed(InputAction action)
        {
            ThrowIfDisposed();
            return action.WasPressedThisFrame();
        }

        bool IsHeld(InputAction action)
        {
            ThrowIfDisposed();
            return action.IsPressed();
        }

        void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(PlayerInputAdapter));
            }
        }
    }
}
