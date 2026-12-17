using NUnit.Framework;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class BonfireRespawnTests
    {
        [Test]
        public void NewRecovery_UsesPlayerSpawn()
        {
            var recovery = new FallRecovery();

            Assert.IsTrue(recovery.UsesPlayerSpawn);
            Assert.AreEqual(0, recovery.BonfireId);
        }

        [Test]
        public void ActivateBonfire_ChangesTheRespawnPoint()
        {
            var site = new RespawnSite();
            var recovery = new FallRecovery(site);

            site.Activate(1);

            Assert.IsFalse(recovery.UsesPlayerSpawn);
            Assert.AreEqual(1, recovery.BonfireId);
        }

        [Test]
        public void ActivateBonfire_Again_KeepsTheSamePoint()
        {
            var site = new RespawnSite();
            var recovery = new FallRecovery(site);

            site.Activate(1);
            site.Activate(1);
            BonfireRest.Apply(site, 1, new CombatActor(1, CombatTuning.CreateDefault()));

            Assert.AreEqual(1, recovery.BonfireId);
            Assert.IsFalse(recovery.IsHandling);
        }

        [Test]
        public void Rest_FillsPoolsAndClearsTheSwing()
        {
            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.ReceiveHit(40f);
            Assert.IsTrue(actor.Stamina.TrySpend(30f));
            var site = new RespawnSite();

            BonfireRest.Apply(site, 1, actor);
            BonfireRest.Apply(site, 1, actor);

            Assert.AreEqual(1, site.BonfireId);
            Assert.AreEqual(actor.Health.Maximum, actor.Health.Current, 0.0001d);
            Assert.AreEqual(actor.Stamina.Maximum, actor.Stamina.Current, 0.0001d);
            Assert.IsFalse(actor.IsDead);
            Assert.AreEqual(CombatPhase.Idle, actor.Phase);
            Assert.IsFalse(actor.IsStunned);
        }

        [Test]
        public void FallRecovery_ReadsTheCheckpointAfterARest()
        {
            var site = new RespawnSite();
            var recovery = new FallRecovery(site);
            Assert.IsTrue(recovery.UsesPlayerSpawn);

            var actor = new CombatActor(1, CombatTuning.CreateDefault());
            actor.ReceiveHit(actor.Health.Maximum + 10f);
            BonfireRest.Apply(site, 1, actor);

            Assert.IsTrue(recovery.TryBegin());
            Assert.AreEqual(1, recovery.BonfireId);
            Assert.IsFalse(recovery.UsesPlayerSpawn);
            Assert.IsFalse(recovery.TryBegin());
            Assert.IsFalse(actor.IsDead);
        }
    }
}
