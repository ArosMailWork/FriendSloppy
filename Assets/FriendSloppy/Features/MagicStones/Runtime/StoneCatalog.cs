// MagicStones feature: the travelling item prefabs that can be spawned at runtime (starting gift, stand, scene change). Built by
// MagicStonesBuilder into Generated/Resources/StoneCatalog.asset. A new stone: add it there.
using FriendSloppy.Features.HandItems;
using UnityEngine;
using UnityEngine.Serialization;

namespace FriendSloppy.Features.MagicStones
{
    public class StoneCatalog : ScriptableObject
    {
        [FormerlySerializedAs("stones")] public Item[] items; // stones + other travelling items; the index is the kind

        /// <summary>The built catalog, null when no builder has run.</summary>
        public static StoneCatalog Load() => Resources.Load<StoneCatalog>(nameof(StoneCatalog));

        public int KindOf(Item item)
        {
            for (int i = 0; i < items.Length; i++)
                if (items[i].GetType() == item.GetType()) return i;
            return -1;
        }
    }
}
