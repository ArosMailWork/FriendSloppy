using NUnit.Framework;

namespace FriendSloppy.Features.HandItems.Tests
{
    public class SlotRulesTests
    {
        [TestCase(0, false, false, false, 0)]
        [TestCase(1, false, true, false, 1)]
        [TestCase(0, true, false, false, 1)]
        [TestCase(1, true, false, false, 0)]
        [TestCase(1, true, true, false, 1)]  // both full: swap with the selected one
        [TestCase(0, true, true, true, -1)]  // reserved slot keeps its item
        [TestCase(0, true, false, true, 1)]  // the other slot still takes it
        public void PickUpSlot(int selected, bool selectedFull, bool otherFull, bool reserved, int expected) =>
            Assert.AreEqual(expected, SlotRules.PickUpSlot(selected, selectedFull, otherFull, reserved));

        [TestCase(0, 1, 1)]
        [TestCase(1, 1, 0)]
        [TestCase(0, -1, 1)]
        [TestCase(1, -1, 0)]
        public void ScrollWraps(int selected, int direction, int expected) =>
            Assert.AreEqual(expected, SlotRules.Step(selected, direction));

        [TestCase(0, false, false, 0)]
        [TestCase(0, true, false, 1)]
        [TestCase(0, true, true, -1)]
        public void EmptySlot(int selected, bool selectedFull, bool otherFull, int expected) =>
            Assert.AreEqual(expected, SlotRules.EmptySlot(selected, selectedFull, otherFull));
    }
}
