using System;
using System.Collections.Generic;
using System.Linq;
using Adrenak.UniVoice;
using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceJitterBufferTests
    {
        const long Ms = TimeSpan.TicksPerMillisecond;

        /// <summary>Sends a tone through the buffer over a fake network and returns what is heard.</summary>
        public static float[] Play(float loss, int jitterMs, int seconds = 6, double drift = 0, VoiceJitterBuffer buffer = null)
        {
            var random = new Random(3);
            var encoder = new VoiceCodec.EncodeFilter();
            var arrivals = new List<(long at, long stamp, byte[] data)>();
            var tone = new float[960];
            var bytes = new byte[960 * 4];
            for (int f = 0; f < seconds * 50; f++)
            {
                for (int i = 0; i < 960; i++) tone[i] = 0.3f * (float)Math.Sin(2 * Math.PI * 220 * (f * 960 + i) / 48000.0);
                Buffer.BlockCopy(tone, 0, bytes, 0, bytes.Length);
                long sent = 1000000 * Ms + f * 20 * Ms;
                AudioFrame p = encoder.Run(new AudioFrame { timestamp = sent, frequency = 48000, channelCount = 1, samples = bytes });
                if (random.NextDouble() >= loss)
                    arrivals.Add((sent + (long)(f * 20 * drift * Ms) + (long)((30 + (random.NextDouble() * 2 - 1) * jitterMs) * Ms), p.timestamp, p.samples));
            }
            arrivals = arrivals.OrderBy(a => a.at).ToList();

            buffer ??= new VoiceJitterBuffer();
            var heard = new List<float>();
            var block = new float[480];
            int next = 0;
            for (long now = arrivals[0].at; heard.Count < seconds * 48000 && (drift == 0 || next < arrivals.Count); now += 10 * Ms)
            {
                while (next < arrivals.Count && arrivals[next].at <= now)
                {
                    buffer.Push(arrivals[next].stamp, arrivals[next].data, arrivals[next].at);
                    next++;
                }
                buffer.Read(block, block.Length, now);
                heard.AddRange(block);
            }
            return heard.ToArray();
        }

        /// <summary>Longest silent stretch (ms) and largest step between two samples, ignoring the start and end.</summary>
        public static void Measure(float[] x, out float longestGapMs, out float largestStep)
        {
            int run = 0, longest = 0;
            largestStep = 0f;
            for (int i = 24000; i < x.Length - 24000; i++)
            {
                run = Math.Abs(x[i]) < 0.002f && Math.Abs(x[i - 1]) < 0.002f ? run + 1 : 0;
                longest = Math.Max(longest, run);
                largestStep = Math.Max(largestStep, Math.Abs(x[i] - x[i - 1]));
            }
            longestGapMs = longest / 48f;
        }

        // drift > 0: the sender's clock is slow (packets arrive further apart than the audio they hold), < 0: fast.
        [TestCase(0.003)]
        [TestCase(-0.003)]
        public void ClockDriftIsFollowedWithoutGapsOrSkips(double drift)
        {
            var buffer = new VoiceJitterBuffer();
            Measure(Play(0f, 0, 60, drift, buffer), out float gap, out float step);
            UnityEngine.Debug.Log($"drift {drift}: longest gap {gap:0} ms, largest step {step:0.000}, buffered {buffer.BufferedMs} ms, speed {buffer.Speed:0.0000}");
            Assert.That(gap, Is.LessThanOrEqualTo(5f));
            Assert.That(step, Is.LessThan(0.012f), "a skipped frame shows up as a jump");
            Assert.That(buffer.BufferedMs, Is.LessThanOrEqualTo(buffer.TargetDelayMs + 20), "audio must not pile up"); // 180 ms without correction
        }

        // A 0.3 tone of 220 Hz moves at most 0.0086 per sample; a click is a jump of many times that.
        [TestCase(0f, 0, 5f)]
        [TestCase(0.05f, 0, 45f)]
        [TestCase(0.10f, 40, 65f)]
        [TestCase(0f, 40, 45f)]
        public void LossAndJitterGiveNoLongGapsAndNoClicks(float loss, int jitterMs, float maxGapMs)
        {
            Measure(Play(loss, jitterMs), out float gap, out float step);
            UnityEngine.Debug.Log($"jitter test loss {loss}, +-{jitterMs} ms: longest gap {gap:0} ms, largest step {step:0.000}");
            Assert.That(gap, Is.LessThanOrEqualTo(maxGapMs));
            Assert.That(step, Is.LessThan(0.06f));
        }
    }
}
