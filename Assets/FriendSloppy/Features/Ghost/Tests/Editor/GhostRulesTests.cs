// EditMode tests of the pure ghost rules: watched player, automatic revival, server store.
using NUnit.Framework;

namespace FriendSloppy.Features.Ghost.Tests
{
    public class GhostRulesTests
    {
        private static readonly uint[] Living = { 2, 5, 9 };

        [Test]
        public void PickStepsThroughTheLivingAndWraps()
        {
            Assert.AreEqual(9u, GhostRules.Pick(Living, 5, 1));
            Assert.AreEqual(2u, GhostRules.Pick(Living, 9, 1));
            Assert.AreEqual(2u, GhostRules.Pick(Living, 5, -1));
            Assert.AreEqual(9u, GhostRules.Pick(Living, 2, -1));
            Assert.AreEqual(5u, GhostRules.Pick(Living, 5, 0));
        }

        [Test]
        public void PickMovesOnWhenTheWatchedIsGone()
        {
            Assert.AreEqual(2u, GhostRules.Pick(Living, 0, 0));
            Assert.AreEqual(9u, GhostRules.Pick(Living, 7, 0));
            Assert.AreEqual(9u, GhostRules.Pick(Living, 7, 1));
            Assert.AreEqual(5u, GhostRules.Pick(Living, 7, -1));
            Assert.AreEqual(2u, GhostRules.Pick(Living, 11, 0));
            Assert.AreEqual(0u, GhostRules.Pick(new uint[0], 5, 1));
        }

        [Test]
        public void AutoRevivalNeedsAnUnbrokenWait()
        {
            var timer = new ReviveTimer();
            Assert.IsFalse(timer.Step(true, 2f, 3f));
            Assert.IsFalse(timer.Step(false, 2f, 3f)); // a living player showed up
            Assert.IsFalse(timer.Step(true, 2f, 3f));
            Assert.IsTrue(timer.Step(true, 1.5f, 3f));
            Assert.IsFalse(timer.Step(true, 1f, 3f));
        }

        [Test]
        public void StoreForgetsOnANewSession()
        {
            var store = new GhostStore<string>();
            store.BeginSession(1);
            store.Set("a", true);
            store.BeginSession(1);
            Assert.IsTrue(store.Contains("a"));
            store.BeginSession(2);
            Assert.IsFalse(store.Contains("a"));
        }

        [Test]
        public void RevivalSpotsAreSeparate()
        {
            for (int i = 0; i < 16; i++)
            for (int j = i + 1; j < 16; j++)
                Assert.Greater((GhostRules.RingSpot(i, 1.7f) - GhostRules.RingSpot(j, 1.7f)).magnitude, 0.8f);
        }
    }
}
