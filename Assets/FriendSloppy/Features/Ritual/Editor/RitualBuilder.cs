// Ritual feature: builds the ritual prefabs and materials (primitives, flat colours) and places them in the open scene.
// Extend: add an AddX method that builds its object through Place (which also registers the prefab for spawning).
using System;
using System.Collections.Generic;
using System.IO;
using FriendSloppy.UI.Settings;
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
                UiKit.ScaleCanvas(canvas); // same scaling as the DAY text above the mana block
            }

            RitualSettings look = Settings();
            var panel = UiKit.NewRect("RitualPanel", canvas.transform); // everything shown only while a round runs
            UiKit.Stretch(panel);
            var hud = canvas.AddComponent<RitualHud>(); // on the canvas: the panel is toggled, the listener stays active
            Assign(hud, "panel", panel.gameObject);

            // Top centre: caption + countdown, readable without a panel.
            var top = new Vector2(0.5f, 1f);
            TMP_Text caption = Anchored(Text(panel, "Caption", 22f, Vector2.zero, new Vector2(600f, 28f)), top, new Vector2(0f, -24f));
            caption.text = "RITUAL ENDS IN";
            caption.color = look.captionColor;
            HudText.AddShadow(caption);
            TMP_Text timer = Anchored(Text(panel, "Timer", 60f, Vector2.zero, new Vector2(600f, 68f)), top, new Vector2(0f, -52f));
            HudText.AddShadow(timer);
            Assign(hud, "timerText", timer);

            // Top right, under the DAY text (TeamStatus): mana, then the checklist.
            TMP_Text mana = Anchored(Text(panel, "Mana", 76f, Vector2.zero, new Vector2(440f, 84f)), Vector2.one, new Vector2(-32f, -68f));
            mana.alignment = TextAlignmentOptions.Right;
            mana.textWrappingMode = TextWrappingModes.NoWrap;
            HudText.AddShadow(mana);
            Assign(hud, "manaText", mana);
            Checklist(panel, hud, look);

            // Below the countdown, narrow enough to stay clear of the checklist.
            TMP_Text ready = Anchored(Text(canvas.transform, "RitualReady", 30f, Vector2.zero, new Vector2(900f, 80f)), top,
                new Vector2(0f, -132f));
            Assign(hud, "readyText", ready);
            Assign(hud, "resultText", Text(canvas.transform, "RitualResult", 96f, Vector2.zero, new Vector2(1400f, 320f)));

            var propHud = canvas.AddComponent<ManaPropHud>();
            Assign(propHud, "settings", Settings());
            Assign(propHud, "text", Text(canvas.transform, "ManaProp", 26f, new Vector2(0f, -170f), new Vector2(900f, 36f)));
            return hud;
        }

        // Outlined box with one template row; RitualHud copies it per step and slides the box open.
        private static void Checklist(Transform panel, RitualHud hud, RitualSettings look)
        {
            const float width = 440f, rowHeight = 40f, padding = 10f;

            RectTransform box = UiKit.NewRect("Checklist", panel);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one;
            box.sizeDelta = new Vector2(width, 0f);
            box.anchoredPosition = new Vector2(-32f, -158f);
            box.gameObject.AddComponent<RoundedBox>().Set(look.outlineColor, look.boxColor, 14f, 2f);
            box.gameObject.AddComponent<RectMask2D>(); // hides the rows the box has not reached yet

            RectTransform row = UiKit.NewRect("Row", box);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(width - 2f * padding, rowHeight);
            row.anchoredPosition = new Vector2(0f, -padding);

            RectTransform highlight = UiKit.NewRect("Highlight", row);
            UiKit.Place(highlight, Vector2.zero, Vector2.one, new Vector2(0f, 2f), new Vector2(0f, -2f));
            var bar = highlight.gameObject.AddComponent<RoundedBox>();
            bar.Set(Color.clear, look.highlightColor, 8f, 0f);

            var left = new Vector2(0f, 0.5f);
            RectTransform tickBox = UiKit.NewRect("TickBox", row);
            tickBox.anchorMin = tickBox.anchorMax = tickBox.pivot = left;
            tickBox.sizeDelta = new Vector2(24f, 24f);
            tickBox.anchoredPosition = new Vector2(8f, 0f);
            var frame = tickBox.gameObject.AddComponent<RoundedBox>();
            frame.Set(look.outlineColor, Color.clear, 5f, 2f);

            RectTransform tick = UiKit.NewRect("Tick", tickBox); // two bars: the font may lack a check mark
            UiKit.Stretch(tick);
            TickBar(tick, new Vector2(-5f, -2f), 10f, -45f, look.successColor);
            TickBar(tick, new Vector2(3f, 1f), 17f, 50f, look.successColor);

            TMP_Text label = Text(row, "Label", 22f, Vector2.zero, Vector2.zero);
            UiKit.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(42f, 0f), new Vector2(-92f, 0f));
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 22f;

            TMP_Text progress = Text(row, "Progress", 22f, Vector2.zero, Vector2.zero);
            UiKit.Place(progress.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-92f, 0f), new Vector2(-8f, 0f));
            progress.alignment = TextAlignmentOptions.Right;
            progress.textWrappingMode = TextWrappingModes.NoWrap;

            var view = row.gameObject.AddComponent<RitualChecklistRow>();
            Assign(view, "highlight", bar);
            Assign(view, "frame", frame);
            Assign(view, "tick", tick.gameObject);
            Assign(view, "label", label);
            Assign(view, "progress", progress);
            row.gameObject.SetActive(false);

            Assign(hud, "checklist", box);
            Assign(hud, "rowTemplate", view);
        }

        private static void TickBar(Transform parent, Vector2 position, float length, float angle, Color color)
        {
            Image bar = UiKit.Box(parent, "Bar", color);
            bar.raycastTarget = false;
            UiKit.Center(bar.rectTransform, new Vector2(length, 4f));
            bar.rectTransform.anchoredPosition = position;
            bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Pins a text to a screen anchor, with the pivot on the same point.
        private static TMP_Text Anchored(TMP_Text text, Vector2 anchor, Vector2 position)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            return text;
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
        public static void AddToPlayer(GameObject root) => Assign(root.AddComponent<SacrificablePlayer>(), "settings", Settings());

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
