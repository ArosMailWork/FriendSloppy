// MagicStones feature: the stone prefabs that can be spawned at runtime (starting gift, stand, scene change). Built by
// MagicStonesBuilder into Generated/Resources/StoneCatalog.asset. A new stone: add it there.
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class StoneCatalog : ScriptableObject
    {
        public MagicStone[] stones; // the index is the stone's kind

        /// <summary>The built catalog, null when no builder has run.</summary>
        public static StoneCatalog Load() => Resources.Load<StoneCatalog>(nameof(StoneCatalog));

        public int KindOf(MagicStone stone)
        {
            for (int i = 0; i < stones.Length; i++)
                if (stones[i].GetType() == stone.GetType()) return i;
            return -1;
        }
    }
}
