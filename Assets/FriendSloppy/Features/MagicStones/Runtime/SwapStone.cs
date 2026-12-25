// MagicStones feature: the swap stone. Left mouse on a player chooses them (free); afterwards left mouse swaps the two
// positions from anywhere (mana + 1 durability). The choice and the durability travel with the stone.
using FriendSloppy.Core;
using FriendSloppy.Features.Grab;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.InventoryHud;
using FriendSloppy.Player;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class SwapStone : MagicStone
    {
        private const float ChooseAimRange = 100f; // aim farther than swapRange: a far player is "too far", never an accidental swap
        private const float PortraitHalfHeight = 0.42f; // half of the height the selfie shows around the eyes (m)

        [SyncVar] private uint _targetId; // netId of the chosen player, 0 = none
        [SyncVar] private int _uses;

        private Texture2D _picture; // local: the chosen player's face
        private uint _pictureId;
        private string _text;
        private int _textUses = -1;

        protected override float AimRange => ChooseAimRange;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _uses = Settings.swapDurability;
        }

        protected override void OnPickedUp(PlayerInventory playerInventory)
        {
            base.OnPickedUp(playerInventory);
            if (playerInventory.netId == _targetId) _targetId = 0;
        }

        [ServerCallback]
        private void Update()
        {
            if (_targetId != 0 && !NetworkServer.spawned.ContainsKey(_targetId)) _targetId = 0; // the target left
        }

        protected override void ServerCast(PlayerInventory user, NetworkIdentity aimed)
        {
            bool otherPlayer = aimed && aimed != user.netIdentity && aimed.TryGetComponent(out PlayerFeatureHost _);
            switch (MagicRules.DecideSwap(_targetId, otherPlayer ? aimed.netId : 0))
            {
                case SwapAction.Choose:
                    if (ServerCanReach(user, aimed, Settings.swapRange)) _targetId = aimed.netId;
                    else ServerTell("Too far or out of sight");
                    break;
                case SwapAction.Swap:
                    ServerSwap(user.netIdentity);
                    break;
                default:
                    ServerTell("Aim at a player to choose them");
                    break;
            }
        }

        [Server]
        private void ServerSwap(NetworkIdentity user)
        {
            if (!NetworkServer.spawned.TryGetValue(_targetId, out NetworkIdentity target))
            {
                _targetId = 0;
                ServerTell("Your target has left");
                return;
            }

            if (!ServerPay(IsFree(user) && IsFree(target), "Can't swap right now")) return;

            LetGoOfProps(user.netId);
            LetGoOfProps(target.netId);

            // Each takes the other's exact spot and stance, so nobody ends inside geometry.
            Vector3 userSpot = user.transform.position, targetSpot = target.transform.position;
            bool userCrouched = user.GetComponent<PlayerController>().IsCrouched;
            bool targetCrouched = target.GetComponent<PlayerController>().IsCrouched;
            ServerMove(user, targetSpot, targetCrouched);
            ServerMove(target, userSpot, userCrouched);

            _uses = MagicRules.AfterUse(_uses);
            if (!MagicRules.IsBroken(_uses)) return;

            ServerTell("The swap stone broke");
            ServerDrop(); // out of the inventory first, so hands and slot are freed on every copy
            NetworkServer.Destroy(gameObject);
        }

        // Not staggered, not locked, not carried, not carrying a body.
        private static bool IsFree(NetworkIdentity player)
        {
            if (player.GetComponent<PlayerStagger>().IsStaggered || player.GetComponent<PlayerController>().IsLocked) return false;
            if (player.TryGetComponent(out Grabbable self) && self.IsHeld) return false;

            foreach (NetworkIdentity other in NetworkServer.spawned.Values)
                if (other.TryGetComponent(out Grabbable body) && body.IsHeldBy(player.netId) && other.TryGetComponent(out IStaggerable _))
                    return false;
            return true;
        }

        // Dragged props stay where they are (a co-holder loses the grip too).
        private static void LetGoOfProps(uint playerNetId)
        {
            foreach (NetworkIdentity other in NetworkServer.spawned.Values)
                if (other.TryGetComponent(out Grabbable prop) && prop.IsHeldBy(playerNetId))
                    prop.ServerOnRoomReset();
        }

        // Same path as FallRespawn: server copy + every client, then the owner (who simulates its own body).
        [Server]
        private void ServerMove(NetworkIdentity player, Vector3 position, bool crouched)
        {
            var body = player.GetComponent<Rigidbody>();
            body.Teleport(position, true);
            player.transform.position = position;
            if (player.TryGetComponent(out NetworkTransformBase sync)) sync.ServerTeleport(position, body.rotation);
            TargetMove(player.connectionToClient, player, position, crouched);
        }

        [TargetRpc]
        private void TargetMove(NetworkConnectionToClient conn, NetworkIdentity player, Vector3 position, bool crouched)
        {
            if (!player || !player.TryGetComponent(out PlayerController controller)) return;
            controller.LocalTeleport(position); // resets the velocity, yaw and pitch stay with the controller
            player.transform.position = position;
            if (crouched) controller.LocalForceCrouch();
        }

        public override string HudText
        {
            get
            {
                if (_textUses == _uses) return _text;
                _textUses = _uses;
                return _text = $"{_uses}/{Settings.swapDurability}";
            }
        }

        /// <summary>Rendered once per chosen target, when the HUD first asks for it.</summary>
        public override Texture HudPicture
        {
            get
            {
                // A pocketed stone is inactive, so the server's Update cannot clear a target that left: hide it here.
                if (_targetId != 0 && !NetworkClient.spawned.ContainsKey(_targetId)) return null;
                if (_pictureId == _targetId) return _picture;

                if (_picture) Destroy(_picture);
                _picture = null;
                if (_targetId == 0) _pictureId = 0;
                else if (NetworkClient.spawned.TryGetValue(_targetId, out NetworkIdentity target) &&
                         target.TryGetComponent(out PlayerFeatureHost host))
                {
                    _pictureId = _targetId;
                    _picture = ItemPictures.Portrait(target.transform, host.Context.ViewPoint, PortraitHalfHeight);
                }

                return _picture;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_picture) Destroy(_picture);
        }
    }
}
