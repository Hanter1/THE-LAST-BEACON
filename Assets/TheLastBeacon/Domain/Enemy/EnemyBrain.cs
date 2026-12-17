using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.States;

namespace TheLastBeacon.Domain.Enemy
{
    /// <summary>
    /// Idle, Chase, Telegraph, Attack, Recovery, Stunned, Dead, and Patrol.
    /// States do not call <see cref="StateMachine.ChangeState"/> from <see cref="IState.Tick"/>.
    /// A swing is either the light or the heavy profile. One id is marked once.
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
        readonly TelegraphState _telegraph;
        readonly PatrolState _patrol;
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
            _telegraph = new TelegraphState(_board);
            _patrol = new PatrolState(_board);
            _healthSeen = combat.Health.Current;
            _machine = new StateMachine();
            _machine.ChangeState(_idle);
        }

        /// <summary>
        /// Puts the fighter back to the idle it had when the level started.
        /// Health and stamina fill through <see cref="CombatActor.RestoreVitals"/>.
        /// The next tick can acquire a target again.
        /// </summary>
        public void RestoreToStart()
        {
            _combat.RestoreVitals();
            _board.Engaged = false;
            _board.StunRemaining = 0f;
            _board.TelegraphRemaining = 0f;
            _board.WantsChase = false;
            _board.WantsReturn = false;
            _board.AttackPressed = false;
            _board.HeavySwing = false;
            _board.Sense = new EnemySense(false, 0f, true);
            _healthSeen = _combat.Health.Current;
            if (!ReferenceEquals(_machine.Current, _idle))
            {
                _machine.ChangeState(_idle);
            }
        }

        public EnemyMode Mode
        {
            get { return _board.Mode; }
        }

        public bool WantsChase
        {
            get { return _board.WantsChase; }
        }

        public bool WantsReturn
        {
            get { return _board.WantsReturn; }
        }

        public bool HeavySwing
        {
            get { return _board.HeavySwing; }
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
            _board.WantsReturn = false;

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

            bool light = _board.AttackPressed && !_board.HeavySwing;
            bool heavy = _board.AttackPressed && _board.HeavySwing;
            var intent = new CombatIntent(light, heavy, false, false);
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

            if (mode == EnemyMode.Telegraph)
            {
                return _telegraph;
            }

            if (mode == EnemyMode.Patrol)
            {
                return _patrol;
            }

            return _idle;
        }

        sealed class Board
        {
            public EnemyMode Mode;
            public EnemyMode RequestedMode;
            public bool WantsChase;
            public bool WantsReturn;
            public bool AttackPressed;
            public bool HeavySwing;
            public bool Engaged;
            public float StunRemaining;
            public float TelegraphRemaining;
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
                Board.WantsReturn = false;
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
                ChooseSwing();
                float cost = Board.HeavySwing
                    ? Board.Tuning.HeavyStaminaCost
                    : Board.Tuning.AttackStaminaCost;
                return Board.Combat.AttackCooldownRemaining <= 0f
                    && Board.Combat.Stamina.Current >= cost;
            }

            protected void ChooseSwing()
            {
                Board.HeavySwing = Board.Sense.Distance >= Board.Tuning.HeavyCommitRange;
            }

            protected void LeaveRangeOrApproach()
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Patrol;
                    return;
                }

                if (Board.Sense.Distance > Board.Tuning.AttackRange)
                {
                    Board.RequestedMode = EnemyMode.Chase;
                    return;
                }

                if (CanAffordAttack())
                {
                    Board.RequestedMode = EnemyMode.Telegraph;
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

                Board.Engaged = true;
                if (Board.Sense.Distance <= Board.Tuning.AttackRange && CanAffordAttack())
                {
                    Board.RequestedMode = EnemyMode.Telegraph;
                    return;
                }

                Board.RequestedMode = EnemyMode.Chase;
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

            protected override void OnEnter()
            {
                Board.Engaged = true;
            }

            protected override void OnTick(float deltaTime)
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Patrol;
                    return;
                }

                if (Board.Sense.Distance <= Board.Tuning.AttackRange && CanAffordAttack())
                {
                    Board.RequestedMode = EnemyMode.Telegraph;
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
                    Board.RequestedMode = EnemyMode.Patrol;
                    return;
                }

                Board.RequestedMode = EnemyMode.Chase;
            }
        }

        sealed class TelegraphState : EnemyState
        {
            public TelegraphState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Telegraph; }
            }

            protected override void OnEnter()
            {
                Board.Engaged = true;
                Board.TelegraphRemaining = Board.Tuning.TelegraphDuration;
                ChooseSwing();
            }

            protected override void OnTick(float deltaTime)
            {
                if (!Board.Sense.HasLivingTarget || Board.Sense.Distance > Board.Tuning.LoseRange)
                {
                    Board.RequestedMode = EnemyMode.Patrol;
                    return;
                }

                Board.TelegraphRemaining -= deltaTime;
                if (Board.TelegraphRemaining > 0f)
                {
                    return;
                }

                Board.RequestedMode = EnemyMode.Attack;
            }
        }

        sealed class PatrolState : EnemyState
        {
            public PatrolState(Board board)
                : base(board)
            {
            }

            public override EnemyMode Kind
            {
                get { return EnemyMode.Patrol; }
            }

            protected override void OnTick(float deltaTime)
            {
                if (Board.Sense.HasLivingTarget && Board.Sense.Distance <= Board.Tuning.DetectRange)
                {
                    Board.Engaged = true;
                    Board.RequestedMode = Board.Sense.Distance <= Board.Tuning.AttackRange
                        && CanAffordAttack()
                        ? EnemyMode.Telegraph
                        : EnemyMode.Chase;
                    return;
                }

                Board.WantsReturn = true;
                if (Board.Sense.AtAnchor)
                {
                    Board.RequestedMode = EnemyMode.Idle;
                }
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
