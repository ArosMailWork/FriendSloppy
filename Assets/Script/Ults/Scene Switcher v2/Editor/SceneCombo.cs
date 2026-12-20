using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

namespace SpellTech.SceneSwitcherV2
{
    [System.Serializable]
    public class SceneCombo
    {
        public string Name = "New Combo";
        public string MainSceneGuid; // Scene mở đầu tiên (Single)
        public List<string> AdditiveSceneGuids = new List<string>(); // Các scene mở thêm (Additive)
    }

    public static class SceneSwitcherComboManager
    {
        private const string ComboDataKey = "SSV2_Combos_Data";

        [System.Serializable]
        private class ComboContainer
        {
            public List<SceneCombo> Combos = new List<SceneCombo>();
        }

        // --- DATA ---
        public static List<SceneCombo> LoadCombos()
        {
            string json = SceneSwitcherProjectData.GetString(ComboDataKey, "{}");
            var container = JsonUtility.FromJson<ComboContainer>(json);
            return container?.Combos ?? new List<SceneCombo>();
        }

        public static void SaveCombos(List<SceneCombo> combos)
        {
            var container = new ComboContainer { Combos = combos };
            string json = JsonUtility.ToJson(container);
            SceneSwitcherProjectData.SetString(ComboDataKey, json);
        }

        // Copies combos from the old machine-wide EditorPrefs, keeping only scenes that exist in this project.
        internal static void MigrateLegacyCombos()
        {
            var legacy = JsonUtility.FromJson<ComboContainer>(EditorPrefs.GetString(ComboDataKey, "{}"));
            var combos = (legacy?.Combos ?? new List<SceneCombo>())
                .Where(c => c != null && SceneSwitcherProjectData.IsValidSceneGuid(c.MainSceneGuid))
                .ToList();

            foreach (var c in combos)
                c.AdditiveSceneGuids = c.AdditiveSceneGuids.Where(SceneSwitcherProjectData.IsValidSceneGuid).ToList();

            SaveCombos(combos);
        }

        // --- LOGIC ---
        public static void ExecuteCombo(SceneCombo combo)
        {
            if (combo == null) return;

            // 1. Hỏi người dùng lưu scene hiện tại nếu cần
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // 2. Mở Main Scene
            string mainPath = AssetDatabase.GUIDToAssetPath(combo.MainSceneGuid);
            if (string.IsNullOrEmpty(mainPath))
            {
                Debug.LogError($"[SceneCombo] Main scene not found or deleted.");
                return;
            }
            EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Single);

            // 3. Mở các Additive Scenes
            foreach (var guid in combo.AdditiveSceneGuids)
            {
                string addPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(addPath))
                {
                    EditorSceneManager.OpenScene(addPath, OpenSceneMode.Additive);
                }
            }
        }
    }
}