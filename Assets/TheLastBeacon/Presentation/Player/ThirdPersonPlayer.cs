using System;
using TheLastBeacon.Application.Combat;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Application.Movement;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Animation;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Player
{
    /// <summary>
    /// Drives a CharacterController from <see cref="IPlayerInput"/>, <see cref="PlayerMotor"/>,
    /// and <see cref="CombatActor"/>. Reads Move, Look, Jump, Sprint, LightAttack,
    /// HeavyAttack, Dodge, Block, and LockOn. A lock replaces mouse orbit with a
    /// capped blend toward the target. Dodge travel uses the stick relative to
    /// that target, or relative to the camera when nothing is locked.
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
        TargetLockOnController _lock;
        CombatAnimationDriver _animation;
        CombatFeedback _feedback;
        Renderer[] _renderers;
        MaterialPropertyBlock _bodyBlock;
        Color _bodyColor;
        float _verticalSpeed;
        float _facingYaw;
        float _dodgeTravelYaw;
        DodgeDirection _dodgeDirection = DodgeDirection.Forward;
        bool _dodgeLatched;
        bool _ready;
        RespawnSite _site;
        FallRecovery _fall;
        EncounterRoster _encounters;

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
            _renderers = GetComponentsInChildren<Renderer>(true);
            _bodyBlock = new MaterialPropertyBlock();
            _bodyColor = new Color(0.45f, 0.32f, 0.18f);
            _facingYaw = transform.eulerAngles.y;
            _site = new RespawnSite();
            _fall = new FallRecovery(_site);
            _ready = true;
        }

        public void BindRespawn(RespawnSite site)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            _site = site;
            _fall = new FallRecovery(site);
        }

        public void BindEncounter(EncounterRoster encounters)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            if (encounters == null)
            {
                throw new ArgumentNullException(nameof(encounters));
            }

            _encounters = encounters;
        }

        /// <summary>
        /// Fills the pools, clears the swing and the lock, records this bonfire,
        /// and restores every enemy on the bound roster. The player stays where
        /// they are. A second call leaves the same checkpoint and restores again.
        /// </summary>
        public void RestAtBonfire(int bonfireId)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            BonfireRest.Apply(_site, bonfireId, _combat, _encounters);
            if (_lock != null)
            {
                _lock.Clear();
            }

            _verticalSpeed = 0f;
            _dodgeLatched = false;
            _dodgeDirection = DodgeDirection.Forward;
        }

        public void BindLockOn(TargetLockOnController lockOn)
        {
            _lock = lockOn;
        }

        public void BindAnimation(CombatAnimationDriver animation)
        {
            _animation = animation;
        }

        public void BindFeedback(CombatFeedback feedback)
        {
            _feedback = feedback;
        }

        /// <summary>
        /// Puts the body on the spawn and refills vitals. A second call is ignored
        /// until <see cref="ReleaseFall"/>, so one fall does not recover twice.
        /// Enemies stay where they are. Only a rest restores them.
        /// </summary>
        public bool RecoverFromFall(Vector3 position, float yawDegrees)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            if (!_fall.TryBegin())
            {
                return false;
            }

            _combat.RestoreVitals();
            if (_lock != null)
            {
                _lock.Clear();
            }

            _verticalSpeed = 0f;
            _dodgeLatched = false;
            _dodgeDirection = DodgeDirection.Forward;
            _facingYaw = yawDegrees;
            _controller.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _controller.enabled = true;
            _camera.SetYaw(yawDegrees);
            return true;
        }

        public void ReleaseFall()
        {
            _fall.Finish();
        }

        void Update()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("ThirdPersonPlayer is not initialized.");
            }

            float deltaTime = Time.deltaTime;
            if (_lock != null)
            {
                _lock.Tick(_input.LockOnPressed, _input.Look.X);
            }

            bool locked = _lock != null && _lock.IsLocked;
            if (locked)
            {
                AimAtLock(deltaTime);
            }
            else
            {
                _camera.ApplyLook(_input.Look);
            }

            CombatIntent intent = CombatIntentReader.Read(_input);
            _combat.Tick(deltaTime, intent);
            _hits.Resolve();
            LatchDodge(locked);

            bool committed = _combat.Phase != CombatPhase.Idle || _combat.IsDead || _combat.IsStunned;
            InputVector2 move = committed ? InputVector2.Zero : _input.Move;
            bool jumpPressed = !committed && _input.JumpPressed;
            bool sprintHeld = !committed && _input.SprintHeld;
            float referenceYaw = locked ? YawTowardLock() : _camera.YawDegrees;
            var step = PlayerMotor.Advance(
                move,
                jumpPressed,
                sprintHeld,
                referenceYaw,
                _facingYaw,
                _verticalSpeed,
                _controller.isGrounded,
                _tuning,
                deltaTime);
            _verticalSpeed = step.VerticalSpeed;
            _facingYaw = step.FacingYawDegrees;
            if (locked && _combat.Kind != CombatKind.Dodge)
            {
                _facingYaw = referenceYaw;
            }

            var velocity = new Vector3(step.VelocityX, _verticalSpeed, step.VelocityZ);
            if (_combat.DodgeBurst && _combat.DodgeActiveDuration > 0.0001f)
            {
                float speed = _motion.DodgeDistance / _combat.DodgeActiveDuration;
                float yawRadians = _dodgeTravelYaw * Mathf.Deg2Rad;
                velocity.x = Mathf.Sin(yawRadians) * speed;
                velocity.z = Mathf.Cos(yawRadians) * speed;
                if (!locked)
                {
                    _facingYaw = _dodgeTravelYaw;
                }
            }

            _controller.Move(velocity * deltaTime);
            transform.rotation = Quaternion.Euler(0f, _facingYaw, 0f);
            _camera.SnapToStoredAngles();
            if (_animation != null)
            {
                float planar = new Vector2(velocity.x, velocity.z).magnitude;
                _animation.Present(planar, _controller.isGrounded, locked, _verticalSpeed, _dodgeDirection);
            }

            if (_feedback != null)
            {
                _feedback.Tick(_combat.DodgeBurst);
            }

            Color tint = BodyTint();
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].GetComponentInParent<WeaponSocket>() == null)
                {
                    UrpTint.Apply(_renderers[i], _bodyBlock, tint);
                }
            }
        }

        void LatchDodge(bool locked)
        {
            if (_combat.Kind != CombatKind.Dodge)
            {
                _dodgeLatched = false;
                return;
            }

            if (_dodgeLatched)
            {
                return;
            }

            float referenceYaw = locked ? YawTowardLock() : _camera.YawDegrees;
            DodgeDirection direction = DodgeDirectionReader.Read(_input.Move.X, _input.Move.Y);
            _dodgeDirection = direction;
            _dodgeTravelYaw = DodgeTravel.YawDegrees(referenceYaw, direction);
            _dodgeLatched = true;
        }

        void AimAtLock(float deltaTime)
        {
            Vector3 from = _camera.transform.position;
            Vector3 to = LockFocus() - from;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float flat = new Vector2(to.x, to.z).magnitude;
            float pitch = 0f;
            if (flat > 0.001f || Mathf.Abs(to.y) > 0.001f)
            {
                pitch = -Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg;
            }

            _camera.BlendToward(yaw, pitch, deltaTime);
        }

        float YawTowardLock()
        {
            Vector3 from = transform.position;
            Vector3 focus = LockFocus();
            return DodgeTravel.Toward(
                new WorldPoint(from.x, from.y, from.z),
                new WorldPoint(focus.x, focus.y, focus.z),
                _camera.YawDegrees);
        }

        Vector3 LockFocus()
        {
            WorldPoint focus = _lock.Focus;
            return new Vector3(focus.X, focus.Y, focus.Z);
        }

        Color BodyTint()
        {
            if (_combat.IsDead)
            {
                return new Color(0.2f, 0.2f, 0.2f);
            }

            if (_combat.IsStunned)
            {
                return new Color(0.75f, 0.55f, 0.2f);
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
