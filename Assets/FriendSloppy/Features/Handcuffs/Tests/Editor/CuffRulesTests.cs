// All-cuffed and hold-to-free rules.
using NUnit.Framework;

namespace FriendSloppy.Features.Handcuffs.Tests
{
    public class CuffRulesTests
    {
        [Test]
        public void AllCuffedNeedsEveryConnectedPlayer()
        {
            Assert.IsTrue(CuffRules.AllCuffed(new[] { true }), "alone: lost when caught");
            Assert.IsTrue(CuffRules.AllCuffed(new[] { true, true, true }));
            Assert.IsFalse(CuffRules.AllCuffed(new[] { true, false }));
            Assert.IsFalse(CuffRules.AllCuffed(new bool[0]), "nobody connected");
        }

        [Test]
        public void HoldMustLastLongEnough()
        {
            Assert.IsFalse(CuffRules.HoldDone(10d, 11d, 3f, 0.3f));
            Assert.IsTrue(CuffRules.HoldDone(10d, 12.9d, 3f, 0.3f));
        }
    }
}
