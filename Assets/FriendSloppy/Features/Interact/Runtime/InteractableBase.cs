// Interact feature: base class for anything the player can look at and press E on (door, button, item...). Derive from it and
// override ServerOnInteract (authoritative action) / RpcOnInteract (feedback on every client). Commands are validated with IsSenderValid.
using System;
using System.Collections.Generic;
using FriendSloppy.VFX;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Interact
{
    public class InteractableBase : NetworkBehaviour, IInteractable
    {
        [SerializeField] private bool isInteractable = true;
        [SerializeField] private bool meetRequirements = true;
        [SerializeField] private string tooltipMessage = "Press [E] to Interact";
        [SerializeField] private string interactableName = "Item";
        [SerializeField] private InteractionCursorType cursorType = InteractionCursorType.Interact;

        private Outline _outline;

        public event Action<IInteractable> OnInteractableChanged;

        /// <summary>False = no hand press animation when pressed (e.g. pick-up items). Read by PlayerInteract.</summary>
        public virtual bool PlaysPressAnimation => true;

        /// <summary>True = a button: E on it makes a click at it that players nearby hear. Played by PlayerInteract.</summary>
        public virtual bool ClicksOnPress => false;

        public virtual bool HoldInteract { get; set; }
        public virtual float HoldDuration { get; set; } = 0.25f;
        public virtual bool IsBeingHovered { get; set; }
        public virtual bool IsBeingHold { get; set; }
        public float HoldProgress { get; set; }

        public virtual bool IsInteractable
        {
            get => isInteractable;
            set => SetField(ref isInteractable, value);
        }

        public virtual bool MeetRequirements
        {
            get => meetRequirements;
            set => SetField(ref meetRequirements, value);
        }

        public virtual string TooltipMessage
        {
            get => tooltipMessage;
            set => SetField(ref tooltipMessage, value);
        }

        public virtual string InteractableName
        {
            get => interactableName;
            set => SetField(ref interactableName, value);
        }

        public virtual InteractionCursorType CursorType
        {
            get => cursorType;
            set => SetField(ref cursorType, value);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (isLocalPlayer) return;

            _outline = gameObject.AddComponent<Outline>();
            _outline.OutlineMode = Outline.Mode.OutlineAll;
            _outline.OutlineColor = Color.yellow;
            _outline.OutlineWidth = 5f;
            _outline.enabled = false;
        }

        private void Awake() => OnAwake();

        protected virtual void OnAwake()
        {
        }

        public virtual void OnHover(PlayerInteract playerInteract)
        {
            if (IsBeingHovered || !IsInteractable || !MeetRequirements) return;

            IsBeingHovered = true;
            if (_outline)
            {
                _outline.enabled = true;
            }

            IsBeingHold = false;
            HoldProgress = 0f;
            CmdOnHover(playerInteract);
        }

        [Command(requiresAuthority = false)]
        private void CmdOnHover(PlayerInteract playerInteract, NetworkConnectionToClient sender = null)
        {
            if (!IsSenderValid(playerInteract, sender)) return;
            ServerOnHover(playerInteract);
        }

        [Server]
        public virtual void ServerOnHover(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void InteractableBase::ServerOnHover(PlayerInteract)' called when server was not active");
            }
        }

        public virtual void OnHoverExit(PlayerInteract playerInteract)
        {
            if (!IsBeingHovered) return;

            IsBeingHovered = false;
            if (_outline)
            {
                _outline.enabled = false;
            }

            IsBeingHold = false;
            HoldProgress = 0f;
            CmdOnHoverExit(playerInteract);
        }

        [Command(requiresAuthority = false)]
        private void CmdOnHoverExit(PlayerInteract playerInteract, NetworkConnectionToClient sender = null)
        {
            if (!IsSenderValid(playerInteract, sender)) return;
            ServerOnHoverExit(playerInteract);
        }

        [Server]
        public virtual void ServerOnHoverExit(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void InteractableBase::ServerOnHoverExit(PlayerInteract)' called when server was not active");
            }
        }

        public virtual void OnHold(PlayerInteract playerInteract)
        {
            if (IsBeingHold) return;

            IsBeingHold = true;
            HoldProgress = 0f;
            CmdOnHold(playerInteract);
        }

        [Command(requiresAuthority = false)]
        private void CmdOnHold(PlayerInteract playerInteract, NetworkConnectionToClient sender = null)
        {
            if (!IsSenderValid(playerInteract, sender) || playerInteract.IsBlockedOnServer) return;
            ServerOnHold(playerInteract);
        }

        [Server]
        public virtual void ServerOnHold(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void InteractableBase::ServerOnHold(PlayerInteract)' called when server was not active");
            }
        }

        public virtual void OnHoldExit(PlayerInteract playerInteract)
        {
            if (!IsBeingHold) return;

            IsBeingHold = false;
            HoldProgress = 0f;
            CmdOnHoldExit(playerInteract);
        }

        [Command(requiresAuthority = false)]
        private void CmdOnHoldExit(PlayerInteract playerInteract, NetworkConnectionToClient sender = null)
        {
            if (!IsSenderValid(playerInteract, sender)) return;
            ServerOnHoldExit(playerInteract);
        }

        [Server]
        public virtual void ServerOnHoldExit(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void InteractableBase::ServerOnHoldExit(PlayerInteract)' called when server was not active");
            }
        }

        public virtual void OnInteract(PlayerInteract playerInteract) => CmdOnInteract(playerInteract);

        [Command(requiresAuthority = false)]
        private void CmdOnInteract(PlayerInteract playerInteract, NetworkConnectionToClient sender = null)
        {
            if (!IsSenderValid(playerInteract, sender) || playerInteract.IsBlockedOnServer) return;
            ServerOnInteract(playerInteract);
        }

        [Server]
        public virtual void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void InteractableBase::ServerOnInteract(PlayerInteract)' called when server was not active");
                return;
            }

            ClientRpcOnInteract(playerInteract);
        }

        [ClientRpc]
        private void ClientRpcOnInteract(PlayerInteract playerInteract) => RpcOnInteract(playerInteract);

        public virtual void RpcOnInteract(PlayerInteract playerInteract)
        {
        }

        protected virtual void OnDestroy() => OnInteractableChanged = null;

        /// <summary>
        /// Server-side check for <c>requiresAuthority = false</c> commands: the interactor the client names
        /// must belong to the connection that sent the command.
        /// </summary>
        protected static bool IsSenderValid(PlayerInteract playerInteract, NetworkConnectionToClient sender)
        {
            if (playerInteract != null && sender != null && playerInteract.connectionToClient == sender) return true;

            Debug.LogWarning("[Interaction] Rejected command: sender does not own the supplied interactor.");
            return false;
        }

        /// <summary>Server-side reach check for samples: is the interactor's player within <paramref name="maxDistance"/> meters of <paramref name="point"/>?</summary>
        protected static bool IsPlayerInRange(PlayerInteract playerInteract, Vector3 point, float maxDistance) =>
            playerInteract != null && (playerInteract.transform.position - point).sqrMagnitude <= maxDistance * maxDistance;

        private bool SetField<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;

            field = value;
            OnInteractableChanged?.Invoke(this);
            return true;
        }
    }
}
