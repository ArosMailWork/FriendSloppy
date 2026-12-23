// Data: every wearable item and the colour palette. Add an item = add an entry here (no code change); ids must be
// unique and never be renamed (they are saved and synced). Server-side validation lives here too.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics
{
    /// <summary>Where an item's prefab is placed.</summary>
    public enum CosmeticAnchor
    {
        Body,  // player root (pivot = centre of the capsule's lower sphere), turns with the body
        Head,  // centre of the capsule's upper sphere, follows look yaw and pitch
        Hands  // one copy on each hand, origin = hand centre, authored in metres
    }

    [Serializable]
    public class CosmeticItem
    {
        public string id;          // stable key, e.g. "hat.top"
        public string displayName; // shown by menus / the shop
        public CosmeticSlot slot;
        public GameObject prefab;  // visuals only, no colliders
        public CosmeticAnchor anchor;
        public bool wornByDefault; // new players start with it (first one per slot wins)
    }

    [CreateAssetMenu(menuName = "FriendSloppy/Cosmetics/Catalog", fileName = "CosmeticCatalog")]
    public class CosmeticCatalog : ScriptableObject
    {
        public List<CosmeticItem> items = new List<CosmeticItem>();
        public List<Color32> palette = new List<Color32>(); // the only colours a player may pick

        /// <summary>Null for empty or unknown ids.</summary>
        public CosmeticItem Find(string id) => string.IsNullOrEmpty(id) ? null : items.Find(i => i != null && i.id == id);

        /// <summary>True for "" (none) and for a known id that belongs to this slot.</summary>
        public bool IsValid(CosmeticSlot slot, string id)
        {
            if ((int)slot < 0 || (int)slot >= CosmeticLook.SlotCount) return false;
            if (string.IsNullOrEmpty(id)) return true;

            CosmeticItem item = Find(id);
            return item != null && item.slot == slot;
        }

        public bool IsPaletteColor(Color32 c) => palette.Exists(p => Same(p, c));

        public static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        /// <summary>Invalid items become none; a colour outside the palette is replaced by <paramref name="fallbackColor"/>.</summary>
        public CosmeticLook Sanitize(CosmeticLook look, Color32 fallbackColor)
        {
            var result = new CosmeticLook { color = IsPaletteColor(look.color) ? look.color : fallbackColor };
            for (int i = 0; i < CosmeticLook.SlotCount; i++)
            {
                var slot = (CosmeticSlot)i;
                string id = look.Get(slot);
                result = result.With(slot, IsValid(slot, id) ? id : "");
            }

            return result;
        }

        /// <summary>Look of a new player: the default items + the first palette colour nobody else wears.</summary>
        public CosmeticLook DefaultLook(ICollection<Color32> usedColors)
        {
            var look = new CosmeticLook();
            if (palette.Count > 0)
            {
                look.color = palette[(usedColors?.Count ?? 0) % palette.Count];
                foreach (Color32 c in palette)
                {
                    if (usedColors != null && Contains(usedColors, c)) continue;
                    look.color = c;
                    break;
                }
            }

            foreach (CosmeticItem item in items)
                if (item != null && item.wornByDefault && look.Get(item.slot) == "") look = look.With(item.slot, item.id);
            return look;
        }

        private static bool Contains(ICollection<Color32> colors, Color32 c)
        {
            foreach (Color32 other in colors)
                if (Same(other, c)) return true;
            return false;
        }
    }
}
