using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Audio.Tests
{
    public class GameSfxTests
    {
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
        public void PlaceholderFiles_PeakBelowFullScale()
        {
            string dir = Application.streamingAssetsPath + "/Sfx";
            foreach (string name in new[] { GameSfx.BatSwing, GameSfx.BatHitPlayer, GameSfx.BatHitObject, GameSfx.Stagger, GameSfx.ItemImpact })
            {
                byte[] bytes = File.ReadAllBytes($"{dir}/{name}.wav");
                int peak = 0;
                for (int i = 44; i + 1 < bytes.Length; i += 2) peak = Mathf.Max(peak, Mathf.Abs((short)(bytes[i] | bytes[i + 1] << 8)));
                Assert.That(peak, Is.InRange(1000, 32000), name);
            }
        }
    }
}
