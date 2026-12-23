using System;
using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceNativeTests
    {
        static float ReductionDb(float[] signal)
        {
            using var rn = RnNoise.TryCreate();
            Assert.That(rn, Is.Not.Null, "rnnoise.dll did not load");
            double before = 0, after = 0;
            var frame = new float[960];
            for (int at = 0; at + 960 <= signal.Length; at += 960)
            {
                Array.Copy(signal, at, frame, 0, 960);
                rn.Process(frame, 960, true);
                if (at < signal.Length / 2) continue; // let it settle
                for (int i = 0; i < 960; i++)
                {
                    before += signal[at + i] * signal[at + i];
                    after += frame[i] * frame[i];
                }
            }
            return (float)(10 * Math.Log10(before / (after + 1e-20)));
        }

        static float[] Through(VoiceCaptureChain chain, float[] microphone, float[] speakers)
        {
            int at = 0;
            chain.Playback = into => { for (int i = 0; i < into.Length; i++) into[i] = at < speakers.Length ? speakers[at++] : 0f; };
            var heard = new System.Collections.Generic.List<float>();
            var block = new float[960];
            for (int i = 0; i + 960 <= microphone.Length; i += 960)
            {
                Array.Copy(microphone, i, block, 0, 960);
                chain.Process(block, 48000, 1, f => heard.AddRange(f));
            }
            return heard.ToArray();
        }

        // The other player's voice comes out of the speakers and reaches the microphone later, at half level.
        [TestCase(120)]
        [TestCase(300)]
        public void EchoAloneDropsAtLeast25Db(int delayMs)
        {
            float[] played = VoiceSignals.Speech(12f, 0.1f), noise = VoiceSignals.Noise(12f, 0.001f);
            var mic = new float[played.Length];
            for (int i = 0; i < mic.Length; i++) mic[i] = noise[i] + (i >= delayMs * 48 ? 0.5f * played[i - delayMs * 48] : 0f);
            float[] heard = Through(new VoiceCaptureChain { AutoVolume = false }, mic, played);
            Assert.That(VoiceSignals.Db(mic, 6 * 48000) - VoiceSignals.Db(heard, 6 * 48000), Is.GreaterThan(25f));
        }

        [Test]
        public void SpeechSurvivesWhileTheEchoPlays()
        {
            float[] played = VoiceSignals.Speech(16f, 0.1f), other = VoiceSignals.Speech(16f, 0.05f, false);
            var near = new float[played.Length];
            var mic = new float[played.Length];
            for (int i = 0; i < near.Length; i++)
            {
                if (i >= 8 * 48000) near[i] = other[(int)((i * 1.37 + 7000) % other.Length)]; // other pitch and rhythm
                mic[i] = near[i] + (i >= 5760 ? 0.5f * played[i - 5760] : 0f);
            }
            float[] clean = Through(new VoiceCaptureChain { AutoVolume = false }, near, new float[0]);
            float[] heard = Through(new VoiceCaptureChain { AutoVolume = false }, mic, played);
            Assert.That(VoiceSignals.SpeechDb(heard, 9 * 48000) - VoiceSignals.SpeechDb(clean, 9 * 48000), Is.InRange(-6f, 3f));
        }

        [Test] public void FanNoiseDropsAtLeast20Db() => Assert.That(ReductionDb(VoiceSignals.Noise(6f, 0.03f, true)), Is.GreaterThan(20f));

        [Test] public void WhiteNoiseDrops() => Assert.That(ReductionDb(VoiceSignals.Noise(6f, 0.03f)), Is.GreaterThan(12f));

        [Test]
        public void ClicksDropAtLeast10Db()
        {
            var random = new Random(5);
            var x = new float[48000 * 6];
            for (int i = 0; i < x.Length; i++) x[i] = (float)((random.NextDouble() - 0.5) * 0.7 * Math.Exp(-(i % 12000) / 150.0));
            Assert.That(ReductionDb(x), Is.GreaterThan(10f));
        }
    }
}
