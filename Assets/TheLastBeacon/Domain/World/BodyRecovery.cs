using System;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// Why a body is being put back on the checkpoint. The checkpoint stays on
    /// <see cref="RespawnSite"/>. This only stops a second recovery from starting.
    /// </summary>
    public enum RecoveryCause
    {
        None = 0,
        Fall = 1,
        CombatDeath = 2
    }

    /// <summary>
    /// One recovery at a time. A fall and a combat death share it, so both
    /// cannot move the body. <see cref="Finish"/> clears only the cause that
    /// started the operation.
    /// </summary>
    public sealed class BodyRecovery
    {
        RecoveryCause _cause;

        public RecoveryCause Cause
        {
            get { return _cause; }
        }

        public bool IsBusy
        {
            get { return _cause != RecoveryCause.None; }
        }

        public bool TryBegin(RecoveryCause cause)
        {
            if (cause == RecoveryCause.None)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cause),
                    cause,
                    "A recovery needs a fall or a combat death.");
            }

            if (_cause != RecoveryCause.None)
            {
                return false;
            }

            _cause = cause;
            return true;
        }

        public void Finish(RecoveryCause cause)
        {
            if (_cause == cause)
            {
                _cause = RecoveryCause.None;
            }
        }
    }
}
