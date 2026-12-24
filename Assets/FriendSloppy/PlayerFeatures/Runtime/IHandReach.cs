// "Reach out and press that" seam (implemented by Hands, used by Interact). Position only, never scale.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IHandReach
    {
        /// <summary>
        /// A hand goes to touch the world point (a surface point, with that surface's normal) and comes back.
        /// False = that hand is busy (gesture, swing) or missing.
        /// </summary>
        bool Reach(Vector3 worldPoint, Vector3 normal, bool leftHand);
    }

    /// <summary>Safety cap for a reach: far above any interaction range, only stops nonsense (bad network data).</summary>
    public static class HandReachLimit
    {
        public const float Distance = 10f; // m
    }

    /// <summary>Marker for a hands-lock owner that only occupies the right hand (a held item): the left one can still press things.</summary>
    public interface IRightHandClaim
    {
    }
}
