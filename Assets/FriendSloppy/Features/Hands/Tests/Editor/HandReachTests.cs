using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Hands.Tests
{
    public class HandReachTests
    {
        [Test]
        public void Clamp_StopsAtArmLength_KeepsNearTargets()
        {
            var shoulder = new Vector3(0.25f, -0.3f, 0f);

            Vector3 far = HandReach.Clamp(shoulder, shoulder + Vector3.forward * 3f, 1.2f);
            Vector3 near = HandReach.Clamp(shoulder, shoulder + Vector3.forward * 0.5f, 1.2f);

            Assert.AreEqual(1.2f, Vector3.Distance(shoulder, far), 1e-4f);
            Assert.AreEqual(0.5f, Vector3.Distance(shoulder, near), 1e-4f);
        }

        [Test]
        public void Offset_GoesOutTouchesAndReturns()
        {
            Vector3 to = Vector3.forward;

            Assert.AreEqual(Vector3.zero, HandReach.Offset(Vector3.zero, to, 0f));
            Assert.AreEqual(to, HandReach.Offset(Vector3.zero, to, HandReach.OutTime + HandReach.HoldTime * 0.5f));
            Assert.AreEqual(Vector3.zero, HandReach.Offset(Vector3.zero, to, HandReach.Duration));
            Assert.AreEqual(0.3f, HandReach.Duration, 1e-4f);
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

                Vector3 next = HandReach.Offset(from, Vector3.forward, now - start);
                largestStep = Mathf.Max(largestStep, Vector3.Distance(hand, next));
                if (pressesPerSecond >= 8) Assert.GreaterOrEqual(next.magnitude, hand.magnitude - 1e-4f, "never pulls back");
                hand = next;
                if (now > 1f) lowestAfterSettling = Mathf.Min(lowestAfterSettling, hand.magnitude);
            }

            // SmoothStep is at most 1.5 times as fast as a straight line.
            Assert.LessOrEqual(largestStep, 1.5f * dt / Mathf.Min(HandReach.OutTime, HandReach.BackTime) + 1e-4f);
            if (pressesPerSecond >= 8) Assert.Greater(lowestAfterSettling, 0.99f, "stays out while spammed");
            else Assert.Less(lowestAfterSettling, 0.01f, "returns between slow presses");

            // ...and after the last press it comes back.
            Assert.AreEqual(Vector3.zero, HandReach.Offset(hand, Vector3.forward, HandReach.Duration));
        }

        [Test]
        public void Offset_NewTarget_LeavesFromWhereTheHandIs()
        {
            Vector3 from = new Vector3(0.3f, 0f, 0.4f);
            Assert.AreEqual(from, HandReach.Offset(from, -Vector3.right, 0f));
        }
    }
}
