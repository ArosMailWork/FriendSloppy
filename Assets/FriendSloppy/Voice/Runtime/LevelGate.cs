// Pure "loud enough to send?" gate of the open mic: a frame passes when its loudness (MicLevelMeter scale, 0..1) reaches the
// threshold, and for a short hold time after that so word endings are not cut. Tune with the constants below.
using UnityEngine;

namespace FriendSloppy.Voice
{
    public sealed class LevelGate
    {
        const int HoldMs = 500;             // keeps sending this long after the last loud frame
        const float MaxThreshold = 0.9f;    // sensitivity 0 %
        const float MinThreshold = 0.05f;   // sensitivity 100 % (never 0: silence must not pass)

        int holdLeftMs;

        /// <summary>Menu sensitivity (0..1, higher = quieter speech passes) -> loudness threshold.</summary>
        public static float Threshold(float sensitivity) => Mathf.Lerp(MaxThreshold, MinThreshold, sensitivity);

        public bool Pass(float loudness, float threshold, int frameMs)
        {
            if (loudness >= threshold)
            {
                holdLeftMs = HoldMs;
                return true;
            }
            if (holdLeftMs <= 0) return false;
            holdLeftMs -= frameMs;
            return true;
        }
    }
}
