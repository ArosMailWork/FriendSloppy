// Builder helper for HUD text that sits directly on the 3D view (no panel behind it): a Rolade font material with a
// dark underlay. An asset, so player builds keep the shader variant. Change the look in the constants below.
#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.UI.Settings
{
    public static class HudText
    {
        private const string Folder = "Assets/FriendSloppy/UI/Settings/Generated";
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.85f); // underlay colour
        private const float Offset = 0.5f;   // down and right, in font padding units
        private const float Dilate = 0.4f;   // thickness around the letters
        private const float Softness = 0.15f;

        /// <summary>Gives the text the shadowed material of its own font.</summary>
        public static void AddShadow(TMP_Text text)
        {
            TMP_FontAsset font = text.font;
            if (!font) return;

            string path = $"{Folder}/{font.name} Shadow.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !material;
            if (created) material = new Material(font.material);
            else material.CopyPropertiesFromMaterial(font.material); // follows a regenerated font atlas

            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", Shadow);
            material.SetFloat("_UnderlayOffsetX", Offset);
            material.SetFloat("_UnderlayOffsetY", -Offset);
            material.SetFloat("_UnderlayDilate", Dilate);
            material.SetFloat("_UnderlaySoftness", Softness);

            if (created)
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
                AssetDatabase.CreateAsset(material, path);
            }
            else EditorUtility.SetDirty(material);

            text.fontSharedMaterial = material;
        }
    }
}
#endif
