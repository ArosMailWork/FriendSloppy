// MagicStones feature: base of every magic stone, a hand Item used with left mouse. The client says where it looks and what it
// aims at, the server checks everything and pays team mana. Add a stone: derive, implement ServerCast (check first, ServerPay
// last), add it to the StoneCatalog. ServerSave/ServerLoad carry its state across scene changes.
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.InventoryHud;
using FriendSloppy.Features.Ritual;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public abstract class MagicStone : Item, IItemHudExtra, ITravellingItem
    {
        [SerializeField] private MagicSettings settings;

        private double _nextUse; // server

        protected MagicSettings Settings => MagicSettings.Or(settings);

        public abstract int ShopPrice { get; }
        public virtual Texture HudPicture => null;
        public virtual string HudText => null;

        /// <summary>No round is running (waiting room): stones work for practice, free.</summary>
        protected static bool Practice => !(RitualManager.Instance && RitualManager.Instance.Running);

        /// <summary>Client: the target under the crosshair, for stones that need one.</summary>
        protected virtual NetworkIdentity LocalAim() => null;

        /// <summary>Server: the user holds this stone and is not blocked. aimed may be null or anything the client claims.
        /// look = the user's view direction.</summary>
        protected abstract void ServerCast(PlayerInventory user, NetworkIdentity aimed, Vector3 look);

        /// <summary>Server: write what has to survive a scene change.</summary>
        public virtual void ServerSave(ref SavedItem saved)
        {
        }

        public virtual void ServerLoad(SavedItem saved)
        {
        }

        // Also called on other clients for the same press: only the holder casts.
        protected override void OnUseItem(bool isPressed)
        {
            if (!isPressed || !Holder || !Holder.isLocalPlayer) return;
            CmdCast(LocalAim(), Holder.Context.ViewPoint.forward);
        }

        [Command(requiresAuthority = false)]
        private void CmdCast(NetworkIdentity aimed, Vector3 look, NetworkConnectionToClient sender = null)
        {
            if (!Holder || sender == null || Holder.connectionToClient != sender) return;
            if (Holder.holdingItem != this || Holder.IsBlockedOnServer || NetworkTime.time < _nextUse) return;
            if (!(look.sqrMagnitude > 0.5f && look.sqrMagnitude < 2f)) return; // a unit vector; also rejects NaN

            _nextUse = NetworkTime.time + Settings.useInterval;
            ServerCast(Holder, aimed, look.normalized);
        }

        /// <summary>Server: range and line of sight to a claimed target.</summary>
        [Server]
        protected bool ServerCanReach(PlayerInventory user, NetworkIdentity target, float range) =>
            Vector3.Distance(user.Context.ViewPoint.position, target.transform.position) <= range + Settings.rangeSlack
            && MagicAim.CanSee(user.Context, target);

        /// <summary>Server: a stone effect happens here (something for listeners such as NPC hearing).</summary>
        public static event System.Action<Vector3> ServerUsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ServerUsed = null; // domain reload is off in Play mode

        /// <summary>Server: last step before the effect. False (with a message to the user) costs nothing.</summary>
        [Server]
        protected bool ServerPay(bool allowed, string refusal)
        {
            if (MagicRules.TrySpend(allowed, Settings.manaCost, Practice, cost => RitualManager.Instance.ServerTrySpendMana(cost)))
            {
                ServerUsed?.Invoke(Holder.transform.position);
                return true;
            }

            ServerTell(allowed ? $"Not enough mana ({Settings.manaCost})" : refusal);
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
