// HUD part for the HandItems feature: throw-charge bar and held-item action list (via PlayerInventory), and the price / description
// canvases above an item the player looks at (needs PlayerInteract for the hover target). Does nothing for parts that are missing.
using UnityEngine;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.UI;

namespace FriendSloppy.App
{
    internal sealed class HandItemsHudBinding : IHudBinding
    {
        private PlayerInteract _interact;
        private ItemPriceDisplayManager _priceDisplay;
        private ItemDescriptionDisplayManager _descriptionDisplay;
        private Item _hoveredItem;

        public void Bind(PlayerContext context, LocalManager manager)
        {
            _priceDisplay = Object.FindFirstObjectByType<ItemPriceDisplayManager>();
            _descriptionDisplay = Object.FindFirstObjectByType<ItemDescriptionDisplayManager>();

            PlayerInventory inventory = context.Get<PlayerInventory>();
            if (inventory != null)
            {
                if (manager.interactionUIPanel != null) manager.interactionUIPanel.SetPlayerInventory(inventory);
                if (manager.heldItemActionPanel != null) manager.heldItemActionPanel.SetPlayerInventory(inventory);
            }

            _interact = context.Get<PlayerInteract>();
            if (_interact != null) _interact.OnTargetInteractableChanged += OnTargetInteractableChanged;
        }

        public void Unbind()
        {
            if (_interact != null) _interact.OnTargetInteractableChanged -= OnTargetInteractableChanged;
            HideHovered();

            _interact = null;
            _priceDisplay = null;
            _descriptionDisplay = null;
        }

        public void SetCamera(Camera camera)
        {
            if (_descriptionDisplay != null) _descriptionDisplay.SetCamera(camera);
        }

        // Show price/description for an item with a SpawnableSO, hide it when the target changes.
        private void OnTargetInteractableChanged(IInteractable interactable)
        {
            Item item = interactable as Item;
            if (item != null && item.spawnableSo == null) item = null;
            if (item == _hoveredItem) return;

            HideHovered();
            _hoveredItem = item;
            if (item == null) return;

            if (_priceDisplay != null) _priceDisplay.ShowPriceForItem(item);
            if (_descriptionDisplay != null && item.ShouldShowHoverDescription) _descriptionDisplay.ShowDescriptionForItem(item);
        }

        private void HideHovered()
        {
            if (_hoveredItem == null) return;

            if (_priceDisplay != null) _priceDisplay.HidePriceForItem(_hoveredItem);
            if (_descriptionDisplay != null) _descriptionDisplay.HideDescriptionForItem(_hoveredItem);
            _hoveredItem = null;
        }
    }
}
