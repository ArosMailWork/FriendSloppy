// Gentle automatic gain after the rules of WebRTC's AGC2: brings speech to a target loudness (LUFS, ITU-R BS.1770) with a
// gain that changes slowly, rises only on speech and never lifts the background noise above a maximum. A peak limiter
// must follow it. 48 kHz mono. Tune with the constants below.
using System;

namespace ProximityVoice
{
    public sealed class AutoGain
    {
        const float MaxGainDb = 30f, MinGainDb = -18f; // below 0: a voice that is shouted into the microphone
        const float MaxNoiseDb = -50f;          // the gain never lifts the background noise above this, dBFS
        const float SpeechAboveNoiseDb = 10f;   // a frame must be this far above the background to count as speech
        const float QuietestSpeechDb = -60f;
        const float SoftSpeechDb = 10f;         // frames this far under the recent loudest do not count towards the level
        const float PeakFallDb = 3f;            // dB per second the remembered loudest frame fades
        const float FrameBiasDb = 4.8f;         // 20 ms speech frames read this much above BS.1770's 400 ms blocks
        const float InitialGainDb = 10f;        // until the first speech is heard
        const float LevelTime = 3f;             // seconds of speech the level estimate averages over
        const float SettleTime = 1f;            // first seconds of speech: the gain moves fast
        const float SettleRate = 15f, UpRate = 4f, DownRate = 8f; // dB per second

        readonly float target;
        float floorDb, loudest = -100f, speechPower, speechTime, gainDb = InitialGainDb, applied = InitialGainDb;
        double s1, s2, s3, s4; // K-weighting filter state

        public AutoGain(float targetLufs) => target = targetLufs;

        /// <summary>Current gain in dB.</summary>
        public float GainDb => gainDb;

        /// <param name="voice">A voice detector heard speech in this block (noise then counts for nothing).</param>
        public void Process(float[] samples, int count, bool voice = true, bool enabled = true)
        {
            double sum = 0, weighted = 0;
            for (int i = 0; i < count; i++)
            {
                // Coefficients of BS.1770 at 48 kHz: a treble shelf, then a high-pass.
                double x = samples[i], y = 1.53512485958697 * x + s1;
                s1 = -2.69169618940638 * x + 1.69065929318241 * y + s2;
                s2 = 1.19839281085285 * x - 0.73248077421585 * y;
                double z = y + s3;
                s3 = -2.0 * y + 1.99004745483398 * z + s4;
                s4 = y - 0.99007225036621 * z;
                sum += x * x;
                weighted += z * z;
            }
            float db = 10f * (float)Math.Log10(sum / count + 1e-12), lufs = -0.691f + 10f * (float)Math.Log10(weighted / count + 1e-12);
            float dt = count / 48000f;
            floorDb = db < floorDb ? Math.Max(db, -90f) : floorDb + 1.5f * dt;

            bool speaking = voice && db > floorDb + SpeechAboveNoiseDb && db > QuietestSpeechDb;
            loudest = Math.Max(speaking ? lufs : -100f, loudest - PeakFallDb * dt);
            if (speaking && lufs > loudest - SoftSpeechDb)
            {
                speechTime += dt;
                speechPower += ((float)(weighted / count) - speechPower) * dt / Math.Min(speechTime, LevelTime);
            }

            float wanted = speechTime > 0f ? target + FrameBiasDb - (-0.691f + 10f * (float)Math.Log10(speechPower + 1e-12f)) : InitialGainDb;
            wanted = Math.Min(Math.Min(MaxGainDb, Math.Max(MinGainDb, wanted)), Math.Max(0f, MaxNoiseDb - floorDb));
            bool settling = speechTime < SettleTime;
            float up = !speaking ? 0f : settling ? SettleRate : UpRate, down = settling ? SettleRate : DownRate;
            gainDb += Math.Max(-down * dt, Math.Min(up * dt, wanted - gainDb));

            float next = enabled ? gainDb : 0f;
            float from = (float)Math.Pow(10, applied / 20f), to = (float)Math.Pow(10, next / 20f);
            for (int i = 0; i < count; i++) samples[i] *= from + (to - from) * (i + 1) / count; // ramp: no steps
            applied = next;
        }
    }
}
