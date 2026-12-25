// Handcuffs feature: adds the component, aim trigger, cuff visuals and HUD text to a player prefab being built.
// Call after the player's layers are set: the aim trigger must stay on a layer the interact ray hits.
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Handcuffs.Editor
{
    public static class HandcuffsBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Handcuffs/Generated";
        private const string FontPath = "Assets/FriendSloppy/Art/Fonts/Rolade-Bold SDF.asset";

        public static PlayerHandcuffs AddToPlayer(GameObject root, Transform leftHand, Transform rightHand)
        {
            var player = root.AddComponent<PlayerHandcuffs>();
            var capsule = root.GetComponent<CapsuleCollider>();

            var aim = new GameObject("CuffAim"); // Default layer on purpose (the interact ray skips the Player layer)
            aim.transform.SetParent(root.transform, false);
            var trigger = aim.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.radius = capsule.radius;
            trigger.height = capsule.height;
            trigger.center = capsule.center;
            trigger.enabled = false;

            Material metal = Mat("CuffMetal", new Color(0.55f, 0.57f, 0.62f));
            var cuffs = new GameObject("Cuffs");
            cuffs.transform.SetParent(root.transform, false);
            Transform leftRing = Ring(cuffs.transform, "LeftRing", metal);
            Transform rightRing = Ring(cuffs.transform, "RightRing", metal);
            Transform rope = Box(cuffs.transform, "Rope", new Vector3(0.025f, 0.025f, 0.3f), metal);
            cuffs.SetActive(false);

            var canvas = new GameObject("CuffHud", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(root.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(canvas.transform, false);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font) text.font = font;
            text.fontSize = 36f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(1400f, 60f);
            text.rectTransform.anchoredPosition = new Vector2(0f, -300f);
            text.enabled = false;

            var serialized = new SerializedObject(player);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("settings", Settings());
            Set("aimTarget", trigger);
            Set("cuffs", cuffs);
            Set("leftHand", leftHand);
            Set("rightHand", rightHand);
            Set("leftRing", leftRing);
            Set("rightRing", rightRing);
            Set("rope", rope);
            Set("hudText", text);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        private static Transform Ring(Transform parent, string name, Material material)
        {
            var ring = new GameObject(name).transform;
            ring.SetParent(parent, false);
            // Four bars around the wrist end of a round hand.
            Box(ring, "Top", new Vector3(0.14f, 0.025f, 0.04f), material).localPosition = new Vector3(0f, 0.065f, -0.05f);
            Box(ring, "Bottom", new Vector3(0.14f, 0.025f, 0.04f), material).localPosition = new Vector3(0f, -0.065f, -0.05f);
            Box(ring, "Left", new Vector3(0.025f, 0.14f, 0.04f), material).localPosition = new Vector3(-0.065f, 0f, -0.05f);
            Box(ring, "Right", new Vector3(0.025f, 0.14f, 0.04f), material).localPosition = new Vector3(0.065f, 0f, -0.05f);
            return ring;
        }

        private static Transform Box(Transform parent, string name, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box.transform;
        }

        private static HandcuffsSettings Settings()
        {
            EnsureFolder();
            string path = Folder + "/HandcuffsSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<HandcuffsSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<HandcuffsSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static Material Mat(string name, Color color)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }
    }
}
