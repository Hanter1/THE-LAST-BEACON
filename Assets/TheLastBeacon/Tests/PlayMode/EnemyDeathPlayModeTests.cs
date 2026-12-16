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
    /// Empties the arena enemy's health and waits until the brain is dead.
    /// </summary>
    public sealed class EnemyDeathPlayModeTests
    {
        [UnityTest]
        public IEnumerator LethalHit_KillsTheEnemy()
        {
            GameBootstrap bootstrap = ArenaPlayModeHost.Create();
            yield return null;

            Transform enemy = bootstrap.World.Root.transform.Find("TestEnemy");
            Assert.IsNotNull(enemy);
            CombatActor actor = enemy.GetComponentInChildren<Hurtbox>().Actor;

            DamageResult result = actor.ReceiveHit(actor.Health.Current);

            Assert.IsTrue(result.Killed);
            Assert.IsTrue(actor.IsDead);
            Assert.AreEqual(0f, actor.Health.Current, 0.001d);

            yield return null;
            yield return null;

            Assert.AreEqual(EnemyMode.Dead, enemy.GetComponent<TestEnemy>().Brain.Mode);
            ArenaPlayModeHost.Destroy(bootstrap);
        }
    }
}
