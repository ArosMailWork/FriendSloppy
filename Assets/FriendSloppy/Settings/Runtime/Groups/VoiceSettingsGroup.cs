// Voice tab: push-to-talk vs open mic, input gain, voice volume -> the existing VoiceChatManager settings.
// Values are pushed whenever a VoiceChatManager exists (it may be created after the saved values were loaded). Also feeds the push-to-talk
// key (InputEvents.OnPushToTalkEvent) into VoiceChatManager.PushToTalkHeld. Delete this file to remove the group.
using FriendSloppy.Input;
using FriendSloppy.Voice;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class VoiceSettingsGroup
    {
        private const string PttId = "voice.pushToTalk", GainId = "voice.inputGain", VolumeId = "voice.volume";
        private static VoiceChatManager _pushedTo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _pushedTo = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            string c = SettingCategories.Voice;
            SettingsService.Register(new SettingDef
            {
                Id = PttId, Category = c, Label = "Push to talk", Tooltip = "Off = open mic (voice activation).", Order = 0,
                Type = SettingType.Toggle, Default = 0f, Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = GainId, Category = c, Label = "Microphone gain", Order = 1, Type = SettingType.Slider,
                Default = 1f, Min = 0f, Max = 4f, Step = 0.1f, Format = v => v.ToString("0.0") + "x", Apply = _ => Push(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = VolumeId, Category = c, Label = "Voice volume", Order = 2, Type = SettingType.Slider,
                Default = 1f, Min = 0f, Max = 2f, Step = 0.05f, Format = SettingDef.Percent, Apply = _ => Push(),
            });

            InputEvents.OnPushToTalkEvent += held => { if (VoiceChatManager.Current != null) VoiceChatManager.Current.PushToTalkHeld = held; };
            SettingsRunner.Ensure();
            SettingsRunner.Tick += Poll;
        }

        private static void Poll()
        {
            if (VoiceChatManager.Current != _pushedTo) Push();
        }

        private static void Push()
        {
            bool ptt = SettingsService.Get(PttId) >= 0.5f;
            InputEvents.SetProximityVoiceChatMode(ptt ? VoiceChatInputMode.PushToTalk : VoiceChatInputMode.VoiceActivation);

            VoiceChatManager manager = VoiceChatManager.Current;
            _pushedTo = manager;
            if (manager == null) return;

            VoiceSettings s = manager.Settings;
            s.inputMode = ptt ? VoiceInputMode.PushToTalk : VoiceInputMode.VoiceActivation;
            s.inputGain = SettingsService.Get(GainId);
            s.masterVoiceVolume = SettingsService.Get(VolumeId);
            manager.ApplyInputSettings();
        }
    }
}
