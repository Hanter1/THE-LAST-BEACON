namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// One slot in a character controller. A slot with no clip stays empty.
    /// </summary>
    public enum AnimationClipRole
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Jump = 3,
        Fall = 4,
        Landing = 5,
        LightAttack = 6,
        HeavyAttack = 7,
        BlockStart = 8,
        BlockLoop = 9,
        BlockEnd = 10,
        DodgeForward = 11,
        DodgeBackward = 12,
        DodgeLeft = 13,
        DodgeRight = 14,
        HitReaction = 15,
        Stunned = 16,
        Death = 17
    }
}
