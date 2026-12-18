using System;
using TheLastBeacon.Application.Input;
using UnityEngine;

namespace TheLastBeacon.Presentation.Player
{
    /// <summary>
    /// Orbits a pivot from <see cref="IPlayerInput.Look"/>. The body does not own this yaw.
    /// Call <see cref="SnapToStoredAngles"/> after the player transform rotates, because this
    /// pivot is a child and parent rotation would otherwise drag the camera.
    /// </summary>
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        ThirdPersonCameraSettings _settings;
        float _yaw;
        float _pitch;
        bool _ready;

        public float YawDegrees
        {
            get { return _yaw; }
        }

        public float LockMaxYawDegreesPerSecond
        {
            get { return _ready ? _settings.LockMaxYawDegreesPerSecond : 0f; }
        }

        /// <summary>
        /// The player's mouse sensitivity, multiplying free look only. 1 is the tuned speed.
        /// </summary>
        public float LookScale { get; set; } = 1f;

        /// <summary>
        /// The player's choice to pitch the camera with the mouse the other way round.
        /// </summary>
        public bool InvertY { get; set; }

        public void Initialize(ThirdPersonCameraSettings settings, float initialYaw)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _settings = settings;
            _yaw = initialYaw;
            _pitch = settings.InitialPitchDegrees;
            _ready = true;
            SnapToStoredAngles();
        }

        public void ApplyLook(InputVector2 look)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Camera rig is not initialized.");
            }

            _yaw += look.X * _settings.YawDegreesPerPixel * LookScale;
            _pitch -= look.Y * _settings.PitchDegreesPerPixel * LookScale * (InvertY ? -1f : 1f);
            if (_pitch < _settings.MinPitchDegrees)
            {
                _pitch = _settings.MinPitchDegrees;
            }

            if (_pitch > _settings.MaxPitchDegrees)
            {
                _pitch = _settings.MaxPitchDegrees;
            }
        }

        /// <summary>
        /// Moves yaw and pitch toward a lock pose, never faster than the settings allow.
        /// Free look uses <see cref="ApplyLook"/> and is unchanged.
        /// </summary>
        public void BlendToward(float yawDegrees, float pitchDegrees, float deltaTime)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Camera rig is not initialized.");
            }

            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            if (pitchDegrees < _settings.MinPitchDegrees)
            {
                pitchDegrees = _settings.MinPitchDegrees;
            }

            if (pitchDegrees > _settings.MaxPitchDegrees)
            {
                pitchDegrees = _settings.MaxPitchDegrees;
            }

            _yaw = MoveAngle(_yaw, yawDegrees, _settings.LockMaxYawDegreesPerSecond * deltaTime);
            _pitch = MoveAngle(_pitch, pitchDegrees, _settings.LockMaxPitchDegreesPerSecond * deltaTime);
        }

        static float MoveAngle(float current, float target, float maxStep)
        {
            float delta = Mathf.DeltaAngle(current, target);
            if (maxStep < 0f)
            {
                maxStep = 0f;
            }

            if (delta > maxStep)
            {
                delta = maxStep;
            }

            if (delta < -maxStep)
            {
                delta = -maxStep;
            }

            return current + delta;
        }

        public void SetYaw(float yawDegrees)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Camera rig is not initialized.");
            }

            _yaw = yawDegrees;
            SnapToStoredAngles();
        }

        public void SnapToStoredAngles()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Camera rig is not initialized.");
            }

            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }
    }
}
