// Ghost feature: adds PlayerGhost (figure, death puff, HUD) to a player prefab being built, and builds the revival altar in the
// open scene. Call AddToPlayer LAST: the ghost state must apply after every other player component started.
using FriendSloppy.Features.Interact;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace FriendSloppy.Features.Ghost.Editor
{
    public static class GhostBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Ghost";
        private const string FontPath = "Assets/FriendSloppy/Art/Fonts/Rolade-Bold SDF.asset";

        /// <param name="bodyRoots">Children of the player that a ghost does not show (body, outfit, hands).</param>
        public static PlayerGhost AddToPlayer(GameObject root, params GameObject[] bodyRoots)
        {
            var ghost = root.AddComponent<PlayerGhost>();
            Material sheet = Ghostly("GhostSheet");
            Material eyes = Mat("GhostEyes", new Color(0.05f, 0.05f, 0.08f), "Universal Render Pipeline/Unlit");

            var figure = new GameObject("GhostFigure").transform;
            figure.SetParent(root.transform, false);
            var tinted = new[]
            {
                Part(figure, "Body", PrimitiveType.Capsule, new Vector3(0f, -0.08f, 0f), new Vector3(0.3f, 0.22f, 0.3f), sheet),
                Part(figure, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0f), Vector3.one * 0.32f, sheet),
                Part(figure, "HandL", PrimitiveType.Sphere, new Vector3(-0.22f, -0.05f, 0.08f), Vector3.one * 0.1f, sheet),
                Part(figure, "HandR", PrimitiveType.Sphere, new Vector3(0.22f, -0.05f, 0.08f), Vector3.one * 0.1f, sheet),
            };
            foreach (float x in new[] { -0.06f, 0.06f })
                Part(figure, "Eye", PrimitiveType.Sphere, new Vector3(x, 0.2f, 0.145f), Vector3.one * 0.055f, eyes);
            figure.gameObject.SetActive(false);

            var serialized = new SerializedObject(ghost);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            void SetArray(string field, Object[] values)
            {
                SerializedProperty array = serialized.FindProperty(field);
                array.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            Set("settings", Settings());
            SetArray("bodyRoots", bodyRoots);
            Set("figure", figure);
            SetArray("tintedFigure", tinted);
            Set("puff", Puff(root.transform, sheet));
            Set("hudText", Hud(root.transform));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return ghost;
        }

        /// <summary>Stone altar with a glowing circle; position is on the floor. Saved with the open scene.</summary>
        public static GameObject AddRevivalAltar(Vector3 position, Quaternion rotation, TMP_FontAsset font = null)
        {
            var root = new GameObject("Revival Altar");
            root.transform.SetPositionAndRotation(position, rotation);
            root.AddComponent<NetworkIdentity>();
            Transform t = root.transform;

            Material stone = Mat("AltarStone", new Color(0.45f, 0.45f, 0.5f));
            Material light = Mat("AltarGlow", new Color(0.35f, 0.95f, 1f), "Universal Render Pipeline/Unlit");

            Renderer glow = Part(t, "Glow", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(2.4f, 0.01f, 2.4f), light);
            Part(t, "GlowCentre", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(2.1f, 0.01f, 2.1f), stone);
            Part(t, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(1.2f, 0.1f, 1.2f), stone);
            Part(t, "Pillar", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.6f, 0.45f), stone);
            Part(t, "Top", PrimitiveType.Cube, new Vector3(0f, 0.87f, 0f), new Vector3(1f, 0.14f, 0.7f), stone);

            // On the root: PlayerInteract looks for the interactable on the object it hits.
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.47f, 0f);
            box.size = new Vector3(1f, 0.94f, 0.8f);

            var text = new GameObject("Sign").AddComponent<TextMeshPro>();
            text.transform.SetParent(t, false);
            text.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            if (font) text.font = font;
            text.rectTransform.sizeDelta = new Vector2(3.5f, 0.9f);
            text.fontSize = 2f;
            text.alignment = TextAlignmentOptions.Center;

            var altar = root.AddComponent<RevivalAltar>();
            var serialized = new SerializedObject(altar);
            serialized.FindProperty("settings").objectReferenceValue = Settings();
            serialized.FindProperty("sign").objectReferenceValue = text;
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static Renderer Part(Transform parent, string name, PrimitiveType type, Vector3 local, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (material.renderQueue >= (int)RenderQueue.Transparent) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // A short burst of small shrinking balls; emitted from code only.
        private static ParticleSystem Puff(Transform parent, Material material)
        {
            var go = new GameObject("DeathPuff");
            go.transform.SetParent(parent, false);
            var puff = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = puff.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.8f;
            main.startSpeed = 1.8f;
            main.startSize = 0.22f;
            main.gravityModifier = -0.15f;
            ParticleSystem.EmissionModule emission = puff.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = puff.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            ParticleSystem.SizeOverLifetimeModule size = puff.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = ball.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(ball);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return puff;
        }

        private static TMP_Text Hud(Transform parent)
        {
            var canvas = new GameObject("GhostHud", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(canvas.transform, false);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font) text.font = font;
            text.fontSize = 40f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f); // bottom: the ritual panel owns the top
            text.rectTransform.sizeDelta = new Vector2(1200f, 120f);
            text.rectTransform.anchoredPosition = new Vector2(0f, 260f);
            text.enabled = false;
            return text;
        }

        private static GhostSettings Settings()
        {
            string path = Folder + "/Generated/GhostSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<GhostSettings>(path);
            if (settings) return settings;

            EnsureFolder();
            settings = ScriptableObject.CreateInstance<GhostSettings>();
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        private static Material Mat(string name, Color color, string shader = "Roystan/ToonURP")
        {
            string path = $"{Folder}/Generated/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                EnsureFolder();
                material = new Material(Shader.Find(shader) ?? Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // URP Unlit switched to alpha blending (the same values its inspector writes).
        private static Material Ghostly(string name)
        {
            Material material = Mat(name, new Color(1f, 1f, 1f, 0.45f), "Universal Render Pipeline/Unlit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder + "/Generated")) AssetDatabase.CreateFolder(Folder, "Generated");
        }
    }
}
