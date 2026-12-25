// MagicStones feature: the physics questions of the swap stone (what the flying stone hits, whether things fit after a swap).
using FriendSloppy.Features.Grab;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public static class SwapPhysics
    {
        private const float Shrink = 0.02f; // fit checks ignore this much overlap (m)

        private static readonly RaycastHit[] Hits = new RaycastHit[32];
        private static readonly Collider[] Overlaps = new Collider[32];

        /// <summary>The nearest solid thing on the way from..to, the thrower excluded. at = where it was touched.</summary>
        public static bool FirstHit(Vector3 from, Vector3 to, float radius, Transform thrower, out Collider hit, out Vector3 at)
        {
            hit = null;
            at = from;
            Vector3 move = to - from;
            float length = move.magnitude;
            if (length <= 1e-4f) return false;

            int count = Physics.SphereCastNonAlloc(from, radius, move / length, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= best || Hits[i].collider.transform.IsChildOf(thrower)) continue;
                best = Hits[i].distance;
                hit = Hits[i].collider;
                at = best > 0f ? Hits[i].point : from; // already touching at the start: Unity reports no point
            }

            return hit;
        }

        /// <summary>The networked thing the stone sticks to, null for walls, floors and everything else.</summary>
        public static NetworkIdentity Stickable(Collider hit)
        {
            bool sticks = hit.GetComponentInParent<IStaggerable>() != null || hit.GetComponentInParent<ISwapTarget>() != null
                          || hit.GetComponentInParent<Grabbable>();
            return sticks ? hit.GetComponentInParent<NetworkIdentity>() : null;
        }

        /// <summary>The swap side of a non-player: its own ISwapTarget, else the adapter of a grabbable prop, else null.</summary>
        public static ISwapTarget TargetOf(NetworkIdentity identity)
        {
            var own = identity.GetComponentInChildren<ISwapTarget>();
            if (own != null) return own;
            return identity.TryGetComponent(out Grabbable prop) ? new GrabbableSwapTarget(prop) : null;
        }

        /// <summary>World box around the solid colliders of an object.</summary>
        public static Bounds BoundsOf(Transform thing)
        {
            var bounds = new Bounds(thing.position, Vector3.zero);
            bool first = true;
            foreach (Collider collider in thing.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled || collider.isTrigger) continue;
                if (first) bounds = collider.bounds;
                else bounds.Encapsulate(collider.bounds);
                first = false;
            }

            return bounds;
        }

        /// <summary>Would the thing, standing with its bottom centre at bottom, stay out of the level?</summary>
        public static bool PropFits(Transform thing, Vector3 bottom, Transform ignore)
        {
            Vector3 size = BoundsOf(thing).size;
            Vector3 half = Vector3.Max(size * 0.5f - Vector3.one * Shrink, Vector3.one * 0.01f);
            int count = Physics.OverlapBoxNonAlloc(bottom + Vector3.up * (size.y * 0.5f), half, Overlaps, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);
            return Clear(count, thing, ignore);
        }

        /// <summary>Would the player's capsule (current stance), standing on feet, stay out of the level?</summary>
        public static bool PlayerFits(CapsuleCollider capsule, Vector3 feet, Transform ignore)
        {
            float radius = capsule.radius;
            float height = Mathf.Max(capsule.height, radius * 2f);
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * radius, feet + Vector3.up * (height - radius),
                radius - Shrink, Overlaps, ~0, QueryTriggerInteraction.Ignore);
            return Clear(count, capsule.transform, ignore);
        }

        // Only the level counts: loose props and bodies get pushed aside by physics.
        private static bool Clear(int count, Transform self, Transform ignore)
        {
            if (count == Overlaps.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other.transform.IsChildOf(self) || other.transform.IsChildOf(ignore)) continue;
                if (other.attachedRigidbody && !other.attachedRigidbody.isKinematic) continue;
                if (other.GetComponentInParent<IStaggerable>() != null) continue;
                return false;
            }

            return true;
        }
    }
}
