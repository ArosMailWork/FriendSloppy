// A body with its own reaction to a weapon hit (knock-out time per kind of target).
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IBatVictim
    {
        float KnockoutSeconds { get; }

        /// <summary>Server only: who swung.</summary>
        void ServerHitBy(Transform attacker);
    }
}
