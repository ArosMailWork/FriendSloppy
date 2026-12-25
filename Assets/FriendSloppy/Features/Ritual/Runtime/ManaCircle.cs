// Ritual feature: the main circle. While a round runs the server burns loose dragged props (Grab) inside its volume into
// mana; hand items are never burnt. Extend: add a rule in CanBurn to protect more things.
using System.Collections.Generic;
using FriendSloppy.Features.Grab;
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

        private readonly Dictionary<uint, float> _lying = new Dictionary<uint, float>(); // server: seconds lying inside
        private readonly HashSet<uint> _seen = new HashSet<uint>();
        private readonly List<uint> _left = new List<uint>();
        private bool _tinted;

        /// <summary>The circle of the loaded map, or null.</summary>
        public static ManaCircle Instance { get; private set; }

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Is a point (a body centre) inside the circle's volume.</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            return offset.x * offset.x + offset.z * offset.z <= radius * radius && offset.y > -0.5f && offset.y < height + 0.5f;
        }

        public override void OnStartServer()
        {
            _burnt.Clear();
            _lying.Clear();
        }

        // Every client: the circle changes colour while it asks for living beings.
        private void Update()
        {
            if (!isClient) return;
            RitualManager manager = RitualManager.Instance;
            bool tint = manager && manager.Running && manager.Stage == RitualStage.Sacrifice;
            if (tint == _tinted) return;
            _tinted = tint;

            MaterialPropertyBlock block = null;
            if (tint)
            {
                Color color = RitualSettings.Or(settings).sacrificeColor;
                block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                block.SetColor("_EmissionColor", color);
            }

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(block);
        }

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

            _seen.Clear();
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = _found[i].attachedRigidbody;
                if (!body || !body.TryGetComponent(out NetworkIdentity identity)) continue;

                Vector3 offset = body.worldCenterOfMass - centre;
                if (offset.x * offset.x + offset.z * offset.z > radius * radius) continue;
                if (manager.Stage == RitualStage.Sacrifice && identity.TryGetComponent(out ISacrificable living))
                {
                    if (living.CanBeSacrificed) Lie(manager, identity, living, body.worldCenterOfMass);
                    continue;
                }

                if (!CanBurn(identity, out int mana) || !_burnt.Add(identity.netId)) continue;

                manager.ServerAddMana(mana);
                Burn(identity, body.worldCenterOfMass);
            }

            // Whoever got up, was picked up or left starts over.
            _left.Clear();
            foreach (uint id in _lying.Keys)
                if (!_seen.Contains(id)) _left.Add(id);
            foreach (uint id in _left) _lying.Remove(id);
        }

        // Once per physics step and body, however many colliders it has.
        [Server]
        private void Lie(RitualManager manager, NetworkIdentity identity, ISacrificable living, Vector3 position)
        {
            uint id = identity.netId;
            if (!_seen.Add(id)) return;

            _lying.TryGetValue(id, out float seconds);
            seconds += Time.fixedDeltaTime;
            _lying[id] = seconds;
            if (seconds < RitualSettings.Or(settings).sacrificeLieSeconds) return;

            bool player = identity.TryGetComponent(out PlayerFeatureHost _);
            if (!manager.ServerTrySacrifice(living)) return;
            _lying.Remove(id);
            if (!player) RpcBurn(position); // a player stays: what happens to them is up to the listeners
        }

        private static bool CanBurn(NetworkIdentity identity, out int mana)
        {
            mana = 0;
            GameObject go = identity.gameObject;
            // Never players (nor staggered bodies / dummies): they are grabbable too.
            if (go.TryGetComponent(out PlayerFeatureHost _) || go.TryGetComponent(out IStaggerable _)) return false;
            if (!go.TryGetComponent(out Grabbable prop) || prop.IsHeld) return false;

            mana = go.TryGetComponent(out ManaValue value) ? value.Current : RitualRules.ManaForMass(prop.Body.mass);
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
