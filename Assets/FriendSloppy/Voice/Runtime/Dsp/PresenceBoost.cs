// Gentle peaking EQ around 3 kHz: consonants come through more clearly and the voice sounds closer.
using System;

namespace FriendSloppy.Voice
{
    public sealed class PresenceBoost
    {
        const double CentreHz = 3000, Q = 0.8, GainDb = 3;

        readonly float b0, b1, b2, a1, a2;
        float z1, z2;

        public PresenceBoost(int sampleRate)
        {
            double w = 2 * Math.PI * CentreHz / sampleRate, alpha = Math.Sin(w) / (2 * Q), cos = Math.Cos(w);
            double a = Math.Pow(10, GainDb / 40), a0 = 1 + alpha / a;
            b0 = (float)((1 + alpha * a) / a0); b1 = (float)(-2 * cos / a0); b2 = (float)((1 - alpha * a) / a0);
            a1 = b1; a2 = (float)((1 - alpha / a) / a0);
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
