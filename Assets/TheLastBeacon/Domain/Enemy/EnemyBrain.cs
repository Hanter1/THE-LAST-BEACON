using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.States;

namespace TheLastBeacon.Domain.Enemy
{
    /// <summary>
    /// Idle, Chase, Attack, Recovery, Stunned, and Dead. States do not call
    /// <see cref="StateMachine.ChangeState"/> from <see cref="IState.Tick"/>.
    /// The swing is the combat actor's light attack, so one id is marked once.
    /// </summary>
    public sealed class EnemyBrain
    {
        readonly StateMachine _machine;
        readonly CombatActor _combat;
        readonly EnemyTuning _tuning;
        readonly Board _board;
        readonly IdleState _idle;
        readonly ChaseState _chase;
        readonly AttackState _attack;
        readonly RecoveryState _recovery;
        readonly StunnedState _stunned;
        readonly DeadState _dead;
        float _healthSeen;

        public EnemyBrain(CombatActor combat, EnemyTuning tuning)
        {
            if (combat == null)
            {
                throw new ArgumentNullException(nameof(combat));
            }

            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            _combat = combat;
            _tuning = tuning;
            _board = new Board();
            _board.Combat = combat;
            _board.Tuning = tuning;
            _idle = new IdleState(_board);
            _chase = new ChaseState(_board);
            _attack = new AttackState(_board);
            _recovery = new RecoveryState(_board);
            _stunned = new StunnedState(_board);
            _dead = new DeadState(_board);
            _healthSeen = combat.Health.Current;
            _machine = new StateMachine();
            _machine.ChangeState(_idle);
        }

        public EnemyMode Mode
        {
            get { return _board.Mode; }
        }

        public bool WantsChase
        {
            get { return _board.WantsChase; }
        }

        public void Tick(float deltaTime, EnemySense sense)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            _board.Sense = sense;
            _board.AttackPressed = false;
            _board.WantsChase = false;

            bool damaged = _combat.Health.Current < _healthSeen;
            _healthSeen = _combat.Health.Current;
            if (_combat.IsDead)
            {
                Go(EnemyMode.Dead);
            }
            else if (damaged)
            {
                _combat.Interrupt();
                if (_board.Mode == EnemyMode.Stunned)
                {
                    _board.StunRemaining = _tuning.StunDuration;
                }
                else
                {
                    Go(EnemyMode.Stunned);
                }
            }

            _machine.Tick(deltaTime);
            for (int step = 0; step < 3 && _board.RequestedMode != _board.Mode; step++)
            {
                Go(_board.RequestedMode);
                _machine.Tick(deltaTime);
            }

            var intent = _board.AttackPressed
                ? new CombatIntent(true, false, false, false)
                : new CombatIntent(false, false, false, false);
            _combat.Tick(deltaTime, intent);
        }

        void Go(EnemyMode mode)
        {
            if (_board.Mode == mode && _machine.Current != null)
            {
                return;
            }

            _machine.ChangeState(StateFor(mode));
        }

        IState StateFor(EnemyMode mode)
        {
            if (mode == EnemyMode.Chase)
            {
                return _chase;
            }

            if (mode == EnemyMode.Attack)
            {
                return _attack;
            }

            if (mode == EnemyMode.Recovery)
            {
                return _recovery;
            }

            if (mode == EnemyMode.Stunned)
            {
                return _stunned;
            }

            if (mode == EnemyMode.Dead)
            {
                return _dead;
            }

            return _idle;
        }

        sealed class Board
        {
            public EnemyMode Mode;
            public EnemyMode RequestedMode;
            public bool WantsChase;
            public bool AttackPressed;
            public float StunRemaining;
            public EnemySense Sense;
            public CombatActor Combat;
            public EnemyTuning Tuning;
        }

        abstract class EnemyState : IState
        {
            protected readonly Board Board;

            protected EnemyState(Board board)
            {
                Board = board;
            }

            public abstract EnemyMode Kind { get; }

            public void Enter()
            {
                Board.Mode = Kind;
                Board.RequestedMode = Kind;
                OnEnter();
            }

            public void Tick(float deltaTime)
            {
                Board.RequestedMode = Kind;
                Board.WantsChase = false;
                Board.AttackPressed = false;
                OnTick(deltaTime);
            }

            public void Exit()
            {
            }

            protected virtual void OnEnter()
            {
            }

            protected abstract void OnTick(float deltaTime);

            protected bool CanAffordAttack()
            {
                return Board.Combat.AttackCooldownRemaining <= 0f
                    && Board.Combat.Stamina.Current >= Board.Tuning.AttackStaminaCost;
            }

            protected void LeaveRangeOrApproach()
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Idle;
                    return;
                }

                if (Board.Sense.Distance > Board.Tuning.AttackRange)
                {
                    Board.RequestedMode = EnemyMode.Chase;
                    return;
                }

                if (CanAffordAttack())
                {
                    Board.RequestedMode = EnemyMode.Attack;
                }
            }
        }

        sealed class IdleState : EnemyState
        {
            public IdleState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Idle; }
            }

            protected override void OnTick(float deltaTime)
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.DetectRange)
                {
                    return;
                }

                Board.RequestedMode = Board.Sense.Distance <= Board.Tuning.AttackRange
                    ? EnemyMode.Attack
                    : EnemyMode.Chase;
            }
        }

        sealed class ChaseState : EnemyState
        {
            public ChaseState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Chase; }
            }

            protected override void OnTick(float deltaTime)
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Idle;
                    return;
                }

                if (Board.Sense.Distance <= Board.Tuning.AttackRange)
                {
                    Board.RequestedMode = EnemyMode.Attack;
                    return;
                }

                Board.WantsChase = true;
            }
        }

        sealed class AttackState : EnemyState
        {
            bool _swingStarted;

            public AttackState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Attack; }
            }

            protected override void OnEnter()
            {
                _swingStarted = false;
            }

            protected override void OnTick(float deltaTime)
            {
                CombatPhase phase = Board.Combat.Phase;
                if (phase == CombatPhase.Startup || phase == CombatPhase.Active)
                {
                    _swingStarted = true;
                    return;
                }

                if (phase == CombatPhase.Recovery || _swingStarted)
                {
                    Board.RequestedMode = EnemyMode.Recovery;
                    return;
                }

                if (CanAffordAttack())
                {
                    Board.AttackPressed = true;
                    return;
                }

                Board.RequestedMode = EnemyMode.Recovery;
            }
        }

        sealed class RecoveryState : EnemyState
        {
            public RecoveryState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Recovery; }
            }

            protected override void OnTick(float deltaTime)
            {
                if (Board.Combat.Phase != CombatPhase.Idle)
                {
                    return;
                }

                LeaveRangeOrApproach();
            }
        }

        sealed class StunnedState : EnemyState
        {
            public StunnedState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Stunned; }
            }

            protected override void OnEnter()
            {
                Board.Combat.Interrupt();
                Board.StunRemaining = Board.Tuning.StunDuration;
            }

            protected override void OnTick(float deltaTime)
            {
                Board.StunRemaining -= deltaTime;
                if (Board.StunRemaining > 0f)
                {
                    return;
                }

                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Idle;
                    return;
                }

                Board.RequestedMode = EnemyMode.Chase;
            }
        }

        sealed class DeadState : EnemyState
        {
            public DeadState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Dead; }
            }

            protected override void OnEnter()
            {
                Board.Combat.Interrupt();
            }

            protected override void OnTick(float deltaTime)
            {
            }
        }
    }
}
