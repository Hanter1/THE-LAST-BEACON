namespace TheLastBeacon.Application.Movement
{
    /// <summary>
    /// Speeds for the third-person body. The camera does not read this.
    /// </summary>
    public sealed class PlayerMotorTuning
    {
        public float WalkSpeed = 4.5f;

        public float SprintSpeed = 7.5f;

        public float JumpSpeed = 6.5f;

        public float Gravity = -20f;

        /// <summary>
        /// Downward speed applied while grounded so the controller stays on the floor.
        /// </summary>
        public float GroundStick = -2f;

        public float RotationDegreesPerSecond = 720f;
    }
}
