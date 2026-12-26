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

        /// <summary>Wallet of a new host session. <paramref name="test"/> above 0 wins over everything (test money).</summary>
        public static int StartMoney(int test, int? saved, int normal) => test > 0 ? test : saved ?? normal;

        /// <summary>What the team has now: the open shop's wallet, else the session's saved one, else what was paid
        /// before the first shop.</summary>
        public static int Wallet(int? shop, int? session, int pending) => shop ?? session ?? pending;

        public static bool Owned(string id, ShopSettings settings, ICollection<string> unlocked) =>
            settings.IsFree(id) || unlocked.Contains(id);

        /// <summary>Random items nobody owns yet, at most <paramref name="count"/>, no doubles.</summary>
        public static List<string> PickStock(IEnumerable<string> all, ShopSettings settings, ICollection<string> unlocked,
            int count, Random random) =>
            all.Where(id => !Owned(id, settings, unlocked)).Distinct().OrderBy(_ => random.Next()).Take(count).ToList();
    }
}
