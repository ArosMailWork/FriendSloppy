// Steady-noise suppressor for 48 kHz mono: short-time FFT, a tracked noise floor per frequency bin and a Wiener gain with
// "decision-directed" smoothing (avoids the chirpy "musical noise"). 20 ms windows, 10 ms hop, delays the signal by 10 ms.
// Feed it blocks whose length is a multiple of Hop. Tune with the constants below.
using System;

namespace FriendSloppy.Voice
{
    public sealed class NoiseSuppressor
    {
        public const int Hop = 480;
        const int Window = Hop * 2, Size = 1024, Bins = Size / 2 + 1;
        const float MinGain = 0.14f;       // deepest cut (-17 dB): leaves a little natural room tone
        const float OverSubtract = 1.2f;   // noise is assumed this much louder than measured
        const float PriorSmooth = 0.98f;   // decision-directed weight of the previous frame
        const float NoiseRise = 1.007f;    // noise floor climbs about 3 dB/s while the bin holds more than noise
        const float SpeechRatio = 2.5f;      // a bin this far above the floor is treated as speech, not noise

        static readonly float[] Shape = MakeWindow();
        readonly float[] input = new float[Window], overlap = new float[Hop], re = new float[Size], im = new float[Size];
        readonly float[] smoothed = new float[Bins], noise = new float[Bins], cleanPower = new float[Bins], gain = new float[Bins];
        int frames;

        static float[] MakeWindow()
        {
            var w = new float[Window]; // square-root Hann: analysis x synthesis adds up to exactly 1
            for (int i = 0; i < Window; i++) w[i] = (float)Math.Sin(Math.PI * (i + 0.5) / Window);
            return w;
        }

        /// <summary>In place. With enabled = false the audio is only delayed (the noise floor keeps being learnt).</summary>
        public void Process(float[] samples, int count, bool enabled = true)
        {
            for (int offset = 0; offset + Hop <= count; offset += Hop) Step(samples, offset, enabled);
        }

        void Step(float[] samples, int offset, bool enabled)
        {
            Array.Copy(input, Hop, input, 0, Hop);
            Array.Copy(samples, offset, input, Hop, Hop);
            for (int i = 0; i < Size; i++) { re[i] = i < Window ? input[i] * Shape[i] : 0f; im[i] = 0f; }
            Fft.Transform(re, im, false);

            frames++;
            for (int k = 0; k < Bins; k++)
            {
                float power = re[k] * re[k] + im[k] * im[k] + 1e-12f;
                smoothed[k] = frames == 1 ? power : 0.8f * smoothed[k] + 0.2f * power;
                // Floor: follows drops quickly, follows rises only slowly, so speech does not raise it.
                if (frames <= 10) noise[k] = frames == 1 ? power : noise[k] + (power - noise[k]) / frames;
                else if (smoothed[k] < noise[k]) noise[k] += 0.2f * (smoothed[k] - noise[k]);
                else if (smoothed[k] < noise[k] * SpeechRatio) noise[k] += 0.02f * (smoothed[k] - noise[k]);
                else noise[k] *= NoiseRise;

                float n = noise[k] * OverSubtract;
                float posterior = power / n;
                float prior = PriorSmooth * cleanPower[k] / n + (1f - PriorSmooth) * Math.Max(posterior - 1f, 0f);
                float g = Math.Max(prior / (1f + prior), MinGain);
                cleanPower[k] = g * g * power;
                gain[k] = enabled ? g : 1f;
            }

            float left = gain[0];
            for (int k = 0; k < Bins; k++)
            {
                float here = gain[k], g = 0.25f * left + 0.5f * here + 0.25f * gain[Math.Min(k + 1, Bins - 1)];
                left = here;
                re[k] *= g; im[k] *= g;
                if (k > 0 && k < Size / 2) { re[Size - k] *= g; im[Size - k] *= g; }
            }

            Fft.Transform(re, im, true);
            for (int i = 0; i < Hop; i++)
            {
                samples[offset + i] = overlap[i] + re[i] * Shape[i];
                overlap[i] = re[i + Hop] * Shape[i + Hop];
            }
        }
    }
}
