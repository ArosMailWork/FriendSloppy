// HUD part for the Interact feature: target name/tooltip/hold bar in InteractionUIPanel and the cursor icon.
// Needs PlayerInteract on the player; does nothing without it.
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.UI;

namespace FriendSloppy.App
{
    internal sealed class InteractHudBinding : IHudBinding
    {
        private PlayerInteract _interact;
        private InteractionUIPanel _panel;

        public void Bind(PlayerContext context, LocalManager manager)
        {
            _panel = manager.interactionUIPanel;
            SetCursor(CursorManager.CursorType.Default);

            _interact = context.Get<PlayerInteract>();
            if (_interact == null) return;

            _interact.OnTargetInteractableChanged += OnTargetInteractableChanged;
            _interact.OnHoldProgressChanged += OnHoldProgressChanged;
        }

        public void Unbind()
        {
            if (_interact != null)
            {
                _interact.OnTargetInteractableChanged -= OnTargetInteractableChanged;
                _interact.OnHoldProgressChanged -= OnHoldProgressChanged;
            }

            _interact = null;
            _panel = null;
        }

        public void SetCamera(Camera camera)
        {
            // The interaction ray reads the camera from PlayerContext.ViewCamera (set by LocalPlayerBinder), nothing to do here.
        }

        private void OnTargetInteractableChanged(IInteractable interactable)
        {
            bool usable = interactable != null && interactable.IsInteractable && interactable.MeetRequirements;

            if (_panel != null)
            {
                if (usable)
                {
                    _panel.SetItemNameText(interactable.InteractableName);
                    _panel.SetTooltip(interactable.TooltipMessage);
                    _panel.UpdateProgressBar(0f);
                }
                else
                {
                    _panel.ResetUI();
                }
            }

            SetCursor(usable ? MapCursor(interactable.CursorType) : CursorManager.CursorType.Default);
        }

        private void OnHoldProgressChanged(float progress)
        {
            if (_panel != null) _panel.UpdateProgressBar(progress);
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
