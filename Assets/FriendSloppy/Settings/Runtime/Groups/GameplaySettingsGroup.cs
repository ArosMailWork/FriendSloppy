// Gameplay tab: crosshair on/off (HudSettings.ShowCrosshair) and language (only when Localization has locales).
// Delete this file to remove the group.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace FriendSloppy.Settings
{
    public static class GameplaySettingsGroup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            SettingsService.Register(new SettingDef
            {
                Id = "gameplay.crosshair", Category = SettingCategories.Gameplay, Label = "Crosshair", Order = 0,
                Type = SettingType.Toggle, Default = 1f, Apply = v => HudSettings.ShowCrosshair = v >= 0.5f,
            });

            if (!LocalizationSettings.HasSettings) return;

            // Locales exist only after Localization finished initialising.
            var init = LocalizationSettings.InitializationOperation;
            if (init.IsDone) RegisterLanguage();
            else init.Completed += _ => RegisterLanguage();
        }

        private static void RegisterLanguage()
        {
            IList<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
            if (locales == null || locales.Count == 0) return;

            var names = new string[locales.Count];
            for (int i = 0; i < names.Length; i++) names[i] = locales[i].LocaleName;

            int current = Mathf.Max(0, locales.IndexOf(LocalizationSettings.SelectedLocale));
            SettingsService.Register(new SettingDef
            {
                Id = "gameplay.language", Category = SettingCategories.Gameplay, Label = "Language", Order = 1,
                Type = SettingType.Choice, Options = names, Default = current,
                Apply = v => LocalizationSettings.SelectedLocale = locales[Mathf.Clamp((int)v, 0, locales.Count - 1)],
            });
        }
    }
}
