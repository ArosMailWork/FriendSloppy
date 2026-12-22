// Controls tab: mouse sensitivity, invert Y, FOV (through PlayerFeatures.LookSettings) + one KeyBind row per keyboard/mouse binding of the Player map.
// Hide an action from the list by adding it to HiddenActions. Delete this file to remove the group.
using System.Collections.Generic;
using System.Text;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class ControlsSettingsGroup
    {
        private const string MapName = "Player";
        private const string KeyboardGroup = "Keyboard&Mouse";

        // Actions that are not rebindable by players (mouse deltas, dev keys, menu/skip keys).
        private static readonly HashSet<string> HiddenActions = new HashSet<string>
            { "Aim", "Scroll", "Console", "EscapeMenu", "F1", "F2", "F3", "F4", "SkipUI" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            string c = SettingCategories.Controls;
            SettingsService.Register(new SettingDef
            {
                Id = "controls.sensitivity", Category = c, Label = "Mouse sensitivity", Order = 0, Type = SettingType.Slider,
                Default = 1f, Min = 0.1f, Max = 3f, Step = 0.05f, Format = v => v.ToString("0.00") + "x",
                Apply = v => LookSettings.Sensitivity = v,
            });
            SettingsService.Register(new SettingDef
            {
                Id = "controls.invertY", Category = c, Label = "Invert Y axis", Order = 1, Type = SettingType.Toggle,
                Default = 0f, Apply = v => LookSettings.InvertY = v >= 0.5f,
            });
            SettingsService.Register(new SettingDef
            {
                Id = "controls.fov", Category = c, Label = "Field of view", Order = 2, Type = SettingType.Slider,
                Default = 70f, Min = 50f, Max = 110f, Step = 1f, Format = v => Mathf.RoundToInt(v) + "°",
                Apply = v => LookSettings.Fov = v,
            });

            RegisterKeyBinds(c);
        }

        private static void RegisterKeyBinds(string category)
        {
            InputReader reader = InputReader.Instance != null ? InputReader.Instance : Resources.Load<InputReader>("InputReader");
            if (reader == null) return;

            // Count keyboard bindings per action so repeated ones get "1", "2"...
            var perAction = new Dictionary<string, int>();
            var rows = new List<BindingInfo>();
            foreach (BindingInfo b in reader.EnumerateBindings(MapName))
            {
                if (b.IsComposite || HiddenActions.Contains(b.ActionName) || !b.Groups.Contains(KeyboardGroup)) continue;

                rows.Add(b);
                perAction[b.ActionName] = perAction.TryGetValue(b.ActionName, out int n) ? n + 1 : 1;
            }

            var seen = new Dictionary<string, int>();
            int order = 100;
            foreach (BindingInfo b in rows)
            {
                string label = Humanize(b.ActionName);
                if (b.IsPartOfComposite) label += " " + Humanize(b.PartName);
                else if (perAction[b.ActionName] > 1)
                {
                    seen[b.ActionName] = seen.TryGetValue(b.ActionName, out int n) ? n + 1 : 1;
                    label += " " + seen[b.ActionName];
                }

                SettingsService.Register(new SettingDef
                {
                    Id = $"controls.key.{b.ActionName}.{b.Index}", Category = category, Label = label, Order = order++,
                    Type = SettingType.KeyBind, ActionName = b.ActionName, BindingIndex = b.Index,
                });
            }
        }

        /// <summary>"ThrowItem" -> "Throw Item", "up" -> "Up".</summary>
        private static string Humanize(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;

            var sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) sb.Append(' ');
                sb.Append(i == 0 ? char.ToUpper(name[i]) : name[i]);
            }

            return sb.ToString();
        }
    }
}
