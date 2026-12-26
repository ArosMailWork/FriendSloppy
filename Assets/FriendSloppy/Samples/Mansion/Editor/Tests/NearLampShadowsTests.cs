// EditMode tests of the pure parts of NearLampShadows: which lamps cast and how they fade.
using System.Collections.Generic;
using NUnit.Framework;

namespace FriendSloppy.Samples.Mansion.Editor.Tests
{
    public class NearLampShadowsTests
    {
        [Test]
        public void PicksTheNearestEligibleLampsAndKeepsACastingOne()
        {
            var distance = new[] { 4f, 1f, 2f, 3f };
            var eligible = new[] { true, false, true, true };
            var picked = new List<int>();
            NearLampShadows.Pick(distance, eligible, new float[4], 2, picked);
            Assert.That(picked, Is.EquivalentTo(new[] { 2, 3 }));

            NearLampShadows.Pick(distance, eligible, new[] { 1f, 0f, 0f, 0f }, 1, picked); // 4 m is not 1.5 m worse than 2 m
            Assert.That(picked, Is.EquivalentTo(new[] { 2 }));
            NearLampShadows.Pick(distance, eligible, new[] { 0f, 0f, 0f, 1f }, 1, picked); // 3 m casting beats 2 m
            Assert.That(picked, Is.EquivalentTo(new[] { 3 }));

            NearLampShadows.Pick(distance, eligible, new float[4], 0, picked);
            Assert.That(picked, Is.Empty);
        }

        [Test]
        public void NeverMoreLampsCastThanAllowed()
        {
            var strength = new[] { 1f, 0f };
            var wanted = new[] { false, true };
            NearLampShadows.Fade(strength, wanted, 1, 0.5f);
            Assert.AreEqual(new[] { 0.5f, 0f }, strength); // the new one waits for the old one
            NearLampShadows.Fade(strength, wanted, 1, 0.5f);
            Assert.AreEqual(new[] { 0f, 0.5f }, strength);
            NearLampShadows.Fade(strength, wanted, 1, 0.75f);
            Assert.AreEqual(new[] { 0f, 1f }, strength);
        }
    }
}
