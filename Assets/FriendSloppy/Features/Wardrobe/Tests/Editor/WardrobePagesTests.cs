using NUnit.Framework;

namespace FriendSloppy.Features.Wardrobe.Tests
{
    public class WardrobePagesTests
    {
        [Test]
        public void OnePagePerSlot()
        {
            var pages = WardrobePages.Build(new[] { 3, 6 }, 6);
            Assert.AreEqual(2, pages.Count);
            Assert.AreEqual(1, pages[1].slot);
            Assert.AreEqual(0, pages[1].first);
            Assert.AreEqual(1, pages[1].parts);
        }

        [Test]
        public void EmptySlotStillHasAPage()
        {
            var pages = WardrobePages.Build(new[] { 0, 2 }, 6);
            Assert.AreEqual(2, pages.Count);
            Assert.AreEqual(0, pages[0].slot);
        }

        [Test]
        public void ExtraItemsContinueOnAnotherPage()
        {
            var pages = WardrobePages.Build(new[] { 13, 1 }, 6);
            Assert.AreEqual(4, pages.Count);
            Assert.AreEqual(12, pages[2].first);
            Assert.AreEqual(2, pages[2].part);
            Assert.AreEqual(3, pages[2].parts);
            Assert.AreEqual(1, pages[3].slot);
        }

        [TestCase(7, 7, 0)]
        [TestCase(-1, 7, 6)]
        [TestCase(3, 7, 3)]
        [TestCase(1, 0, 0)]
        public void FlippingWraps(int page, int count, int expected) => Assert.AreEqual(expected, WardrobePages.Wrap(page, count));
    }
}
