// Three-band compressor (lows / voice body / consonants): each band is evened out on its own, so a loud vowel does not
// duck the consonants and much less clipping is needed for the same loudness. The bands add back to the input exactly.
using System;

namespace FriendSloppy.Voice
{
    public sealed class MultibandCompressor
    {
        const double LowHz = 300, HighHz = 2500;
        const float LowThresholdDb = -18f, MidThresholdDb = -18f, HighThresholdDb = -24f;
        const float Slope = 0.66f;                                      // 3:1 above the threshold
        const float Average = 0.004f, Attack = 0.01f, Release = 0.0004f; // per sample at 48 kHz: 5, 2, 50 ms

        struct LowPass
        {
            float b0, b1, a1, a2, x1, x2, y1, y2;

            public LowPass(double hz, int rate)
            {
                double w = 2 * Math.PI * hz / rate, alpha = Math.Sin(w) / Math.Sqrt(2), cos = Math.Cos(w), a0 = 1 + alpha;
                this = default;
                b0 = (float)((1 - cos) / 2 / a0); b1 = 2 * b0;
                a1 = (float)(-2 * cos / a0); a2 = (float)((1 - alpha) / a0);
            }

            public float Next(float x)
            {
                float y = b0 * x + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        struct Band
        {
            float mean, envelope, threshold;

            public Band(float thresholdDb) { this = default; threshold = thresholdDb; }

            public float Next(float x)
            {
                mean += (x * x - mean) * Average;
                envelope += (mean - envelope) * (mean > envelope ? Attack : Release);
                float over = 10f * (float)Math.Log10(envelope + 1e-12f) - threshold;
                return over <= 0f ? x : x * (float)Math.Pow(10, -over * Slope / 20f);
            }
        }

        LowPass low1, low2, mid1, mid2;
        Band low = new Band(LowThresholdDb), mid = new Band(MidThresholdDb), high = new Band(HighThresholdDb);

        public MultibandCompressor(int sampleRate)
        {
            low1 = low2 = new LowPass(LowHz, sampleRate);
            mid1 = mid2 = new LowPass(HighHz, sampleRate);
        }

        public void Process(float[] samples, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float l = low2.Next(low1.Next(samples[i])), rest = samples[i] - l;
                float m = mid2.Next(mid1.Next(rest));
                samples[i] = low.Next(l) + mid.Next(m) + high.Next(rest - m);
            }
        }
    }
}
