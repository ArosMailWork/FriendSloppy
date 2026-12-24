using System;
using System.Collections.Generic;
using System.Linq;
using Adrenak.UniVoice;
using ProximityVoice;
using NUnit.Framework;
using UnityEngine;

namespace ProximityVoice.Tests
{
    public class VoiceDspTests
    {
        static float[] Run(VoiceCaptureChain chain, float[] input, int rate = 48000, int channels = 1)
        {
            var output = new List<float>();
            int step = rate / 50 * channels;
            var block = new float[step];
            for (int i = 0; i + step <= input.Length; i += step)
            {
                Array.Copy(input, i, block, 0, step);
                chain.Process(block, rate, channels, f => output.AddRange(f));
            }
            return output.ToArray();
        }

        [TestCase(-40f)]
        [TestCase(-30f)]
        [TestCase(-20f)]
        public void SpeechOfAnyLevelComesOutAtTheSameLoudness(float inputDb)
        {
            float[] output = Run(new VoiceCaptureChain(), VoiceSignals.Speech(12f, Mathf.Pow(10, inputDb / 20)));
            float[] heard = VoiceSignals.ThroughCodec(output);
            // Spoken sentences land within 1 dB of the target; these synthetic syllables read about 2.5 dB lower.
            Assert.That(VoiceSignals.Lufs(heard, 6 * 48000), Is.InRange(VoiceCaptureChain.TargetLoudness - 3f, VoiceCaptureChain.TargetLoudness + 2f), "as the others hear it");
        }

        // Without processing to do, the chain may only filter the lows and scale: no compression, no saturation.
        [Test]
        public void CleanSpeechIsNotDistorted()
        {
            float[] input = VoiceSignals.Speech(6f, 0.05f);
            float[] output = Run(new VoiceCaptureChain { AutoVolume = false, NoiseSuppression = false, EchoCancellation = false }, input);
            var expected = (float[])input.Clone();
            new HighPassFilter(48000).Process(expected, expected.Length);
            Assert.That(VoiceSignals.BestSnrDb(expected, output, 960), Is.GreaterThan(40f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SteadyNoiseIsReducedAndNotPumpedUp(bool fan)
        {
            float[] noise = VoiceSignals.Noise(8f, 0.01f, fan);
            float[] output = Run(new VoiceCaptureChain { AutoVolume = false }, noise);
            Assert.That(VoiceSignals.Db(noise) - VoiceSignals.Db(output, 2 * 48000), Is.GreaterThan(12f));
            Assert.That(VoiceSignals.Db(Run(new VoiceCaptureChain(), noise), 2 * 48000), Is.LessThan(-43f), "automatic gain must not lift the noise");
        }

        [Test]
        public void WithoutNoiseSuppressionTheGainDoesNotPullUpTheNoise()
        {
            float[] noise = VoiceSignals.Noise(8f, 0.005f); // -46 dBFS
            float[] output = Run(new VoiceCaptureChain { NoiseSuppression = false }, noise);
            Assert.That(VoiceSignals.Db(output, 2 * 48000) - VoiceSignals.Db(noise), Is.LessThan(1f));
        }

        [TestCase(44100, 1)]
        [TestCase(16000, 1)]
        [TestCase(48000, 2)]
        public void AnyMicrophoneFormatGivesExactFramesAtTheRightLength(int rate, int channels)
        {
            var chain = new VoiceCaptureChain();
            int frames = 0;
            for (int i = 0; i < 100; i++) chain.Process(new float[rate / 50 * channels], rate, channels, f => { Assert.That(f.Length, Is.EqualTo(960)); frames++; });
            Assert.That(frames, Is.InRange(98, 100));
        }

        [Test]
        public void LimiterOnlyDelaysWhatStaysUnderTheCeiling()
        {
            var x = VoiceSignals.Noise(1f, 0.1f);
            var y = (float[])x.Clone();
            new PeakLimiter().Process(y, y.Length);
            for (int i = 240; i < x.Length; i++) Assert.That(y[i], Is.EqualTo(x[i - 240]).Within(1e-6f));
        }

        [Test]
        public void LimiterNeverPassesTheCeiling()
        {
            var limiter = new PeakLimiter();
            var x = new float[9600];
            for (int i = 0; i < x.Length; i++) x[i] = (i / 1000 % 3 == 0 ? 4f : 0.3f) * (float)Math.Sin(i * 0.13);
            limiter.Process(x, x.Length);
            Assert.That(x.Max(Math.Abs), Is.InRange(0.7f, 0.8401f));
        }

        [Test]
        public void GateSendsTheFrameBeforeTheWordStarts()
        {
            var gate = new LevelGateFilter(() => 0.3f, () => 1f);
            AudioFrame Frame(float value, long time)
            {
                var bytes = new byte[960 * 4];
                for (int i = 0; i < 960; i++) BitConverter.GetBytes(value).CopyTo(bytes, i * 4);
                return new AudioFrame { timestamp = time, frequency = 48000, channelCount = 1, samples = bytes };
            }
            Assert.That(gate.Run(Frame(0.001f, 1)).samples, Is.Empty);
            Assert.That(gate.Run(Frame(0.2f, 2)).timestamp, Is.EqualTo(1), "quiet frame before the loud one");
            Assert.That(gate.Run(Frame(0.2f, 3)).timestamp, Is.EqualTo(2));
        }

        [Test]
        public void ClosedGateStillHandsOnEveryFrameOnce()
        {
            var gate = new LevelGateFilter(() => 0.3f, () => 1f);
            var times = new List<long>();
            for (int i = 1; i <= 5; i++)
            {
                AudioFrame sent = gate.Run(new AudioFrame { timestamp = i, frequency = 48000, channelCount = 1, samples = new byte[960 * 4] });
                Assert.That(sent.samples, Is.Empty);
                times.Add(sent.timestamp);
            }
            Assert.That(times, Is.EqualTo(new long[] { 1, 1, 2, 3, 4 })); // the first call has nothing older to hand on
        }

        [Test]
        public void SpatialVoiceIsFullNearFadesAndStopsAtTheMaximum()
        {
            float At(float metres) => VoiceSpatial.DistanceGain(metres);
            Assert.That(At(1f), Is.EqualTo(1f));
            Assert.That(At(2f), Is.EqualTo(1f));
            Assert.That(At(4f), Is.EqualTo(0.5f).Within(1e-5f), "-6 dB per doubling");
            Assert.That(At(8f), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(At(18f), Is.EqualTo(0f));

            float previous = 1f;
            for (float metres = 0f; metres <= 19f; metres += 0.05f)
            {
                float gain = At(metres);
                Assert.That(gain, Is.LessThanOrEqualTo(previous), $"never louder further away ({metres} m)");
                Assert.That(previous - gain, Is.LessThan(0.03f), $"no step at {metres} m");
                previous = gain;
            }

            VoiceSpatial.Ears(1f, 2f, out float left, out float right);
            Assert.That(right, Is.EqualTo(1f));
            Assert.That(left, Is.InRange(0.3f, 0.4f));
        }
    }
}
