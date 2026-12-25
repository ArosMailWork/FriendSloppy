using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Instruments.Tests
{
    public class InstrumentMathsTests
    {
        private static NoteArea[] Piano() => InstrumentMaths.PianoLayout(60, 15, 0.5f, 2f, 0.3f, 1.2f);

        [Test]
        public void Frequencies_FollowEqualTemperament()
        {
            Assert.AreEqual(440f, InstrumentMaths.Frequency(69), 0.001f);
            Assert.AreEqual(261.63f, InstrumentMaths.Frequency(60), 0.01f);
            Assert.AreEqual(880f, InstrumentMaths.Frequency(81), 0.001f);
        }

        [Test]
        public void Layouts_HaveTwoOctaves()
        {
            NoteArea[] piano = Piano(), harp = InstrumentMaths.HarpLayout(48, 15, 0.14f, 2.4f);
            Assert.AreEqual(25, piano.Length);
            for (int i = 0; i < piano.Length; i++) Assert.AreEqual(60 + i, piano[i].midi);
            Assert.AreEqual(15, harp.Length);
            Assert.AreEqual(72, harp[14].midi);
        }

        [Test]
        public void KeyFromPosition_BlackKeyWinsAtTheFarEnd()
        {
            NoteArea[] piano = Piano();
            const float border = -3.25f; // between C and D
            Assert.AreEqual(61, piano[InstrumentMaths.NoteAt(piano, new Vector2(border, 0.5f))].midi);
            Assert.AreEqual(62, piano[InstrumentMaths.NoteAt(piano, new Vector2(border + 0.05f, -0.5f))].midi);
            Assert.AreEqual(-1, InstrumentMaths.NoteAt(piano, new Vector2(0f, 1.5f)));
        }

        [Test]
        public void Stepping_RetriggersOnlyAfterLeavingTheKey()
        {
            NoteArea[] piano = Piano();
            var onC = new Vector2(-3.5f, -0.5f);
            int key = InstrumentMaths.SteppedKey(piano, -1, onC, 0.04f);
            Assert.AreEqual(0, key);
            Assert.AreEqual(key, InstrumentMaths.SteppedKey(piano, key, onC, 0.04f));
            Assert.AreEqual(key, InstrumentMaths.SteppedKey(piano, key, new Vector2(-3.23f, -0.5f), 0.04f)); // just past the edge
            Assert.AreNotEqual(key, InstrumentMaths.SteppedKey(piano, key, new Vector2(-3f, -0.5f), 0.04f));
            Assert.AreEqual(61, piano[InstrumentMaths.SteppedKey(piano, key, new Vector2(-3.26f, 0.5f), 0.04f)].midi); // onto black
        }

        [Test]
        public void RateLimit_IsPerPlayerAndRefills()
        {
            var limiter = new NoteRateLimiter();
            for (int i = 0; i < 3; i++) Assert.IsTrue(limiter.Allow(1, 0f, 10f, 3));
            Assert.IsFalse(limiter.Allow(1, 0f, 10f, 3));
            Assert.IsTrue(limiter.Allow(2, 0f, 10f, 3));
            Assert.IsTrue(limiter.Allow(1, 0.11f, 10f, 3));
            Assert.IsFalse(limiter.Allow(1, 0.11f, 10f, 3));
        }

        [Test]
        public void Samples_AreBoundedAndHarpPitchIsCorrectable()
        {
            float[] harp = InstrumentMaths.HarpSample(523.25f, 0.5f, out float actual);
            Assert.AreEqual(523.25f, actual, 6f);
            foreach (float[] data in new[] { harp, InstrumentMaths.PianoSample(261.63f, 0.5f) })
            {
                float peak = 0f;
                foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
                Assert.That(peak, Is.InRange(0.3f, 0.901f));
                Assert.AreEqual(0f, data[data.Length - 1], 0.001f);
            }
        }
    }
}
