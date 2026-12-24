using NUnit.Framework;

namespace FriendSloppy.Features.Wardrobe.Tests
{
    public class WardrobePagesTests
    {
        [TestCase(0, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 3)]
        [TestCase(28, 4)]
        public void PagesPerCategory(int items, int pages) => Assert.AreEqual(pages, new WardrobePages(new[] { items }, 9).PageCount);

        [Test]
        public void FlippingWrapsInsideTheCategory()
        {
            var pages = new WardrobePages(new[] { 20, 5 }, 9);
            pages.Flip(-1);
            Assert.AreEqual(2, pages.Page);
            Assert.AreEqual(18, pages.First);
            pages.Flip(1);
            Assert.AreEqual(0, pages.Page);
            Assert.AreEqual(0, pages.Category);
        }

        [Test]
        public void FlippingASinglePageStaysThere()
        {
            var pages = new WardrobePages(new[] { 0 }, 9);
            pages.Flip(1);
            pages.Flip(-1);
            Assert.AreEqual(0, pages.Page);
        }

        [Test]
        public void SelectingACategoryOpensItsFirstPage()
        {
            var pages = new WardrobePages(new[] { 20, 10 }, 9);
            pages.Flip(1);
            pages.Select(1);
            Assert.AreEqual(1, pages.Category);
            Assert.AreEqual(0, pages.Page);
            Assert.AreEqual(2, pages.PageCount);

            pages.Flip(1);
            pages.Select(1); // the open tab again
            Assert.AreEqual(0, pages.Page);
        }

        [Test]
        public void SelectingAnUnknownCategoryDoesNothing()
        {
            var pages = new WardrobePages(new[] { 20 }, 9);
            pages.Flip(1);
            pages.Select(3);
            Assert.AreEqual(0, pages.Category);
            Assert.AreEqual(1, pages.Page);
        }

        [TestCase(7, 7, 0)]
        [TestCase(-1, 7, 6)]
        [TestCase(3, 7, 3)]
        [TestCase(1, 0, 0)]
        public void Wrap(int page, int count, int expected) => Assert.AreEqual(expected, WardrobePages.Wrap(page, count));
    }
}
