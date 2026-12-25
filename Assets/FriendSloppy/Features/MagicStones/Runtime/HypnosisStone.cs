// MagicStones feature: the hypnosis stone. Staggers one aimed IStaggerable (player, dummy, NPC). Unlimited uses, one cooldown
// per stone on server time, so passing the stone on does not reset it.
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.Player;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class HypnosisStone : MagicStone
    {
        [SyncVar] private double _readyAt; // NetworkTime.time

        private string _text;
        private int _textSeconds;

        protected override NetworkIdentity LocalAim() => MagicAim.Find(Holder.Context, Settings.hypnosisRange);

        public override int ShopPrice => Settings.hypnosisPrice;

        public override void ServerSave(ref SavedItem saved) => saved.readyAt = _readyAt;

        public override void ServerLoad(SavedItem saved) => _readyAt = saved.readyAt;

        public override string HudText
        {
            get
            {
                int seconds = Mathf.CeilToInt(MagicRules.CooldownLeft(_readyAt, NetworkTime.time));
                if (seconds == _textSeconds) return _text;
                _textSeconds = seconds;
                return _text = seconds > 0 ? $"{seconds}s" : null;
            }
        }

        protected override void ServerCast(PlayerInventory user, NetworkIdentity aimed, Vector3 look)
        {
            float left = MagicRules.CooldownLeft(_readyAt, NetworkTime.time);
            if (left > 0f)
            {
                ServerTell($"Recharging ({Mathf.CeilToInt(left)} s)");
                return;
            }

            IStaggerable target = aimed && aimed != user.netIdentity ? aimed.GetComponentInChildren<IStaggerable>() : null;
            bool valid = target != null && ServerCanReach(user, aimed, Settings.hypnosisRange)
                         && !(aimed.TryGetComponent(out PlayerController player) && player.IsLocked); // a locked player ignores staggers
            if (!ServerPay(valid, "No target in reach")) return;

            target.ServerStagger(Vector3.up * Settings.hypnosisImpulse, Settings.hypnosisSeconds);
            _readyAt = NetworkTime.time + Settings.hypnosisCooldown;
        }
    }
}
