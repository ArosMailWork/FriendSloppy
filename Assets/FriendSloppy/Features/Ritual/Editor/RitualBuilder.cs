// Ritual feature: builds the ritual prefabs and materials (primitives, flat colours) and places them in the open scene.
// Extend: add an AddX method that builds its object through Place (which also registers the prefab for spawning).
using System;
using System.Collections.Generic;
using System.IO;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.Ritual.Editor
{
    public static class RitualBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Ritual/Generated";
        private const string FontPath = "Assets/FriendSloppy/Art/Fonts/Rolade-Bold SDF.asset";
        private const int Segments = 32;              // pieces of one drawn ring
        private const float ManaRadius = 1.5f;        // main circle (m), same as ManaCircle.radius
        private const float SideRadius = 0.8f;        // side circle drawing (m)

        // Prefabs already rebuilt since the last script reload: placing several objects builds each prefab once.
        private static readonly HashSet<string> Built = new HashSet<string>();

        public static GameObject AddManaCircle(Vector3 position, Transform parent = null, NetworkManager network = null) =>
            Place("ManaCircle", position, parent, network, () =>
            {
                var root = Networked("ManaCircle");
                Assign(root.AddComponent<ManaCircle>(), "settings", Settings());
                Shape(root.transform, "Floor", PrimitiveType.Cylinder, Vector3.up * 0.004f,
                    new Vector3(ManaRadius * 2f, 0.002f, ManaRadius * 2f), Mat("ManaFloor", new Color(0.12f, 0.07f, 0.2f)));
                Material glow = Mat("ManaLine", new Color(0.65f, 0.35f, 1f), true);
                Ring(root.transform, ManaRadius, 0.012f, 0.08f, glow);
                Ring(root.transform, ManaRadius * 0.7f, 0.012f, 0.04f, glow);
                Star(root.transform, ManaRadius * 0.7f, 0.012f, 0.04f, glow);

                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true; // aimable, never in the way of props
                box.center = Vector3.up * 0.1f;
                box.size = new Vector3(ManaRadius * 2f, 0.2f, ManaRadius * 2f);
                var finish = root.AddComponent<ManaCircleFinish>();
                Assign(finish, "settings", Settings());
                var serialized = new SerializedObject(finish);
                serialized.FindProperty("interactableName").stringValue = "Mana circle";
                serialized.FindProperty("tooltipMessage").stringValue = "[E] Hold to finish";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return root;
            });

        public static GameObject AddSideCircle(Vector3 position, Transform parent = null, NetworkManager network = null) =>
            Place("SideCircle", position, parent, network, () =>
            {
                var root = Networked("SideCircle");
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true; // aimable, never in the way
                box.center = Vector3.up * 0.1f;
                box.size = new Vector3(SideRadius * 2f, 0.2f, SideRadius * 2f);

                var mark = Group(root.transform, "Mark");
                // Glowing dashed amber ring: seen from across a dark room, not mistaken for the solid white drawing.
                List<Transform> dashes = Ring(mark, SideRadius, 0.006f, 0.07f, Mat("SideMark", new Color(0.95f, 0.45f, 0.08f), true));
                for (int i = 1; i < dashes.Count; i += 2) Object.DestroyImmediate(dashes[i].gameObject);

                var drawing = Group(root.transform, "Drawing");
                Material chalk = Mat("ChalkLine", new Color(0.95f, 0.95f, 0.9f), true);
                var strokes = new List<Object>();
                foreach (Transform piece in Ring(drawing, SideRadius, 0.012f, 0.05f, chalk)) strokes.Add(piece.gameObject);
                foreach (Transform piece in Star(drawing, SideRadius, 0.012f, 0.03f, chalk)) strokes.Add(piece.gameObject);

                var candle = Group(root.transform, "CandleSlot");
                CandleLook(candle, Vector3.up * 0.12f);
                Shape(candle, "Flame", PrimitiveType.Sphere, Vector3.up * 0.28f, new Vector3(0.05f, 0.09f, 0.05f),
                    Mat("CandleFlame", new Color(1f, 0.65f, 0.15f), true));
                var light = Group(candle, "Light").gameObject.AddComponent<Light>();
                light.transform.localPosition = Vector3.up * 0.35f;
                light.color = new Color(1f, 0.65f, 0.3f);
                light.range = 2f;
                light.intensity = 1f;
                candle.gameObject.SetActive(false);

                var circle = root.AddComponent<SideCircle>();
                Assign(circle, "settings", Settings());
                Assign(circle, "mark", mark.gameObject);
                Assign(circle, "candleTemplate", candle.gameObject);
                var serialized = new SerializedObject(circle);
                SerializedProperty list = serialized.FindProperty("strokes");
                list.arraySize = strokes.Count;
                for (int i = 0; i < strokes.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = strokes[i];
                serialized.FindProperty("interactableName").stringValue = "Side circle";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return root;
            });

        /// <summary>Chalk at the scene root (items must not be parented, late joiners would not find them).</summary>
        public static GameObject AddChalk(Vector3 position, NetworkManager network = null) =>
            Place("Chalk", position, null, network, () =>
            {
                var root = ItemRoot<Chalk>("Chalk", 0.2f, new Vector3(0.07f, 0.07f, 0.18f), out Transform model);
                Shape(model, "Stick", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.06f, 0.09f, 0.06f),
                    Mat("Chalk", new Color(0.95f, 0.95f, 0.9f))).localRotation = Quaternion.Euler(90f, 0f, 0f);
                return root;
            });

        /// <summary>Candle at the scene root.</summary>
        public static GameObject AddCandle(Vector3 position, NetworkManager network = null) =>
            Place("Candle", position, null, network, () =>
            {
                var root = ItemRoot<Candle>("Candle", 0.3f, new Vector3(0.1f, 0.27f, 0.1f), out Transform model);
                CandleLook(model, Vector3.zero);
                return root;
            });

        public static GameObject AddManager(Transform parent = null, NetworkManager network = null) =>
            Place("RitualManager", Vector3.zero, parent, network, () =>
            {
                var root = Networked("RitualManager");
                Assign(root.AddComponent<RitualManager>(), "settings", Settings());
                return root;
            });

        /// <summary>HUD on the given screen canvas; without one a canvas is created.</summary>
        public static RitualHud AddHud(GameObject canvas = null)
        {
            if (!canvas)
            {
                canvas = new GameObject("RitualCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            var panel = new GameObject("RitualPanel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(360f, 150f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            var back = panel.GetComponent<Image>();
            back.color = new Color(0.07f, 0.08f, 0.11f, 0.65f);
            back.raycastTarget = false;

            var hud = canvas.AddComponent<RitualHud>(); // on the canvas: the panel is toggled, the listener stays active
            Assign(hud, "panel", panel);
            Assign(hud, "timerText", Text(rect, "Timer", 56f, new Vector2(0f, 34f), new Vector2(340f, 64f)));
            Assign(hud, "manaText", Text(rect, "Mana", 28f, new Vector2(0f, -18f), new Vector2(340f, 34f)));
            Assign(hud, "sidesText", Text(rect, "Sides", 28f, new Vector2(0f, -52f), new Vector2(340f, 34f)));
            TMP_Text ready = Text(canvas.transform, "RitualReady", 30f, new Vector2(0f, -224f), new Vector2(1200f, 80f));
            ready.rectTransform.anchorMin = ready.rectTransform.anchorMax = new Vector2(0.5f, 1f); // below the panel
            Assign(hud, "readyText", ready);
            Assign(hud, "resultText", Text(canvas.transform, "RitualResult", 96f, Vector2.zero, new Vector2(1400f, 320f)));

            var propHud = canvas.AddComponent<ManaPropHud>();
            Assign(propHud, "settings", Settings());
            Assign(propHud, "text", Text(canvas.transform, "ManaProp", 26f, new Vector2(0f, -170f), new Vector2(900f, 36f)));
            return hud;
        }

        // ---- shared helpers ----

        private static GameObject Place(string name, Vector3 position, Transform parent, NetworkManager network, Func<GameObject> make)
        {
            string path = Folder + "/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab || !Built.Contains(path))
            {
                EnsureFolder();
                GameObject temp = make();
                prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
                Object.DestroyImmediate(temp);
                Built.Add(path);
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (parent) instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            Register(prefab, network);
            return instance;
        }

        private static void Register(GameObject prefab, NetworkManager network)
        {
            if (!network) network = Object.FindAnyObjectByType<NetworkManager>(FindObjectsInactive.Include);
            if (!network)
            {
                Debug.LogWarning($"[Ritual] No NetworkManager in the scene: add '{prefab.name}' to its spawnable prefabs.");
                return;
            }

            if (network.spawnPrefabs.Contains(prefab)) return;
            network.spawnPrefabs.Add(prefab);
            EditorUtility.SetDirty(network);
        }

        private static GameObject Networked(string name)
        {
            var root = new GameObject(name);
            root.AddComponent<NetworkIdentity>();
            return root;
        }

        private static GameObject ItemRoot<T>(string name, float mass, Vector3 size, out Transform model) where T : RitualItem
        {
            var root = Networked(name);
            root.AddComponent<Rigidbody>().mass = mass;
            root.AddComponent<BoxCollider>().size = size;
            model = Group(root.transform, "Model");
            var sync = root.AddComponent<NetworkRigidbodyUnreliable>(); // Item switches it off while in the hand
            sync.target = root.transform;
            sync.syncDirection = SyncDirection.ServerToClient; // the server simulates items

            var item = root.AddComponent<T>();
            item.modelTransform = model;
            var serialized = new SerializedObject(item);
            serialized.FindProperty("interactableName").stringValue = name;
            serialized.FindProperty("tooltipMessage").stringValue = "[E] Pick Up";
            serialized.FindProperty("settings").objectReferenceValue = Settings();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static void CandleLook(Transform parent, Vector3 centre)
        {
            Shape(parent, "Wax", PrimitiveType.Cylinder, centre, new Vector3(0.09f, 0.12f, 0.09f), Mat("Wax", new Color(0.92f, 0.85f, 0.65f)));
            Shape(parent, "Wick", PrimitiveType.Cube, centre + Vector3.up * 0.13f, new Vector3(0.012f, 0.03f, 0.012f),
                Mat("Wick", new Color(0.15f, 0.12f, 0.1f)));
        }

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // Collider-free primitive.
        private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        private static List<Transform> Ring(Transform parent, float radius, float lift, float width, Material material)
        {
            var pieces = new List<Transform>();
            for (int i = 0; i < Segments; i++)
                pieces.Add(Line(parent, Point(radius, i, Segments), Point(radius, i + 1, Segments), lift, width, material));
            return pieces;
        }

        private static List<Transform> Star(Transform parent, float radius, float lift, float width, Material material)
        {
            var pieces = new List<Transform>();
            for (int i = 0; i < 5; i++)
                pieces.Add(Line(parent, Point(radius, i * 2, 5), Point(radius, i * 2 + 2, 5), lift, width, material));
            return pieces;
        }

        private static Vector3 Point(float radius, int index, int count)
        {
            float angle = index * Mathf.PI * 2f / count;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
        }

        private static Transform Line(Transform parent, Vector3 from, Vector3 to, float lift, float width, Material material)
        {
            Vector3 d = to - from;
            Transform line = Shape(parent, "Line", PrimitiveType.Cube, (from + to) * 0.5f + Vector3.up * lift,
                new Vector3(width, 0.004f, d.magnitude), material);
            line.localRotation = Quaternion.LookRotation(d);
            return line;
        }

        private static TMP_Text Text(Transform parent, string name, float size, Vector2 position, Vector2 area)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font) text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = area;
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Player prefab being built: the player can be a living sacrifice.</summary>
        public static void AddToPlayer(GameObject root) => Set(root.AddComponent<SacrificablePlayer>(), "settings", Settings());

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RitualSettings Settings()
        {
            EnsureFolder();
            string path = Folder + "/RitualSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<RitualSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<RitualSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static Material Mat(string name, Color color, bool glow = false)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            // Same toon look as the other builders; glowing lines need URP Lit for emission.
            Shader shader = (glow ? null : Shader.Find("Roystan/ToonURP")) ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.color = color;
            if (glow)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color);
            }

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
