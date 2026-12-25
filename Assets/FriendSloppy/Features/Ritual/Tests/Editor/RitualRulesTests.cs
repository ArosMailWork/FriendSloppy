// Ritual feature: EditMode tests of the pure rules. Add a test with every new rule.
using System;
using System.Linq;
using NUnit.Framework;

namespace FriendSloppy.Features.Ritual.Tests
{
    public class RitualRulesTests
    {
        [TestCase(9, 10, 2, 2, 100d, RitualOutcome.Running)]
        [TestCase(10, 10, 1, 2, 100d, RitualOutcome.Running)]
        [TestCase(10, 10, 2, 2, 100d, RitualOutcome.Success)]
        [TestCase(12, 10, 0, 0, 1d, RitualOutcome.Success)]
        [TestCase(10, 10, 2, 2, 0d, RitualOutcome.Failure)]
        [TestCase(0, 10, 0, 1, -1d, RitualOutcome.Failure)]
        public void Evaluate(int mana, int quota, int done, int total, double left, RitualOutcome expected) =>
            Assert.AreEqual(expected, RitualRules.Evaluate(mana, quota, done, total, left));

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
    }
}
