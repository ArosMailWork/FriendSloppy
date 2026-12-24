// Pure paging rules of the wardrobe: one category (cosmetic slot) is open at a time and has as many pages as its items
// need (an empty one keeps one empty page); flipping wraps around inside it; selecting a category opens its first page.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Features.Wardrobe
{
    public class WardrobePages
    {
        private readonly IReadOnlyList<int> _itemCounts;
        private readonly int _cells;

        /// <summary>itemCounts[category] = number of items in it. cells (per page) must be at least 1.</summary>
        public WardrobePages(IReadOnlyList<int> itemCounts, int cells)
        {
            _itemCounts = itemCounts;
            _cells = cells;
        }

        public int Category { get; private set; }
        public int Page { get; private set; } // 0-based, within the category
        public int PageCount => Math.Max(1, (_itemCounts[Category] + _cells - 1) / _cells);
        public int First => Page * _cells;    // index of the page's first item within the category

        public void Select(int category)
        {
            if (category < 0 || category >= _itemCounts.Count) return;

            Category = category;
            Page = 0;
        }

        public void Flip(int step) => Page = Wrap(Page + step, PageCount);

        public static int Wrap(int page, int count) => count <= 0 ? 0 : (page % count + count) % count;
    }
}
