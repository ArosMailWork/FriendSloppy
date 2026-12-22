using Mirror;
using UnityEngine;
using FriendSloppy.Core;

public class PlayerCarry : Item
{
    public SpringPositionFollower handSpring;

    [SerializeField] private PlayerHandButtonAnimation phba;

    private PlayerController _pc;

    protected override void OnAwake()
    {
        base.OnAwake();
        _pc = GetComponent<PlayerController>();
    }

    private void Start()
    {
        IsInteractable = !_pc.hasBody && !Holder;
    }

    protected override void OnPickedUp(PlayerInventory playerInventory)
    {
        base.OnPickedUp(playerInventory);
        RpcOnPickedUp(playerInventory.GetComponent<PlayerCarry>());
    }

    [ClientRpc]
    private void RpcOnPickedUp(PlayerCarry holderCarry)
    {
        phba.LocalResetHands();
        if (!isLocalPlayer) return;

        _pc.State = PlayerController.PlayerState.Locked;
        holderCarry.MeetRequirements = false;
        holderCarry.handSpring.enabled = false;
        handSpring.enabled = false;
    }

    protected override void OnDropped(PlayerInventory playerInventory)
    {
        base.OnDropped(playerInventory);
        TargetOnDropped(connectionToClient, playerInventory.GetComponent<PlayerCarry>());
    }

    [TargetRpc]
    private void TargetOnDropped(NetworkConnection conn, PlayerCarry holderCarry)
    {
        _pc.State = PlayerController.PlayerState.Ragdoll;
        holderCarry.MeetRequirements = true;
        holderCarry.GetComponentInChildren<SpringPositionFollower>().enabled = true;
        handSpring.enabled = true;
    }

    public override void ServerThrow(Vector3 position, Quaternion rotation, Vector3 force, Vector3 torque)
    {
        if (Holder)
            ServerDrop();

        TargetOnThrow(connectionToClient, force, torque);
    }

    [TargetRpc]
    private void TargetOnThrow(NetworkConnection conn, Vector3 force, Vector3 torque)
    {
        Rb.AddForce(force, ForceMode.VelocityChange);
        Rb.AddTorque(torque, ForceMode.VelocityChange);
    }

    public void LocalSetInteractable(bool isInteractable)
    {
        CmdSetInteractable(isInteractable);
    }

    public bool TryGetHolderInventory(out PlayerInventory holderInventory)
    {
        holderInventory = Holder;
        return holderInventory;
    }

    [Command]
    private void CmdSetInteractable(bool isInteractable)
    {
        RpcSetInteractable(isInteractable);
    }

    [ClientRpc]
    private void RpcSetInteractable(bool isInteractable)
    {
        InteractableName = GetComponent<PlayerProfile>().playerName;
        IsInteractable = isInteractable;
        CursorType = isInteractable && MeetRequirements
            ? CursorManager.CursorType.Interact
            : CursorManager.CursorType.Default;
    }
}