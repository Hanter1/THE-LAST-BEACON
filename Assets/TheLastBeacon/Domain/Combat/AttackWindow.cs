namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// One damaging window per swing id. A repeated open for the same id is ignored.
    /// Closing or cancelling does not allow that id to open again.
    /// When <see cref="RequiresAnimatorEvents"/> is false, melee still uses the actor phase.
    /// </summary>
    public sealed class AttackWindow
    {
        int _consumedSwing;
        int _openSwing;
        bool _open;

        public bool RequiresAnimatorEvents { get; private set; }

        public bool IsOpen
        {
            get { return _open; }
        }

        public void UseAnimatorEvents()
        {
            RequiresAnimatorEvents = true;
        }

        public bool IsOpenFor(int swingId)
        {
            return _open && _openSwing == swingId;
        }

        /// <summary>
        /// Opens the window for this swing. Returns false when the id was already used,
        /// including after a close or a cancel.
        /// </summary>
        public bool TryOpen(int swingId)
        {
            if (swingId <= 0 || swingId == _consumedSwing || (_open && _openSwing == swingId))
            {
                return false;
            }

            _consumedSwing = swingId;
            _openSwing = swingId;
            _open = true;
            return true;
        }

        public void Close(int swingId)
        {
            if (!_open || _openSwing != swingId)
            {
                return;
            }

            _open = false;
        }

        public void Cancel()
        {
            _open = false;
        }

        /// <summary>
        /// Closes the window when this swing can no longer connect.
        /// An interrupt does not change the swing id, so <see cref="CancelIfNot"/> would leave it open.
        /// </summary>
        public void CloseWhenSwingCannotConnect(bool canConnect)
        {
            if (!canConnect && _open)
            {
                Cancel();
            }
        }

        /// <summary>
        /// Closes a window that belongs to an older swing. The swing that is open now stays open.
        /// </summary>
        public void CancelIfNot(int swingId)
        {
            if (_open && _openSwing != swingId)
            {
                _open = false;
            }
        }
    }
}
