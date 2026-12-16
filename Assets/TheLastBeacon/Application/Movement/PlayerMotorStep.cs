namespace TheLastBeacon.Application.Movement
{
    /// <summary>
    /// One frame of third-person motion. Velocities are meters per second.
    /// FacingYawDegrees is the body yaw after this frame's rotation step.
    /// </summary>
    public struct PlayerMotorStep
    {
        public float VelocityX;

        public float VelocityZ;

        public float VerticalSpeed;

        public float FacingYawDegrees;
    }
}
