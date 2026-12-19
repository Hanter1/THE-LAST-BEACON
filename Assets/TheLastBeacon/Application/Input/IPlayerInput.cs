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

        /// <summary>
        /// True on the frame the heal control goes down. R, a sip from the flask.
        /// </summary>
        bool HealPressed { get; }

        /// <summary>
        /// True on the frame Escape goes down. Read even while suspended.
        /// </summary>
        bool PausePressed { get; }

        /// <summary>
        /// True on the frame Enter or Space goes down. Read even while suspended.
        /// </summary>
        bool ConfirmPressed { get; }

        /// <summary>
        /// The movement keys for menu navigation. Read even while suspended.
        /// </summary>
        InputVector2 Navigate { get; }

        /// <summary>
        /// While true, every gameplay control reads as released, so a menu can own the keys.
        /// </summary>
        bool Suspended { get; set; }
    }
}
