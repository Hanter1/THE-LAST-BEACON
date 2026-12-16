using System;

namespace TheLastBeacon.Domain.States
{
    /// <summary>
    /// Single-current-state machine. Starts with no state.
    /// Enter, Exit, and Tick must not call <see cref="ChangeState"/> on this instance.
    /// </summary>
    public sealed class StateMachine
    {
        IState _current;
        bool _transitioning;

        public IState Current
        {
            get { return _current; }
        }

        public void ChangeState(IState next)
        {
            if (_transitioning)
            {
                throw new InvalidOperationException(
                    "Cannot change state while a transition is in progress.");
            }

            if (ReferenceEquals(_current, next))
            {
                return;
            }

            _transitioning = true;
            try
            {
                if (_current != null)
                {
                    _current.Exit();
                }

                _current = next;

                if (_current != null)
                {
                    _current.Enter();
                }
            }
            finally
            {
                _transitioning = false;
            }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            if (_current != null)
            {
                _current.Tick(deltaTime);
            }
        }
    }
}
