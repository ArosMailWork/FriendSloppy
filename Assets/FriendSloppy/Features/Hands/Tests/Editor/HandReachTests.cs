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
        public void Weight_GoesOutTouchesAndReturns()
        {
            Assert.AreEqual(0f, HandReach.Weight(0f));
            Assert.AreEqual(1f, HandReach.Weight(HandReach.OutTime + HandReach.HoldTime * 0.5f), 1e-4f);
            Assert.AreEqual(0f, HandReach.Weight(HandReach.Duration));
            Assert.AreEqual(0.3f, HandReach.Duration, 1e-4f);
        }
    }
}
