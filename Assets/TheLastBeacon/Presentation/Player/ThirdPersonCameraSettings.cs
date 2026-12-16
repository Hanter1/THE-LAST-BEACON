using UnityEngine;

namespace TheLastBeacon.Presentation.Player
{
    /// <summary>
    /// Mouse look and third-person rig distances. Created by the composition root.
    /// Yaw and pitch are degrees per mouse-pixel. Positive pitch looks down.
    /// </summary>
    public sealed class ThirdPersonCameraSettings
    {
        public float YawDegreesPerPixel = 0.12f;

        public float PitchDegreesPerPixel = 0.1f;

        public float MinPitchDegrees = -30f;

        public float MaxPitchDegrees = 55f;

        public float InitialPitchDegrees = 15f;

        public float CameraDistance = 4.2f;

        public float VerticalArmLength = 0.15f;

        public Vector3 ShoulderOffset = new Vector3(0.4f, 0f, 0f);

        public float CameraSide = 1f;

        public Vector3 FollowDamping = new Vector3(0.08f, 0.15f, 0.08f);

        public float CollisionRadius = 0.2f;

        public float DampingIntoCollision = 0.05f;

        public float DampingFromCollision = 0.35f;

        public float LockMaxYawDegreesPerSecond = 140f;

        public float LockMaxPitchDegreesPerSecond = 70f;
    }
}
