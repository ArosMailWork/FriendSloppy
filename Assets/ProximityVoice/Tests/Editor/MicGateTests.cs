using ProximityVoice;
using NUnit.Framework;

namespace ProximityVoice.Tests
{
    public class MicGateTests
    {
        [Test]
        public void QuietFramesDoNotPassLoudOnesDo()
        {
            var gate = new LevelGate();
            Assert.IsFalse(gate.Pass(0.29f, 0.3f, 20));
            Assert.IsTrue(gate.Pass(0.3f, 0.3f, 20));
        }

        [Test]
        public void HoldsForHalfASecondAfterTheLastLoudFrame()
        {
            var gate = new LevelGate();
            gate.Pass(1f, 0.3f, 20);
            for (int i = 0; i < 25; i++) Assert.IsTrue(gate.Pass(0f, 0.3f, 20), "frame " + i);
            Assert.IsFalse(gate.Pass(0f, 0.3f, 20));
        }

        [Test]
        public void HigherSensitivityLowersTheThreshold()
        {
            Assert.Less(LevelGate.Threshold(1f), LevelGate.Threshold(0f));
            Assert.Greater(LevelGate.Threshold(1f), 0f);
            Assert.AreEqual(0.3f, LevelGate.Threshold(0.7f), 0.02f);
        }
    }
}
