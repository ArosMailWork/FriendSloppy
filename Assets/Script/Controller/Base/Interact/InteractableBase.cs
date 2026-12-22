using System;
using System.Collections.Generic;
using FriendSloppy.VFX;
using Mirror;
using UnityEngine;

public class InteractableBase : NetworkBehaviour, IInteractable
{
    [SerializeField] private bool isInteractable = true;
    [SerializeField] private bool meetRequirements = true;
    [SerializeField] private string tooltipMessage = "Press [E] to Interact";
    [SerializeField] private string interactableName = "Item";
    [SerializeField] private CursorManager.CursorType cursorType = CursorManager.CursorType.Interact;

    private Outline _outline;

    public event Action<IInteractable> OnInteractableChanged;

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

    public virtual CursorManager.CursorType CursorType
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
    private void CmdOnHover(PlayerInteract playerInteract) => ServerOnHover(playerInteract);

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
    private void CmdOnHoverExit(PlayerInteract playerInteract) => ServerOnHoverExit(playerInteract);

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
    private void CmdOnHold(PlayerInteract playerInteract) => ServerOnHold(playerInteract);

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
    private void CmdOnHoldExit(PlayerInteract playerInteract) => ServerOnHoldExit(playerInteract);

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
    private void CmdOnInteract(PlayerInteract playerInteract) => ServerOnInteract(playerInteract);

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

    private bool SetField<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;

        field = value;
        OnInteractableChanged?.Invoke(this);
        return true;
    }
}