using NUnit.Framework;

namespace FriendSloppy.Features.Rope.Tests
{
    public class RopeRulesTests
    {
        [Test]
        public void TyingNeedsARopeAndAKnockedOutBody()
        {
            Assert.AreEqual(RopeAction.Tie, RopeRules.Decide(true, true, false));
            Assert.AreEqual(RopeAction.None, RopeRules.Decide(true, false, false), "standing");
            Assert.AreEqual(RopeAction.None, RopeRules.Decide(false, true, false), "no rope");
            Assert.AreEqual(RopeAction.Untie, RopeRules.Decide(false, true, true));
        }

        [Test]
        public void TieTimer()
        {
            Assert.IsFalse(RopeRules.Expired(0d, 100d), "not tied");
            Assert.IsFalse(RopeRules.Expired(100d, 99.9d));
            Assert.IsTrue(RopeRules.Expired(100d, 100d));
            Assert.AreEqual(90, RopeRules.SecondsLeft(100d, 10d));
            Assert.AreEqual(1, RopeRules.SecondsLeft(100d, 99.5d));
            Assert.IsFalse(RopeRules.HoldDone(10d, 11d, 1.5f, 0.25f));
            Assert.IsTrue(RopeRules.HoldDone(10d, 11.3d, 1.5f, 0.25f));
        }

        [Test]
        public void DefaultNumbers()
        {
            RopeSettings settings = RopeSettings.Or(null);
            Assert.AreEqual(100, settings.price);
            Assert.AreEqual(90f, settings.tiedSeconds);
        }
    }
}
