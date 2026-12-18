using TheLastBeacon.Domain.Enemy;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>
    /// Whether an enemy is hunting or fighting right now, as music and the boss bar see it.
    /// </summary>
    public static class EnemyEngagement
    {
        public static bool IsEngaged(EnemyBrain brain)
        {
            if (brain == null || brain.WantsReturn)
            {
                return false;
            }

            switch (brain.Mode)
            {
                case EnemyMode.Chase:
                case EnemyMode.Telegraph:
                case EnemyMode.Attack:
                case EnemyMode.Recovery:
                case EnemyMode.Stunned:
                    return true;
                default:
                    return false;
            }
        }
    }
}
