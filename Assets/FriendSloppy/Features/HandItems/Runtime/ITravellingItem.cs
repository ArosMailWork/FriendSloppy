// A hand item that travels with its player between scenes and is sold at the stand (magic stones, rope). The store is in
// Features/MagicStones (StonePersistence): add the prefab to its catalog and implement this.
namespace FriendSloppy.Features.HandItems
{
    public struct SavedItem
    {
        public int slot;      // inventory slot it goes back into
        public int kind;      // index in the catalog
        public int uses;      // durability left (swap stone)
        public double readyAt; // cooldown end, NetworkTime.time (hypnosis stone)
    }

    public interface ITravellingItem
    {
        /// <summary>Team money at the stand.</summary>
        int ShopPrice { get; }

        /// <summary>Server: write / read what has to survive a scene change.</summary>
        void ServerSave(ref SavedItem saved);
        void ServerLoad(SavedItem saved);
    }
}
