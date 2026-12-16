using System;
using TheLastBeacon.Application.Combat;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Application.Movement;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Player
{
    /// <summary>
    /// Drives a CharacterController from <see cref="IPlayerInput"/>, <see cref="PlayerMotor"/>,
    /// and <see cref="CombatActor"/>. Reads Move, Look, Jump, Sprint, LightAttack,
    /// HeavyAttack, Dodge, and Block.
    /// </summary>
    public sealed class ThirdPersonPlayer : MonoBehaviour
    {
        IPlayerInput _input;
        ThirdPersonCameraRig _camera;
        CharacterController _controller;
        PlayerMotorTuning _tuning;
        CombatActor _combat;
        MeleeHitQuery _hits;
        CombatMotionSettings _motion;
        Renderer _bodyRenderer;
        MaterialPropertyBlock _bodyBlock;
        Color _bodyColor;
        float _verticalSpeed;
        float _facingYaw;
        bool _ready;

        public CombatActor Combat
        {
            get { return _combat; }
        }

        public void Initialize(
            IPlayerInput input,
            ThirdPersonCameraRig camera,
            CharacterController controller,
            PlayerMotorTuning tuning,
            CombatActor combat,
            MeleeHitQuery hits,
            CombatMotionSettings motion,
            Renderer bodyRenderer)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            if (combat == null)
            {
                throw new ArgumentNullException(nameof(combat));
            }

            if (hits == null)
            {
                throw new ArgumentNullException(nameof(hits));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            if (bodyRenderer == null)
            {
                throw new ArgumentNullException(nameof(bodyRenderer));
            }

            _input = input;
            _camera = camera;
            _controller = controller;
            _tuning = tuning;
            _combat = combat;
            _hits = hits;
            _motion = motion;
            _bodyRenderer = bodyRenderer;
            _bodyBlock = new MaterialPropertyBlock();
            _bodyColor = new Color(0.45f, 0.32f, 0.18f);
            _facingYaw = transform.eulerAngles.y;
            _ready = true;
        }

        void Update()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            _camera.ApplyLook(_input.Look);
            float deltaTime = Time.deltaTime;
            CombatIntent intent = CombatIntentReader.Read(_input);
            _combat.Tick(deltaTime, intent);
            _hits.Resolve();

            bool committed = _combat.Phase != CombatPhase.Idle || _combat.IsDead;
            InputVector2 move = committed ? InputVector2.Zero : _input.Move;
            bool jumpPressed = !committed && _input.JumpPressed;
            bool sprintHeld = !committed && _input.SprintHeld;
            var step = PlayerMotor.Advance(
                move,
                jumpPressed,
                sprintHeld,
                _camera.YawDegrees,
                _facingYaw,
                _verticalSpeed,
                _controller.isGrounded,
                _tuning,
                deltaTime);
            _verticalSpeed = step.VerticalSpeed;
            _facingYaw = step.FacingYawDegrees;

            var velocity = new Vector3(step.VelocityX, _verticalSpeed, step.VelocityZ);
            if (_combat.DodgeBurst && _combat.DodgeActiveDuration > 0.0001f)
            {
                float speed = _motion.DodgeDistance / _combat.DodgeActiveDuration;
                float yawRadians = _facingYaw * Mathf.Deg2Rad;
                velocity.x = Mathf.Sin(yawRadians) * speed;
                velocity.z = Mathf.Cos(yawRadians) * speed;
            }

            _controller.Move(velocity * deltaTime);
            transform.rotation = Quaternion.Euler(0f, _facingYaw, 0f);
            _camera.SnapToStoredAngles();
            UrpTint.Apply(_bodyRenderer, _bodyBlock, BodyTint());
        }

        Color BodyTint()
        {
            if (_combat.IsDead)
            {
                return new Color(0.2f, 0.2f, 0.2f);
            }

            if (_combat.Kind == CombatKind.Dodge && _combat.DodgeBurst)
            {
                return new Color(0.35f, 0.75f, 0.85f);
            }

            if (_combat.IsInvulnerable)
            {
                return new Color(0.85f, 0.25f, 0.2f);
            }

            if (_combat.IsBlocking)
            {
                return new Color(0.35f, 0.45f, 0.75f);
            }

            if (_combat.Phase == CombatPhase.Active)
            {
                return new Color(0.9f, 0.85f, 0.7f);
            }

            if (_combat.Phase == CombatPhase.Startup)
            {
                return new Color(0.75f, 0.65f, 0.3f);
            }

            if (_combat.Phase == CombatPhase.Recovery)
            {
                return new Color(0.4f, 0.3f, 0.2f);
            }

            return _bodyColor;
        }
    }
}
