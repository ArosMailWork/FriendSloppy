// Base of the wardrobe's E targets. Plain MonoBehaviour on purpose: everything here is local to one player, so nothing
// is sent over the network (InteractableBase would send hover and press commands).
using System;
using FriendSloppy.Features.Interact;
using FriendSloppy.VFX;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public abstract class WardrobeInteractable : MonoBehaviour, IInteractable
    {
        private string _name = "";
        private string _tooltip = "";
        private Outline _outline;

        public event Action<IInteractable> OnInteractableChanged;

        public float HoldDuration { get; set; }
        public bool HoldInteract { get; set; }
        public bool IsInteractable { get; set; } = true;
        public bool MeetRequirements { get; set; } = true;
        public bool IsBeingHovered { get; set; }
        public bool IsBeingHold { get; set; }
        public float HoldProgress { get; set; }
        public InteractionCursorType CursorType { get; set; } = InteractionCursorType.Interact;

        public string TooltipMessage
        {
            get => _tooltip;
            set => SetText(ref _tooltip, value);
        }

        public string InteractableName
        {
            get => _name;
            set => SetText(ref _name, value);
        }

        /// <summary>The object whose meshes glow yellow when aimed at (call again after those meshes were replaced).</summary>
        protected void SetOutlineTarget(GameObject target)
        {
            _outline = target == null ? null : target.AddComponent<Outline>();
            if (_outline == null) return;

            _outline.OutlineMode = Outline.Mode.OutlineAll;
            _outline.OutlineColor = Color.yellow;
            _outline.OutlineWidth = 5f;
            _outline.enabled = IsBeingHovered;
        }

        public void OnHover(PlayerInteract playerInteract) => Hover(true);

        public void OnHoverExit(PlayerInteract playerInteract) => Hover(false);

        public abstract void OnInteract(PlayerInteract playerInteract);

        // Nothing happens on the server and there is no hold interaction.
        public void ServerOnHover(PlayerInteract playerInteract) { }
        public void ServerOnHoverExit(PlayerInteract playerInteract) { }
        public void OnHold(PlayerInteract playerInteract) { }
        public void ServerOnHold(PlayerInteract playerInteract) { }
        public void OnHoldExit(PlayerInteract playerInteract) { }
        public void ServerOnHoldExit(PlayerInteract playerInteract) { }
        public void ServerOnInteract(PlayerInteract playerInteract) { }
        public void RpcOnInteract(PlayerInteract playerInteract) { }

        private void Hover(bool hovered)
        {
            IsBeingHovered = hovered;
            if (_outline != null) _outline.enabled = hovered;
        }

        private void SetText(ref string field, string value)
        {
            if (field == value) return;

            field = value;
            OnInteractableChanged?.Invoke(this);
        }

        protected virtual void OnDestroy() => OnInteractableChanged = null;
    }
}
