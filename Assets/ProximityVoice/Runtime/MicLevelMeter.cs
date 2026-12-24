// Pure maths of the local mic meter: raw samples -> loudness 0..1 on a dB scale -> smoothed value for UI.
// Tune the range and speeds with the constants below.
using System;
using UnityEngine;

namespace ProximityVoice
{
    public static class MicLevelMeter
    {
        const float FloorDb = -58f; // at or below = 0 (room noise)
        const float CeilDb = -12f;  // at or above = 1; processed speech (about -15 dB while talking) nearly fills it
        const float Rise = 30f;     // smoothing speed going up (1/s)
        const float Fall = 7f;      // smoothing speed going down (1/s)

        public static float Loudness(ReadOnlySpan<float> samples)
        {
            if (samples.Length == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
            return FromRms(Mathf.Sqrt(sum / samples.Length));
        }

        public static float FromRms(float rms) =>
            rms <= 0f ? 0f : Mathf.InverseLerp(FloorDb, CeilDb, 20f * Mathf.Log10(rms));

        public static float Smooth(float current, float target, float deltaTime)
        {
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-(target > current ? Rise : Fall) * deltaTime));
            return next < 0.005f && target <= 0f ? 0f : next;
        }
    }
}
