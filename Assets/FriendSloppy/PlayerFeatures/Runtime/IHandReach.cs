// "Reach out and press that" seam (implemented by Hands, used by Interact). Position only, never scale.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IHandReach
    {
        /// <summary>A hand goes to the world point and comes back. False = that hand is busy (gesture, swing) or missing.</summary>
        bool Reach(Vector3 worldPoint, bool leftHand);
    }

    /// <summary>Marker for a hands-lock owner that only occupies the right hand (a held item): the left one can still press things.</summary>
    public interface IRightHandClaim
    {
    }
}
