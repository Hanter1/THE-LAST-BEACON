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

            _yaw += look.X * _settings.YawDegreesPerPixel;
            _pitch -= look.Y * _settings.PitchDegreesPerPixel;
            if (_pitch < _settings.MinPitchDegrees)
            {
                _pitch = _settings.MinPitchDegrees;
            }

            if (_pitch > _settings.MaxPitchDegrees)
            {
                _pitch = _settings.MaxPitchDegrees;
            }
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
