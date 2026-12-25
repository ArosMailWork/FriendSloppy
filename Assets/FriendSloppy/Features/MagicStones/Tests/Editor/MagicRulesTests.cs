using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones.Tests
{
    public class MagicRulesTests
    {
        [TestCase(0u, 0u, SwapAction.Nothing)]
        [TestCase(0u, 5u, SwapAction.Choose)]
        [TestCase(5u, 0u, SwapAction.Swap)]
        [TestCase(5u, 5u, SwapAction.Swap)]
        [TestCase(5u, 7u, SwapAction.Choose)]
        public void DecideSwap(uint chosen, uint aimed, SwapAction expected) =>
            Assert.AreEqual(expected, MagicRules.DecideSwap(chosen, aimed));

        [Test]
        public void ManaIsOnlyAskedForAfterTheChecks()
        {
            int asked = 0;
            Assert.IsFalse(MagicRules.TrySpend(false, 5, cost => { asked += cost; return true; }));
            Assert.AreEqual(0, asked);
            Assert.IsTrue(MagicRules.TrySpend(true, 5, cost => { asked += cost; return true; }));
            Assert.AreEqual(5, asked);
            Assert.IsFalse(MagicRules.TrySpend(true, 5, _ => false));
        }

        [Test]
        public void DurabilityRunsOut()
        {
            int uses = 3;
            for (int i = 0; i < 2; i++) uses = MagicRules.AfterUse(uses);
            Assert.IsFalse(MagicRules.IsBroken(uses));
            Assert.IsTrue(MagicRules.IsBroken(MagicRules.AfterUse(uses)));
        }

        [Test]
        public void CooldownCountsDownToZero()
        {
            Assert.AreEqual(30f, MagicRules.CooldownLeft(50d, 20d));
            Assert.AreEqual(0f, MagicRules.CooldownLeft(50d, 60d));
        }

        [Test]
        public void GateKicksAlongItsForwardFromBothSides()
        {
            Vector3 outward = MagicRules.Outward(Quaternion.Euler(0f, 270f, 0f));
            Assert.That(Vector3.Distance(outward, Vector3.left), Is.LessThan(1e-4f));
            // A point inside the room is moved outside, one already outside stays.
            Assert.That(Vector3.Distance(MagicRules.PushOut(new Vector3(1f, 1f, 0f), Vector3.zero, outward, 0.5f),
                new Vector3(-0.5f, 1f, 0f)), Is.LessThan(1e-4f));
            Assert.AreEqual(new Vector3(-2f, 1f, 0f), MagicRules.PushOut(new Vector3(-2f, 1f, 0f), Vector3.zero, outward, 0.5f));
        }

        [Test]
        public void GateCatchesFastMoversButNotTeleports()
        {
            var box = new Bounds(Vector3.up, new Vector3(2f, 2f, 1f));
            Assert.IsTrue(MagicRules.Crosses(new Vector3(0f, 1f, -1f), new Vector3(0f, 1f, 1f), box, 3f));
            Assert.IsFalse(MagicRules.Crosses(new Vector3(0f, 1f, -5f), new Vector3(0f, 1f, 5f), box, 3f));
            Assert.IsFalse(MagicRules.Crosses(new Vector3(2f, 1f, -1f), new Vector3(2f, 1f, 1f), box, 3f));
        }
    }
}
