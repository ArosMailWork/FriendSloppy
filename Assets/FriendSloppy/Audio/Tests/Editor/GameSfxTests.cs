using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Audio.Tests
{
    public class GameSfxTests
    {
        [Test]
        public void DistanceGain_LouderThingsCarryFarther()
        {
            Assert.AreEqual(1f, GameSfx.DistanceGain(GameSfx.ButtonPress, 1.5f));
            Assert.AreEqual(0.5f, GameSfx.DistanceGain(GameSfx.ItemImpact, 3f), 1e-5f);
            Assert.AreEqual(0f, GameSfx.DistanceGain(GameSfx.ButtonPress, 12f));
            Assert.Greater(GameSfx.DistanceGain(GameSfx.ItemImpact, 12f), 0f);
        }

        [Test]
        public void Impact_SlowerThanMinimum_IsSilent()
        {
            GameSfx.Impact(1f, 1.5f, 9f, out float volume, out _);
            Assert.AreEqual(0f, volume);
        }

        [Test]
        public void Impact_FasterIsLouderAndHigher_CappedAtMaximum()
        {
            GameSfx.Impact(2f, 1.5f, 9f, out float slowVolume, out float slowPitch);
            GameSfx.Impact(6f, 1.5f, 9f, out float fastVolume, out float fastPitch);
            GameSfx.Impact(50f, 1.5f, 9f, out float maxVolume, out float maxPitch);

            Assert.Greater(slowVolume, 0f);
            Assert.Greater(fastVolume, slowVolume);
            Assert.Greater(fastPitch, slowPitch);
            Assert.AreEqual(1f, maxVolume);
            Assert.AreEqual(1.1f, maxPitch, 1e-4f);
        }

        [Test]
        public void EverySound_HasAWavThatPeaksBelowFullScale()
        {
            string dir = Application.streamingAssetsPath + "/Sfx";
            foreach (string name in GameSfx.Names)
            {
                byte[] bytes = File.ReadAllBytes($"{dir}/{name}.wav");
                int peak = 0;
                for (int i = 44; i + 1 < bytes.Length; i += 2) peak = Mathf.Max(peak, Mathf.Abs((short)(bytes[i] | bytes[i + 1] << 8)));
                Assert.That(peak, Is.InRange(1000, 32000), name);
            }
        }

        [Test]
        public void SoundLibraryAsset_ListsEverySoundWithAVolume()
        {
            var library = Resources.Load<SoundLibrary>("SoundLibrary");
            Assert.IsNotNull(library, "Audio/Resources/SoundLibrary.asset is missing");
            foreach (string name in GameSfx.Names)
            {
                Assert.IsTrue(library.TryGetEntry(name, out SoundLibrary.Entry entry), name);
                Assert.That(entry.volume, Is.InRange(0.05f, 1f), name);
            }
        }
    }
}
