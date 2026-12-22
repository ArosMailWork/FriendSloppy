// Audio tab: one volume slider per FMOD bus found at runtime (ids "audio.bus.<name>") + mute-when-unfocused.
// Waits for DynamicAudioManager's bus discovery (it resets every bus to 1) and re-applies the saved values afterwards.
// Delete this file to remove the group.
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Audio;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class AudioSettingsGroup
    {
        private const string BusPrefix = "audio.bus.";
        private const string MuteUnfocusedId = "audio.muteUnfocused";

        private static DynamicAudioManager _hooked;
        private static readonly List<string> BusIds = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _hooked = null; BusIds.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            SettingsService.Register(new SettingDef
            {
                Id = MuteUnfocusedId, Category = SettingCategories.Audio, Label = "Mute when window is not focused",
                Order = 1000, Type = SettingType.Toggle, Default = 0f, Apply = _ => ApplyFocus(Application.isFocused),
            });

            SettingsRunner.Ensure();
            SettingsRunner.Tick += Poll;
            SettingsRunner.FocusChanged += ApplyFocus;
        }

        // The manager may appear later (first scene) or be replaced: hook each new instance once.
        private static void Poll()
        {
            DynamicAudioManager manager = DynamicAudioManager.Instance;
            if (manager == null || manager == _hooked) return;

            _hooked = manager;
            manager.BusesDiscovered += OnBusesReady;
            if (manager.BusesReady) OnBusesReady();
        }

        private static void OnBusesReady()
        {
            DynamicAudioManager manager = DynamicAudioManager.Instance;
            if (manager == null) return;

            List<string> names = manager.BusNames.Where(n => n != "Master").OrderBy(n => n).ToList();
            names.Insert(0, "Master");
            for (int i = 0; i < names.Count; i++)
            {
                string bus = names[i];
                string id = BusPrefix + bus;
                if (!BusIds.Contains(id)) BusIds.Add(id);
                // Register loads the saved value and applies it to the (just reset) bus.
                SettingsService.Register(new SettingDef
                {
                    Id = id, Category = SettingCategories.Audio, Label = bus + " volume", Order = i, Type = SettingType.Slider,
                    Default = 1f, Min = 0f, Max = 1f, Step = 0.01f, Format = SettingDef.Percent,
                    Apply = v => DynamicAudioManager.Instance?.SetBusVolume(bus, v),
                });
            }
        }

        private static void ApplyFocus(bool focused)
        {
            DynamicAudioManager manager = DynamicAudioManager.Instance;
            if (manager == null || !manager.BusesReady) return;

            bool mute = SettingsService.Get(MuteUnfocusedId) >= 0.5f && !focused;
            manager.SetBusMute("Master", mute);
        }
    }
}
