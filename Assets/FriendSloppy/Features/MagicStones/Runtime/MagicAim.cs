// MagicStones feature: what is under the crosshair (client) and whether the user can see it (server).
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public static class MagicAim
    {
        private const float AssistRadius = 0.2f; // a near miss this close still counts (m)

        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>The staggerable target (player, dummy, NPC) in front of the view, or null. Walls block.</summary>
        public static NetworkIdentity Find(PlayerContext user, float range)
        {
            Transform view = user.ViewPoint;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, Hits, range, ~0, QueryTriggerInteraction.Ignore);
            NetworkIdentity target = Target(count, user.Root.transform);
            if (target) return target;

            count = Physics.SphereCastNonAlloc(view.position, AssistRadius, view.forward, Hits, range, ~0, QueryTriggerInteraction.Ignore);
            return Target(count, user.Root.transform);
        }

        // The nearest hit that is not the user's own body.
        private static NetworkIdentity Target(int count, Transform user)
        {
            Collider best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance <= 0f || hit.distance >= bestDistance || hit.collider.transform.IsChildOf(user)) continue;
                best = hit.collider;
                bestDistance = hit.distance;
            }

            return best && best.GetComponentInParent<IStaggerable>() != null ? best.GetComponentInParent<NetworkIdentity>() : null;
        }

        /// <summary>True when the target's middle or head is not hidden behind the level or a prop.</summary>
        public static bool CanSee(PlayerContext user, NetworkIdentity target)
        {
            Vector3 middle = target.transform.position;
            Vector3 head = target.TryGetComponent(out PlayerFeatureHost host) ? host.Context.ViewPoint.position : middle + Vector3.up * 0.6f;
            Vector3 eye = user.ViewPoint.position;
            return Clear(eye, middle, user.Root.transform, target.transform) || Clear(eye, head, user.Root.transform, target.transform);
        }

        private static bool Clear(Vector3 from, Vector3 to, Transform user, Transform target)
        {
            Vector3 d = to - from;
            int count = Physics.RaycastNonAlloc(from, d.normalized, Hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = Hits[i].collider;
                if (hit.transform.IsChildOf(user) || hit.transform.IsChildOf(target)) continue;
                if (hit.GetComponentInParent<IStaggerable>() == null) return false; // other bodies do not hide the target
            }

            return true;
        }
    }
}
