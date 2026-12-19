using System;
using TheLastBeacon.Application.Events;
using TheLastBeacon.Application.Sessions;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Domain.States;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Infrastructure.Input;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Enemy;

namespace TheLastBeacon.Presentation.Composition
{
    /// <summary>
    /// Composition root. This is the only place that constructs concrete
    /// services, combat actors, the enemy brain, the encounter roster, and the playable body.
    /// </summary>
    public static class GameComposer
    {
        public const int PlayerCombatId = 1;
        public const int EnemyCombatId = 2;
        public const int FirstMinionId = 3;
        public const int MinionCount = 3;

        /// <summary>The first lesser foe on the route, alone on the switchback, is the brute.</summary>
        public const int BruteIndex = 0;

        public static GameSession Compose()
        {
            var events = new DomainEventBus();
            var stateMachine = new StateMachine();
            var input = new PlayerInputAdapter();
            return new GameSession(events, stateMachine, input);
        }

        public static PlayableWorld BuildPlayable(GameSession session, bool showTitle = false)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            var playerCombat = new CombatActor(PlayerCombatId, CombatTuning.CreateDefault());
            var enemyCombatTuning = CombatTuning.CreateEnemy();
            var enemyPerception = EnemyTuning.CreateDefault();
            if (enemyPerception.AttackStaminaCost != enemyCombatTuning.LightAttack.StaminaCost)
            {
                throw new InvalidOperationException(
                    "Enemy perception stamina cost does not match the enemy light swing.");
            }

            if (enemyPerception.HeavyStaminaCost != enemyCombatTuning.HeavyAttack.StaminaCost)
            {
                throw new InvalidOperationException(
                    "Enemy heavy stamina cost does not match the enemy heavy swing.");
            }

            var enemyCombat = new CombatActor(EnemyCombatId, enemyCombatTuning);
            var enemyBrain = new EnemyBrain(enemyCombat, enemyPerception);

            var minionTuning = CombatTuning.CreateMinion();
            var minionPerception = EnemyTuning.CreateMinion();
            var bruteTuning = CombatTuning.CreateBrute();
            var brutePerception = EnemyTuning.CreateBrute();
            if (minionPerception.AttackStaminaCost != minionTuning.LightAttack.StaminaCost
                || minionPerception.HeavyStaminaCost != minionTuning.HeavyAttack.StaminaCost
                || brutePerception.AttackStaminaCost != bruteTuning.LightAttack.StaminaCost
                || brutePerception.HeavyStaminaCost != bruteTuning.HeavyAttack.StaminaCost)
            {
                throw new InvalidOperationException(
                    "Minion perception stamina costs do not match the minion swings.");
            }

            var minionCombats = new CombatActor[MinionCount];
            var minionBrains = new EnemyBrain[MinionCount];
            for (int i = 0; i < MinionCount; i++)
            {
                bool brute = i == BruteIndex;
                minionCombats[i] = new CombatActor(FirstMinionId + i, brute ? bruteTuning : minionTuning);
                minionBrains[i] = new EnemyBrain(minionCombats[i], brute ? brutePerception : minionPerception);
            }

            var playerMotion = new CombatMotionSettings();
            var enemyHits = new CombatMotionSettings(0f, 0.65f, 0.9f, 1f);
            return PlayableWorldBuilder.Build(
                session,
                playerCombat,
                playerMotion,
                enemyBrain,
                enemyCombat,
                enemyHits,
                new EnemyMotionSettings(),
                enemyPerception,
                new RespawnSite(),
                new EncounterRoster(),
                minionCombats,
                minionBrains,
                showTitle);
        }
    }
}
