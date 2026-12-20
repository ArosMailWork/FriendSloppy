using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace SpellTech.SceneSwitcherV2
{
    public static class SceneSwitcherTagManagerV2
    {
        private const string GlobalTagsKey = "SSV2_GlobalTags_Data";
        private const string SceneMappingKey = "SSV2_SceneMapping_Data";
        private const string TagColorsKey = "SSV2_TagColors_Data"; // New Key
        public const string Untagged = "Untagged";

        public static List<string> GetGlobalTags()
        {
            string data = SceneSwitcherProjectData.GetString(GlobalTagsKey, Untagged);
            var tags = data.Split('|').ToList();
            if (!tags.Contains(Untagged)) tags.Insert(0, Untagged);
            return tags;
        }

        public static void AddGlobalTag(string tag, Color color)
        {
            if (string.IsNullOrEmpty(tag) || tag == Untagged) return;
            var tags = GetGlobalTags();
            if (!tags.Contains(tag))
            {
                tags.Add(tag);
                SceneSwitcherProjectData.SetString(GlobalTagsKey, string.Join("|", tags));
            }
            SetTagColor(tag, color);
        }

        // ================= TAG COLORS (NEW) =================
        public static Color GetTagColor(string tag)
        {
            if (string.IsNullOrEmpty(tag) || tag == Untagged) return new Color(0.9f, 0.9f, 0.9f, 1f); // Default text color

            string data = SceneSwitcherProjectData.GetString(TagColorsKey, "{}");
            var dict = JsonUtility.FromJson<ColorMap>(data) ?? new ColorMap();
            return dict.Get(tag);
        }

        public static void SetTagColor(string tag, Color color)
        {
            if (string.IsNullOrEmpty(tag) || tag == Untagged) return;

            string data = SceneSwitcherProjectData.GetString(TagColorsKey, "{}");
            var dict = JsonUtility.FromJson<ColorMap>(data) ?? new ColorMap();
            dict.Set(tag, color);
            SceneSwitcherProjectData.SetString(TagColorsKey, JsonUtility.ToJson(dict));
        }

        // ================= REMOVE / RENAME =================
        public static bool RemoveGlobalTag(string tag)
        {
            if (string.IsNullOrEmpty(tag) || tag == Untagged) return false;

            var tags = GetGlobalTags();
            if (!tags.Contains(tag)) return false;

            tags.Remove(tag);
            SceneSwitcherProjectData.SetString(GlobalTagsKey, string.Join("|", tags));

            // Any scene using removed tag -> Untagged
            ReplaceTagInMapping(tag, Untagged);
            
            // Remove Color
            var colorMap = JsonUtility.FromJson<ColorMap>(SceneSwitcherProjectData.GetString(TagColorsKey, "{}"));
            if(colorMap != null)
            {
                int idx = colorMap.Keys.IndexOf(tag);
                if(idx >= 0) { colorMap.Keys.RemoveAt(idx); colorMap.Values.RemoveAt(idx); }
                SceneSwitcherProjectData.SetString(TagColorsKey, JsonUtility.ToJson(colorMap));
            }

            return true;
        }

        public static bool RenameGlobalTag(string oldTag, string newTag)
        {
            if (string.IsNullOrEmpty(oldTag) || oldTag == Untagged) return false;
            if (string.IsNullOrWhiteSpace(newTag)) return false;

            newTag = newTag.Trim();
            if (newTag == Untagged) return false;

            var tags = GetGlobalTags();
            if (!tags.Contains(oldTag)) return false;
            if (tags.Contains(newTag)) return false; // Avoid duplicates

            int idx = tags.IndexOf(oldTag);
            tags[idx] = newTag;
            SceneSwitcherProjectData.SetString(GlobalTagsKey, string.Join("|", tags));

            // Move Color
            Color oldColor = GetTagColor(oldTag);
            SetTagColor(newTag, oldColor);
            
            // Update mapping
            ReplaceTagInMapping(oldTag, newTag);
            return true;
        }

        private static void ReplaceTagInMapping(string fromTag, string toTag)
        {
            string mapping = SceneSwitcherProjectData.GetString(SceneMappingKey, "{}");
            var dict = JsonUtility.FromJson<TagMap>(mapping) ?? new TagMap();

            for (int i = 0; i < dict.Values.Count; i++)
            {
                if (dict.Values[i] == fromTag)
                    dict.Values[i] = toTag;
            }

            SceneSwitcherProjectData.SetString(SceneMappingKey, JsonUtility.ToJson(dict));
        }

        // ================= SCENE TAG =================
        public static string GetSceneTag(string guid)
        {
            string mapping = SceneSwitcherProjectData.GetString(SceneMappingKey, "{}");
            var dict = JsonUtility.FromJson<TagMap>(mapping) ?? new TagMap();
            return dict.Get(guid);
        }

        public static void SetSceneTag(string guid, string tag)
        {
            string mapping = SceneSwitcherProjectData.GetString(SceneMappingKey, "{}");
            var dict = JsonUtility.FromJson<TagMap>(mapping) ?? new TagMap();
            dict.Set(guid, tag);
            SceneSwitcherProjectData.SetString(SceneMappingKey, JsonUtility.ToJson(dict));
        }

        // Copies tag data from the old machine-wide EditorPrefs: only scenes that exist in this project
        // and only the tags (with colors) those scenes use.
        internal static void MigrateLegacyData()
        {
            var legacyMap = JsonUtility.FromJson<TagMap>(EditorPrefs.GetString(SceneMappingKey, "{}")) ?? new TagMap();
            var map = new TagMap();
            for (int i = 0; i < legacyMap.Keys.Count && i < legacyMap.Values.Count; i++)
            {
                if (SceneSwitcherProjectData.IsValidSceneGuid(legacyMap.Keys[i]))
                    map.Set(legacyMap.Keys[i], legacyMap.Values[i]);
            }

            var usedTags = map.Values.Where(t => !string.IsNullOrEmpty(t) && t != Untagged).Distinct().ToList();
            var tags = EditorPrefs.GetString(GlobalTagsKey, Untagged).Split('|')
                .Where(usedTags.Contains)
                .Union(usedTags)
                .Prepend(Untagged);

            var legacyColors = JsonUtility.FromJson<ColorMap>(EditorPrefs.GetString(TagColorsKey, "{}")) ?? new ColorMap();
            var colors = new ColorMap();
            foreach (var t in usedTags)
            {
                if (legacyColors.Keys.Contains(t))
                    colors.Set(t, legacyColors.Get(t));
            }

            SceneSwitcherProjectData.SetString(SceneMappingKey, JsonUtility.ToJson(map));
            SceneSwitcherProjectData.SetString(GlobalTagsKey, string.Join("|", tags));
            SceneSwitcherProjectData.SetString(TagColorsKey, JsonUtility.ToJson(colors));
        }

        [System.Serializable]
        private class TagMap
        {
            public List<string> Keys = new List<string>();
            public List<string> Values = new List<string>();

            public string Get(string k)
            {
                int i = Keys.IndexOf(k);
                return i != -1 ? Values[i] : Untagged;
            }

            public void Set(string k, string v)
            {
                int i = Keys.IndexOf(k);
                if (i != -1) Values[i] = v;
                else { Keys.Add(k); Values.Add(v); }
            }
        }

        [System.Serializable]
        private class ColorMap
        {
            public List<string> Keys = new List<string>();
            public List<Color> Values = new List<Color>();

            public Color Get(string k)
            {
                int i = Keys.IndexOf(k);
                // Default Light Text Color
                return i != -1 ? Values[i] : new Color(0.8f, 0.8f, 0.8f, 1f); 
            }

            public void Set(string k, Color v)
            {
                int i = Keys.IndexOf(k);
                if (i != -1) Values[i] = v;
                else { Keys.Add(k); Values.Add(v); }
            }
        }
    }
}