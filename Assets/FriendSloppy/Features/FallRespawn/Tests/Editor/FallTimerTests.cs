using NUnit.Framework;

namespace FriendSloppy.Features.FallRespawn.Tests
{
    public class FallTimerTests
    {
        [Test]
        public void FiresOnlyAfterAnUnbrokenDelay()
        {
            var timer = new FallTimer();
            Assert.IsFalse(timer.Step(true, 6f, 10f));
            Assert.IsFalse(timer.Step(false, 1f, 10f)); // back above: starts over
            Assert.IsFalse(timer.Step(true, 9f, 10f));
            Assert.IsTrue(timer.Step(true, 1f, 10f));
            Assert.IsFalse(timer.Step(true, 9f, 10f)); // and again from zero
        }
    }
}
