// Joint throw rules: window, strength check with the voters only, averaging of looks and charges.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Grab.Tests
{
    public class ThrowVoteTests
    {
        private const float Strength = 45f, Window = 0.5f;
        private ThrowVote _vote;

        [SetUp] public void SetUp() => _vote = new ThrowVote();

        private bool Add(uint voter, Vector3 look, float charge = 1f, float now = 0f) => _vote.Add(voter, look, charge, now, Window);
        private static Vector3 Yaw(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;

        [Test]
        public void OneVoter_StrongEnough_ThrowsAlongLook()
        {
            Add(1, Vector3.forward * 5f, 0.4f);
            Assert.IsTrue(_vote.TryResolve(Strength, 45f, out Vector3 direction, out float charge));
            Assert.AreEqual(1f, direction.magnitude, 1e-4f);
            Assert.AreEqual(0.4f, charge, 1e-4f);
        }

        [TestCase(1, 60f, false)]
        [TestCase(2, 60f, true)]
        [TestCase(2, 120f, false)]
        [TestCase(3, 120f, true)]
        public void Strength_CountsVotersOnly(int voters, float mass, bool thrown)
        {
            for (uint i = 1; i <= voters; i++) Add(i, Vector3.forward);
            Assert.AreEqual(thrown, _vote.TryResolve(Strength, mass, out _, out _));
        }

        [Test]
        public void SameLooks_FullForce_ChargeAveraged()
        {
            Add(1, Vector3.forward, 0.2f);
            Add(2, Vector3.forward, 1f);
            Add(3, Vector3.forward, 0.6f);
            Assert.IsTrue(_vote.TryResolve(Strength, 120f, out Vector3 direction, out float charge));
            Assert.AreEqual(1f, direction.magnitude, 1e-4f);
            Assert.AreEqual(0.6f, charge, 1e-4f);
        }

        [Test]
        public void DivergingLooks_AverageBetween_Weaker()
        {
            Add(1, Yaw(0f));
            Add(2, Yaw(60f));
            Assert.IsTrue(_vote.TryResolve(Strength, 60f, out Vector3 direction, out _));
            Assert.AreEqual(30f, Vector3.Angle(Vector3.forward, direction), 1e-2f);
            Assert.AreEqual(Mathf.Cos(30f * Mathf.Deg2Rad), direction.magnitude, 1e-4f);
        }

        [Test]
        public void OppositeLooks_Fail()
        {
            Add(1, Vector3.forward);
            Add(2, Vector3.back);
            Assert.IsFalse(_vote.TryResolve(Strength, 60f, out _, out _));
        }

        [Test]
        public void Window_ClosesOnTime_OrWhenEveryHolderVoted()
        {
            Add(1, Vector3.forward, 1f, 10f);
            Assert.IsFalse(_vote.IsDue(10.49f, 2));
            Assert.IsTrue(_vote.IsDue(10.5f, 2));
            Add(2, Vector3.forward, 1f, 10.2f);
            Assert.IsTrue(_vote.IsDue(10.2f, 2));
            Assert.IsFalse(_vote.IsDue(10.2f, 3));
        }

        [Test]
        public void LateVote_IsRefused_ThenOpensANewWindow()
        {
            Add(1, Vector3.forward);
            Assert.IsFalse(Add(2, Vector3.forward, 1f, 0.8f));
            _vote.Clear();
            Assert.IsTrue(Add(2, Vector3.forward, 1f, 0.8f));
            Assert.IsFalse(_vote.IsDue(1.2f, 2));
            Assert.IsFalse(_vote.TryResolve(Strength, 60f, out _, out _));
        }

        [Test]
        public void SecondVoteFromSameHolder_IsIgnored()
        {
            Assert.IsTrue(Add(1, Vector3.forward));
            Assert.IsFalse(Add(1, Vector3.forward));
            Assert.IsFalse(_vote.TryResolve(Strength, 60f, out _, out _));
        }

        [Test]
        public void VoterLeaving_LosesTheVote()
        {
            Add(1, Vector3.forward);
            Add(2, Vector3.forward);
            _vote.Remove(2);
            Assert.IsFalse(_vote.HasVoted(2));
            Assert.IsFalse(_vote.TryResolve(Strength, 60f, out _, out _));
            _vote.Remove(1);
            Assert.IsFalse(_vote.IsOpen);
            Assert.IsFalse(_vote.IsDue(100f, 0));
        }
    }
}
