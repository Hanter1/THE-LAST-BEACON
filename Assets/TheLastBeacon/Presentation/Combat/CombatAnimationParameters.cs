namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Names the animator parameters a combat clip set is expected to expose.
    /// No controller asset is included. Clips are wired in the Editor.
    /// </summary>
    public static class CombatAnimationParameters
    {
        public const string Speed = "Speed";

        public const string IsGrounded = "IsGrounded";

        public const string IsBlocking = "IsBlocking";

        public const string IsDodging = "IsDodging";

        public const string IsLockedOn = "IsLockedOn";

        public const string AttackType = "AttackType";

        public const string HitReaction = "HitReaction";

        public const string IsDead = "IsDead";

        public const string VerticalSpeed = "VerticalSpeed";

        public const string DodgeDirection = "DodgeDirection";

        public const string IsStunned = "IsStunned";

        public const string Locomotion = "Locomotion";

        public const string BlockPhase = "BlockPhase";

        public const string JustLanded = "JustLanded";

        public const int AttackNone = 0;

        public const int AttackLight = 1;

        public const int AttackHeavy = 2;
    }
}
