using System.Collections.Generic;
using NUnit.Framework;

namespace FriendSloppy.Features.Shop.Tests
{
    public class ShopLedgerTests
    {
        private readonly ShopSettings _settings = new ShopSettings();
        private readonly List<string> _unlocked = new List<string> { "hat.top" };

        [Test]
        public void WalletPrefersShopThenSessionThenPendingPay()
        {
            Assert.AreEqual(70, ShopLedger.Wallet(70, 500, 30));
            Assert.AreEqual(500, ShopLedger.Wallet(null, 500, 30));
            Assert.AreEqual(30, ShopLedger.Wallet(null, null, 30));
            Assert.AreEqual(0, ShopLedger.Wallet(0, 500, 30));
        }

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

        [Test]
        public void TestMoneyWinsOverSavedWallet_ZeroTurnsItOff()
        {
            Assert.AreEqual(9999, ShopLedger.StartMoney(9999, 120, 500));
            Assert.AreEqual(9999, ShopLedger.StartMoney(9999, null, 500));
            Assert.AreEqual(120, ShopLedger.StartMoney(0, 120, 500));
            Assert.AreEqual(500, ShopLedger.StartMoney(0, null, 500));
        }

        [Test]
        public void RefreshCostsFive() => Assert.AreEqual(5, _settings.refreshCost);
    }
}
