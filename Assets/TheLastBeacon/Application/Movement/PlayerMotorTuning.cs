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
        /// Downward speed while grounded. Horizontal speed is not shortened on a
        /// hill, so the body has to drop at sprint × tan(slope). The controller
        /// allows 45°, and sprint there needs 7.5 m/s. At −2 a 27° descent
        /// leaves the capsule, and the fall loop plays for the whole hill.
        /// </summary>
        public float GroundStick = -9f;

        public float RotationDegreesPerSecond = 720f;
    }
}
