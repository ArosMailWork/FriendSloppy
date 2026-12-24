using NUnit.Framework;

namespace FriendSloppy.PlayerFeatures.Tests
{
    public class StaggerRecoveryTests
    {
        private const float End = 10f, Delay = 1.2f;
        private const float Grounded = StaggerRecovery.GroundContactSeconds;
        private const float Never = float.NegativeInfinity; // never grabbed

        [Test]
        public void HeldInTheAir_NeverGetsUp()
            => Assert.IsFalse(StaggerRecovery.CanGetUp(1000f, End, true, 1000f, Delay, 0f));

        [Test]
        public void HeldOnTheGround_BeforeTheTime_StaysDown()
            => Assert.IsFalse(StaggerRecovery.CanGetUp(End - 0.1f, End, true, Never, Delay, 5f));

        [Test]
        public void HeldOnTheGround_AfterTheTime_GetsUp()
            => Assert.IsTrue(StaggerRecovery.CanGetUp(End, End, true, End, Delay, Grounded));

        [Test]
        public void Thrown_StillInTheAir_StaysDown()
            => Assert.IsFalse(StaggerRecovery.CanGetUp(End + 30f, End, false, End, Delay, 0f));

        [Test]
        public void Landed_AfterTheDelay_GetsUp()
            => Assert.IsTrue(StaggerRecovery.CanGetUp(End + 30f, End, false, End, Delay, Grounded));

        [Test]
        public void Landed_RightAfterRelease_WaitsForTheDelay()
            => Assert.IsFalse(StaggerRecovery.CanGetUp(End + 1f, End, false, End + 0.5f, Delay, Grounded));

        [Test]
        public void BriefContact_DoesNotCount()
            => Assert.IsFalse(StaggerRecovery.CanGetUp(End + 30f, End, false, Never, Delay, Grounded - 0.02f));
    }
}
