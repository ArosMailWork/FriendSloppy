// MagicStones feature: base of every magic stone, a hand Item used with left mouse. The client says what it aims at, the server
// checks everything and pays team mana. Add a stone: derive, set AimRange, implement ServerCast (check first, ServerPay last).
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.InventoryHud;
using FriendSloppy.Features.Ritual;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public abstract class MagicStone : Item, IItemHudExtra
    {
        [SerializeField] private MagicSettings settings;

        private double _nextUse; // server

        protected MagicSettings Settings => MagicSettings.Or(settings);

        public virtual Texture HudPicture => null;
        public virtual string HudText => null;

        /// <summary>How far the client looks for a target (m).</summary>
        protected abstract float AimRange { get; }

        /// <summary>Server: the user holds this stone and is not blocked. aimed may be null or anything the client claims.</summary>
        protected abstract void ServerCast(PlayerInventory user, NetworkIdentity aimed);

        // Also called on other clients for the same press: only the holder casts.
        protected override void OnUseItem(bool isPressed)
        {
            if (!isPressed || !Holder || !Holder.isLocalPlayer) return;
            CmdCast(MagicAim.Find(Holder.Context, AimRange));
        }

        [Command(requiresAuthority = false)]
        private void CmdCast(NetworkIdentity aimed, NetworkConnectionToClient sender = null)
        {
            if (!Holder || sender == null || Holder.connectionToClient != sender) return;
            if (Holder.holdingItem != this || Holder.IsBlockedOnServer || NetworkTime.time < _nextUse) return;

            _nextUse = NetworkTime.time + Settings.useInterval;
            ServerCast(Holder, aimed);
        }

        /// <summary>Server: range and line of sight to a claimed target.</summary>
        [Server]
        protected bool ServerCanReach(PlayerInventory user, NetworkIdentity target, float range) =>
            Vector3.Distance(user.Context.ViewPoint.position, target.transform.position) <= range + Settings.rangeSlack
            && MagicAim.CanSee(user.Context, target);

        /// <summary>Server: last step before the effect. False (with a message to the user) costs nothing.</summary>
        [Server]
        protected bool ServerPay(bool allowed, string refusal)
        {
            RitualManager ritual = RitualManager.Instance;
            if (MagicRules.TrySpend(allowed, Settings.manaCost, cost => ritual && ritual.ServerTrySpendMana(cost))) return true;

            if (!allowed) ServerTell(refusal);
            else ServerTell(ritual && ritual.Running ? $"Not enough mana ({Settings.manaCost})" : "No ritual running");
            return false;
        }

        [Server]
        protected void ServerTell(string message)
        {
            if (Holder) TargetTell(Holder.connectionToClient, message);
        }

        [TargetRpc]
        private void TargetTell(NetworkConnectionToClient conn, string message) => MagicMessage.Show(message);

        /// <summary>Server: move a just knocked-out stone (the scanner gate keeps it on its own side).</summary>
        [Server]
        public void ServerPushOut(Vector3 position, Vector3 velocity)
        {
            Rb.position = position;
            transform.position = position;
            Rb.linearVelocity = velocity;
        }
    }
}
