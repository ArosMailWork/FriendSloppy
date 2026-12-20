using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpellTech.SceneSwitcherV2
{
    /// <summary>
    /// Per-project key/value storage for Scene Switcher data (bookmarks, tags, combos).
    /// Saved in UserSettings/SceneSwitcherV2.json so each project keeps its own data.
    /// On first use in a project, data from the old machine-wide EditorPrefs is copied over,
    /// keeping only entries whose scenes exist in this project.
    /// </summary>
    internal static class SceneSwitcherProjectData
    {
        [System.Serializable]
        private class Store
        {
            public List<string> Keys = new List<string>();
            public List<string> Values = new List<string>();
        }

        private static Store _store;

        private static string FilePath =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), "UserSettings", "SceneSwitcherV2.json");

        public static string GetString(string key, string defaultValue)
        {
            var store = Load();
            int i = store.Keys.IndexOf(key);
            return i >= 0 ? store.Values[i] : defaultValue;
        }

        public static void SetString(string key, string value)
        {
            var store = Load();
            int i = store.Keys.IndexOf(key);
            if (i >= 0) store.Values[i] = value;
            else { store.Keys.Add(key); store.Values.Add(value); }
            Save();
        }

        public static bool IsValidSceneGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(guid)) != null;
        }

        private static Store Load()
        {
            if (_store != null) return _store;

            if (File.Exists(FilePath))
            {
                _store = JsonUtility.FromJson<Store>(File.ReadAllText(FilePath)) ?? new Store();
                return _store;
            }

            // First run in this project: migrate valid legacy data, then create the file.
            _store = new Store();
            SceneSwitcherToolWindowV2.MigrateLegacyBookmarks();
            SceneSwitcherTagManagerV2.MigrateLegacyData();
            SceneSwitcherComboManager.MigrateLegacyCombos();
            Save();
            return _store;
        }

        private static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(_store, true));
        }
    }
}
