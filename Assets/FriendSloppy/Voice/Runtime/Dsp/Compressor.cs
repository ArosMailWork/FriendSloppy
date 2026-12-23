// Makes speech dense and loud: lifts the whole voice, holds the loud parts back (soft knee 4:1) and turns what is far
// below speech further down, so pauses do not get louder. Expects speech already normalised by AutoGain.
using System;

namespace FriendSloppy.Voice
{
    public sealed class Compressor
    {
        const float ThresholdDb = -24f, Ratio = 4f, KneeDb = 8f;
        const float MakeupDb = 15f;
        const float ExpandBelowDb = -30f;  // quieter than this is background, not speech
        const float ExpandSlope = 1f;      // extra dB of cut per dB below that
        const float MaxCutDb = 18f;
        const float AverageMs = 8f;             // loudness is measured over about this long
        const float AttackMs = 5f, ReleaseMs = 100f;

        readonly float average, attack, release;
        float mean, envelope; // short-time power and its attack / release follower

        public Compressor(int sampleRate)
        {
            average = 1f - (float)Math.Exp(-1000.0 / (AverageMs * sampleRate));
            attack = 1f - (float)Math.Exp(-1000.0 / (AttackMs * sampleRate));
            release = 1f - (float)Math.Exp(-1000.0 / (ReleaseMs * sampleRate));
        }

        /// <summary>Gain in dB for a signal at this level.</summary>
        public static float GainDb(float levelDb)
        {
            float over = levelDb - ThresholdDb, slope = 1f - 1f / Ratio, cut = 0f;
            if (over >= KneeDb / 2) cut = slope * over;
            else if (over > -KneeDb / 2) cut = slope * (over + KneeDb / 2) * (over + KneeDb / 2) / (2 * KneeDb);
            float expand = Math.Min(MaxCutDb, Math.Max(0f, ExpandBelowDb - levelDb) * ExpandSlope);
            return MakeupDb - cut - expand;
        }

        public void Process(float[] samples, int count)
        {
            for (int i = 0; i < count; i++)
            {
                mean += (samples[i] * samples[i] - mean) * average;
                envelope += (mean - envelope) * (mean > envelope ? attack : release);
                samples[i] *= (float)Math.Pow(10, GainDb(10f * (float)Math.Log10(envelope + 1e-12f)) / 20f);
            }
        }
    }
}
