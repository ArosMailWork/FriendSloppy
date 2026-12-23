using FriendSloppy.Voice;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceTalkTests
    {
        private const string Old = "test_voice_ptt", New = "test_voice_mode";

        [TearDown]
        public void TearDown() { PlayerPrefs.DeleteKey(Old); PlayerPrefs.DeleteKey(New); }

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

        [TestCase(1f, 0f)] // push to talk on -> hold to talk
        [TestCase(0f, 2f)] // off -> open mic
        public void OldPushToTalkValueIsMigrated(float old, float expected)
        {
            PlayerPrefs.SetFloat(Old, old);
            VoiceSettingsGroup.MigrateTalkMode(Old, New);
            Assert.AreEqual(expected, PlayerPrefs.GetFloat(New, -1f));
            Assert.IsFalse(PlayerPrefs.HasKey(Old));
        }

        [Test]
        public void NothingToMigrateLeavesTheDefault()
        {
            VoiceSettingsGroup.MigrateTalkMode(Old, New);
            Assert.IsFalse(PlayerPrefs.HasKey(New));
        }

        [Test]
        public void SavedMicrophoneIsFoundByName()
        {
            string[] devices = { "A", "B" };
            Assert.AreEqual(2, VoiceSettingsGroup.MicIndex(devices, "B"));
            Assert.AreEqual(0, VoiceSettingsGroup.MicIndex(devices, "unplugged"));
            Assert.AreEqual(0, VoiceSettingsGroup.MicIndex(devices, ""));
            CollectionAssert.AreEqual(new[] { "No microphone" }, VoiceSettingsGroup.MicOptions(new string[0]));
        }

        [Test]
        public void LevelIsZeroForRoomNoiseAndMidToHighForSpeech()
        {
            Assert.AreEqual(0f, MicLevelMeter.FromRms(0f));
            Assert.AreEqual(0f, MicLevelMeter.FromRms(0.002f));              // -54 dB
            Assert.AreEqual(0.43f, MicLevelMeter.FromRms(0.0316f), 0.01f);    // -30 dB
            Assert.AreEqual(0.7f, MicLevelMeter.FromRms(0.1259f), 0.01f);    // -18 dB
            Assert.AreEqual(1f, MicLevelMeter.FromRms(1f));
        }
    }
}
