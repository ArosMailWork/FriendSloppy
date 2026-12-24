// Pure shop rules: the team wallet, what is unlocked, buying and picking the goods on display.
using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendSloppy.Features.Shop
{
    public static class ShopLedger
    {
        /// <summary>Total price of the distinct, still locked items in the basket.</summary>
        public static int Total(IEnumerable<string> basket, ShopSettings settings, ICollection<string> unlocked) =>
            basket.Distinct().Where(id => !Owned(id, settings, unlocked)).Sum(settings.PriceOf);

        public static bool Owned(string id, ShopSettings settings, ICollection<string> unlocked) =>
            settings.IsFree(id) || unlocked.Contains(id);

        /// <summary>Random items nobody owns yet, at most <paramref name="count"/>, no doubles.</summary>
        public static List<string> PickStock(IEnumerable<string> all, ShopSettings settings, ICollection<string> unlocked,
            int count, Random random) =>
            all.Where(id => !Owned(id, settings, unlocked)).Distinct().OrderBy(_ => random.Next()).Take(count).ToList();
    }
}
