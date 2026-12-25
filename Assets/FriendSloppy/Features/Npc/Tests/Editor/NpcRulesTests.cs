// View cone, hunter state changes and the catch cooldown.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Npc.Tests
{
    public class NpcRulesTests
    {
        private static bool Sees(Vector3 target, float range = 14f, float angle = 110f) =>
            NpcRules.InViewCone(Vector3.zero, Vector3.forward, target, range, angle);

        [Test]
        public void ViewConeLimitsRangeAndHorizontalAngle()
        {
            Assert.IsTrue(Sees(new Vector3(0f, 0f, 10f)));
            Assert.IsTrue(Sees(new Vector3(0f, -3f, 5f)), "height does not narrow the cone");
            Assert.IsFalse(Sees(new Vector3(0f, 0f, 15f)), "too far");
            Assert.IsFalse(Sees(new Vector3(10f, 0f, 1f)), "beside");
            Assert.IsFalse(Sees(new Vector3(0f, 0f, -2f)), "behind");
            Assert.IsTrue(Sees(new Vector3(0f, 0f, -2f), angle: 360f));
            Assert.IsFalse(Sees(new Vector3(0f, 0f, 8f), range: 6f), "crouch range");
        }

        private static HunterState Next(HunterState state, bool sees = false, bool heard = false, bool arrived = false,
            bool timeUp = false, float sinceSeen = 0f) => NpcRules.Next(state, sees, heard, arrived, timeUp, sinceSeen, 1.5f);

        [Test]
        public void SeeingAlwaysChasesExceptWhileResting()
        {
            foreach (HunterState state in new[] { HunterState.Patrol, HunterState.Suspicious, HunterState.Search, HunterState.Chase })
                Assert.AreEqual(HunterState.Chase, Next(state, sees: true));
            Assert.AreEqual(HunterState.Rest, Next(HunterState.Rest, sees: true, heard: true));
            Assert.AreEqual(HunterState.Patrol, Next(HunterState.Rest, timeUp: true));
        }

        [Test]
        public void NoiseThenSearchThenPatrol()
        {
            Assert.AreEqual(HunterState.Suspicious, Next(HunterState.Patrol, heard: true));
            Assert.AreEqual(HunterState.Suspicious, Next(HunterState.Suspicious));
            Assert.AreEqual(HunterState.Search, Next(HunterState.Suspicious, arrived: true));
            Assert.AreEqual(HunterState.Suspicious, Next(HunterState.Search, heard: true));
            Assert.AreEqual(HunterState.Patrol, Next(HunterState.Search, timeUp: true));
        }

        [Test]
        public void LostSightSearchesAfterAGrace()
        {
            Assert.AreEqual(HunterState.Chase, Next(HunterState.Chase, sinceSeen: 1f));
            Assert.AreEqual(HunterState.Search, Next(HunterState.Chase, sinceSeen: 2f));
        }

        [Test]
        public void CatchNeedsReachSameFloorAndNoCooldown()
        {
            var near = new Vector3(1f, 0f, 0f);
            Assert.IsTrue(NpcRules.CanCatch(Vector3.zero, near, 1.4f, 10f, 0f));
            Assert.IsFalse(NpcRules.CanCatch(Vector3.zero, near, 1.4f, 10f, 16f), "resting");
            Assert.IsFalse(NpcRules.CanCatch(Vector3.zero, new Vector3(2f, 0f, 0f), 1.4f, 10f, 0f), "too far");
            Assert.IsFalse(NpcRules.CanCatch(Vector3.zero, new Vector3(0f, 3.5f, 0f), 1.4f, 10f, 0f), "other floor");
        }
    }
}
