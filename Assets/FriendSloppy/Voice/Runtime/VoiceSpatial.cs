// Pure maths of proximity voice: how loud each ear hears a speaker. Full level near, gentle fading, silent at the max
// distance, and never only in one ear. Tune with the constants below.
using System;

namespace FriendSloppy.Voice
{
    public static class VoiceSpatial
    {
        const float Slope = 0.7f;        // fading after the full-level distance (1 = inverse law)
        const float TaperStart = 0.6f;   // share of the max distance where the final fade to silence begins
        const float FarEarCut = 0.65f;   // a speaker fully to one side: the other ear still gets 35 % (-9 dB)
        const float SideBlend = 1f;      // metres: closer than this the direction matters less and less

        public static float DistanceGain(float distance, float fullLevel, float max)
        {
            if (distance >= max) return 0f;
            float gain = distance <= fullLevel ? 1f : (float)Math.Pow(fullLevel / distance, Slope);
            float taper = max * TaperStart;
            return distance <= taper ? gain : gain * (max - distance) / (max - taper);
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
