// Numbers of the team shop, edited on the TeamShop component: starting money, free items, prices.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Features.Shop
{
    [Serializable]
    public class ShopSettings
    {
        [Serializable]
        public struct Price
        {
            public string id;   // cosmetic item id, e.g. "hat.crown"
            public int amount;
        }

        public int startMoney = 500;    // team wallet of a new save (GameManager.startMoney overrides it for tests)
        public int refreshCost = 5;     // price of one "refresh" press
        public int defaultPrice = 100;  // every item without its own price
        public bool saveProgress = true; // the host keeps wallet and unlocks between sessions

        public List<string> freeItems = new List<string> { "glasses.sunglasses", "hat.cap", "clothes.shirt" };
        public List<Price> prices = new List<Price> { new Price { id = "hat.crown", amount = 300 } }; // exceptions

        public bool IsFree(string id) => freeItems.Contains(id);

        public int PriceOf(string id)
        {
            foreach (Price price in prices)
                if (price.id == id) return price.amount;
            return defaultPrice;
        }
    }
}
