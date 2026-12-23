// A chain of all-pass filters: the voice sounds the same, but its sharp one-sided peaks are spread out in time, so it can
// be made louder before the limiter has to act (the usual broadcast trick).
using System;

namespace FriendSloppy.Voice
{
    public sealed class PhaseRotator
    {
        static readonly double[] Stages = { 150, 300, 600, 1100, 2000, 3500 }; // centre of each all-pass in Hz
        const double Q = 0.7;

        readonly float[] a1 = new float[Stages.Length], a2 = new float[Stages.Length];
        readonly float[] z1 = new float[Stages.Length], z2 = new float[Stages.Length];

        public PhaseRotator(int sampleRate)
        {
            for (int s = 0; s < Stages.Length; s++)
            {
                double w = 2 * Math.PI * Stages[s] / sampleRate, alpha = Math.Sin(w) / (2 * Q), a0 = 1 + alpha;
                a1[s] = (float)(-2 * Math.Cos(w) / a0);
                a2[s] = (float)((1 - alpha) / a0);
            }
        }

        public void Process(float[] samples, int count)
        {
            for (int s = 0; s < Stages.Length; s++)
                for (int i = 0; i < count; i++)
                {
                    float x = samples[i], y = a2[s] * x + z1[s];
                    z1[s] = a1[s] * (x - y) + z2[s];
                    z2[s] = x - a2[s] * y;
                    samples[i] = y;
                }
        }
    }
}
