// Pure paging rules of the wardrobe: one page shows one slot; a slot with more items than cells continues on the next
// page; an empty slot still gets one (empty) page; flipping wraps around.
using System.Collections.Generic;

namespace FriendSloppy.Features.Wardrobe
{
    public readonly struct WardrobePage
    {
        public readonly int slot;  // index of the slot
        public readonly int first; // index of the first item of this page within the slot
        public readonly int part;  // 0-based page number within the slot
        public readonly int parts; // pages this slot takes

        public WardrobePage(int slot, int part, int parts, int cells)
        {
            this.slot = slot;
            this.part = part;
            this.parts = parts;
            first = part * cells;
        }
    }

    public static class WardrobePages
    {
        /// <summary>itemCounts[slot] = number of items of that slot. cells must be at least 1.</summary>
        public static List<WardrobePage> Build(IReadOnlyList<int> itemCounts, int cells)
        {
            var pages = new List<WardrobePage>();
            for (int slot = 0; slot < itemCounts.Count; slot++)
            {
                int parts = itemCounts[slot] <= 0 ? 1 : (itemCounts[slot] + cells - 1) / cells;
                for (int part = 0; part < parts; part++) pages.Add(new WardrobePage(slot, part, parts, cells));
            }

            return pages;
        }

        public static int Wrap(int page, int count) => count <= 0 ? 0 : (page % count + count) % count;
    }
}
