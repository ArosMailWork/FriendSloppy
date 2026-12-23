// Look-ahead peak limiter (48 kHz): output never exceeds the ceiling. The very top of extreme peaks is rounded off first,
// so a single spike does not duck the whole voice. Peaks are detected between the samples too ("true peak").
// Delays the signal by 5 ms. Works in 1 ms blocks; feed it blocks whose length is a multiple of Block.
using System;

namespace FriendSloppy.Voice
{
    public sealed class PeakLimiter
    {
        public const int Block = 48;
        const int Ahead = 5;              // blocks of look-ahead
        const float Release = 0.1f;       // share of the way back to unity per block (about 10 ms)
        const float Top = 0.95f;          // above the knee samples are bent softly towards this

        readonly float[] delay = new float[Block * Ahead];
        readonly float[] need = new float[Ahead + 1]; // gain each upcoming block can take, newest last
        float gain = 1f;
        int delayPos;

        readonly float ceiling, knee;
        static readonly float[] Between = Interpolator(); // 8 taps for each of the 3 points between two samples
        readonly float[] history = new float[8];

        static float[] Interpolator()
        {
            var taps = new float[24];
            for (int q = 1; q < 4; q++)
                for (int j = 0; j < 8; j++)
                {
                    double t = j - 3 - q / 4.0;
                    taps[(q - 1) * 8 + j] = (float)(Math.Sin(Math.PI * t) / (Math.PI * t) * (0.54 + 0.46 * Math.Cos(Math.PI * t / 4.5)));
                }
            return taps;
        }

        /// <summary>For decoded audio: the codec overshoots the peaks it was given, so they are bent softly instead of
        /// ducking the whole voice.</summary>
        public static PeakLimiter ForReceive() => new PeakLimiter(0.86f, 0.7f);

        /// <summary>Highest level around the newest samples, the reconstructed wave between them included.</summary>
        float TruePeak(float sample)
        {
            Array.Copy(history, 1, history, 0, 7);
            history[7] = sample;
            float peak = Math.Abs(sample);
            for (int q = 0; q < 24; q += 8)
            {
                float v = 0f;
                for (int j = 0; j < 8; j++) v += history[j] * Between[q + j];
                peak = Math.Max(peak, Math.Abs(v));
            }
            return peak;
        }

        /// <param name="ceiling">highest output level (true peak); 0.82 = -1.7 dBFS.</param>
        /// <param name="knee">soft saturation starts here; above the ceiling = none.</param>
        public PeakLimiter(float ceiling = 0.82f, float knee = 1f) { this.ceiling = ceiling; this.knee = knee; for (int i = 0; i < need.Length; i++) need[i] = 1f; }

        public void Process(float[] samples, int count)
        {
            for (int offset = 0; offset + Block <= count; offset += Block)
            {
                float peak = 0f;
                for (int i = 0; i < Block; i++)
                {
                    float x = samples[offset + i], level = Math.Abs(x);
                    if (level > knee && knee < ceiling)
                        samples[offset + i] = Math.Sign(x) * (knee + (Top - knee) * (float)Math.Tanh((level - knee) / (Top - knee)));
                    peak = Math.Max(peak, TruePeak(samples[offset + i]));
                }
                Array.Copy(need, 1, need, 0, Ahead);
                need[Ahead] = peak > ceiling ? ceiling / peak : 1f;

                // need[0] is the block leaving now; need[b] must be reached after b more blocks, so the gain slides down in time.
                float next = Math.Min(gain + (1f - gain) * Release, need[0]);
                for (int b = 1; b <= Ahead; b++) next = Math.Min(next, gain + (need[b] - gain) / b);

                for (int i = 0; i < Block; i++)
                {
                    float g = gain + (next - gain) * (i + 1) / Block, x = samples[offset + i];
                    samples[offset + i] = Math.Max(-ceiling, Math.Min(ceiling, delay[delayPos] * g));
                    delay[delayPos] = x;
                    delayPos = (delayPos + 1) % delay.Length;
                }
                gain = next;
            }
        }
    }
}
