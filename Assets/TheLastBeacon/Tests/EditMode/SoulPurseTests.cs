using System;
using NUnit.Framework;
using TheLastBeacon.Domain.World;

namespace TheLastBeacon.EditModeTests
{
    public sealed class SoulPurseTests
    {
        [Test]
        public void Gain_AddsAndRejectsNonPositive()
        {
            var purse = new SoulPurse();
            purse.Gain(250);
            purse.Gain(250);
            Assert.AreEqual(500, purse.Carried);
            Assert.Throws<ArgumentOutOfRangeException>(() => purse.Gain(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => purse.Gain(-5));
        }

        [Test]
        public void Drop_LeavesEverythingAsAStain()
        {
            var purse = new SoulPurse();
            purse.Gain(250);
            Assert.AreEqual(0, purse.Drop());
            Assert.AreEqual(0, purse.Carried);
            Assert.IsTrue(purse.HasStain);
            Assert.AreEqual(250, purse.StainAmount);
            Assert.AreEqual(1, purse.StainsLeft);
        }

        [Test]
        public void Recover_ReturnsTheStainOnce()
        {
            var purse = new SoulPurse();
            purse.Gain(250);
            purse.Drop();
            purse.Gain(100);
            Assert.AreEqual(250, purse.Recover());
            Assert.AreEqual(350, purse.Carried);
            Assert.IsFalse(purse.HasStain);
            Assert.AreEqual(0, purse.Recover());
            Assert.AreEqual(350, purse.Carried);
        }

        [Test]
        public void DyingAgainBeforeRecovery_LosesTheOldStain()
        {
            var purse = new SoulPurse();
            purse.Gain(250);
            purse.Drop();
            purse.Gain(100);
            Assert.AreEqual(250, purse.Drop());
            Assert.AreEqual(100, purse.StainAmount);
            Assert.AreEqual(2, purse.StainsLeft);
        }

        [Test]
        public void DyingEmptyHanded_WipesTheStainAndLeavesNone()
        {
            var purse = new SoulPurse();
            purse.Gain(250);
            purse.Drop();
            Assert.AreEqual(250, purse.Drop());
            Assert.IsFalse(purse.HasStain);
            Assert.AreEqual(0, purse.StainAmount);
            Assert.AreEqual(1, purse.StainsLeft);
        }

        [Test]
        public void RestoreStain_PutsBackAKeptStainThatCanBeRecovered()
        {
            var purse = new SoulPurse();
            purse.Gain(40);
            purse.RestoreStain(300);
            Assert.AreEqual(40, purse.Carried);
            Assert.IsTrue(purse.HasStain);
            Assert.AreEqual(300, purse.StainAmount);
            Assert.AreEqual(1, purse.StainsLeft);
            Assert.AreEqual(300, purse.Recover());
            Assert.AreEqual(340, purse.Carried);
            Assert.Throws<ArgumentOutOfRangeException>(() => purse.RestoreStain(0));
        }
    }
}
