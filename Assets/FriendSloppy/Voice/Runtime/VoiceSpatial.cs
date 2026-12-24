// Pure maths of proximity voice: how loud each ear hears a speaker. Full level near, fading along a curve, silent at
// the max distance, and never only in one ear. Distances and curve are set on VoicePlayer; ear constants below.
using System;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public static class VoiceSpatial
    {
        public const float FullDistance = 8f, SilentDistance = 50f; // defaults, in metres
        const float FarEarCut = 0.65f;   // a speaker fully to one side: the other ear still gets 35 % (-9 dB)
        const float SideBlend = 1f;      // metres: closer than this the direction matters less and less

        /// <summary>Default fade: eases out of full volume and eases into silence.</summary>
        public static AnimationCurve DefaultFalloff() => AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        static readonly AnimationCurve shared = DefaultFalloff();

        /// <summary>Volume (0..1) at this distance with the default voice distances and curve: for anything that should
        /// fade like a voice.</summary>
        public static float DistanceGain(float distance) => DistanceGain(distance, FullDistance, SilentDistance, shared);

        /// <param name="falloff">volume (0..1) over the way from the full-level distance (0) to the max distance (1).</param>
        public static float DistanceGain(float distance, float fullLevel, float max, AnimationCurve falloff)
        {
            if (distance >= max) return 0f;
            if (distance <= fullLevel) return 1f;
            return Mathf.Clamp01(falloff.Evaluate((distance - fullLevel) / (max - fullLevel)));
        }

        /// <summary>side: -1 = fully left of the listener, 0 = ahead or behind, 1 = fully right.</summary>
        public static void Ears(float side, float distance, out float left, out float right)
        {
            side = Math.Max(-1f, Math.Min(1f, side)) * Math.Min(1f, distance / SideBlend);
            left = 1f - FarEarCut * Math.Max(0f, side);
            right = 1f - FarEarCut * Math.Max(0f, -side);
        }
    }
}
