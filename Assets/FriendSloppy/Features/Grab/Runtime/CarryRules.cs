// Pure rules of carrying weight (no scene objects), so they can be unit tested. Used by Grabbable and PlayerGrabber.
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public static class CarryRules
    {
        public static bool IsTooHeavy(float mass, int holders, float holderStrength) => holders > 0 && mass > holders * holderStrength;

        /// <summary>
        /// How far in front of the camera a prop is held: preferred, but far enough that a prop of this radius stays clearance
        /// away from the camera, up to max.
        /// </summary>
        public static float HoldDistance(float preferred, float propRadius, float clearance, float max) =>
            Mathf.Max(preferred, Mathf.Min(propRadius + clearance, max));

        /// <summary>
        /// Movement speed multiplier of one holder: 1 while its share of the mass is at most freeKg, speedAtFull at its full strength
        /// (and beyond), a smooth curve between.
        /// </summary>
        public static float SpeedMultiplier(float mass, int holders, float holderStrength, float freeKg, float speedAtFull)
        {
            float share = mass / Mathf.Max(holders, 1);
            if (share <= freeKg) return 1f;
            return Mathf.SmoothStep(1f, speedAtFull, (share - freeKg) / Mathf.Max(holderStrength - freeKg, 0.01f));
        }

        /// <summary>
        /// May one more player take hold? An E carry is exclusive: nobody joins it, and it cannot start on something already held.
        /// </summary>
        public static bool CanJoin(int holders, int maxHolders, bool carried, bool wantsCarry)
            => !carried && (wantsCarry ? holders == 0 : holders < maxHolders);
    }
}
