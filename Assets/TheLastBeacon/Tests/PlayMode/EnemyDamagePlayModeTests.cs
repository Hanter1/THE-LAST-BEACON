using System.Collections;
using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Composition;
using TheLastBeacon.Presentation.Enemy;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheLastBeacon.PlayModeTests
{
    /// <summary>
    /// Strikes the enemy that the arena builder placed and waits for its stun.
    /// </summary>
    public sealed class EnemyDamagePlayModeTests
    {
        [UnityTest]
        public IEnumerator Hit_ReducesHealth_AndEntersStunned()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            yield return null;

            Transform enemy = bootstrap.World.Root.transform.Find("TestEnemy");
            Assert.IsNotNull(enemy);
            CombatActor actor = enemy.GetComponentInChildren<Hurtbox>().Actor;
            float before = actor.Health.Current;

            DamageResult result = actor.ReceiveHit(12f);

            Assert.AreEqual(12f, result.HealthLost, 0.001d);
            Assert.IsFalse(result.Killed);
            Assert.AreEqual(before - 12f, actor.Health.Current, 0.001d);

            yield return null;
            yield return null;

            Assert.AreEqual(EnemyMode.Stunned, enemy.GetComponent<TestEnemy>().Brain.Mode);
            ArenaPlayModeHost.Destroy(bootstrap);
        }
    }
}
