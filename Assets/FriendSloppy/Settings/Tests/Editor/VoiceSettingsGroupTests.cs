// Saved voice settings of the game (migrations, microphone list). Tests of the voice module itself: ProximityVoice/Tests.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceSettingsGroupTests
    {
        private const string Old = "test_voice_ptt", New = "test_voice_mode";

        [TearDown]
        public void TearDown() { PlayerPrefs.DeleteKey(Old); PlayerPrefs.DeleteKey(New); }

        [Test]
        public void SessionOnlyValuesAreNotSavedAndResetUnmutes()
        {
            const string id = "test.sessionOnly";
            bool muted = true;
            UnityEngine.PlayerPrefs.DeleteKey("settings." + id);
            SettingsService.Register(new SettingDef
            {
                Id = id, Category = "TestCat", Type = SettingType.Slider, Default = 1f, Max = 2f, SessionOnly = true,
                IsMuted = () => muted, SetMuted = m => muted = m,
            });
            SettingsService.Set(id, 1.5f, false);
            SettingsService.Reset(id);
            Assert.IsFalse(UnityEngine.PlayerPrefs.HasKey("settings." + id));
            Assert.AreEqual(1f, SettingsService.Get(id));
            Assert.IsFalse(muted);
            SettingsService.Unregister(id);
        }

        [Test]
        public void OldGainAndVolumeAreResetOnlyOnce()
        {
            const string done = "test.levelsReset", gain = "test.gain";
            PlayerPrefs.SetFloat(gain, 4f);
            VoiceSettingsGroup.MigrateLevels(done, gain);
            Assert.That(PlayerPrefs.HasKey(gain), Is.False);
            PlayerPrefs.SetFloat(gain, 2f);
            VoiceSettingsGroup.MigrateLevels(done, gain);
            Assert.That(PlayerPrefs.GetFloat(gain), Is.EqualTo(2f));
            PlayerPrefs.DeleteKey(done);
            PlayerPrefs.DeleteKey(gain);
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
    }
}
