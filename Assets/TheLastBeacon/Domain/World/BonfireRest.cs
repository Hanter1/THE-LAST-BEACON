using System;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// One rest at a bonfire. It fills the player's pools, clears the swing,
    /// records that bonfire as the checkpoint, and restores every registered enemy.
    /// Calling it again does the same thing. A null roster restores only the player.
    /// </summary>
    public static class BonfireRest
    {
        public static void Apply(RespawnSite site, int bonfireId, CombatActor actor)
        {
            Apply(site, bonfireId, actor, null);
        }

        public static void Apply(
            RespawnSite site,
            int bonfireId,
            CombatActor actor,
            EncounterRoster encounters)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            site.Activate(bonfireId);
            actor.RestoreVitals();
            if (encounters != null)
            {
                encounters.RestoreAll();
            }
        }
    }
}
