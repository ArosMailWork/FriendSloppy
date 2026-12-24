// Shape of the press reach: how far out the hand is over time, and how far an arm can go. Pure functions.
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    public static class HandReach
    {
        public const float OutTime = 0.12f, HoldTime = 0.06f, BackTime = 0.12f;
        public const float Duration = OutTime + HoldTime + BackTime;

        /// <summary>
        /// How far the hand is from its normal pose, <paramref name="time"/> seconds after a press: it leaves from
        /// <paramref name="from"/> (where it was at the press, zero for a resting hand), is at <paramref name="to"/> (the
        /// target) and comes back to zero. So a press during a reach carries on from there without a jump.
        /// </summary>
        public static Vector3 Offset(Vector3 from, Vector3 to, float time)
        {
            if (time >= Duration) return Vector3.zero;
            if (time < OutTime) return Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / OutTime));
            return to * Mathf.SmoothStep(0f, 1f, (Duration - time) / BackTime); // held at 1 until BackTime is left
        }

        /// <summary>The target, pulled back toward the shoulder when it is farther than the arm is long.</summary>
        public static Vector3 Clamp(Vector3 shoulder, Vector3 target, float armLength) =>
            shoulder + Vector3.ClampMagnitude(target - shoulder, armLength);
    }
}
