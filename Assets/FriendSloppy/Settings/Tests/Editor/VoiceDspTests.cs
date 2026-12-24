using System;
using System.Collections.Generic;
using System.Linq;
using Adrenak.UniVoice;
using FriendSloppy.Voice;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Settings.Tests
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
            Assert.That(VoiceSignals.Lufs(heard, 6 * 48000), Is.InRange(-8.5f, -7f), "as the others hear it");
            Assert.That(heard.Max(Math.Abs), Is.LessThanOrEqualTo(0.8601f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SteadyNoiseIsReducedAndNotPumpedUp(bool fan)
        {
            float[] noise = VoiceSignals.Noise(8f, 0.01f, fan);
            float[] output = Run(new VoiceCaptureChain { AutoVolume = false }, noise);
            Assert.That(VoiceSignals.Db(noise) - VoiceSignals.Db(output, 2 * 48000), Is.GreaterThan(12f));
            Assert.That(VoiceSignals.Db(Run(new VoiceCaptureChain(), noise), 2 * 48000), Is.LessThan(-43f), "compressor must not lift the noise");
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
        public void LimiterNeverPassesTheCeiling()
        {
            var limiter = new PeakLimiter();
            var x = new float[9600];
            for (int i = 0; i < x.Length; i++) x[i] = (i / 1000 % 3 == 0 ? 4f : 0.3f) * (float)Math.Sin(i * 0.13);
            limiter.Process(x, x.Length);
            Assert.That(x.Max(Math.Abs), Is.InRange(0.7f, 0.8301f));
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
            Assert.That(gate.Run(Frame(0.001f, 1)).samples, Is.Null);
            Assert.That(gate.Run(Frame(0.2f, 2)).timestamp, Is.EqualTo(1), "quiet frame before the loud one");
            Assert.That(gate.Run(Frame(0.2f, 3)).timestamp, Is.EqualTo(2));
        }

        [Test]
        public void SpatialVoiceIsFullNearFadesAndStopsAtTheMaximum()
        {
            AnimationCurve curve = VoiceSpatial.DefaultFalloff();
            float At(float metres) => VoiceSpatial.DistanceGain(metres, 8f, 50f, curve);
            Assert.That(VoiceSpatial.DistanceGain(29f), Is.EqualTo(At(29f)), "the shared entry uses the same curve");
            Assert.That(At(8f), Is.EqualTo(1f));
            Assert.That(At(10f), Is.GreaterThan(0.98f), "eases out of full volume");
            Assert.That(At(29f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(At(48f), Is.LessThan(0.01f), "eases into silence");
            Assert.That(At(50f), Is.EqualTo(0f));
            VoiceSpatial.Ears(1f, 2f, out float left, out float right);
            Assert.That(right, Is.EqualTo(1f));
            Assert.That(left, Is.InRange(0.3f, 0.4f));
        }

        [Test]
        public void OldGainAndVolumeAreResetOnlyOnce()
        {
            const string done = "test.levelsReset", gain = "test.gain";
            PlayerPrefs.SetFloat(gain, 4f);
            VoiceSettingsGroup.MigrateLevels(done, gain);
            Assert.That(PlayerPrefs.HasKey(gain), Is.False);
            PlayerPrefs.SetFloat(gain, 2f);
            VoiceSettingsGroup.MigrateLevels(done, gain);
            Assert.That(PlayerPrefs.GetFloat(gain), Is.EqualTo(2f));
            PlayerPrefs.DeleteKey(done);
            PlayerPrefs.DeleteKey(gain);
        }
    }
}
