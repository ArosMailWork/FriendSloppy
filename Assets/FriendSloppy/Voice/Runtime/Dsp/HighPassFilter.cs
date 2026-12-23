// Second order (Butterworth) high-pass: removes DC offset, desk thumps and most mains hum before anything else.
using System;

namespace FriendSloppy.Voice
{
    public sealed class HighPassFilter
    {
        readonly float b0, b1, b2, a1, a2;
        float z1, z2;

        public HighPassFilter(int sampleRate, float cutoffHz = 90f)
        {
            double w = 2 * Math.PI * cutoffHz / sampleRate, alpha = Math.Sin(w) / Math.Sqrt(2), cos = Math.Cos(w), a0 = 1 + alpha;
            b0 = (float)((1 + cos) / 2 / a0); b1 = (float)(-(1 + cos) / a0); b2 = b0;
            a1 = (float)(-2 * cos / a0); a2 = (float)((1 - alpha) / a0);
        }

        public void Process(float[] samples, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = samples[i], y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                samples[i] = y;
            }
        }
    }
}
