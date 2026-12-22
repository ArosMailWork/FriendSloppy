// SlamStagger: put it on something moved by Transform or kinematically (a swinging door) so it knocks a player down when it hits them.
// Rigidbody hits (thrown crates, flung bodies) are NOT handled here: StaggerImpactDetector on the victim owns those, so one hit never staggers twice.
// Same maths as the detector: momentum = weight x relative speed, knock = momentum x knockPerMomentum clamped. Server only. Extend: add it + set the numbers.
using System.Collections.Generic;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.SlamStagger
{
    public class SlamStagger : MonoBehaviour
    {
        [Tooltip("Weight to count, kg (a Transform-moved door has no real mass).")]
        public float weight = 60f;
        [Tooltip("Minimum momentum (weight x speed relative to the player, kg*m/s) to stagger.")]
        public float momentumThreshold = 90f;
        [Tooltip("Layers that can be hit.")]
        public LayerMask hitMask = ~0;
        [Tooltip("Knock speed (m/s) = momentum x this, clamped between min and max.")]
        public float knockPerMomentum = 0.08f;
        public float minKnockSpeed = 3f;
        public float maxKnockSpeed = 9f;
        [Tooltip("Extra upward share of the knock.")]
        public float upBias = 0.35f;
        [Tooltip("Stagger length (s). 0 = the target's default.")]
        public float duration;
        [Tooltip("The same player cannot be hit again by this object for this long (s).")]
        public float retriggerDelay = 1.5f;

        private const float Skin = 0.05f; // grows the query box a little so touching counts
        private readonly Collider[] _hits = new Collider[16];
        private readonly Dictionary<IStaggerable, float> _lastHit = new Dictionary<IStaggerable, float>();
        private Collider[] _colliders;
        private Rigidbody _rb;
        private Vector3 _lastCenter;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
        }

        private void OnEnable() => _lastCenter = Center();

        private Vector3 Center()
        {
            Bounds b = default;
            bool first = true;
            foreach (Collider c in _colliders)
            {
                if (!c || !c.enabled || c.isTrigger) continue;
                if (first) { b = c.bounds; first = false; }
                else b.Encapsulate(c.bounds);
            }
            return first ? transform.position : b.center;
        }

        private void FixedUpdate()
        {
            if (!NetworkServer.active) return;

            Vector3 center = Center();
            // Movement between two physics steps: doors are moved by Transform and a kinematic-vs-kinematic pair raises no collision events.
            Vector3 velocity = (center - _lastCenter) / Mathf.Max(Time.fixedDeltaTime, 1e-4f);
            _lastCenter = center;

            if (_rb != null && !_rb.isKinematic) return; // simulated bodies belong to StaggerImpactDetector
            if (weight * velocity.magnitude < momentumThreshold) return; // cheap early out: also skips resting objects

            foreach (Collider c in _colliders)
            {
                if (!c || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) continue;
                int count = Overlap(c);
                for (int i = 0; i < count; i++) TryStagger(_hits[i], velocity, center);
            }
        }

        private int Overlap(Collider c)
        {
            if (c is BoxCollider box)
            {
                Vector3 s = Vector3.Scale(box.size * 0.5f, box.transform.lossyScale);
                Vector3 half = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) + Vector3.one * Skin;
                return Physics.OverlapBoxNonAlloc(box.transform.TransformPoint(box.center), half, _hits, box.transform.rotation, hitMask, QueryTriggerInteraction.Ignore);
            }

            Bounds b = c.bounds;
            return Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * Skin, _hits, Quaternion.identity, hitMask, QueryTriggerInteraction.Ignore);
        }

        private void TryStagger(Collider other, Vector3 velocity, Vector3 center)
        {
            if (other.transform.IsChildOf(transform)) return; // ourselves

            IStaggerable target = other.GetComponentInParent<IStaggerable>();
            if (target == null) return;
            if (target is IGrabGate gate && gate.CanBeGrabbed) return; // already down
            if (_lastHit.TryGetValue(target, out float t) && Time.time - t < retriggerDelay) return;

            // Speed relative to the target, so walking away from a slow door does not count and walking into it does.
            Vector3 relative = velocity;
            Rigidbody otherRb = other.attachedRigidbody;
            if (otherRb != null && !otherRb.isKinematic) relative -= otherRb.linearVelocity;
            float momentum = weight * relative.magnitude;
            if (momentum < momentumThreshold) return;

            Vector3 dir = Vector3.ProjectOnPlane(relative, Vector3.up);
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.ProjectOnPlane(other.bounds.center - center, Vector3.up);
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : transform.forward;
            dir = (dir + Vector3.up * upBias).normalized;

            if (_lastHit.Count > 32) _lastHit.Clear();
            _lastHit[target] = Time.time;
            target.ServerStagger(dir * Mathf.Clamp(momentum * knockPerMomentum, minKnockSpeed, maxKnockSpeed), duration);
        }
    }
}
