// Voice tab: talk mode, microphone, input gain, voice volume -> the existing VoiceChatManager settings.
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
                Id = GainId, Category = c, Label = "Microphone gain", Order = 2, Type = SettingType.Slider,
                Default = 1f, Min = 0f, Max = 4f, Step = 0.1f, Format = v => v.ToString("0.0") + "x", Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = VolumeId, Category = c, Label = "Voice volume", Order = 3, Type = SettingType.Slider,
                Default = 1f, Min = 0f, Max = 2f, Step = 0.05f, Format = SettingDef.Percent, Apply = _ => Push(),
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

        private static void OnVoiceKey(bool held)
        {
            if (VoiceChatManager.Current != null) VoiceChatManager.Current.PushToTalkHeld = held;
        }

        private static void Poll()
        {
            if (VoiceChatManager.Current != _pushedTo) Push();
        }

        private static void Push()
        {
            VoiceChatManager manager = VoiceChatManager.Current;
            _pushedTo = manager;
            if (manager == null) return;

            VoiceSettings s = manager.Settings;
            s.inputMode = Modes[Mathf.Clamp(Mathf.RoundToInt(SettingsService.Get(ModeId)), 0, Modes.Length - 1)];
            s.inputGain = SettingsService.Get(GainId);
            s.masterVoiceVolume = SettingsService.Get(VolumeId);
            manager.SetMicrophoneDevice(SavedMic);
            manager.ApplyInputSettings();
        }
    }
}
