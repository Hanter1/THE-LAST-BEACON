using System;
using TheLastBeacon.Application.Events;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.States;

namespace TheLastBeacon.Application.Sessions
{
    /// <summary>
    /// The running game as the application sees it: an event channel, a state
    /// machine, and the player input port. Gameplay systems receive this session
    /// from the composition root. There is no global instance.
    /// </summary>
    public sealed class GameSession : IDisposable
    {
        readonly StateMachine _stateMachine;
        bool _disposed;

        public GameSession(IDomainEventBus events, StateMachine stateMachine, IPlayerInput playerInput)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            if (stateMachine == null)
            {
                throw new ArgumentNullException(nameof(stateMachine));
            }

            if (playerInput == null)
            {
                throw new ArgumentNullException(nameof(playerInput));
            }

            Events = events;
            _stateMachine = stateMachine;
            PlayerInput = playerInput;
        }

        public IDomainEventBus Events { get; }

        public IPlayerInput PlayerInput { get; }

        /// <summary>
        /// The active state, or null before the first <see cref="ChangeState"/>.
        /// </summary>
        public IState CurrentState
        {
            get { return _stateMachine.Current; }
        }

        public void ChangeState(IState next)
        {
            ThrowIfDisposed();
            _stateMachine.ChangeState(next);
        }

        public void Tick(float deltaTime)
        {
            ThrowIfDisposed();
            _stateMachine.Tick(deltaTime);
        }

        /// <summary>
        /// Disables player input when the adapter implements <see cref="IDisposable"/>.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            var disposable = PlayerInput as IDisposable;
            if (disposable != null)
            {
                disposable.Dispose();
            }
        }

        void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(GameSession));
            }
        }
    }
}
