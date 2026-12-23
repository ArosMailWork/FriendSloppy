// The synced/saved appearance of a player: one body colour + one item id per slot ("" = none). Treat as immutable:
// use With/WithColor to get a changed copy. Add a slot by appending to CosmeticSlot (saves use the slot name).
using System;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics
{
    public enum CosmeticSlot
    {
        Hat,
        Clothes,
        Glasses,
        Necklace,
        Shoes,
        Hands,
        Face
    }

    [Serializable]
    public struct CosmeticLook
    {
        public static readonly int SlotCount = Enum.GetValues(typeof(CosmeticSlot)).Length;

        public Color32 color;  // body and hands; alpha 0 = not set yet
        public string[] items; // indexed by CosmeticSlot, may be null

        public bool HasColor => color.a != 0;

        public string Get(CosmeticSlot slot)
        {
            int i = (int)slot;
            return items != null && i >= 0 && i < items.Length ? items[i] ?? "" : "";
        }

        public CosmeticLook With(CosmeticSlot slot, string id)
        {
            var copy = new string[SlotCount];
            for (int i = 0; i < copy.Length; i++) copy[i] = Get((CosmeticSlot)i);
            copy[(int)slot] = id ?? "";
            return new CosmeticLook { color = color, items = copy };
        }

        public CosmeticLook WithColor(Color32 value) => new CosmeticLook { color = value, items = items };
    }
}
