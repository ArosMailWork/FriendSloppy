using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Interaction;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.UI;

namespace FriendSloppy.App
{
    /// <summary>
    /// Glue between the local player's gameplay events (Interaction) and the presentation (UI panels, cursor,
    /// price/description canvases). Lives in the composition root so Interaction and Player never reference UI.
    /// </summary>
    public sealed class LocalPlayerBinder
    {
        private PlayerFeatureHost _host;
        private PlayerInteract _interact;
        private InteractionUIPanel _interactionPanel;
        private ItemPriceDisplayManager _priceDisplay;
        private ItemDescriptionDisplayManager _descriptionDisplay;

        public bool IsBound => _interact != null;

        /// <summary>Connects the local player's components to the UI owned by <paramref name="manager"/>.</summary>
        public void Bind(NetworkIdentity player, LocalManager manager)
        {
            Unbind();

            _interactionPanel = manager.interactionUIPanel;
            _priceDisplay = Object.FindFirstObjectByType<ItemPriceDisplayManager>();
            _descriptionDisplay = Object.FindFirstObjectByType<ItemDescriptionDisplayManager>();

            if (player.TryGetComponent(out PlayerInventory inventory))
            {
                if (_interactionPanel != null) _interactionPanel.SetPlayerInventory(inventory);
                if (manager.heldItemActionPanel != null) manager.heldItemActionPanel.SetPlayerInventory(inventory);
            }

            player.TryGetComponent(out _host);
            SetCamera(manager.mainCamera);
            SetCursor(CursorManager.CursorType.Default);

            if (!player.TryGetComponent(out _interact)) return;

            _interact.OnTargetInteractableChanged += OnTargetInteractableChanged;
            _interact.OnHoldProgressChanged += OnHoldProgressChanged;
            _interact.OnItemHoverStarted += OnItemHoverStarted;
            _interact.OnItemHoverEnded += OnItemHoverEnded;
            _interact.ViewCamera = manager.mainCamera;
        }

        public void Unbind()
        {
            if (_interact != null)
            {
                _interact.OnTargetInteractableChanged -= OnTargetInteractableChanged;
                _interact.OnHoldProgressChanged -= OnHoldProgressChanged;
                _interact.OnItemHoverStarted -= OnItemHoverStarted;
                _interact.OnItemHoverEnded -= OnItemHoverEnded;
            }

            _interact = null;
            _host = null;
            _interactionPanel = null;
            _priceDisplay = null;
            _descriptionDisplay = null;
        }

        /// <summary>Gives the bound player and world-space UI the (new) main camera.</summary>
        public void SetCamera(Camera camera)
        {
            if (_host != null) _host.SetViewCamera(camera);
            if (_interact != null) _interact.ViewCamera = camera;
            if (_descriptionDisplay != null) _descriptionDisplay.SetCamera(camera);
        }

        private void OnTargetInteractableChanged(IInteractable interactable)
        {
            bool usable = interactable != null && interactable.IsInteractable && interactable.MeetRequirements;

            if (_interactionPanel != null)
            {
                if (usable)
                {
                    _interactionPanel.SetItemNameText(interactable.InteractableName);
                    _interactionPanel.SetTooltip(interactable.TooltipMessage);
                    _interactionPanel.UpdateProgressBar(0f);
                }
                else
                {
                    _interactionPanel.ResetUI();
                }
            }

            SetCursor(usable ? MapCursor(interactable.CursorType) : CursorManager.CursorType.Default);
        }

        private void OnHoldProgressChanged(float progress)
        {
            if (_interactionPanel != null) _interactionPanel.UpdateProgressBar(progress);
        }

        private void OnItemHoverStarted(Item item)
        {
            if (_priceDisplay != null) _priceDisplay.ShowPriceForItem(item);
            if (_descriptionDisplay != null && item.ShouldShowHoverDescription) _descriptionDisplay.ShowDescriptionForItem(item);
        }

        private void OnItemHoverEnded(Item item)
        {
            if (_priceDisplay != null) _priceDisplay.HidePriceForItem(item);
            if (_descriptionDisplay != null) _descriptionDisplay.HideDescriptionForItem(item);
        }

        private static void SetCursor(CursorManager.CursorType type)
        {
            CursorManager cursor = MonoSingleton<CursorManager>.Instance;
            if (cursor != null) cursor.SetCursorType(type);
        }

        private static CursorManager.CursorType MapCursor(InteractionCursorType type) => type switch
        {
            InteractionCursorType.Interact => CursorManager.CursorType.Interact,
            InteractionCursorType.Forbidden => CursorManager.CursorType.Forbidden,
            InteractionCursorType.Speak => CursorManager.CursorType.Speak,
            InteractionCursorType.Play => CursorManager.CursorType.Play,
            InteractionCursorType.Custom => CursorManager.CursorType.Custom,
            InteractionCursorType.PointUI => CursorManager.CursorType.PointUI,
            InteractionCursorType.Lock => CursorManager.CursorType.Lock,
            InteractionCursorType.Unlock => CursorManager.CursorType.Unlock,
            _ => CursorManager.CursorType.Default
        };
    }
}
