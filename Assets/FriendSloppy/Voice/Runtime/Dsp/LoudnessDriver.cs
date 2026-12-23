// Drives speech to a target loudness in LUFS (how loud it sounds, ITU-R BS.1770 weighting): measures what leaves the
// limiter and slowly adjusts the gain in front of it. In pauses the gain drops, so noise is not driven up with the voice.
using System;

namespace FriendSloppy.Voice
{
    public sealed class LoudnessDriver
    {
        const float StartDb = 14f, MinDb = 4f, MaxDb = 24f;
        const float RateDb = 4f;           // dB per second
        const float AverageTime = 2f;      // seconds of speech the loudness estimate averages over
        const float PauseCutDb = 24f;      // turned down by this much when nobody is talking
        const float HoldSeconds = 0.15f;   // stays open this long after speech, so word endings are kept
        const float BlockTime = 0.2f;      // loudness is gated on stretches of about this length (BS.1770: 400 ms blocks)
        const float GateDb = 10f;          // stretches this far under the estimate do not count

        readonly float target;
        float driveDb = StartDb, power, shortTerm, hold, gain;
        double s1, s2, s3, s4; // K-weighting filter state

        public LoudnessDriver(float targetLufs)
        {
            target = targetLufs;
            power = (float)Math.Pow(10, (targetLufs + 0.691f) / 10f);
        }

        /// <summary>Before the limiter: applies the drive, less when the frame and the ones just before held no speech.</summary>
        public void Drive(float[] samples, int count, int sampleRate, bool speech)
        {
            hold = speech ? HoldSeconds : hold - (float)count / sampleRate;
            float wanted = (float)Math.Pow(10, (driveDb - (hold > 0f ? 0f : PauseCutDb)) / 20f);
            float open = 1f - (float)Math.Exp(-1.0 / (0.003 * sampleRate)), close = 1f - (float)Math.Exp(-1.0 / (0.06 * sampleRate));
            for (int i = 0; i < count; i++)
            {
                gain += (wanted - gain) * (wanted > gain ? open : close);
                samples[i] *= gain;
            }
        }

        /// <summary>After the limiter: learns how loud the result is. speech = the frame holds speech.</summary>
        public void Measure(float[] samples, int count, int sampleRate, bool speech)
        {
            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                // Coefficients of BS.1770 at 48 kHz: a treble shelf, then a high-pass.
                double x = samples[i], y = 1.53512485958697 * x + s1;
                s1 = -2.69169618940638 * x + 1.69065929318241 * y + s2;
                s2 = 1.19839281085285 * x - 0.73248077421585 * y;
                double z = y + s3;
                s3 = -2.0 * y + 1.99004745483398 * z + s4;
                s4 = y - 0.99007225036621 * z;
                sum += z * z;
            }
            float dt = (float)count / sampleRate;
            shortTerm += ((float)(sum / count) - shortTerm) * dt / BlockTime;
            if (!speech || shortTerm < power * (float)Math.Pow(10, -GateDb / 10f)) return;
            power += (shortTerm - power) * dt / AverageTime;
            float error = target - (-0.691f + 10f * (float)Math.Log10(power + 1e-12f));
            driveDb = Math.Max(MinDb, Math.Min(MaxDb, driveDb + Math.Max(-1f, Math.Min(1f, error)) * RateDb * dt));
        }
    }
}
