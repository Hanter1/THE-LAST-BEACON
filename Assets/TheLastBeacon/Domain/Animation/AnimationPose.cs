using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Animation
{
    public enum LocomotionMode
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Jump = 3,
        Fall = 4,
        Landing = 5
    }

    public enum BlockPhase
    {
        None = 0,
        Start = 1,
        Loop = 2,
        End = 3
    }

    /// <summary>
    /// One frame of animator inputs. The actor decides the pose. The animator only plays it.
    /// </summary>
    public struct AnimationPose
    {
        public AnimationPose(
            float speed,
            float verticalSpeed,
            bool isGrounded,
            bool isBlocking,
            bool isDodging,
            bool isLockedOn,
            int attackType,
            bool isDead,
            bool isStunned,
            bool hitPulse,
            DodgeDirection dodgeDirection,
            LocomotionMode locomotion,
            BlockPhase blockPhase,
            bool justLanded)
        {
            Speed = speed;
            VerticalSpeed = verticalSpeed;
            IsGrounded = isGrounded;
            IsBlocking = isBlocking;
            IsDodging = isDodging;
            IsLockedOn = isLockedOn;
            AttackType = attackType;
            IsDead = isDead;
            IsStunned = isStunned;
            HitPulse = hitPulse;
            DodgeDirection = dodgeDirection;
            Locomotion = locomotion;
            BlockPhase = blockPhase;
            JustLanded = justLanded;
        }

        public float Speed { get; }

        public float VerticalSpeed { get; }

        public bool IsGrounded { get; }

        public bool IsBlocking { get; }

        public bool IsDodging { get; }

        public bool IsLockedOn { get; }

        public int AttackType { get; }

        public bool IsDead { get; }

        public bool IsStunned { get; }

        public bool HitPulse { get; }

        public DodgeDirection DodgeDirection { get; }

        public LocomotionMode Locomotion { get; }

        public BlockPhase BlockPhase { get; }

        public bool JustLanded { get; }
    }
}
