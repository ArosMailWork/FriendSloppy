// Ritual feature: the main circle. While a round runs the server burns free items (HandItems) and loose props (Grab) inside
// its volume into mana. Extend: add a rule in CanBurn to protect more things.
using System.Collections.Generic;
using FriendSloppy.Features.Grab;
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class ManaCircle : NetworkBehaviour
    {
        [SerializeField] private RitualSettings settings;
        [Tooltip("Radius of the burning area (m).")]
        [SerializeField] private float radius = 1.5f;
        [Tooltip("Height of the burning area above the floor (m).")]
        [SerializeField] private float height = 1.2f;

        private readonly Collider[] _found = new Collider[128];
        private readonly HashSet<uint> _burnt = new HashSet<uint>(); // server: each object counts once

        public override void OnStartServer() => _burnt.Clear();

        // An overlap query instead of trigger messages: sleeping bodies (thrown in before the round) are found too.
        [ServerCallback]
        private void FixedUpdate()
        {
            RitualManager manager = RitualManager.Instance;
            if (!manager || !manager.Running) return;

            Vector3 centre = transform.position;
            var half = new Vector3(radius, height * 0.5f, radius);
            int count = Physics.OverlapBoxNonAlloc(centre + Vector3.up * half.y, half, _found, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Rigidbody body = _found[i].attachedRigidbody;
                if (!body || !body.TryGetComponent(out NetworkIdentity identity)) continue;

                Vector3 offset = body.worldCenterOfMass - centre;
                if (offset.x * offset.x + offset.z * offset.z > radius * radius) continue;
                if (!CanBurn(identity, out int mana) || !_burnt.Add(identity.netId)) continue;

                manager.ServerAddMana(mana);
                Burn(identity, body.worldCenterOfMass);
            }
        }

        private static bool CanBurn(NetworkIdentity identity, out int mana)
        {
            mana = 0;
            GameObject go = identity.gameObject;
            // Never players (nor staggered bodies / dummies), never the ritual's own tools.
            if (go.TryGetComponent(out PlayerFeatureHost _) || go.TryGetComponent(out IStaggerable _)) return false;
            if (go.TryGetComponent(out RitualItem _)) return false;

            float mass;
            if (go.TryGetComponent(out Item item))
            {
                if (item.GetIsBeingHeld()) return false; // in a hand or a pocket
                mass = item.Mass; // the live body mass is tweened just after a drop
            }
            else if (go.TryGetComponent(out Grabbable prop))
            {
                if (prop.IsHeld) return false;
                mass = prop.Body.mass;
            }
            else return false;

            mana = go.TryGetComponent(out ManaValue value) ? value.mana : RitualRules.ManaForMass(mass);
            return true;
        }

        [Server]
        private void Burn(NetworkIdentity identity, Vector3 position)
        {
            // Let go of holders / pending throw votes before the object disappears.
            foreach (IRoomResettable resettable in identity.GetComponents<IRoomResettable>()) resettable.ServerOnRoomReset();
            RpcBurn(position);
            NetworkServer.Destroy(identity.gameObject);
        }

        [ClientRpc]
        private void RpcBurn(Vector3 position) => BurnEffect.Play(position, RitualSettings.Or(settings));
    }
}
