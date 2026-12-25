// MagicStones feature: the swap stone. Left mouse throws it; it sticks to the first player, NPC/dummy or prop it touches. Left
// mouse again trades places with that thing from anywhere (mana + 1 durability). Its slot stays reserved while it is out. The
// item itself never leaves the slot: the server simulates an arc, every client draws a copy of the model along it.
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
        private const float PortraitHalfHeight = 0.42f; // half of the height the selfie shows around the eyes (m)
        private const float FitSkin = 0.05f;            // things are put down this far above the floor (m)

        [SyncVar] private SwapState _state;
        [SyncVar] private Vector3 _origin;    // the throw: start, velocity and time give the arc on every copy
        [SyncVar] private Vector3 _velocity;
        [SyncVar] private double _thrownAt;
        [SyncVar] private uint _targetId;     // netId of the thing it sticks to, 0 = none
        [SyncVar] private Vector3 _stuckAt;   // in that thing's local space
        [SyncVar] private int _uses;

        private Vector3 _lastPoint; // server: where the flight was last step
        private GameObject _visual; // every client: the model out in the world
        private Texture2D _picture; // local: picture of the thing it sticks to
        private uint _pictureId;
        private string _text;
        private int _textUses = -1;

        public override bool IsOut => _state != SwapState.Held;
        public override int ShopPrice => Settings.swapPrice;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _uses = Settings.swapDurability;
        }

        public override void ServerSave(ref SavedItem saved) => saved.uses = _uses;

        public override void ServerLoad(SavedItem saved) => _uses = saved.uses;

        /// <summary>Back into the slot, free.</summary>
        public override void ServerRecall()
        {
            _state = SwapState.Held;
            _targetId = 0;
        }

        // Every drop path (disconnect, room reset): a dropped stone is just a stone again.
        protected override void OnDropped(PlayerInventory playerInventory)
        {
            base.OnDropped(playerInventory);
            ServerRecall();
        }

        protected override void ServerCast(PlayerInventory user, NetworkIdentity aimed, Vector3 look)
        {
            switch (MagicRules.DecideSwap(_state))
            {
                case SwapAction.Throw:
                    ServerLaunch(user, look);
                    break;
                case SwapAction.Swap:
                    ServerSwap(user);
                    break;
            }
        }

        // ---- flight ----

        [Server]
        private void ServerLaunch(PlayerInventory user, Vector3 look)
        {
            _origin = _lastPoint = user.Context.ViewPoint.position; // from the eyes: it cannot start behind a wall
            _velocity = look * Settings.swapThrowSpeed + Vector3.up * Settings.swapThrowLift;
            _thrownAt = NetworkTime.time;
            _state = SwapState.Flying;
        }

        [ServerCallback]
        private void FixedUpdate()
        {
            if (_state == SwapState.Held) return;
            if (!Holder)
            {
                ServerRecall();
                return;
            }

            if (_state == SwapState.Stuck)
            {
                if (TryTarget(out _)) return;
                ServerTell("Your target is gone");
                ServerRecall();
                return;
            }

            float t = Mathf.Min((float)(NetworkTime.time - _thrownAt), Settings.swapFlightSeconds);
            Vector3 point = MagicRules.ArcPoint(_origin, _velocity, Settings.swapThrowGravity, t);
            if (SwapPhysics.FirstHit(_lastPoint, point, Settings.swapHitRadius, Holder.transform, out Collider hit, out Vector3 at))
            {
                NetworkIdentity target = SwapPhysics.Stickable(hit);
                if (target) ServerStick(target, at);
                else ServerRecall(); // a wall or the floor
                return;
            }

            _lastPoint = point;
            if (t >= Settings.swapFlightSeconds) ServerRecall();
        }

        [Server]
        private void ServerStick(NetworkIdentity target, Vector3 point)
        {
            _targetId = target.netId;
            _stuckAt = target.transform.InverseTransformPoint(point);
            _state = SwapState.Stuck;
            ServerTell("It stuck: left mouse = swap, Q = call it back");
        }

        // Burnt, disconnected, switched off or out of play (dead) targets are gone.
        private bool TryTarget(out NetworkIdentity target) =>
            NetworkServer.spawned.TryGetValue(_targetId, out target) && target && target.gameObject.activeInHierarchy
            && !OutOfPlay.Is(target);

        // ---- swap ----

        [Server]
        private void ServerSwap(PlayerInventory user)
        {
            if (!TryTarget(out NetworkIdentity target))
            {
                ServerTell("Your target is gone");
                ServerRecall();
                return;
            }

            string refusal = "Can't swap right now";
            System.Action swap = null;
            if (IsFree(user.netIdentity))
                swap = target.TryGetComponent(out PlayerFeatureHost _)
                    ? PlanPlayerSwap(user.netIdentity, target)
                    : PlanThingSwap(user.netIdentity, target, ref refusal);

            bool practice = Practice;
            if (!ServerPay(swap != null, refusal)) return;

            swap();
            ServerRecall();
            _uses = MagicRules.AfterUse(_uses, practice);
            if (!MagicRules.IsBroken(_uses)) return;

            ServerTell("The swap stone broke");
            ServerDrop(); // out of the inventory first, so hands and slot are freed on every copy
            NetworkServer.Destroy(gameObject);
        }

        // Each takes the other's exact spot and stance, so nobody ends inside geometry.
        private System.Action PlanPlayerSwap(NetworkIdentity user, NetworkIdentity target)
        {
            if (!IsFree(target)) return null;

            return () =>
            {
                LetGoOfProps(user.netId);
                LetGoOfProps(target.netId);
                Vector3 userSpot = user.transform.position, targetSpot = target.transform.position;
                if (IsTied(target)) // lying: its pivot is low, stand the user on the floor under it
                {
                    float pivot = userSpot.y - user.GetComponent<CapsuleCollider>().bounds.min.y;
                    targetSpot.y = target.GetComponent<CapsuleCollider>().bounds.min.y + pivot + FitSkin;
                }

                bool userCrouched = user.GetComponent<PlayerController>().IsCrouched;
                bool targetCrouched = target.GetComponent<PlayerController>().IsCrouched;
                ServerMove(user, targetSpot, targetCrouched);
                ServerMove(target, userSpot, userCrouched);
            };
        }

        // Props and NPCs have their own pivots and sizes: both are placed by the bottom of their bounds, after a fit check.
        private System.Action PlanThingSwap(NetworkIdentity user, NetworkIdentity target, ref string refusal)
        {
            ISwapTarget thing = SwapPhysics.TargetOf(target);
            if (thing == null || !thing.CanSwap)
            {
                refusal = "Can't swap with that";
                return null;
            }

            var capsule = user.GetComponent<CapsuleCollider>();
            Vector3 position = user.transform.position;
            var feet = new Vector3(position.x, capsule.bounds.min.y, position.z);
            Vector3 lift = Vector3.up * FitSkin;
            Vector3 theirs = thing.SwapPosition;
            if (!SwapPhysics.PropFits(target.transform, feet + lift, user.transform))
            {
                refusal = "It does not fit here";
                return null;
            }

            if (!SwapPhysics.PlayerFits(capsule, theirs + lift, target.transform))
            {
                refusal = "You don't fit there";
                return null;
            }

            bool crouched = user.GetComponent<PlayerController>().IsCrouched;
            float pivot = position.y - feet.y;
            return () =>
            {
                LetGoOfProps(user.netId);
                thing.ServerSwapTo(feet + lift);
                ServerMove(user, theirs + lift + Vector3.up * pivot, crouched);
            };
        }

        private static bool IsTied(NetworkIdentity player) => player.TryGetComponent(out ITieable tie) && tie.IsTied;

        // Not staggered (unless tied), not locked, not carried, not carrying a body.
        private static bool IsFree(NetworkIdentity player)
        {
            if ((player.GetComponent<PlayerStagger>().IsStaggered && !IsTied(player)) || player.GetComponent<PlayerController>().IsLocked)
                return false;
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
            // A tied body is simulated here, its owner only follows.
            if (!player.GetComponent<PlayerStagger>().IsStaggered) TargetMove(player.connectionToClient, player, position, crouched);
        }

        [TargetRpc]
        private void TargetMove(NetworkConnectionToClient conn, NetworkIdentity player, Vector3 position, bool crouched)
        {
            if (!player || !player.TryGetComponent(out PlayerController controller)) return;
            controller.LocalTeleport(position); // resets the velocity, yaw and pitch stay with the controller
            player.transform.position = position;
            if (crouched) controller.LocalForceCrouch();
        }

        // ---- what everybody sees ----

        private void LateUpdate()
        {
            if (!isClient) return;
            if (!IsOut)
            {
                if (!_visual) return;
                Destroy(_visual);
                modelTransform.gameObject.SetActive(!Holder || !isInPocket); // back in the hand, or dropped
                return;
            }

            if (modelTransform.gameObject.activeSelf) modelTransform.gameObject.SetActive(false);
            if (!_visual)
            {
                _visual = Instantiate(modelTransform.gameObject); // meshes only, no scripts or colliders
                _visual.transform.localScale = AuthoredModelScale;
                _visual.SetActive(true);
            }

            if (_state == SwapState.Flying)
            {
                float t = Mathf.Clamp((float)(NetworkTime.time - _thrownAt), 0f, Settings.swapFlightSeconds);
                _visual.transform.position = MagicRules.ArcPoint(_origin, _velocity, Settings.swapThrowGravity, t);
            }
            else if (NetworkClient.spawned.TryGetValue(_targetId, out NetworkIdentity target) && target)
                _visual.transform.SetPositionAndRotation(target.transform.TransformPoint(_stuckAt), target.transform.rotation);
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

        /// <summary>Picture of what the stone sticks to, rendered once per target when the HUD first asks for it.</summary>
        public override Texture HudPicture
        {
            get
            {
                uint id = _state == SwapState.Stuck ? _targetId : 0;
                if (_pictureId == id) return _picture;

                if (_picture) Destroy(_picture);
                _picture = null;
                if (id == 0) _pictureId = 0;
                else if (NetworkClient.spawned.TryGetValue(id, out NetworkIdentity target) && target)
                {
                    _pictureId = id;
                    _picture = target.TryGetComponent(out PlayerFeatureHost host)
                        ? ItemPictures.Portrait(target.transform, host.Context.ViewPoint, PortraitHalfHeight)
                        : ItemPictures.Snapshot(target.transform, target.transform.lossyScale,
                            child => child.GetComponent<Item>() != null);
                }

                return _picture;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_visual) Destroy(_visual);
            if (_picture) Destroy(_picture);
        }
    }
}
