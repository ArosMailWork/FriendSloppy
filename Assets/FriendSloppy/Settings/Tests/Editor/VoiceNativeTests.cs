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
