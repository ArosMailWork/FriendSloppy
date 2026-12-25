// How a crouching body gets shorter: read IBodyCrouch.CrouchDrop from the player and move things with CrouchShape.
// Only a middle zone is compressed; everything below stays, everything above moves down rigidly.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IBodyCrouch
    {
        /// <summary>Metres the top of the body is lowered right now (0 = standing), already eased.</summary>
        float CrouchDrop { get; }
    }

    public static class CrouchShape
    {
        /// <summary>Height of point y after the zone [low, high] lost 'drop' of its length.</summary>
        public static float Shift(float y, float low, float high, float drop)
        {
            if (y <= low) return y;
            if (y >= high) return y - drop;
            return low + (y - low) * (high - low - drop) / (high - low);
        }

        /// <summary>A capsule can lose at most its straight part: below that it is a ball.</summary>
        public static float ClampDrop(float drop, float capsuleHeight, float capsuleRadius) =>
            Mathf.Clamp(drop, 0f, Mathf.Max(0f, capsuleHeight - 2f * capsuleRadius));

        /// <summary>Crouched while the key is held, and afterwards for as long as there is no room to stand.</summary>
        public static bool StaysCrouched(bool wanted, bool crouched, bool roomToStand) => wanted || (crouched && !roomToStand);
    }
}
