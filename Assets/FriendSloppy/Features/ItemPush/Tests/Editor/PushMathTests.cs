using NUnit.Framework;

namespace FriendSloppy.Features.ItemPush.Tests
{
    public class PushMathTests
    {
        [Test]
        public void HitSpeed_LightFliesHeavyBarelyMoves()
        {
            Assert.AreEqual(11f, PushMath.HitSpeed(20f, 1f, 11f), 1e-4f); // capped
            Assert.AreEqual(4f, PushMath.HitSpeed(20f, 5f, 11f), 1e-4f);
            Assert.AreEqual(1f, PushMath.HitSpeed(20f, 20f, 11f), 1e-4f);
            Assert.Less(PushMath.HitSpeed(20f, 120f, 11f), 0.2f);
        }

        [Test]
        public void NudgeSpeed_IsCappedAndScaledByMass()
        {
            Assert.AreEqual(1f, PushMath.NudgeSpeed(1f, 1f, 1.5f, 5f), 1e-4f);
            Assert.AreEqual(1.5f, PushMath.NudgeSpeed(8f, 1f, 1.5f, 5f), 1e-4f);
            Assert.AreEqual(0.375f, PushMath.NudgeSpeed(8f, 20f, 1.5f, 5f), 1e-4f);
            Assert.AreEqual(0f, PushMath.NudgeSpeed(-3f, 1f, 1.5f, 5f));
        }
    }
}
