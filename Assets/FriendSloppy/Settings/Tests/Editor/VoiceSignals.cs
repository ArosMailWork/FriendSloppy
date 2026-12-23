using System;

namespace FriendSloppy.Settings.Tests
{
    /// <summary>Synthetic, repeatable test audio (48 kHz mono) and the measurements used on it.</summary>
    public static class VoiceSignals
    {
        /// <summary>Speech-like: a voiced source with vowel formants and hiss bursts, in syllables with pauses between
        /// words. rms is the loudness of the whole clip.</summary>
        public static float[] Speech(float seconds, float rms, bool fricatives = true)
        {
            var random = new Random(7);
            var x = new float[(int)(seconds * 48000) / 960 * 960];
            double phase = 0, previous = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / 48000.0;
                phase += 2 * Math.PI * (130 + 35 * Math.Sin(2 * Math.PI * 0.9 * t)) / 48000;
                double voiced = 0;
                for (int h = 1; h <= 30; h++)
                {
                    double hz = h * 130.0;
                    double formants = 1 / (1 + Math.Pow((hz - 600) / 200, 2)) + 0.6 / (1 + Math.Pow((hz - 1700) / 300, 2))
                                      + 0.25 / (1 + Math.Pow((hz - 2900) / 500, 2)) + 0.03;
                    voiced += Math.Sin(h * phase) * formants;
                }
                double white = random.NextDouble() - 0.5, hiss = white - previous;
                previous = white;
                double word = t % 1.6 < 1.2 ? 1 : 0; // 1.2 s of words, 0.4 s pause
                double syllable = Math.Pow(Math.Sin(Math.PI * (t * 4 % 1)), 2);
                bool fricative = fricatives && (int)(t * 4) % 5 == 4;
                x[i] = (float)(word * syllable * (fricative ? hiss * 0.6 : voiced * 0.4));
            }
            return Scale(x, rms);
        }

        /// <summary>White noise, or a fan / mains hum like rumble.</summary>
        public static float[] Noise(float seconds, float rms, bool fan = false)
        {
            var random = new Random(11);
            var x = new float[(int)(seconds * 48000) / 960 * 960];
            float low = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                float white = (float)random.NextDouble() - 0.5f;
                low += 0.05f * (white - low);
                x[i] = fan ? low * 4 + white * 0.15f + 0.1f * (float)Math.Sin(2 * Math.PI * 100 * i / 48000.0) : white;
            }
            return Scale(x, rms);
        }

        static float[] Scale(float[] x, float rms)
        {
            double sum = 0;
            foreach (float v in x) sum += v * v;
            float k = rms / (float)Math.Sqrt(sum / x.Length);
            for (int i = 0; i < x.Length; i++) x[i] *= k;
            return x;
        }

        public static float Db(float[] x, int from = 0, int to = -1)
        {
            if (to < 0) to = x.Length;
            double sum = 1e-20;
            for (int i = from; i < to; i++) sum += x[i] * x[i];
            return 10f * (float)Math.Log10(sum / (to - from));
        }

        /// <summary>What a listener gets: Opus encode, decode and the receive limiter.</summary>
        public static float[] ThroughCodec(float[] x)
        {
            var encoder = FriendSloppy.Voice.VoiceCodec.CreateEncoder();
            var decoder = FriendSloppy.Voice.VoiceCodec.CreateDecoder();
            var limiter = FriendSloppy.Voice.PeakLimiter.ForReceive();
            var heard = new float[x.Length / 960 * 960];
            var frame = new float[960];
            var input = new float[960];
            var packet = new byte[1200];
            for (int f = 0; f < heard.Length / 960; f++)
            {
                Array.Copy(x, f * 960, input, 0, 960);
                var data = new byte[encoder.Encode(input, 960, packet)];
                Array.Copy(packet, data, data.Length);
                decoder.Decode(data, frame, 960, false);
                limiter.Process(frame, 960);
                Array.Copy(frame, 0, heard, f * 960, 960);
            }
            return heard;
        }

        /// <summary>Integrated loudness, ITU-R BS.1770: weighted like the ear hears, silence gated out.</summary>
        public static float Lufs(float[] x, int from = 0)
        {
            float[] k = Filter(Filter(x, 1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585),
                               1.0, -2.0, 1.0, -1.99004745483398, 0.99007225036621);
            var blocks = new System.Collections.Generic.List<double>();
            for (int s = from; s + 19200 <= k.Length; s += 4800)
            {
                double power = Math.Pow(10, Db(k, s, s + 19200) / 10);
                if (-0.691 + 10 * Math.Log10(power) > -70) blocks.Add(power);
            }
            double mean = 0, gated = 0;
            foreach (double b in blocks) mean += b / blocks.Count;
            int n = 0;
            foreach (double b in blocks)
                if (b > mean / 10) { gated += b; n++; }
            return (float)(-0.691 + 10 * Math.Log10(gated / n));
        }

        static float[] Filter(float[] x, double b0, double b1, double b2, double a1, double a2)
        {
            var y = new float[x.Length];
            double z1 = 0, z2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double v = x[i], o = b0 * v + z1;
                z1 = b1 * v - a1 * o + z2;
                z2 = b2 * v - a2 * o;
                y[i] = (float)o;
            }
            return y;
        }

        /// <summary>Loudness while talking: 20 ms frames within 10 dB of the clip's average (pauses left out).</summary>
        public static float SpeechDb(float[] x, int from = 0)
        {
            float gate = Db(x, from) - 10f;
            double sum = 0;
            int frames = 0;
            for (int i = from; i + 960 <= x.Length; i += 960)
            {
                float db = Db(x, i, i + 960);
                if (db < gate) continue;
                sum += Math.Pow(10, db / 10);
                frames++;
            }
            return 10f * (float)Math.Log10(sum / Math.Max(1, frames));
        }

        /// <summary>Signal to error ratio after lining the output up with the input (delay 0..maxLag samples).</summary>
        public static float BestSnrDb(float[] input, float[] output, int maxLag, int from = 4800)
        {
            float best = -99f;
            for (int lag = 0; lag <= maxLag; lag++)
            {
                double signal = 0, error = 1e-20;
                for (int i = from; i < input.Length - maxLag; i += 3)
                {
                    double d = output[i + lag] - input[i];
                    signal += input[i] * input[i];
                    error += d * d;
                }
                best = Math.Max(best, 10f * (float)Math.Log10(signal / error));
            }
            return best;
        }
    }
}
