using System;
using TheLastBeacon.Application.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastBeacon.Infrastructure.Input
{
    /// <summary>
    /// Reads <c>PlayerInputActions</c> from Resources. Bindings live in that asset:
    /// WASD, mouse delta, Space, both Shift keys, left mouse, right mouse, both Alt
    /// keys, Q, E, R, the middle mouse button, Escape, Enter. This type is constructed only from <c>GameComposer</c>.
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
        readonly InputAction _heal;
        readonly InputAction _pause;
        readonly InputAction _confirm;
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
            _heal = _map.FindAction("Heal", true);
            _pause = _map.FindAction("Pause", true);
            _confirm = _map.FindAction("Confirm", true);
            _map.Enable();
        }

        public bool Suspended { get; set; }

        public InputVector2 Move
        {
            get { return Suspended ? new InputVector2(0f, 0f) : ReadAxes(_move); }
        }

        public InputVector2 Look
        {
            get { return Suspended ? new InputVector2(0f, 0f) : ReadAxes(_look); }
        }

        public bool JumpPressed
        {
            get { return !Suspended && WasPressed(_jump); }
        }

        public bool SprintHeld
        {
            get { return !Suspended && IsHeld(_sprint); }
        }

        public bool LightAttackPressed
        {
            get { return !Suspended && WasPressed(_lightAttack); }
        }

        public bool HeavyAttackPressed
        {
            get { return !Suspended && WasPressed(_heavyAttack); }
        }

        public bool DodgePressed
        {
            get { return !Suspended && WasPressed(_dodge); }
        }

        public bool BlockHeld
        {
            get { return !Suspended && IsHeld(_block); }
        }

        public bool LockOnPressed
        {
            get { return !Suspended && WasPressed(_lockOn); }
        }

        public bool InteractPressed
        {
            get { return !Suspended && WasPressed(_interact); }
        }

        public bool HealPressed
        {
            get { return !Suspended && WasPressed(_heal); }
        }

        public bool PausePressed
        {
            get { return WasPressed(_pause); }
        }

        public bool ConfirmPressed
        {
            get { return WasPressed(_confirm); }
        }

        public InputVector2 Navigate
        {
            get { return ReadAxes(_move); }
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
