// Shape of the press reach: how far out the hand is over time, and where it stops. Pure functions.
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    public static class HandReach
    {
        public const float HoldTime = 0.1f;                        // the hand rests on the point this long (s)
        public const float NearTravel = 0.11f, FarTravel = 0.17f;  // time out, and again back, for a near / far target (s)
        public const float NearDistance = 0.7f, FarDistance = 3f;  // distance from the eye where those times apply (m)

        /// <summary>Time out (and back) for a target that far from the eye: longer for far ones, so it does not look like a jump.</summary>
        public static float TravelTime(float distance) =>
            Mathf.Lerp(NearTravel, FarTravel, Mathf.InverseLerp(NearDistance, FarDistance, distance));

        public static float Duration(float travel) => travel * 2f + HoldTime;

        /// <summary>
        /// How far the hand is from its normal pose, <paramref name="time"/> seconds after a press: it leaves from
        /// <paramref name="from"/> (where it was at the press, zero for a resting hand), is at <paramref name="to"/> (the
        /// target) and comes back to zero. So a press during a reach carries on from there without a jump.
        /// </summary>
        public static Vector3 Offset(Vector3 from, Vector3 to, float time, float travel)
        {
            float left = Duration(travel) - time;
            if (left <= 0f) return Vector3.zero;
            if (time < travel) return Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / travel));
            return to * Mathf.SmoothStep(0f, 1f, left / travel); // held at 1 until only the way back is left
        }

        /// <summary>Where the centre of a round hand goes so that its surface touches the point without sinking in.</summary>
        public static Vector3 Center(Vector3 point, Vector3 normal, float radius) => point + normal.normalized * radius;
    }
}
