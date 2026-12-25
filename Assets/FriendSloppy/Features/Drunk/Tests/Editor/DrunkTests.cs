using NUnit.Framework;
using ProximityVoice;
using UnityEngine;

namespace FriendSloppy.Features.Drunk.Tests
{
    public class DrunkTests
    {
        [TestCase(0.0, 0f)]
        [TestCase(1.0, 0.5f)]
        [TestCase(2.0, 1f)]
        [TestCase(28.75, 0.5f)]
        [TestCase(30.0, 0f)]
        public void StrengthRampsInAndOut(double now, float expected) =>
            Assert.AreEqual(expected, DrunkMaths.Strength(now, 0, 30, 2f, 2.5f), 1e-4f);

        [Test]
        public void SecondBottleRestartsWithoutStacking()
        {
            double start = 0, end = 30;
            DrunkMaths.Restart(20, ref start, ref end, 30f, 2f, 2.5f);
            Assert.AreEqual(50, end, 1e-4);
            Assert.AreEqual(1f, DrunkMaths.Strength(20, start, end, 2f, 2.5f), 1e-4f);
        }

        [Test]
        public void RestartDuringFadeOutContinuesFromCurrentStrength()
        {
            double start = 0, end = 30;
            DrunkMaths.Restart(28.75, ref start, ref end, 30f, 2f, 2.5f);
            Assert.AreEqual(0.5f, DrunkMaths.Strength(28.75, start, end, 2f, 2.5f), 1e-4f);
        }

        [Test]
        public void FirstBottleStartsSober()
        {
            double start = 0, end = 0;
            DrunkMaths.Restart(100, ref start, ref end, 30f, 2f, 2.5f);
            Assert.AreEqual(100, start, 1e-4);
            Assert.AreEqual(130, end, 1e-4);
        }

        [Test]
        public void RadiusIsMeasuredToTheWholeBody()
        {
            Vector3 feet = Vector3.zero, head = new Vector3(0f, 1.7f, 0f);
            Assert.IsTrue(DrunkMaths.InRadius(new Vector3(2.9f, 1f, 0f), feet, head, 3f));
            Assert.IsFalse(DrunkMaths.InRadius(new Vector3(3.1f, 1f, 0f), feet, head, 3f));
            Assert.IsTrue(DrunkMaths.InRadius(new Vector3(0f, 4.6f, 0f), feet, head, 3f));
        }

        [Test]
        public void VoiceFadeTakesItsSecondsAndBlendsDryIntoWet()
        {
            float weight = VoiceFxFade.Step(0f, 1f, 1f, 2f);
            Assert.AreEqual(0.5f, weight, 1e-4f);
            VoiceFxFade.Mix(weight, out float wet, out float dry);
            Assert.AreEqual(0.5f, wet, 1e-4f);
            Assert.AreEqual(0.5f, dry, 1e-4f);
            Assert.AreEqual(0f, VoiceFxFade.Step(weight, 0f, 5f, 2f));
            Assert.AreEqual(1f, VoiceFxFade.Step(0f, 1f, 0.01f, 0f));
        }
    }
}
