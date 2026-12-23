using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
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
    }
}
