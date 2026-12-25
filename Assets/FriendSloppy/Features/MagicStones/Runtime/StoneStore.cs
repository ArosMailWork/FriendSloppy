// MagicStones feature: what the server keeps of each player's stones between scenes (pure, EditMode tested).
using System.Collections.Generic;

namespace FriendSloppy.Features.MagicStones
{
    public struct SavedStone
    {
        public int slot;      // inventory slot it goes back into
        public int kind;      // index in StoneCatalog
        public int uses;      // durability left (swap)
        public double readyAt; // cooldown end, NetworkTime.time (hypnosis)
    }

    /// <summary>Stones per player key. A key is "joined" from its first Join until Forget or Clear.</summary>
    public sealed class StoneStore<TKey>
    {
        private readonly Dictionary<TKey, List<SavedStone>> _kept = new Dictionary<TKey, List<SavedStone>>();

        /// <summary>True only the first time (the player gets the starting gift); otherwise kept is what was saved.</summary>
        public bool Join(TKey key, out List<SavedStone> kept)
        {
            if (_kept.TryGetValue(key, out kept)) return false;
            _kept[key] = kept = new List<SavedStone>();
            return true;
        }

        public void Save(TKey key, List<SavedStone> stones)
        {
            if (_kept.ContainsKey(key)) _kept[key] = stones;
        }

        public void Forget(TKey key) => _kept.Remove(key);

        public void Clear() => _kept.Clear();
    }
}
