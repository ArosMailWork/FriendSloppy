// Pure rules of carrying weight (no scene objects), so they can be unit tested. Used by Grabbable and PlayerGrabber.
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public static class CarryRules
    {
        private const float FreeLoadKg = 5f;         // no slowdown up to this many kg per holder
        private const float CurveExcessKg = 34f;     // kg above the free load where the speed is about half
        private const float CurveSharpness = 1.25f;  // higher = heavy loads slow down faster
        private const float MinSpeed = 0.18f;        // never slower than this share of the normal speed
        private const float BodySpeedAtFull = 0.35f; // carried players/NPCs: speed at the holder's full strength
        private const float FadeStart = 0.8f;        // m the prop may lag before walking away from it slows
        private const float FadeLength = 0.8f;       // m further until walking away stops

        /// <summary>The holders cannot lift it off the floor: it is dragged.</summary>
        public static bool IsDragged(float mass, int holders, float holderStrength) => holders > 0 && mass > holders * holderStrength;

        /// <summary>
        /// How far in front of the camera a prop is held: preferred, but far enough that a prop of this radius stays clearance
        /// away from the camera, up to max.
        /// </summary>
        public static float HoldDistance(float preferred, float propRadius, float clearance, float max) =>
            Mathf.Max(preferred, Mathf.Min(propRadius + clearance, max));

        /// <summary>
        /// Speed multiplier for a prop, by the share of one holder: 1 up to 5 kg, about 0.8 at 15, 0.45 at 45, 0.36 at 60,
        /// never below 0.18 (from about 120 kg).
        /// </summary>
        public static float SpeedMultiplier(float mass, int holders)
        {
            float excess = mass / Mathf.Max(holders, 1) - FreeLoadKg;
            if (excess <= 0f) return 1f;
            return Mathf.Max(MinSpeed, 1f / (1f + Mathf.Pow(excess / CurveExcessKg, CurveSharpness)));
        }

        /// <summary>Speed multiplier for a carried player/NPC: relative to the (large) strength one holder has for bodies.</summary>
        public static float BodySpeedMultiplier(float mass, int holders, float holderStrength)
        {
            float share = mass / Mathf.Max(holders, 1);
            if (share <= FreeLoadKg) return 1f;
            return Mathf.SmoothStep(1f, BodySpeedAtFull, (share - FreeLoadKg) / Mathf.Max(holderStrength - FreeLoadKg, 0.01f));
        }

        /// <summary>How much of the walk away from the prop is left (1..0): distance = holder to grab point, rest = at grab time.</summary>
        public static float AwayAllowed(float distance, float rest) => 1f - Mathf.Clamp01((distance - rest - FadeStart) / FadeLength);

        /// <summary>
        /// May one more player take hold? An E carry is exclusive: nobody joins it, and it cannot start on something already held.
        /// </summary>
        public static bool CanJoin(int holders, int maxHolders, bool carried, bool wantsCarry)
            => !carried && (wantsCarry ? holders == 0 : holders < maxHolders);
    }
}
