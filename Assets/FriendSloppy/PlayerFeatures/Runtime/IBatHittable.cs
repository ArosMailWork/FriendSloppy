using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    /// <summary>A ball that reacts to a swing with its own speed instead of the weapon's prop push.</summary>
    public interface IBatHittable
    {
        /// <summary>False = treated like any other prop.</summary>
        bool IsBattable { get; }

        /// <summary>Server only. look = full view direction of the batter.</summary>
        void ServerBatHit(Vector3 look);
    }
}
