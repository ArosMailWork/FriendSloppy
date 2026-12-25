using System.Collections.Generic;
using FriendSloppy.Features.HandItems;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones.Tests
{
    public class MagicRulesTests
    {
        [TestCase(SwapState.Held, SwapAction.Throw)]
        [TestCase(SwapState.Flying, SwapAction.Nothing)]
        [TestCase(SwapState.Stuck, SwapAction.Swap)]
        public void DecideSwap(SwapState state, SwapAction expected) => Assert.AreEqual(expected, MagicRules.DecideSwap(state));

        [Test]
        public void ThrownStoneFliesInAnArc()
        {
            Vector3 point = MagicRules.ArcPoint(Vector3.up, new Vector3(10f, 2f, 0f), 4f, 1f);
            Assert.That(Vector3.Distance(point, new Vector3(10f, 1f, 0f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void PracticeIsFree()
        {
            Assert.IsTrue(MagicRules.TrySpend(true, 5, true, _ => false));
            Assert.IsFalse(MagicRules.TrySpend(false, 5, true, _ => true));
            Assert.AreEqual(3, MagicRules.AfterUse(3, true));
        }

        [Test]
        public void StartingGiftOnlyOnce()
        {
            var store = new ItemStore<string>();
            Assert.IsTrue(store.Join("a", out _));
            Assert.IsFalse(store.Join("a", out _));
            Assert.IsTrue(store.Join("b", out _));
        }

        [Test]
        public void StoreKeepsStonesUntilThePlayerLeaves()
        {
            var store = new ItemStore<string>();
            store.Save("a", new List<SavedItem> { new SavedItem() });
            Assert.IsTrue(store.Join("a", out List<SavedItem> kept), "saving before joining is ignored");
            Assert.AreEqual(0, kept.Count);

            store.Save("a", new List<SavedItem> { new SavedItem { slot = 1, kind = 1, uses = 2, readyAt = 7d } });
            Assert.IsFalse(store.Join("a", out kept));
            Assert.AreEqual(1, kept.Count);
            Assert.AreEqual(2, kept[0].uses);
            Assert.AreEqual(1, kept[0].slot);

            store.Forget("a");
            Assert.IsTrue(store.Join("a", out kept));
            Assert.AreEqual(0, kept.Count);
        }

        [Test]
        public void ManaIsOnlyAskedForAfterTheChecks()
        {
            int asked = 0;
            Assert.IsFalse(MagicRules.TrySpend(false, 5, false, cost => { asked += cost; return true; }));
            Assert.AreEqual(0, asked);
            Assert.IsTrue(MagicRules.TrySpend(true, 5, false, cost => { asked += cost; return true; }));
            Assert.AreEqual(5, asked);
            Assert.IsFalse(MagicRules.TrySpend(true, 5, false, _ => false));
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
