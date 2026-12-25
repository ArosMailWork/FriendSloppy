// MagicStones feature: builds the stone prefabs and materials (primitives, toon shader), the StoneCatalog, the stone stand and
// the scanner gates of the open scene. Extend: add a look + an AddX method and list the prefab in BuildCatalog.
using FriendSloppy.Features.HandItems;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.MagicStones.Editor
{
    public static class MagicStonesBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/MagicStones/Generated";
        private const float StoneMass = 0.5f;
        private const float Post = 0.08f;     // thickness of the gate frame (m)
        private const float LineHeight = 1f;  // scan line above the floor (m)
        private const float Glow = 1.5f;      // emission strength of crystals and scan line

        // Prefabs already rebuilt since the last script reload.
        private static readonly HashSet<string> Built = new HashSet<string>();

        /// <summary>Cyan diamond with two small shards. At the scene root (items must not be parented).</summary>
        public static GameObject AddSwapStone(Vector3 position, NetworkManager network = null) =>
            Place(SwapPrefab(), position, network);

        /// <summary>Round magenta eye on a dark ring. At the scene root.</summary>
        public static GameObject AddHypnosisStone(Vector3 position, NetworkManager network = null) =>
            Place(HypnosisPrefab(), position, network);

        /// <summary>The prefabs the server can spawn at runtime (starting gift, stand, scene change). Every build that should
        /// have them calls this once.</summary>
        public static StoneCatalog BuildCatalog(params Item[] extra)
        {
            var items = new List<Item>
            {
                SwapPrefab().GetComponent<MagicStone>(),
                HypnosisPrefab().GetComponent<MagicStone>()
            };

            const string folder = Folder + "/Resources";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Folder, "Resources");
            string path = folder + "/" + nameof(StoneCatalog) + ".asset";
            var catalog = AssetDatabase.LoadAssetAtPath<StoneCatalog>(path);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<StoneCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            // Other modules' travelling items stay, whatever order the builders run in.
            if (catalog.items != null) items.AddRange(catalog.items.Where(item => item && !(item is MagicStone)));
            items.AddRange(extra);
            catalog.items = items.Distinct().ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>A small counter on the floor point `position` with one display per stone, facing its local +Z. Needs a
        /// TeamShop in the scene. Scene ids are assigned by the caller.</summary>
        public static GameObject AddStoneStand(Vector3 position, Quaternion rotation, Material wood, TMP_FontAsset font,
            params (Item prefab, string name, System.Action<Transform> look)[] extra)
        {
            StoneCatalog catalog = BuildCatalog();
            var root = new GameObject("StoneStand"); // no NetworkIdentity: the displays have their own
            root.transform.SetPositionAndRotation(position, rotation);
            Shape(root.transform, "Counter", PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f + 0.45f * extra.Length, 0.8f, 0.45f), wood, Vector3.zero)
                .gameObject.AddComponent<BoxCollider>();

            var goods = new List<(Item prefab, string name, System.Action<Transform> look)>
            {
                (catalog.items[0], "Swap stone", SwapLook),
                (catalog.items[1], "Hypnosis stone", HypnosisLook)
            };
            goods.AddRange(extra);
            for (int i = 0; i < goods.Count; i++)
                Display(root.transform, (i - (goods.Count - 1) * 0.5f) * 0.5f, goods[i].prefab, goods[i].name, goods[i].look, wood, font);
            return root;
        }

        private static void Display(Transform stand, float x, Item stone, string name, System.Action<Transform> look,
            Material wood, TMP_FontAsset font)
        {
            var go = new GameObject(name + " display");
            go.transform.SetParent(stand, false);
            go.transform.localPosition = new Vector3(x, 0.8f, 0f);
            go.AddComponent<NetworkIdentity>();
            var box = go.AddComponent<BoxCollider>(); // pad and stone together, so either can be aimed at
            box.center = new Vector3(0f, 0.18f, 0f);
            box.size = new Vector3(0.36f, 0.36f, 0.36f);
            Shape(go.transform, "Pad", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.02f, 0.32f), wood, Vector3.zero);

            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            model.localPosition = new Vector3(0f, 0.2f, 0f);
            model.localScale = Vector3.one * 1.4f;
            look(model);

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(go.transform, false);
            if (font) label.font = font;
            label.fontSize = 0.8f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.rectTransform.sizeDelta = new Vector2(0.6f, 0.25f);
            label.rectTransform.anchoredPosition3D = new Vector3(0f, 0.55f, 0f);
            label.rectTransform.localRotation = Quaternion.Euler(0f, 180f, 0f); // readable from local +Z

            var serialized = new SerializedObject(go.AddComponent<StoneDisplay>());
            serialized.FindProperty("stone").objectReferenceValue = stone;
            serialized.FindProperty("stoneName").stringValue = name;
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.FindProperty("interactableName").stringValue = name;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SwapPrefab() => Prefab<SwapStone>("SwapStone", "Swap stone", SwapLook);

        private static GameObject HypnosisPrefab() => Prefab<HypnosisStone>("HypnosisStone", "Hypnosis stone", HypnosisLook);

        private static void SwapLook(Transform model)
        {
            Material crystal = Mat("SwapCrystal", new Color(0.15f, 0.85f, 1f), Glow);
            Shape(model, "Core", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.16f, 0.1f), crystal, new Vector3(0f, 45f, 0f));
            Shape(model, "ShardLeft", PrimitiveType.Cube, new Vector3(-0.07f, -0.04f, 0f), new Vector3(0.04f, 0.1f, 0.04f), crystal, new Vector3(0f, 45f, 25f));
            Shape(model, "ShardRight", PrimitiveType.Cube, new Vector3(0.07f, -0.04f, 0f), new Vector3(0.04f, 0.1f, 0.04f), crystal, new Vector3(0f, 45f, -25f));
        }

        private static void HypnosisLook(Transform model)
        {
            Shape(model, "Orb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, Mat("HypnosisCrystal", new Color(1f, 0.2f, 0.8f), Glow), Vector3.zero);
            Shape(model, "Ring", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.2f, 0.01f, 0.2f), Mat("HypnosisRing", new Color(0.2f, 0.05f, 0.25f)), new Vector3(20f, 0f, 0f));
        }

        /// <summary>A frame on the floor point `position`; its forward (rotation) is the side players are thrown to.
        /// A scene object, not a prefab: every gate has its own size. The parent must not have a NetworkIdentity.</summary>
        public static GameObject AddScannerGate(Vector3 position, Quaternion rotation, float width, float height, Transform parent = null)
        {
            var root = new GameObject("ScannerGate");
            if (parent) root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, rotation);
            root.AddComponent<NetworkIdentity>();

            Material frame = Mat("GateFrame", new Color(0.18f, 0.2f, 0.24f));
            Material idle = Mat("GateIdle", new Color(0.2f, 1f, 0.35f), Glow);
            float side = (width - Post) * 0.5f;
            Shape(root.transform, "PostLeft", PrimitiveType.Cube, new Vector3(-side, height * 0.5f, 0f), new Vector3(Post, height, 0.24f), frame, Vector3.zero);
            Shape(root.transform, "PostRight", PrimitiveType.Cube, new Vector3(side, height * 0.5f, 0f), new Vector3(Post, height, 0.24f), frame, Vector3.zero);
            Shape(root.transform, "Top", PrimitiveType.Cube, new Vector3(0f, height - Post * 0.5f, 0f), new Vector3(width, Post, 0.24f), frame, Vector3.zero);
            Transform line = Shape(root.transform, "ScanLine", PrimitiveType.Cube, Vector3.up * LineHeight,
                new Vector3(width - Post * 2f, 0.02f, 0.02f), idle, Vector3.zero);

            var serialized = new SerializedObject(root.AddComponent<ScannerGate>());
            serialized.FindProperty("settings").objectReferenceValue = Settings();
            serialized.FindProperty("width").floatValue = width;
            serialized.FindProperty("height").floatValue = height;
            serialized.FindProperty("scanLine").objectReferenceValue = line.GetComponent<Renderer>();
            serialized.FindProperty("idleMaterial").objectReferenceValue = idle;
            serialized.FindProperty("alarmMaterial").objectReferenceValue = Mat("GateAlarm", new Color(1f, 0.1f, 0.1f), Glow);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject Place(GameObject prefab, Vector3 position, NetworkManager network)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            Register(prefab, network);
            return instance;
        }

        private static GameObject Prefab<T>(string name, string displayName, System.Action<Transform> look) where T : MagicStone
        {
            string path = Folder + "/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab || !Built.Contains(path))
            {
                EnsureFolder();
                var root = new GameObject(name);
                root.AddComponent<NetworkIdentity>();
                root.AddComponent<Rigidbody>().mass = StoneMass;
                root.AddComponent<BoxCollider>().size = new Vector3(0.18f, 0.16f, 0.14f);
                var model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                look(model);

                var sync = root.AddComponent<NetworkRigidbodyUnreliable>(); // Item switches it off while in the hand
                sync.target = root.transform;
                sync.syncDirection = SyncDirection.ServerToClient; // the server simulates items

                var stone = root.AddComponent<T>();
                stone.modelTransform = model;
                stone.gripPoint = new Vector3(-0.03f, -0.1f, -0.1f); // rests up and in front of the hand
                var serialized = new SerializedObject(stone);
                serialized.FindProperty("interactableName").stringValue = displayName;
                serialized.FindProperty("tooltipMessage").stringValue = "[E] Pick Up";
                serialized.FindProperty("settings").objectReferenceValue = Settings();
                serialized.ApplyModifiedPropertiesWithoutUndo();

                prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                Built.Add(path);
            }

            return prefab;
        }

        private static void Register(GameObject prefab, NetworkManager network)
        {
            if (!network) network = Object.FindAnyObjectByType<NetworkManager>(FindObjectsInactive.Include);
            if (!network)
            {
                Debug.LogWarning($"[MagicStones] No NetworkManager in the scene: add '{prefab.name}' to its spawnable prefabs.");
                return;
            }

            if (network.spawnPrefabs.Contains(prefab)) return;
            network.spawnPrefabs.Add(prefab);
            EditorUtility.SetDirty(network);
        }

        // Collider-free primitive.
        private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        private static MagicSettings Settings()
        {
            EnsureFolder();
            string path = Folder + "/MagicSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<MagicSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<MagicSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static Material Mat(string name, Color color, float glow = 0f)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.color = color;
            material.SetFloat("_EmissionStrength", glow);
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
