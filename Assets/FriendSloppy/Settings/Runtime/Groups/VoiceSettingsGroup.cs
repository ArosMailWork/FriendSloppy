// Voice tab: talk mode, microphone, noise suppression, echo cancellation, auto volume, gain trim, voice volume -> the existing VoiceChatManager settings.
// Values are pushed whenever a VoiceChatManager exists (it may be created after the saved values were loaded). Also feeds the voice
// key (InputEvents.OnPushToTalkEvent) into VoiceChatManager.PushToTalkHeld. Delete this file to remove the group.
using System;
using System.Linq;
using FriendSloppy.Input;
using FriendSloppy.Voice;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class VoiceSettingsGroup
    {
        private const string ModeId = "voice.talkMode", MicId = "voice.microphone", GainId = "voice.inputGain", VolumeId = "voice.volume";
        private const string MeterId = "voice.micMeter", SensitivityId = "voice.openMicSensitivity", HearId = "voice.hearMyVoice";
        private const string NoiseId = "voice.noiseSuppression", AutoId = "voice.autoVolume", EchoId = "voice.echoCancellation";
        private const string LevelsResetKey = "settings.voice.autoVolumeMigrated";
        private const float DefaultSensitivity = 0.7f; // threshold of about 0.3
        private const string OldPttKey = "settings.voice.pushToTalk"; // replaced by the talk mode
        private const string MicNameKey = "voice.microphoneName";     // saved by name: the device order changes between runs

        // Talk mode rows, in the order shown. The first one is the default.
        private static readonly string[] ModeLabels = { "Hold to talk", "Toggle", "Open mic" };
        private static readonly VoiceInputMode[] Modes = { VoiceInputMode.PushToTalk, VoiceInputMode.Toggle, VoiceInputMode.VoiceActivation };

        private static VoiceChatManager _pushedTo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _pushedTo = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            MigrateTalkMode(OldPttKey, "settings." + ModeId);
            MigrateLevels(LevelsResetKey, "settings." + GainId, "settings." + VolumeId);

            string c = SettingCategories.Voice;
            SettingsService.Register(new SettingDef
            {
                Id = ModeId, Category = c, Label = "Talk mode", Tooltip = "Open mic = voice activation, the voice key mutes.",
                Order = 0, Type = SettingType.Choice, Default = 0f, Options = ModeLabels, Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = MicId, Category = c, Label = "Microphone", Order = 1, Type = SettingType.Choice, Default = 0f,
                OptionsProvider = () => MicOptions(VoiceChatManager.GetMicrophoneDevices()),
                Load = () => MicIndex(VoiceChatManager.GetMicrophoneDevices(), SavedMic), Apply = ApplyMic,
            });
            SettingsService.Register(new SettingDef
            {
                Id = MeterId, Category = c, Label = "Mic test", Order = 2, Type = SettingType.Meter,
                Level = () => VoiceChatManager.Current != null ? VoiceChatManager.Current.MicLevel : 0f, Marker = OpenMicThreshold,
            });
            SettingsService.Register(new SettingDef
            {
                Id = HearId, Category = c, Label = "Hear my voice", Order = 3, Type = SettingType.Toggle, Default = 0f,
                Tooltip = "Plays your microphone back to you only. Use headphones.", SessionOnly = true, ResetOnClose = true,
                Apply = v => { if (VoiceChatManager.Current != null) VoiceChatManager.Current.HearSelf = v >= 0.5f; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = SensitivityId, Category = c, Label = "Sensitivity (Open mic)", Order = 4, Type = SettingType.Slider,
                Tooltip = "Open mic only. Higher = quieter speech gets through.",
                Default = DefaultSensitivity, Min = 0f, Max = 1f, Step = 0.05f, Format = SettingDef.Percent, Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = GainId, Category = c, Label = "Microphone gain", Order = 8, Type = SettingType.Slider,
                Tooltip = "Fine tuning on top of auto volume.",
                Default = 1f, Min = 0f, Max = 4f, Step = 0.1f, Format = v => v.ToString("0.0") + "x", Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = VolumeId, Category = c, Label = "Voice volume", Order = 9, Type = SettingType.Slider,
                Default = 1f, Min = 0f, Max = 2f, Step = 0.05f, Format = SettingDef.Percent, Apply = _ => Push(),
            });

            SettingsService.Register(new SettingDef
            {
                Id = NoiseId, Category = c, Label = "Noise suppression", Order = 5, Type = SettingType.Toggle, Default = 1f,
                Tooltip = "Removes fan noise, hiss and hum from your microphone.", Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = EchoId, Category = c, Label = "Echo cancellation", Order = 6, Type = SettingType.Toggle, Default = 1f,
                Tooltip = "Keeps the other players' voices from your speakers out of your microphone.", Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = AutoId, Category = c, Label = "Auto volume", Order = 7, Type = SettingType.Toggle, Default = 1f,
                Tooltip = "Keeps your voice equally loud whatever your microphone level is.", Apply = _ => Push(),
            });

            // -= first: with domain reload off InputEvents keeps subscribers between Play sessions.
            InputEvents.OnPushToTalkEvent -= OnVoiceKey;
            InputEvents.OnPushToTalkEvent += OnVoiceKey;
            SettingsRunner.Ensure();
            SettingsRunner.Tick += Poll;
        }

        /// <summary>Old "Push to talk" toggle -> talk mode index (on = hold to talk, off = open mic).</summary>
        public static void MigrateTalkMode(string oldKey, string newKey)
        {
            if (!PlayerPrefs.HasKey(oldKey)) return;

            if (!PlayerPrefs.HasKey(newKey))
            {
                VoiceInputMode mode = PlayerPrefs.GetFloat(oldKey) >= 0.5f ? VoiceInputMode.PushToTalk : VoiceInputMode.VoiceActivation;
                PlayerPrefs.SetFloat(newKey, Array.IndexOf(Modes, mode));
            }
            PlayerPrefs.DeleteKey(oldKey);
        }

        /// <summary>Gain and volume saved before auto volume existed were turned up to make up for quiet voice and would
        /// now be far too loud: forget them once.</summary>
        public static void MigrateLevels(string doneKey, params string[] keys)
        {
            if (PlayerPrefs.HasKey(doneKey)) return;
            foreach (string key in keys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetInt(doneKey, 1);
        }

        public static string[] MicOptions(string[] devices) =>
            devices.Length == 0 ? new[] { "No microphone" } : new[] { "Default" }.Concat(devices).ToArray();

        /// <summary>Row index of a saved device name; 0 (Default) when none is saved or it is unplugged.</summary>
        public static int MicIndex(string[] devices, string saved) => Array.IndexOf(devices, saved) + 1;

        private static string SavedMic => PlayerPrefs.GetString(MicNameKey, "");

        private static void ApplyMic(float value)
        {
            string[] devices = VoiceChatManager.GetMicrophoneDevices();
            int index = Mathf.RoundToInt(value);
            // Only a real change is saved: re-applying must not forget an unplugged device.
            if (index != MicIndex(devices, SavedMic))
                PlayerPrefs.SetString(MicNameKey, index > 0 && index <= devices.Length ? devices[index - 1] : "");
            Push();
        }

        private static float OpenMicThreshold() =>
            Modes[Mathf.Clamp(Mathf.RoundToInt(SettingsService.Get(ModeId)), 0, Modes.Length - 1)] == VoiceInputMode.VoiceActivation
                ? LevelGate.Threshold(SettingsService.Get(SensitivityId)) : -1f;

        private static void OnVoiceKey(bool held)
        {
            if (VoiceChatManager.Current != null) VoiceChatManager.Current.PushToTalkHeld = held;
        }

        private static void Poll()
        {
            if (VoiceChatManager.Current != _pushedTo) Push();
        }

        private static float Saved(string id, float fallback) =>
            SettingsService.All.Any(d => d.Id == id) ? SettingsService.Get(id) : fallback;

        private static void Push()
        {
            VoiceChatManager manager = VoiceChatManager.Current;
            _pushedTo = manager;
            if (manager == null) return;

            VoiceSettings s = manager.Settings;
            s.inputMode = Modes[Mathf.Clamp(Mathf.RoundToInt(SettingsService.Get(ModeId)), 0, Modes.Length - 1)];
            s.inputGain = SettingsService.Get(GainId);
            s.masterVoiceVolume = SettingsService.Get(VolumeId);
            s.noiseSuppression = Saved(NoiseId, 1f) >= 0.5f;
            s.autoVolume = Saved(AutoId, 1f) >= 0.5f;
            s.echoCancellation = Saved(EchoId, 1f) >= 0.5f;
            // Not registered yet while the earlier rows are applied during Install.
            s.openMicThreshold = LevelGate.Threshold(Saved(SensitivityId, DefaultSensitivity));
            manager.SetMicrophoneDevice(SavedMic);
            manager.ApplyInputSettings();
        }
    }
}
