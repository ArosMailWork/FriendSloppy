using System.Collections.Generic;
using NUnit.Framework;

namespace FriendSloppy.Features.Shop.Tests
{
    public class ShopLedgerTests
    {
        private readonly ShopSettings _settings = new ShopSettings();
        private readonly List<string> _unlocked = new List<string> { "hat.top" };

        [Test]
        public void TotalSkipsFreeOwnedAndDoubles() => Assert.AreEqual(400, ShopLedger.Total(
            new[] { "hat.cap", "hat.top", "hat.crown", "hat.crown", "shoes.boots" }, _settings, _unlocked));

        [Test]
        public void StockHoldsOnlyLockedItemsOnce()
        {
            var all = new[] { "hat.cap", "hat.top", "hat.crown", "shoes.boots", "shoes.boots" };
            List<string> stock = ShopLedger.PickStock(all, _settings, _unlocked, 6, new System.Random(1));
            CollectionAssert.AreEquivalent(new[] { "hat.crown", "shoes.boots" }, stock);
        }
    }
}
