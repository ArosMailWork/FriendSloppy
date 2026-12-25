// MagicStones feature: what the server keeps of each player's travelling items (stones, rope) between scenes (pure, EditMode tested).
using FriendSloppy.Features.HandItems;
using System.Collections.Generic;

namespace FriendSloppy.Features.MagicStones
{
    /// <summary>Travelling items per player key. A key is "joined" from its first Join until Forget or Clear.</summary>
    public sealed class ItemStore<TKey>
    {
        private readonly Dictionary<TKey, List<SavedItem>> _kept = new Dictionary<TKey, List<SavedItem>>();

        /// <summary>True only the first time (the player gets the starting gift); otherwise kept is what was saved.</summary>
        public bool Join(TKey key, out List<SavedItem> kept)
        {
            if (_kept.TryGetValue(key, out kept)) return false;
            _kept[key] = kept = new List<SavedItem>();
            return true;
        }

        public void Save(TKey key, List<SavedItem> stones)
        {
            if (_kept.ContainsKey(key)) _kept[key] = stones;
        }

        public void Forget(TKey key) => _kept.Remove(key);

        public void Clear() => _kept.Clear();
    }
}
