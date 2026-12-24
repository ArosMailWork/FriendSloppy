using ProximityVoice;
using NUnit.Framework;

namespace ProximityVoice.Tests
{
    public class VoiceTalkTests
    {
        private static void Press(TalkGate gate) { gate.KeyHeld = true; gate.KeyHeld = false; }

        [Test]
        public void HoldIsOpenOnlyWhileHeld()
        {
            var gate = new TalkGate { Mode = VoiceInputMode.PushToTalk };
            Assert.IsFalse(gate.IsOpen);
            gate.KeyHeld = true; Assert.IsTrue(gate.IsOpen);
            gate.KeyHeld = false; Assert.IsFalse(gate.IsOpen);
        }

        [Test]
        public void ToggleStartsClosedAndClosesAgainOnModeChange()
        {
            var gate = new TalkGate { Mode = VoiceInputMode.Toggle };
            Assert.IsFalse(gate.IsOpen);
            Press(gate); Assert.IsTrue(gate.IsOpen);
            gate.KeyHeld = true; gate.KeyHeld = true; // a repeated "held" is one press
            Assert.IsFalse(gate.IsOpen);
            gate.KeyHeld = false;
            Press(gate);
            gate.Mode = VoiceInputMode.PushToTalk; gate.Mode = VoiceInputMode.Toggle;
            Assert.IsFalse(gate.IsOpen);
        }

        [Test]
        public void OpenMicStartsUnmutedAndTheKeyMutes()
        {
            var gate = new TalkGate { Mode = VoiceInputMode.VoiceActivation };
            Assert.IsTrue(gate.IsOpen);
            Press(gate); Assert.IsFalse(gate.IsOpen);
            Press(gate); Assert.IsTrue(gate.IsOpen);
        }

        [Test]
        public void LevelIsZeroForRoomNoiseAndMidToHighForSpeech()
        {
            Assert.AreEqual(0f, MicLevelMeter.FromRms(0f));
            Assert.AreEqual(0f, MicLevelMeter.FromRms(0.001f));              // -60 dB
            Assert.AreEqual(0.61f, MicLevelMeter.FromRms(0.0316f), 0.01f);    // -30 dB
            Assert.AreEqual(0.87f, MicLevelMeter.FromRms(0.1259f), 0.01f);    // -18 dB
            Assert.AreEqual(1f, MicLevelMeter.FromRms(1f));
        }
    }
}
