// Descriptor of one setting. Groups (Settings/Runtime/Groups) create these and hand them to SettingsService.Register;
// the settings UI builds itself from the registry. Add a category name here only if a new tab is really needed.
using System;

namespace FriendSloppy.Settings
{
    public enum SettingType { Slider, Toggle, Choice, KeyBind, Meter }

    public static class SettingCategories
    {
        public const string Controls = "Controls", Screen = "Screen", Graphics = "Graphics",
            PostProcessing = "Post Processing", Audio = "Audio", Voice = "Voice", Gameplay = "Gameplay";

        /// <summary>Tab order in the UI.</summary>
        public static readonly string[] Order = { Controls, Screen, Graphics, PostProcessing, Audio, Voice, Gameplay };
    }

    public class SettingDef
    {
        public string Id, Category, Label, Tooltip;
        public SettingType Type;
        public int Order;
        /// <summary>Slider (Step 0 = continuous); Toggle 0/1; Choice = option index.</summary>
        public float Default, Min, Max, Step;
        /// <summary>Choice only; the provider wins if set.</summary>
        public string[] Options;
        public Func<string[]> OptionsProvider;
        /// <summary>Choice only: the last option only describes a state ("Custom"), the arrows never step onto it.</summary>
        public bool LastOptionIsStatus;
        /// <summary>Optional text for a slider value (e.g. "75%").</summary>
        public Func<float, string> Format;
        /// <summary>Pushes the value into the game.</summary>
        public Action<float> Apply;
        /// <summary>Optional: the value lives elsewhere (e.g. saved by name, the option index can change); read instead of the stored number.</summary>
        public Func<float> Load;
        /// <summary>Never written to PlayerPrefs: starts from Load (or Default) and lasts as long as the game does.</summary>
        public bool SessionOnly;
        /// <summary>Back to Default when the settings menu closes (live checks such as "Hear my voice").</summary>
        public bool ResetOnClose;
        /// <summary>Optional heading shown above the first row of consecutive rows with the same section.</summary>
        public string Section;
        /// <summary>Slider only, optional: adds a mute button to the row. Reset unmutes.</summary>
        public Func<bool> IsMuted;
        public Action<bool> SetMuted;
        /// <summary>Meter only (read-only row, stores nothing): level 0..1, read every frame.</summary>
        public Func<float> Level;
        /// <summary>Meter only, optional: threshold 0..1 drawn on the bar; negative = hidden.</summary>
        public Func<float> Marker;
        /// <summary>UI shows a keep/revert countdown after changing it (e.g. resolution).</summary>
        public bool NeedsConfirm;
        /// <summary>KeyBind only: the UI uses InputReader directly with these.</summary>
        public string ActionName;
        public int BindingIndex;

        /// <summary>Ready-made <see cref="Format"/>: 0.75 -> "75%".</summary>
        public static string Percent(float v) => UnityEngine.Mathf.RoundToInt(v * 100f) + "%";

        /// <summary>False for rows that have no number: key bindings and meters.</summary>
        public bool HasValue => Type != SettingType.KeyBind && Type != SettingType.Meter;

        public string[] GetOptions() => OptionsProvider != null ? OptionsProvider() : Options;
    }
}
