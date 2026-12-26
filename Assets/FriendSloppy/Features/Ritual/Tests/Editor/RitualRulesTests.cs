// Ritual feature: EditMode tests of the pure rules. Add a test with every new rule.
using System;
using System.Linq;
using NUnit.Framework;

namespace FriendSloppy.Features.Ritual.Tests
{
    public class RitualRulesTests
    {
        [TestCase(9, 10, 2, 2, false)]
        [TestCase(10, 10, 1, 2, false)]
        [TestCase(10, 10, 2, 2, true)]
        [TestCase(12, 10, 0, 0, true)]
        public void IsReady(int mana, int quota, int done, int total, bool expected) =>
            Assert.AreEqual(expected, RitualRules.IsReady(mana, quota, done, total));

        [TestCase(true, false, 100d, RitualOutcome.Running)] // ready is not finished
        [TestCase(false, true, 100d, RitualOutcome.Running)]
        [TestCase(true, true, 1d, RitualOutcome.Success)]
        [TestCase(true, false, 0d, RitualOutcome.Failure)]
        [TestCase(true, true, 0d, RitualOutcome.Failure)]
        [TestCase(false, false, -1d, RitualOutcome.Failure)]
        public void Evaluate(bool ready, bool finish, double left, RitualOutcome expected) =>
            Assert.AreEqual(expected, RitualRules.Evaluate(ready, finish, left));

        // mana/10, sides/2, sacrifices/3 -> state of the four rows
        [TestCase(0, 0, 0, "Current Current Later Later")]
        [TestCase(10, 1, 0, "Done Current Later Later")]
        [TestCase(12, 2, 1, "Done Done Current Later")]
        [TestCase(10, 2, 3, "Done Done Done Current")]
        [TestCase(8, 2, 3, "Current Done Done Later")] // mana spent again: the tick comes off
        public void ChecklistStates(int mana, int sides, int given, string expected) => Assert.AreEqual(expected,
            string.Join(" ", RitualRules.Checklist(mana, 10, sides, 2, given, 3).Select(row => row.State)));

        [Test]
        public void ChecklistProgressAndEmptySteps()
        {
            ChecklistRow[] rows = RitualRules.Checklist(45, 105, 1, 2, 0, 0);
            Assert.AreEqual("45/105", rows[0].Progress);
            Assert.AreEqual("1/2", rows[1].Progress);
            Assert.AreEqual(ChecklistState.Hidden, rows[2].State);
            Assert.AreEqual("", rows[3].Progress);
        }

        [TestCase(10, 10, true)]
        [TestCase(10, 0, true)]
        [TestCase(9, 10, false)]
        [TestCase(10, -1, false)]
        public void CanSpend(int mana, int amount, bool expected) => Assert.AreEqual(expected, RitualRules.CanSpend(mana, amount));

        [TestCase(72, 60, 5, 60)]
        [TestCase(60, 60, 5, 0)]
        [TestCase(40, 60, 5, 0)]
        public void Reward(int mana, int quota, int perMana, int expected) =>
            Assert.AreEqual(expected, RitualRules.Reward(mana, quota, perMana));

        [TestCase(10, 10, 2f, 10)]   // gentle
        [TestCase(10, 10, 3.5f, 10)] // exactly the minimum speed
        [TestCase(10, 10, 3.6f, 9)]  // any counted hit costs at least 1
        [TestCase(10, 10, 8.5f, 7)]  // harder costs more
        [TestCase(10, 10, 99f, 2)]   // floor: 20 %
        [TestCase(15, 15, 99f, 3)]
        [TestCase(2, 10, 99f, 2)]    // already at the floor
        [TestCase(1, 1, 99f, 1)]     // never below 1
        [TestCase(0, 0, 99f, 0)]
        public void ManaAfterImpact(int current, int start, float speed, int expected) =>
            Assert.AreEqual(expected, RitualRules.ManaAfterImpact(current, start, speed, 3.5f, 0.06f, 20));

        [TestCase(0.2f, 1)]
        [TestCase(1f, 2)]
        [TestCase(12.25f, 25)]
        [TestCase(500f, 100)]
        public void ManaForMass(float kg, int expected) => Assert.AreEqual(expected, RitualRules.ManaForMass(kg));

        [TestCase(0, 5, 1)]
        [TestCase(2, 5, 2)]
        [TestCase(9, 5, 3)]
        [TestCase(3, 2, 2)]
        [TestCase(2, 0, 0)]
        public void ClampSideCount(int requested, int spots, int expected) =>
            Assert.AreEqual(expected, RitualRules.ClampSideCount(requested, spots));

        [Test]
        public void PickIndices_DifferentAndInRange()
        {
            var random = new Random(7);
            for (int run = 0; run < 50; run++)
            {
                int[] picked = RitualRules.PickIndices(3, 5, random);
                Assert.AreEqual(3, picked.Distinct().Count());
                Assert.IsTrue(picked.All(i => i >= 0 && i < 5));
            }
        }

        [Test]
        public void PickIndices_CanPickEverySpot()
        {
            var random = new Random(3);
            var seen = Enumerable.Range(0, 100).SelectMany(_ => RitualRules.PickIndices(1, 4, random)).Distinct();
            Assert.AreEqual(4, seen.Count());
            Assert.AreEqual(0, RitualRules.PickIndices(2, 0, random).Length);
        }

        [Test]
        public void StepDraw_FillsAndStopsAtOne()
        {
            Assert.AreEqual(0.5f, RitualRules.StepDraw(0f, 1.5f, 3f), 1e-5f);
            Assert.AreEqual(1f, RitualRules.StepDraw(0.9f, 1f, 3f));
            Assert.AreEqual(1f, RitualRules.StepDraw(0f, 0.01f, 0f));
        }

        [TestCase(300d, "05:00")]
        [TestCase(59.2d, "01:00")]
        [TestCase(0.1d, "00:01")]
        [TestCase(-3d, "00:00")]
        public void FormatTime(double seconds, string expected) => Assert.AreEqual(expected, RitualRules.FormatTime(seconds));

        [Test]
        public void SacrificeStageComesBetweenGatheringAndReady()
        {
            Assert.AreEqual(RitualStage.Gathering, RitualRules.Stage(9, 10, 1, 1, 0, 2), "no quota");
            Assert.AreEqual(RitualStage.Gathering, RitualRules.Stage(10, 10, 0, 1, 0, 2), "circle open");
            Assert.AreEqual(RitualStage.Sacrifice, RitualRules.Stage(10, 10, 1, 1, 1, 2));
            Assert.AreEqual(RitualStage.Ready, RitualRules.Stage(10, 10, 1, 1, 2, 2));
            Assert.AreEqual(RitualStage.Gathering, RitualRules.Stage(9, 10, 1, 1, 2, 2), "spent mana pauses the round");
        }

        [Test]
        public void SacrificeCountStaysInRange()
        {
            var random = new System.Random(1);
            for (int i = 0; i < 50; i++) Assert.That(RitualRules.PickSacrifices(1, 3, random), Is.InRange(1, 3));
            Assert.AreEqual(2, RitualRules.PickSacrifices(2, 2, random));
        }

        [Test]
        public void LostOnlyWhenNobodyCanAct()
        {
            Assert.IsTrue(RitualRules.AnyCanAct(new[] { false, true }));
            Assert.IsFalse(RitualRules.AnyCanAct(new[] { false, false }));
            Assert.IsTrue(RitualRules.AnyCanAct(new bool[0]), "nobody connected");
        }
    }
}
