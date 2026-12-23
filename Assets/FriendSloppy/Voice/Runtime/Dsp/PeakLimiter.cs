// Look-ahead peak limiter (48 kHz): output never exceeds the ceiling. The very top of extreme peaks is rounded off first,
// so a single spike does not duck the whole voice.
// Delays the signal by 5 ms. Works in 1 ms blocks; feed it blocks whose length is a multiple of Block.
using System;

namespace FriendSloppy.Voice
{
    public sealed class PeakLimiter
    {
        public const int Block = 48;
        const int Ahead = 5;              // blocks of look-ahead
        const float Ceiling = 0.85f;      // -1.4 dBFS: the codec overshoots a little, output stays under -1
        const float Release = 0.1f;       // share of the way back to unity per block (about 10 ms)
        const float Knee = 0.8f, Top = 1.2f; // above the knee samples are bent softly towards Top

        readonly float[] delay = new float[Block * Ahead];
        readonly float[] need = new float[Ahead + 1]; // gain each upcoming block can take, newest last
        float gain = 1f;
        int delayPos;

        public PeakLimiter() { for (int i = 0; i < need.Length; i++) need[i] = 1f; }

        public void Process(float[] samples, int count)
        {
            for (int offset = 0; offset + Block <= count; offset += Block)
            {
                float peak = 0f;
                for (int i = 0; i < Block; i++)
                {
                    float x = samples[offset + i], level = Math.Abs(x);
                    if (level > Knee)
                        samples[offset + i] = Math.Sign(x) * (Knee + (Top - Knee) * (float)Math.Tanh((level - Knee) / (Top - Knee)));
                    peak = Math.Max(peak, Math.Abs(samples[offset + i]));
                }
                Array.Copy(need, 1, need, 0, Ahead);
                need[Ahead] = peak > Ceiling ? Ceiling / peak : 1f;

                // need[0] is the block leaving now; need[b] must be reached after b more blocks, so the gain slides down in time.
                float next = Math.Min(gain + (1f - gain) * Release, need[0]);
                for (int b = 1; b <= Ahead; b++) next = Math.Min(next, gain + (need[b] - gain) / b);

                for (int i = 0; i < Block; i++)
                {
                    float g = gain + (next - gain) * (i + 1) / Block, x = samples[offset + i];
                    samples[offset + i] = Math.Max(-Ceiling, Math.Min(Ceiling, delay[delayPos] * g));
                    delay[delayPos] = x;
                    delayPos = (delayPos + 1) % delay.Length;
                }
                gain = next;
            }
        }
    }
}
