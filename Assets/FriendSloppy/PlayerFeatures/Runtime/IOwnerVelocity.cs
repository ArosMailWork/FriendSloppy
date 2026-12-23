// How fast a player is really moving, also on machines where its body is only a kinematic copy (whose own velocity is 0).
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IOwnerVelocity
    {
        /// <summary>Velocity of the player as its owner simulates it (on the server: as last reported).</summary>
        Vector3 OwnerVelocity { get; }
    }
}
