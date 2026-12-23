// Automatic gain control: brings speech to a fixed loudness whatever the microphone level is. It only learns from frames
// that stand clearly above the background, so silence and steady noise are never pumped up. Tune with the constants below.
using System;

namespace FriendSloppy.Voice
{
    public sealed class AutoGain
    {
        const float TargetDb = -16.5f;          // speech RMS after the gain, dBFS (the limiter takes about 0.5 dB)
        const float MaxGainDb = 30f, MinGainDb = -12f;
        const float SpeechAboveNoiseDb = 10f;   // a frame must be this far above the background to count as speech
        const float QuietestSpeechDb = -60f;
        const float LevelTime = 1.5f;           // seconds of speech the level estimate averages over
        const float SettleTime = 1f;            // first seconds of speech: the gain moves fast
        const float SettleRate = 40f, UpRate = 4f, DownRate = 12f; // dB per second

        float floorDb = -50f, speechPower, speechTime, gainDb = 12f, applied = 12f;

        /// <summary>Current gain in dB.</summary>
        public float GainDb => gainDb;
        /// <summary>The last block stood clearly above the background.</summary>
        public bool Speaking { get; private set; }

        public void Process(float[] samples, int count, int sampleRate, bool enabled = true)
        {
            double sum = 0;
            for (int i = 0; i < count; i++) sum += samples[i] * samples[i];
            float power = (float)(sum / Math.Max(1, count)), db = 10f * (float)Math.Log10(power + 1e-12f);
            float dt = (float)count / sampleRate;
            floorDb = db < floorDb ? Math.Max(db, -90f) : floorDb + 1.5f * dt;

            Speaking = db > floorDb + SpeechAboveNoiseDb && db > QuietestSpeechDb;
            if (Speaking)
            {
                speechTime += dt;
                speechPower += (power - speechPower) * Math.Max(dt / Math.Min(speechTime, LevelTime), 0f);
                float wanted = Math.Min(MaxGainDb, Math.Max(MinGainDb, TargetDb - 10f * (float)Math.Log10(speechPower + 1e-12f)));
                float rate = speechTime < SettleTime ? SettleRate : wanted > gainDb ? UpRate : DownRate;
                gainDb += Math.Max(-rate * dt, Math.Min(rate * dt, wanted - gainDb));
            }

            float target = enabled ? gainDb : 0f;
            float from = (float)Math.Pow(10, applied / 20f), to = (float)Math.Pow(10, target / 20f);
            for (int i = 0; i < count; i++) samples[i] *= from + (to - from) * (i + 1) / count; // ramp: no steps
            applied = target;
        }
    }
}
