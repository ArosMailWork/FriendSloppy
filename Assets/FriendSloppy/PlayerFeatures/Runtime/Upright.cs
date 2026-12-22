// Shared get-up math: the upright rotation closest to a tumbled body (used by the player and by test dummies).
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public static class Upright
    {
        /// <summary>Stands the body up along the shortest arc and returns that rotation (yaw only).</summary>
        public static Quaternion Nearest(Quaternion body)
        {
            Vector3 up = body * Vector3.up;
            // Exactly upside down has no shortest arc: flip around the body's own right axis so the result is stable.
            Quaternion straighten = up.y < -0.999f
                ? Quaternion.AngleAxis(180f, body * Vector3.right)
                : Quaternion.FromToRotation(up, Vector3.up);
            return Quaternion.Euler(0f, (straighten * body).eulerAngles.y, 0f);
        }
    }
}
