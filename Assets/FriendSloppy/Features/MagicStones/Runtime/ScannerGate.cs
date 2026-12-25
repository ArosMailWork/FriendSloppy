// MagicStones feature: a door frame that throws back every player carrying a magic stone (hand or pocket). The kick always
// goes along the gate's forward (its outward side), whichever side the player comes from. The server decides.
using System.Collections.Generic;
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Player;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class ScannerGate : NetworkBehaviour
    {
        [SerializeField] private MagicSettings settings;
        [SerializeField] private float width = 1.8f;   // opening (m)
        [SerializeField] private float height = 2.5f;
        [SerializeField] private Renderer scanLine;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material alarmMaterial;

        private readonly Dictionary<uint, Vector3> _lastSpot = new Dictionary<uint, Vector3>(); // server, gate space
        private readonly Dictionary<uint, float> _nextHit = new Dictionary<uint, float>();     // server

        private MagicSettings Settings => MagicSettings.Or(settings);

        // Positions, not trigger events: the server copy of a remote player is kinematic and may move in jumps.
        [ServerCallback]
        private void FixedUpdate()
        {
            var box = new Bounds(Vector3.up * (height * 0.5f), new Vector3(width, height, Settings.gateHalfDepth * 2f));
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                NetworkIdentity player = connection.identity;
                if (!player) continue;

                Vector3 spot = transform.InverseTransformPoint(player.transform.position);
                Vector3 last = _lastSpot.TryGetValue(player.netId, out Vector3 previous) ? previous : spot;
                _lastSpot[player.netId] = spot;
                if (MagicRules.Crosses(last, spot, box, Settings.gateMaxStep)) ServerScan(player);
            }
        }

        [Server]
        private void ServerScan(NetworkIdentity player)
        {
            if (_nextHit.TryGetValue(player.netId, out float next) && Time.time < next) return;
            if (!player.TryGetComponent(out PlayerStagger stagger) || stagger.IsStaggered) return;
            var inventory = player.GetComponentInChildren<PlayerInventory>();
            if (!inventory || !CarriesStone(inventory)) return;

            _nextHit[player.netId] = Time.time + Settings.gateCooldown;
            Vector3 outward = MagicRules.Outward(transform.rotation);
            Vector3 kick = outward * Settings.gateKickSpeed + Vector3.up * Settings.gateUpSpeed;
            var held = inventory.holdingItem as MagicStone;
            // The impulse cancels the walking speed, so running at the gate does not beat the kick.
            Vector3 velocity = player.TryGetComponent(out IOwnerVelocity owner) ? owner.OwnerVelocity : Vector3.zero;
            stagger.ServerStagger(kick - velocity, Settings.gateStaggerSeconds);

            // The stagger rule knocks the held stone out in a random direction: it must not fly into the room.
            if (held && !held.GetIsBeingHeld())
                held.ServerPushOut(MagicRules.PushOut(held.transform.position, transform.position, outward, Settings.gateStoneClearance), kick);
            RpcAlarm();
        }

        private static bool CarriesStone(PlayerInventory inventory)
        {
            if (inventory.holdingItem is MagicStone) return true;
            foreach (Item item in inventory.Pockets)
                if (item is MagicStone) return true;
            return false;
        }

        [ClientRpc]
        private void RpcAlarm()
        {
            GameSfx.Play(GameSfx.ShopDeny, transform.position + Vector3.up);
            if (!scanLine) return;
            scanLine.sharedMaterial = alarmMaterial;
            CancelInvoke(nameof(ResetLine));
            Invoke(nameof(ResetLine), Settings.gateAlarmSeconds);
        }

        private void ResetLine() => scanLine.sharedMaterial = idleMaterial;
    }
}
