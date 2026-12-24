// Shape of the press reach: how far out the hand is over time, and how far an arm can go. Pure functions.
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    public static class HandReach
    {
        public const float OutTime = 0.12f, HoldTime = 0.06f, BackTime = 0.12f;
        public const float Duration = OutTime + HoldTime + BackTime;

        /// <summary>0 = normal pose, 1 = touching the target; <paramref name="time"/> in seconds since the press.</summary>
        public static float Weight(float time)
        {
            if (time <= 0f || time >= Duration) return 0f;
            if (time < OutTime) return Mathf.SmoothStep(0f, 1f, time / OutTime);
            return Mathf.SmoothStep(0f, 1f, (Duration - time) / BackTime);
        }

        /// <summary>The target, pulled back toward the shoulder when it is farther than the arm is long.</summary>
        public static Vector3 Clamp(Vector3 shoulder, Vector3 target, float armLength) =>
            shoulder + Vector3.ClampMagnitude(target - shoulder, armLength);
    }
}
