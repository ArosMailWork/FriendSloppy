// Rope feature: the hand item. It has no use of its own: with it selected, hold E on a knocked-out body (RopeHands).
// One rope ties once. It travels between maps like a magic stone.
using FriendSloppy.Features.HandItems;
using UnityEngine;

namespace FriendSloppy.Features.Rope
{
    public class RopeItem : Item, ITravellingItem
    {
        [SerializeField] private RopeSettings settings;

        public int ShopPrice => RopeSettings.Or(settings).price;

        public void ServerSave(ref SavedItem saved) { }

        public void ServerLoad(SavedItem saved) { }
    }
}
