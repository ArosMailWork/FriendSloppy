// How hard loose props get pushed (server). Pure numbers, shared by the carried-item nudge and the melee hit.
using UnityEngine;

namespace FriendSloppy.Features.ItemPush
{
    public static class PushMath
    {
        /// <summary>Speed (m/s) a prop of <paramref name="mass"/> kg gets from an <paramref name="impulse"/> (N*s): light flies, heavy barely moves.</summary>
        public static float HitSpeed(float impulse, float mass, float maxSpeed) => Mathf.Min(maxSpeed, impulse / Mathf.Max(0.01f, mass));

        /// <summary>
        /// Gentle push by a carried item: never faster than the item moves toward the prop nor than <paramref name="maxSpeed"/>,
        /// scaled down above <paramref name="fullPushMass"/> kg.
        /// </summary>
        public static float NudgeSpeed(float approachSpeed, float mass, float maxSpeed, float fullPushMass)
        {
            float share = Mathf.Min(1f, fullPushMass / Mathf.Max(0.01f, mass));
            return Mathf.Clamp(approachSpeed, 0f, maxSpeed) * share;
        }

        /// <summary>True if something without a rigidbody (a wall, a closed door frame...) lies between the two points.</summary>
        public static bool BehindWall(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 1e-3f) return false;

            int count = Physics.RaycastNonAlloc(from, delta / distance, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Hits[i].rigidbody == null) return true;
            return false;
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
    }
}
