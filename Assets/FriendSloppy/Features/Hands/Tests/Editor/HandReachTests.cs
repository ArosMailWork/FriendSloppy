using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Hands.Tests
{
    public class HandReachTests
    {
        // What HandMotion does at the held moment: base pose + other layers + reach offset.
        [TestCase(0.3f)]
        [TestCase(0.7f)]
        [TestCase(1.5f)]
        [TestCase(2f)]
        [TestCase(3f)]
        [TestCase(3.5f)] // raycastDistance 3 m + the aim sphere and crouch/angle slack
        public void AtHold_HandSurfaceTouchesThePoint(float distance)
        {
            const float radius = 0.125f;
            var point = new Vector3(0.1f, -0.2f, 1f).normalized * distance;
            var normal = new Vector3(0f, 1f, -1f).normalized; // a surface seen at an angle
            var basePose = new Vector3(0.4f, -0.3f, 0.72f);
            var layers = new Vector3(0.05f, 0.02f, -0.03f);
            float travel = HandReach.TravelTime(distance);
            Vector3 to = HandReach.Center(point, normal, radius) - basePose - layers;

            foreach (float time in new[] { travel, travel + HandReach.HoldTime * 0.5f, travel + HandReach.HoldTime })
            {
                Vector3 hand = basePose + layers + HandReach.Offset(Vector3.zero, to, time, travel);
                Assert.AreEqual(radius, Vector3.Distance(hand, point), 0.001f, "surface at the point");
                Assert.AreEqual(radius, Vector3.Dot(hand - point, normal), 0.001f, "not through the surface");
            }
        }

        [Test]
        public void Offset_GoesOutHoldsAndReturns()
        {
            Vector3 to = Vector3.forward;
            float travel = HandReach.FarTravel;

            Assert.AreEqual(Vector3.zero, HandReach.Offset(Vector3.zero, to, 0f, travel));
            Assert.AreEqual(to, HandReach.Offset(Vector3.zero, to, travel + HandReach.HoldTime * 0.5f, travel));
            Assert.AreEqual(Vector3.zero, HandReach.Offset(Vector3.zero, to, HandReach.Duration(travel), travel));
        }

        [Test]
        public void Timing_LongerForFarTargets_StaysSnappy()
        {
            float near = HandReach.Duration(HandReach.TravelTime(0.3f));
            float far = HandReach.Duration(HandReach.TravelTime(10f));

            Assert.Less(near, far);
            Assert.GreaterOrEqual(near, 0.3f);
            Assert.LessOrEqual(far, 0.45f);
        }

        // Presses at a steady rate, the way HandMotion uses Offset: each one starts from where the hand is.
        [TestCase(3, 60)]
        [TestCase(8, 60)]
        [TestCase(15, 60)]
        [TestCase(15, 240)]
        public void RepeatedPresses_NeverJump(int pressesPerSecond, int framesPerSecond)
        {
            float dt = 1f / framesPerSecond, start = 0f, nextPress = 0f, largestStep = 0f, lowestAfterSettling = 1f;
            Vector3 from = Vector3.zero, hand = Vector3.zero;

            for (int frame = 0; frame < framesPerSecond * 2; frame++)
            {
                float now = frame * dt;
                if (now >= nextPress)
                {
                    from = hand;
                    start = now;
                    nextPress += 1f / pressesPerSecond;
                }

                Vector3 next = HandReach.Offset(from, Vector3.forward, now - start, HandReach.NearTravel);
                largestStep = Mathf.Max(largestStep, Vector3.Distance(hand, next));
                if (pressesPerSecond >= 8) Assert.GreaterOrEqual(next.magnitude, hand.magnitude - 1e-4f, "never pulls back");
                hand = next;
                if (now > 1f) lowestAfterSettling = Mathf.Min(lowestAfterSettling, hand.magnitude);
            }

            // SmoothStep is at most 1.5 times as fast as a straight line.
            Assert.LessOrEqual(largestStep, 1.5f * dt / HandReach.NearTravel + 1e-4f);
            if (pressesPerSecond >= 8) Assert.Greater(lowestAfterSettling, 0.99f, "stays out while spammed");
            else Assert.Less(lowestAfterSettling, 0.01f, "returns between slow presses");

            // ...and after the last press it comes back.
            Assert.AreEqual(Vector3.zero, HandReach.Offset(hand, Vector3.forward, HandReach.Duration(HandReach.NearTravel), HandReach.NearTravel));
        }

        [Test]
        public void Offset_NewTarget_LeavesFromWhereTheHandIs()
        {
            Vector3 from = new Vector3(0.3f, 0f, 0.4f);
            Assert.AreEqual(from, HandReach.Offset(from, -Vector3.right, 0f, HandReach.NearTravel));
        }
    }
}
