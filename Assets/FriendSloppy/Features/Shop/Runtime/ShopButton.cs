// The counter's two buttons: buy what is in the basket, or refresh the goods.
using FriendSloppy.Features.Interact;
using UnityEngine;

namespace FriendSloppy.Features.Shop
{
    public class ShopButton : InteractableBase
    {
        [SerializeField] private TeamShop shop;
        [SerializeField] private bool refresh; // false = buy

        public override bool ClicksOnPress => true;

        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!IsPlayerInRange(playerInteract, transform.position, 5f)) return;

            if (refresh) shop.Refresh();
            else shop.Buy();
        }
    }
}
