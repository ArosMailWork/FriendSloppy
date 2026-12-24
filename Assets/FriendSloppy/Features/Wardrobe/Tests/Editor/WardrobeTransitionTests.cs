using NUnit.Framework;

namespace FriendSloppy.Features.Wardrobe.Tests
{
    public class WardrobeTransitionTests
    {
        private const float Step = 0.01f;

        private static int Run(WardrobeTransition doors, float seconds)
        {
            int swaps = 0;
            for (float t = 0f; t < seconds; t += Step)
            {
                if (!doors.Tick(Step)) continue;

                Assert.AreEqual(0f, doors.Openness, "content swapped while the doors were not shut");
                swaps++;
            }

            return swaps;
        }

        [Test]
        public void ShutsSwapsOnceAndOpensAgain()
        {
            var doors = new WardrobeTransition();
            Assert.IsTrue(doors.IsOpen);
            doors.Request();
            Assert.IsFalse(doors.IsOpen);
            Assert.AreEqual(0, Run(doors, WardrobeTransition.CloseTime * 0.5f));
            Assert.AreEqual(1, Run(doors, 1f));
            Assert.IsTrue(doors.IsOpen);
        }

        [Test]
        public void PressWhileClosingSwapsOnlyOnce()
        {
            var doors = new WardrobeTransition();
            doors.Request();
            Run(doors, WardrobeTransition.CloseTime * 0.5f);
            doors.Request();
            Assert.AreEqual(1, Run(doors, 1f));
            Assert.IsTrue(doors.IsOpen);
        }

        [Test]
        public void PressWhileShutSwapsAgainAtOnce()
        {
            var doors = new WardrobeTransition();
            doors.Request();
            while (!doors.Tick(Step)) { }

            doors.Request();
            Assert.IsTrue(doors.Tick(Step));
            Assert.AreEqual(0f, doors.Openness);
            Assert.AreEqual(0, Run(doors, 1f));
            Assert.IsTrue(doors.IsOpen);
        }

        [Test]
        public void PressWhileOpeningTurnsBackAndSwapsWhenShut()
        {
            var doors = new WardrobeTransition();
            doors.Request();
            while (!doors.Tick(Step)) { }

            Run(doors, WardrobeTransition.ShutTime + WardrobeTransition.OpenTime * 0.5f);
            float half = doors.Openness;
            Assert.Greater(half, 0f);
            Assert.Less(half, 1f);

            doors.Request();
            Assert.IsFalse(doors.Tick(Step));
            Assert.Less(doors.Openness, half);
            Assert.AreEqual(1, Run(doors, 1f));
            Assert.IsTrue(doors.IsOpen);
        }

        [Test]
        public void FinishOpensAndReportsADueSwap()
        {
            var doors = new WardrobeTransition();
            Assert.IsFalse(doors.Finish());
            doors.Request();
            doors.Tick(Step);
            Assert.IsTrue(doors.Finish());
            Assert.IsTrue(doors.IsOpen);
            Assert.AreEqual(0, Run(doors, 1f));
        }
    }
}
