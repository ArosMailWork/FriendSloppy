// Npc feature: builds the NPC prefabs, materials and settings (primitives only) and places them in the open scene.
// New NPC kind = one more AddX calling Place with its look. Call after the NetworkManager exists (spawn prefabs).
using System;
using System.Collections.Generic;
using System.IO;
using FriendSloppy.Features.Grab;
using FriendSloppy.Player;
using Mirror;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.Npc.Editor
{
    public static class NpcBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Npc/Generated";
        private const string Layer = "Player"; // player probes skip it, the grab ray hits it
        private const float BodyStrength = 8f; // one player can carry a staggered NPC, like a staggered player

        private static readonly HashSet<string> Built = new HashSet<string>(); // prefabs rebuilt since the last script reload

        public static GameObject AddWanderer(Vector3 position, NetworkManager network = null) =>
            Place("Wanderer", position, network, () =>
            {
                GameObject root = Body<WandererNpc>("Wanderer", 0.35f, 1.7f, 70f, out Transform visual);
                Material skin = Mat("WandererBody", Color.white);
                Material dark = Mat("NpcDark", new Color(0.12f, 0.11f, 0.13f));
                var tinted = new List<Object>
                {
                    Capsule(visual, 0.35f, 1.7f, skin),
                    Shape(visual, "LeftHand", PrimitiveType.Sphere, new Vector3(-0.48f, 0.3f, 0.1f), Vector3.one * 0.17f, skin),
                    Shape(visual, "RightHand", PrimitiveType.Sphere, new Vector3(0.48f, 0.3f, 0.1f), Vector3.one * 0.17f, skin)
                };
                // Eyes show which way it faces.
                Shape(visual, "LeftEye", PrimitiveType.Sphere, new Vector3(-0.1f, 0.95f, 0.31f), Vector3.one * 0.09f, dark);
                Shape(visual, "RightEye", PrimitiveType.Sphere, new Vector3(0.1f, 0.95f, 0.31f), Vector3.one * 0.09f, dark);
                Assign(root.GetComponent<WandererNpc>(), "tinted", tinted);
                return root;
            });

        public static GameObject AddHunter(Vector3 position, NetworkManager network = null) =>
            Place("HereticHunter", position, network, () =>
            {
                const float radius = 0.45f, height = 2.05f;
                GameObject root = Body<HunterNpc>("HereticHunter", radius, height, 95f, out Transform visual);
                Material coat = Mat("HunterCoat", new Color(0.09f, 0.08f, 0.11f));
                Material plate = Mat("HunterPlate", new Color(0.27f, 0.29f, 0.33f));
                Material trim = Mat("HunterTrim", new Color(0.75f, 0.6f, 0.25f));
                Material glow = Mat("HunterVisor", Color.white, true);

                // Shorter than the collider capsule: the coat ends at the neck, so the helm and visor stay visible.
                Shape(visual, "Body", PrimitiveType.Capsule, new Vector3(0f, 0.35f, 0f), new Vector3(2f * radius, 0.8f, 2f * radius), coat);
                Shape(visual, "Skirt", PrimitiveType.Cylinder, new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.3f, 1f), coat);
                Shape(visual, "Chest", PrimitiveType.Cube, new Vector3(0f, 0.6f, 0.36f), new Vector3(0.55f, 0.5f, 0.18f), plate);
                Shape(visual, "Back", PrimitiveType.Cube, new Vector3(0f, 0.6f, -0.36f), new Vector3(0.55f, 0.5f, 0.18f), plate);
                Shape(visual, "Belt", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.93f, 0.04f, 0.93f), trim);
                foreach (float side in new[] { -1f, 1f })
                {
                    Shape(visual, "Pauldron", PrimitiveType.Sphere, new Vector3(side * 0.42f, 0.88f, 0f), new Vector3(0.36f, 0.28f, 0.4f), plate);
                    Shape(visual, "Hand", PrimitiveType.Sphere, new Vector3(side * 0.6f, 0.35f, 0.1f), Vector3.one * 0.23f, plate);
                }

                // Great helm: a flat-topped drum over the head, a glowing visor slit and a small cross.
                Shape(visual, "Helm", PrimitiveType.Cylinder, new Vector3(0f, 1.33f, 0f), new Vector3(0.62f, 0.27f, 0.62f), plate);
                Shape(visual, "HelmRim", PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), new Vector3(0.66f, 0.025f, 0.66f), trim);
                var visor = new List<Object>
                {
                    Shape(visual, "Visor", PrimitiveType.Cube, new Vector3(0f, 1.4f, 0.3f), new Vector3(0.36f, 0.06f, 0.05f), glow)
                };
                Shape(visual, "CrossUp", PrimitiveType.Cube, new Vector3(0f, 1.23f, 0.31f), new Vector3(0.05f, 0.2f, 0.04f), trim);
                Shape(visual, "CrossSide", PrimitiveType.Cube, new Vector3(0f, 1.27f, 0.31f), new Vector3(0.15f, 0.05f, 0.04f), trim);
                Assign(root.GetComponent<HunterNpc>(), "visor", visor);
                return root;
            });

        /// <summary>The object that builds the NavMesh from these static scenery roots. One per map.</summary>
        public static NpcNavMesh AddNavMesh(params GameObject[] roots)
        {
            var navMesh = new GameObject("NpcNavMesh").AddComponent<NpcNavMesh>();
            Assign(navMesh, "settings", Settings());
            Assign(navMesh, "roots", new List<Object>(roots));
            return navMesh;
        }

        /// <summary>A place on the floor the hunter patrols to.</summary>
        public static GameObject AddPatrolPoint(Vector3 position)
        {
            var point = new GameObject("NpcPatrolPoint");
            point.AddComponent<NpcPatrolPoint>();
            point.transform.position = position;
            return point;
        }

        // ---- shared ----

        // position = a point on the floor.
        private static GameObject Place(string name, Vector3 position, NetworkManager network, Func<GameObject> make)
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
            instance.transform.position = position + Vector3.up * prefab.GetComponent<CapsuleCollider>().radius;

            if (!network) network = Object.FindAnyObjectByType<NetworkManager>(FindObjectsInactive.Include);
            if (!network) Debug.LogWarning($"[Npc] No NetworkManager in the scene: add '{name}' to its spawnable prefabs.");
            else if (!network.spawnPrefabs.Contains(prefab))
            {
                network.spawnPrefabs.Add(prefab);
                EditorUtility.SetDirty(network);
            }

            return instance;
        }

        // Pivot = lower sphere centre, like the player, so a tumbling body turns upright above the floor.
        private static GameObject Body<T>(string name, float radius, float height, float mass, out Transform visual) where T : NpcBody
        {
            var root = new GameObject(name);
            root.AddComponent<NetworkIdentity>();
            var body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = height;
            capsule.center = new Vector3(0f, height * 0.5f - radius, 0f);

            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false; // the server enables it once the NavMesh exists
            agent.radius = Settings().navRadius;
            agent.height = height;
            agent.baseOffset = radius;

            var npc = root.AddComponent<T>();
            Assign(npc, "settings", Settings());
            var sync = root.AddComponent<NetworkTransformUnreliable>();
            sync.target = root.transform;
            sync.syncDirection = SyncDirection.ServerToClient;
            root.AddComponent<StaggerImpactDetector>();
            var grab = new SerializedObject(root.AddComponent<Grabbable>());
            grab.FindProperty("manageBodyMode").boolValue = false; // NpcBody owns it
            grab.FindProperty("strengthMultiplier").floatValue = BodyStrength;
            grab.ApplyModifiedPropertiesWithoutUndo();

            visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            int layer = LayerMask.NameToLayer(Layer);
            if (layer >= 0) root.layer = layer; // only the collider matters
            return root;
        }

        private static Renderer Capsule(Transform parent, float radius, float height, Material material) =>
            Shape(parent, "Body", PrimitiveType.Capsule, new Vector3(0f, height * 0.5f - radius, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), material); // primitive capsule is 1 wide, 2 tall

        private static Renderer Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(Object target, string field, List<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty list = serialized.FindProperty(field);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NpcSettings Settings()
        {
            EnsureFolder();
            string path = Folder + "/NpcSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<NpcSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<NpcSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static Material Mat(string name, Color color, bool glow = false)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            // Glowing parts need URP Lit for emission, the rest is toon like everything else.
            Shader shader = (glow ? null : Shader.Find("Roystan/ToonURP")) ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.color = color;
            if (material.HasProperty("_AmbientColor")) material.SetColor("_AmbientColor", new Color(0.4f, 0.4f, 0.4f, 1f));
            if (glow) material.EnableKeyword("_EMISSION");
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
