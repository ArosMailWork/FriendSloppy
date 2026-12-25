// Fades a player's movement in one horizontal direction (e.g. away from a dragged prop that lags). Set it through
// PlayerContext.SetMoveFade; the controller passes its wanted velocity through here.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public static class MoveFade
    {
        /// <summary>Leaves only allowed (0..1) of the velocity part along away (horizontal, normalized).</summary>
        public static Vector3 Limit(Vector3 velocity, Vector3 away, float allowed)
        {
            float outward = Vector3.Dot(velocity, away);
            return outward > 0f ? velocity - away * (outward * (1f - allowed)) : velocity;
        }
    }
}
