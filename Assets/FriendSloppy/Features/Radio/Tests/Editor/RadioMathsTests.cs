using System.Collections.Generic;
using FriendSloppy.Audio;
using ProximityVoice;
using NUnit.Framework;

namespace FriendSloppy.Features.Radio.Tests
{
    public class RadioMathsTests
    {
        [TestCase(10.0, 10.0, 0.0)]  // just switched on
        [TestCase(15.0, 10.0, 5.0)]
        [TestCase(75.0, 10.0, 1.0)]  // third time round a 32 s loop
        [TestCase(9.0, 10.0, 31.0)]  // client clock a bit behind the server
        public void LoopPosition_WrapsInsideTheLoop(double now, double since, double expected)
        {
            Assert.AreEqual(expected, RadioMaths.LoopPosition(now, since, 32.0), 1e-9);
        }

        [Test]
        public void LoopPosition_EmptyLoopIsZero() => Assert.AreEqual(0.0, RadioMaths.LoopPosition(5.0, 1.0, 0.0));

        [Test]
        public void Drift_GoesTheShortWayRoundTheSeam()
        {
            Assert.AreEqual(0.2, RadioMaths.Drift(31.9, 0.1, 32.0), 1e-9);
            Assert.AreEqual(3.0, RadioMaths.Drift(4.0, 7.0, 32.0), 1e-9);
        }

        [Test]
        public void Hear_OwnCarriedRadioSitsAtTheRightSideAndIsQuieter()
        {
            float gain = RadioMaths.Hear(true, -1f, 0.6f, 1f, 0.8f, 0.6f, out float left, out float right);
            Assert.AreEqual(0.6f, gain);
            Assert.AreEqual(1f, right);
            Assert.AreEqual(1f - 0.65f * 0.8f, left, 1e-5f);
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Hear_AnyOtherRadioComesFromWhereItIs(float side)
        {
            float gain = RadioMaths.Hear(false, side, 4f, 0.7f, 0.8f, 0.6f, out float left, out float right);
            Assert.AreEqual(0.7f, gain);
            Assert.AreEqual(1f, side > 0f ? right : left);
            Assert.AreEqual(0.35f, side > 0f ? left : right, 1e-5f);
        }

        [Test]
        public void SettingVolume_PrefersMusicThenSfxNeverVoice()
        {
            var buses = new List<DynamicAudioManager.BusConfig> { Bus("Master", 0.1f), Bus("Voice", 0.2f) };
            Assert.AreEqual(1f, RadioMaths.SettingVolume(buses));

            buses.Add(Bus("SFX", 0.6f));
            Assert.AreEqual(0.6f, RadioMaths.SettingVolume(buses));

            buses.Add(Bus("Music", 0.4f));
            Assert.AreEqual(0.4f, RadioMaths.SettingVolume(buses));

            buses[buses.Count - 1].Muted = true;
            Assert.AreEqual(0f, RadioMaths.SettingVolume(buses));
        }

        [Test]
        public void CatchUpPitch_EasesSmallOffsetsBothWaysAcrossTheSeam()
        {
            Assert.AreEqual(1f, RadioMaths.CatchUpPitch(10.0, 10.04, 32));
            Assert.AreEqual(1.01f, RadioMaths.CatchUpPitch(10.0, 10.2, 32));
            Assert.AreEqual(0.99f, RadioMaths.CatchUpPitch(10.2, 10.0, 32));
            Assert.AreEqual(1.01f, RadioMaths.CatchUpPitch(31.9, 0.1, 32));
        }

        private static DynamicAudioManager.BusConfig Bus(string name, float volume) =>
            new DynamicAudioManager.BusConfig { FriendlyName = name, Volume = volume };
    }
}
