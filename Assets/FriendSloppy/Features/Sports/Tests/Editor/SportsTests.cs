using FriendSloppy.Features.Sports;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Sports.Tests
{
    public class SportsTests
    {
        // ItemThrowSettings defaults and the FPS test player.
        private const float MinForce = 5f, MaxForce = 20f, ConstantMass = 1f;
        private const float ReleaseHeight = 0.85f; // eye height above the floor
        private const float G = 9.81f;

        private static float Speed(float force) => force / (SportsTuning.BasketballMass + ConstantMass);

        [TestCase(3f)]
        [TestCase(4f)]
        [TestCase(5f)]
        public void ChargedThrowDropsIntoTheRim(float distance)
        {
            const float angle = 55f * Mathf.Deg2Rad;
            float h = SportsTuning.RimHeight - ReleaseHeight;
            float cos = Mathf.Cos(angle), tan = Mathf.Tan(angle);
            float speed = Mathf.Sqrt(G * distance * distance / (2f * cos * cos * (distance * tan - h)));

            Assert.That(speed, Is.InRange(Speed(MinForce), Speed(MaxForce)));
            float apexDistance = speed * speed * Mathf.Sin(angle) * cos / G;
            Assert.Less(apexDistance, distance, "ball must be coming down at the rim");
        }

        [Test]
        public void TapThrowStaysBelowTheRim()
        {
            float apex = ReleaseHeight + Speed(MinForce) * Speed(MinForce) / (2f * G); // straight up = the highest case
            Assert.Less(apex, SportsTuning.RimHeight);
        }

        [Test]
        public void BallFitsThroughTheRim()
        {
            float hole = SportsTuning.RimRadius - SportsTuning.RimTube;
            Assert.Greater(hole, SportsTuning.BasketballRadius * 1.5f);
        }

        [Test]
        public void BattedBallFliesAtItsSpeedAlongTheLook()
        {
            Vector3 v = BattedBall.HitVelocity(Vector3.forward, 20f, 0.15f);
            Assert.AreEqual(20f, v.magnitude, 0.001f);
            Assert.Greater(v.z, 19f);
            Assert.Greater(v.y, 0f);
        }
    }
}
