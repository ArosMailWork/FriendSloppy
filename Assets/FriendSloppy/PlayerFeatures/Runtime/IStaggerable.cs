// Something that can be staggered (knocked into a tumbling ragdoll) by hits. Implemented by the player; called on the server only.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IStaggerable
    {
        /// <summary>Server only. impulse = velocity change (direction * strength); duration in seconds (0 = default).</summary>
        void ServerStagger(Vector3 impulse, float duration);
    }
}
