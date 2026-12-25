// Rope feature, on every body that can be tied (player prefab, wanderer prefab; added by RopeBuilder). Tied = stays knocked
// down until the time runs out, a friend unties it or the ritual takes it; the body itself asks ITieable.IsTied. Every copy
// draws the rope and the countdown from primitives, so late joiners see them too.
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Rope
{
    public class Tieable : NetworkBehaviour, ITieable
    {
        [SerializeField] private RopeSettings settings;

        [SyncVar] private double _until; // NetworkTime.time, 0 = not tied

        private GameObject _rope;
        private TextMeshPro _countdown;

        public bool IsTied => _until > 0d;
        public int SecondsLeft => RopeRules.SecondsLeft(_until, NetworkTime.time);
        public bool Down => TryGetComponent(out IGrabGate gate) && gate.CanBeGrabbed;

        /// <summary>Server. False = not knocked out or already tied.</summary>
        [Server]
        public bool ServerTie()
        {
            if (IsTied || !Down) return false;
            _until = NetworkTime.time + RopeSettings.Or(settings).tiedSeconds;
            return true;
        }

        [Server]
        public void ServerUntie() => _until = 0d;

        private void Update()
        {
            // A body that got back on its feet some other way (respawn, fall) is not tied any more.
            if (isServer && IsTied && (RopeRules.Expired(_until, NetworkTime.time) || !Down)) ServerUntie();
        }

        private void LateUpdate()
        {
            if (!isClient) return;
            if (!IsTied)
            {
                Clear();
                return;
            }

            if (!_rope) Build();
            _countdown.text = $"Tied {SecondsLeft}s";
            Camera cam = Camera.main;
            Transform label = _countdown.transform;
            label.position = transform.position + Vector3.up * 1.1f;
            if (cam) label.rotation = Quaternion.LookRotation(label.position - cam.transform.position);
        }

        private void OnDisable() => Clear();

        private void Build()
        {
            var capsule = GetComponent<CapsuleCollider>();
            Vector3 centre = capsule ? capsule.center : Vector3.zero;
            float radius = capsule ? capsule.radius : 0.35f;
            float height = capsule ? capsule.height : 1.7f;

            _rope = new GameObject("Rope");
            _rope.transform.SetParent(transform, false);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", RopeSettings.Or(settings).ropeColor);
            block.SetColor("_Color", RopeSettings.Or(settings).ropeColor);
            for (int i = -1; i <= 1; i++)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Collider ringCollider = ring.GetComponent<Collider>();
                ringCollider.enabled = false;
                Destroy(ringCollider);
                ring.transform.SetParent(_rope.transform, false);
                ring.transform.localPosition = centre + Vector3.up * (i * height * 0.2f);
                ring.transform.localScale = new Vector3(radius * 2f + 0.06f, 0.03f, radius * 2f + 0.06f);
                ring.GetComponent<Renderer>().SetPropertyBlock(block);
            }

            _countdown = new GameObject("TiedCountdown").AddComponent<TextMeshPro>();
            _countdown.fontSize = 1.6f;
            _countdown.alignment = TextAlignmentOptions.Center;
            _countdown.rectTransform.sizeDelta = new Vector2(1.5f, 0.4f);
        }

        private void Clear()
        {
            if (_rope) Destroy(_rope);
            if (_countdown) Destroy(_countdown.gameObject);
            _rope = null;
            _countdown = null;
        }
    }
}
