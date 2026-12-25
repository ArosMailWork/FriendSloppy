using FriendSloppy.Features.Grab;
using FriendSloppy.PlayerFeatures;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Grab.Tests
{
    public class CarryRulesTests
    {
        private static float Speed(float mass, int holders, float strength = 45f) => CarryRules.SpeedMultiplier(mass, holders, strength, 5f, 0.35f);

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
            Assert.AreEqual(1f, Speed(1f, 1));
            Assert.AreEqual(1f, Speed(5f, 1));
            Assert.AreEqual(1f, Speed(20f, 4));
        }

        [Test]
        public void FullStrengthAndBeyondIsTheMinimum()
        {
            Assert.AreEqual(0.35f, Speed(45f, 1), 1e-4f);
            Assert.AreEqual(0.35f, Speed(120f, 1), 1e-4f);
        }

        [Test]
        public void SpeedDropsSmoothlyWithLoadAndRisesWithHolders()
        {
            float previous = 1f;
            for (float mass = 6f; mass <= 45f; mass += 1f)
            {
                float speed = Speed(mass, 1);
                Assert.Less(speed, previous);
                Assert.Less(previous - speed, 0.05f);
                previous = speed;
            }
            Assert.Greater(Speed(40f, 2), Speed(40f, 1));
        }

        [Test]
        public void CarriedBodyIsOnlyMildlySlowing() => Assert.Greater(Speed(80f, 1, 360f), 0.9f);

        [Test]
        public void TooHeavyNeedsEnoughHolders()
        {
            Assert.IsFalse(CarryRules.IsTooHeavy(120f, 0, 45f));
            Assert.IsTrue(CarryRules.IsTooHeavy(120f, 2, 45f));
            Assert.IsFalse(CarryRules.IsTooHeavy(120f, 3, 45f));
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

        [Test]
        public void LeashStopsOnlyTheOutwardPart()
        {
            var velocity = new Vector3(2f, -1f, 3f);
            Assert.AreEqual(velocity, MoveLeash.Limit(new Vector3(1f, 0f, 0f), velocity, Vector3.zero, 2f));
            Assert.AreEqual(new Vector3(0f, -1f, 3f), MoveLeash.Limit(new Vector3(2f, 5f, 0f), velocity, Vector3.zero, 2f));
            var inward = new Vector3(-2f, 0f, 0f);
            Assert.AreEqual(inward, MoveLeash.Limit(new Vector3(3f, 0f, 0f), inward, Vector3.zero, 2f));
        }
    }
}
