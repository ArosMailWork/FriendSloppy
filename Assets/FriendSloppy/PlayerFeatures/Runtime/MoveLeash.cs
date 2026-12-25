// A leash keeps a player near a point (e.g. holding something too heavy to move). Set it through PlayerContext.SetLeash;
// the controller passes its velocity through here, so the player is stopped at the edge instead of pulled or teleported.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public static class MoveLeash
    {
        /// <summary>Removes the horizontal part of velocity that leads farther from center, once position is radius or more away.</summary>
        public static Vector3 Limit(Vector3 position, Vector3 velocity, Vector3 center, float radius)
        {
            Vector3 away = position - center;
            away.y = 0f;
            if (away.sqrMagnitude < radius * radius || away.sqrMagnitude < 0.0001f) return velocity;
            away.Normalize();
            float outward = Vector3.Dot(velocity, away);
            return outward > 0f ? velocity - away * outward : velocity;
        }
    }
}
