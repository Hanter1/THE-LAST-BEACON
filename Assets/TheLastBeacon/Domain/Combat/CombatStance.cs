namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// The pose the animator and the UI read. It is derived from the actor.
    /// It is not a second state machine.
    /// </summary>
    public enum CombatStance
    {
        Idle = 0,
        LightAttack = 1,
        HeavyAttack = 2,
        Blocking = 3,
        Dodging = 4,
        Stunned = 5,
        Dead = 6
    }

    public static class CombatStanceView
    {
        public static CombatStance Read(CombatActor actor)
        {
            if (actor == null)
            {
                throw new System.ArgumentNullException(nameof(actor));
            }

            if (actor.IsDead)
            {
                return CombatStance.Dead;
            }

            if (actor.IsStunned)
            {
                return CombatStance.Stunned;
            }

            if (actor.Phase == CombatPhase.Idle || actor.Kind == CombatKind.None)
            {
                return CombatStance.Idle;
            }

            if (actor.Kind == CombatKind.LightAttack)
            {
                return CombatStance.LightAttack;
            }

            if (actor.Kind == CombatKind.HeavyAttack)
            {
                return CombatStance.HeavyAttack;
            }

            if (actor.Kind == CombatKind.Block)
            {
                return CombatStance.Blocking;
            }

            if (actor.Kind == CombatKind.Dodge)
            {
                return CombatStance.Dodging;
            }

            return CombatStance.Idle;
        }
    }
}
