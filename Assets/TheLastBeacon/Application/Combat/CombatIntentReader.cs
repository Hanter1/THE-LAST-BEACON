using System;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Application.Combat
{
    /// <summary>
    /// Copies LightAttack, HeavyAttack, Dodge, and Block off <see cref="IPlayerInput"/>.
    /// </summary>
    public static class CombatIntentReader
    {
        public static CombatIntent Read(IPlayerInput input)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            return new CombatIntent(
                input.LightAttackPressed,
                input.HeavyAttackPressed,
                input.DodgePressed,
                input.BlockHeld);
        }
    }
}
