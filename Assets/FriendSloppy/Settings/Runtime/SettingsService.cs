// Static registry + PlayerPrefs storage ("settings.<id>" = float) for all settings. Register from a group, read/write from anywhere.
// Values are clamped, applied through SettingDef.Apply and saved (unless save=false). KeyBind (InputReader owns bindings), Meter and SessionOnly defs store nothing.
using System;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Input;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class SettingsService
    {
        private const string KeyPrefix = "settings.";
        private const string VersionKey = "settings.version";
        private const int CurrentVersion = 1;

        private static readonly List<SettingDef> Defs = new List<SettingDef>();
        private static readonly Dictionary<string, SettingDef> ById = new Dictionary<string, SettingDef>();
        private static readonly Dictionary<string, float> Values = new Dictionary<string, float>();

        public static IReadOnlyList<SettingDef> All => Defs;
        public static event Action<SettingDef> Changed;
        public static event Action Registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Defs.Clear(); ById.Clear(); Values.Clear();
            Changed = null; Registered = null;
        }

        public static IEnumerable<SettingDef> InCategory(string category) =>
            Defs.Where(d => d.Category == category).OrderBy(d => d.Order);

        /// <summary>Loads the saved value (or Default), applies it, then raises <see cref="Registered"/>. Re-registering an id replaces the old def.</summary>
        public static void Register(SettingDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return;

            Unregister(def.Id, false);
            Defs.Add(def);
            ById[def.Id] = def;

            if (def.HasValue)
            {
                float value = def.Load != null ? def.Load()
                    : def.SessionOnly ? def.Default : PlayerPrefs.GetFloat(KeyPrefix + def.Id, def.Default);
                Values[def.Id] = Clamp(def, value);
                ApplyValue(def);
            }

            Registered?.Invoke();
        }

        public static void Unregister(string id) => Unregister(id, true);

        private static void Unregister(string id, bool notify)
        {
            if (!ById.TryGetValue(id, out SettingDef def)) return;

            Defs.Remove(def);
            ById.Remove(id);
            Values.Remove(id);
            if (notify) Registered?.Invoke();
        }

        public static float Get(string id)
        {
            if (ById.TryGetValue(id, out SettingDef live) && live.Load != null) return Clamp(live, live.Load());
            if (Values.TryGetValue(id, out float value)) return value;
            return ById.TryGetValue(id, out SettingDef def) ? def.Default : 0f;
        }

        public static void Set(string id, float value, bool save = true)
        {
            if (!ById.TryGetValue(id, out SettingDef def) || !def.HasValue) return;

            Values[id] = Clamp(def, value);
            if (!def.SessionOnly) PlayerPrefs.SetFloat(KeyPrefix + id, Values[id]);
            ApplyValue(def);
            Changed?.Invoke(def);
            if (save) Save();
        }

        public static void Reset(string id)
        {
            if (!ById.TryGetValue(id, out SettingDef def)) return;

            if (def.Type == SettingType.KeyBind)
            {
                InputReader.Instance?.ResetBindingOverride(def.ActionName, def.BindingIndex);
                Changed?.Invoke(def);
            }
            else
            {
                Set(id, def.Default, false);
                def.SetMuted?.Invoke(false);
            }
        }

        public static void ResetCategory(string category)
        {
            foreach (SettingDef def in InCategory(category).ToList()) Reset(def.Id);

            // One call also clears bindings that have no def (e.g. hidden ones).
            if (category == SettingCategories.Controls) InputReader.Instance?.ResetAllBindingOverrides();
            Save();
        }

        public static void ResetAll()
        {
            foreach (string category in SettingCategories.Order) ResetCategory(category);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(VersionKey, CurrentVersion);
            PlayerPrefs.Save();
        }

        private static float Clamp(SettingDef def, float value)
        {
            switch (def.Type)
            {
                case SettingType.Toggle:
                    return value >= 0.5f ? 1f : 0f;
                case SettingType.Choice:
                    string[] options = def.GetOptions();
                    float max = options != null && options.Length > 0 ? options.Length - 1 : 0f;
                    return Mathf.Clamp(Mathf.Round(value), 0f, max);
                default:
                    if (def.Step > 0f) value = def.Min + Mathf.Round((value - def.Min) / def.Step) * def.Step;
                    return Mathf.Clamp(value, def.Min, def.Max);
            }
        }

        private static void ApplyValue(SettingDef def)
        {
            if (def.Apply == null) return;

            try { def.Apply(Values[def.Id]); }
            catch (Exception e) { Debug.LogError($"[Settings] Apply failed for '{def.Id}': {e}"); }
        }
    }
}
