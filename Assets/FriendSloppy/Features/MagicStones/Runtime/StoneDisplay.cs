// MagicStones feature: one display of the stone stand. E buys that stone for team money (TeamShop): into a free slot, else it
// drops in front of the buyer. Prices: MagicSettings. Built by MagicStonesBuilder.AddStoneStand.
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using FriendSloppy.Features.Shop;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class StoneDisplay : InteractableBase
    {
        private const float UseRange = 5f;      // server: farthest buyer (m)
        private const float DropAhead = 0.7f;   // a stone without a slot drops this far in front of the buyer (m)
        private const float DropHeight = 0.4f;

        [SerializeField] private MagicSettings settings;
        [SerializeField] private MagicStone stone;  // the prefab sold here
        [SerializeField] private string stoneName;
        [SerializeField] private TMP_Text label;

        private int Price => stone is SwapStone ? MagicSettings.Or(settings).swapPrice : MagicSettings.Or(settings).hypnosisPrice;

        public override bool ClicksOnPress => true;

        protected override void OnAwake()
        {
            base.OnAwake();
            label.text = $"{stoneName}\n${Price}";
            TooltipMessage = $"Press [E] to buy (${Price})";
        }

        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!IsPlayerInRange(playerInteract, transform.position, UseRange)) return;
            if (!playerInteract.TryGetComponent(out PlayerInventory inventory) || inventory.IsBlockedOnServer) return;

            TeamShop shop = TeamShop.Instance;
            StoneCatalog catalog = StoneCatalog.Load();
            if (!shop || !catalog) return;

            if (!shop.ServerTrySpend(Price))
            {
                TargetDenied(inventory.connectionToClient, Price);
                return;
            }

            int slot = inventory.EmptySlot;
            Transform buyer = inventory.transform;
            Vector3 front = buyer.position + buyer.forward * DropAhead + Vector3.up * DropHeight;
            MagicStone bought = StonePersistence.ServerSpawn(catalog.KindOf(stone), slot >= 0 ? buyer.position : front);
            if (bought && slot >= 0) bought.ServerGiveTo(inventory, slot);
        }

        [TargetRpc]
        private void TargetDenied(NetworkConnectionToClient conn, int price) => MagicMessage.Show($"Not enough money (${price})");
    }
}
