// CarryPlayer feature (optional add-on): lets another player pick up this player while they are a ragdoll (PlayerCarry is an Item).
// Needs HandItems + Interact + the Player module; Player does not know about it. Delete this folder (and the component on the player
// prefab) to remove the ability; the ragdoll itself keeps working.
using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using FriendSloppy.Player;

namespace FriendSloppy.Features.CarryPlayer
{
    public class PlayerCarry : Item
    {
        public SpringPositionFollower handSpring;

        [SerializeField] private PlayerHandButtonAnimation phba;

        private PlayerController _pc;
        private PlayerProfile _profile;

        // A carried player keeps its own model, so no pop-in scale tween on enable.
        protected override bool ShowModelOnPickUp => false;

        protected override void OnAwake()
        {
            base.OnAwake();
            _pc = GetComponent<PlayerController>();
            _profile = GetComponent<PlayerProfile>();
            _pc.StateChanged += OnPlayerStateChanged;
        }

        private void Start()
        {
            IsInteractable = !_pc.hasBody && !Holder;
        }

        protected override void OnDestroy()
        {
            if (_pc != null) _pc.StateChanged -= OnPlayerStateChanged;
            base.OnDestroy();
        }

        // Only a ragdolled player can be picked up (this used to be called by PlayerController directly).
        private void OnPlayerStateChanged(PlayerController.PlayerState state) =>
            LocalSetInteractable(state == PlayerController.PlayerState.Ragdoll);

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
            if (_profile != null) InteractableName = _profile.playerName;
            IsInteractable = isInteractable;
            CursorType = isInteractable && MeetRequirements
                ? InteractionCursorType.Interact
                : InteractionCursorType.Default;
        }
    }
}
