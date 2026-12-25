// Pure maths of proximity voice: how loud each ear hears a speaker. Full level near, inverse distance law further away,
// silent at the max distance, and never only in one ear. Distances and curve are set on VoicePlayer; ear constants below.
using System;
using UnityEngine;

namespace ProximityVoice
{
    public static class VoiceSpatial
    {
        public const float FullDistance = 2f;    // default: full voice volume up to here (m)
        public const float SilentDistance = 18f; // default: a voice is silent from here (m)
        const float FadeStart = 0.6f;    // part of the silent distance where the fade to silence begins
        const float FarEarCut = 0.65f;   // a speaker fully to one side: the other ear still gets 35 % (-9 dB)
        const float SideBlend = 1f;      // metres: closer than this the direction matters less and less

        /// <summary>The default curve has no keys, which means "use <see cref="Rolloff"/>". Draw keys to override it.</summary>
        public static AnimationCurve DefaultFalloff() => new AnimationCurve();

        /// <summary>Volume (0..1) of a sound at this distance, close to real life: full up to <paramref name="reference"/>,
        /// then the inverse distance law (-6 dB per doubling), faded smoothly to silence before <paramref name="max"/>.</summary>
        public static float Rolloff(float distance, float reference, float max)
        {
            if (distance >= max) return 0f;
            if (distance <= reference) return 1f;
            float start = Math.Max(reference, max * FadeStart);
            float t = Math.Max(0f, (distance - start) / (max - start));
            return reference / distance * (1f - t * t * (3f - 2f * t));
        }

        /// <summary>Volume (0..1) at this distance with the default voice distances.</summary>
        public static float DistanceGain(float distance) => Rolloff(distance, FullDistance, SilentDistance);

        /// <param name="falloff">volume (0..1) over the way from the full-level distance (0) to the max distance (1);
        /// null or without keys = <see cref="Rolloff"/>.</param>
        public static float DistanceGain(float distance, float fullLevel, float max, AnimationCurve falloff)
        {
            if (falloff == null || falloff.length == 0) return Rolloff(distance, fullLevel, max);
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
