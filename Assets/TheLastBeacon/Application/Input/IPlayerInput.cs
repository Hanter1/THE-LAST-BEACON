namespace TheLastBeacon.Application.Input
{
    /// <summary>
    /// What the rest of the game reads for the player device. Values are for the
    /// current frame. Pressed properties are true only on the frame the control
    /// goes down. Held properties stay true while the control is down.
    /// Read them from Update, after the input system has processed this frame.
    /// </summary>
    public interface IPlayerInput
    {
        InputVector2 Move { get; }

        InputVector2 Look { get; }

        bool JumpPressed { get; }

        bool SprintHeld { get; }

        bool LightAttackPressed { get; }

        bool HeavyAttackPressed { get; }

        bool DodgePressed { get; }

        bool BlockHeld { get; }

        /// <summary>
        /// True on the frame the lock-on control goes down. Middle mouse.
        /// </summary>
        bool LockOnPressed { get; }

        /// <summary>
        /// True on the frame the interact control goes down. E, beside a bonfire.
        /// </summary>
        bool InteractPressed { get; }
    }
}
