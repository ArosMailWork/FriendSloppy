using FriendSloppy.Features.Grab;
using FriendSloppy.PlayerFeatures;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Grab.Tests
{
    public class CarryRulesTests
    {
        [Test]
        public void HoldDistanceIsFixedUntilThePropWouldReachTheCamera()
        {
            Assert.AreEqual(2f, CarryRules.HoldDistance(2f, 0.2f, 0.6f, 3.5f));
            Assert.AreEqual(2.6f, CarryRules.HoldDistance(2f, 2f, 0.6f, 3.5f), 1e-4f);
            Assert.AreEqual(3.5f, CarryRules.HoldDistance(2f, 10f, 0.6f, 3.5f));
        }

        [Test]
        public void LightLoadDoesNotSlow()
        {
            Assert.AreEqual(1f, CarryRules.SpeedMultiplier(1f, 1));
            Assert.AreEqual(1f, CarryRules.SpeedMultiplier(5f, 1));
            Assert.AreEqual(1f, CarryRules.SpeedMultiplier(20f, 4));
        }

        [TestCase(15f, 0.8f)]
        [TestCase(45f, 0.45f)]
        [TestCase(60f, 0.35f)]
        [TestCase(110f, 0.18f)]
        public void SpeedFollowsTheCurve(float share, float expected) =>
            Assert.AreEqual(expected, CarryRules.SpeedMultiplier(share, 1), 0.03f);

        [Test]
        public void SpeedDropsSmoothlyAndNeverBelowTheMinimum()
        {
            float previous = 1f;
            for (float mass = 6f; mass <= 110f; mass += 1f)
            {
                float speed = CarryRules.SpeedMultiplier(mass, 1);
                Assert.Less(speed, previous);
                Assert.Less(previous - speed, 0.05f);
                previous = speed;
            }
            Assert.AreEqual(0.18f, CarryRules.SpeedMultiplier(500f, 1), 1e-4f);
            Assert.Greater(CarryRules.SpeedMultiplier(90f, 2), CarryRules.SpeedMultiplier(90f, 1));
        }

        [Test]
        public void CarriedBodyIsOnlyMildlySlowing() => Assert.Greater(CarryRules.BodySpeedMultiplier(80f, 1, 360f), 0.9f);

        [Test]
        public void DraggedUntilEnoughHoldersLift()
        {
            Assert.IsFalse(CarryRules.IsDragged(120f, 0, 45f));
            Assert.IsFalse(CarryRules.IsDragged(45f, 1, 45f));
            Assert.IsTrue(CarryRules.IsDragged(120f, 2, 45f));
            Assert.IsFalse(CarryRules.IsDragged(120f, 3, 45f));
        }

        [Test]
        public void WalkingAwayFadesOnlyWhenThePropLags()
        {
            Assert.AreEqual(1f, CarryRules.AwayAllowed(2f, 2f));
            Assert.AreEqual(1f, CarryRules.AwayAllowed(2.8f, 2f), 1e-4f);
            Assert.AreEqual(0.5f, CarryRules.AwayAllowed(3.2f, 2f), 1e-4f);
            Assert.AreEqual(0f, CarryRules.AwayAllowed(5f, 2f));
        }

        [Test]
        public void FadeKeepsBackAndSidewaysMovement()
        {
            var away = new Vector3(1f, 0f, 0f);
            Assert.AreEqual(new Vector3(0f, -1f, 3f), MoveFade.Limit(new Vector3(2f, -1f, 3f), away, 0f));
            Assert.AreEqual(new Vector3(1f, 0f, 3f), MoveFade.Limit(new Vector3(2f, 0f, 3f), away, 0.5f));
            var back = new Vector3(-2f, 0f, 0f);
            Assert.AreEqual(back, MoveFade.Limit(back, away, 0f));
        }

        [Test]
        public void CarryIsExclusive()
        {
            Assert.IsTrue(CarryRules.CanJoin(0, 4, false, true));
            Assert.IsFalse(CarryRules.CanJoin(1, 4, false, true));  // already grabbed: no E carry
            Assert.IsFalse(CarryRules.CanJoin(1, 4, true, false));  // carried: no grab joins
            Assert.IsTrue(CarryRules.CanJoin(1, 4, false, false));
            Assert.IsFalse(CarryRules.CanJoin(4, 4, false, false));
        }
    }
}
