// Rope feature: builds the rope item prefab, adds it to the travelling item catalog and the stand, and puts the tying
// components on the player and NPC prefabs. Settings asset: Features/Rope/Generated/RopeSettings.asset.
using System;
using System.IO;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.MagicStones.Editor;
using Mirror;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.Rope.Editor
{
    public static class RopeBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Rope/Generated";

        /// <summary>Player prefab being built: can tie others and be tied.</summary>
        public static void AddToPlayer(GameObject root)
        {
            Assign(root.AddComponent<Tieable>());
            Assign(root.AddComponent<RopeHands>());
        }

        /// <summary>A placed NPC: its prefab (and so every instance) can be tied.</summary>
        public static void AddTieableToPrefabOf(GameObject instance)
        {
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                if (!scope.prefabContentsRoot.GetComponent<Tieable>()) Assign(scope.prefabContentsRoot.AddComponent<Tieable>());
        }

        /// <summary>Rebuilds the rope prefab, registers it as a travelling item and returns what the stand sells.</summary>
        public static (Item prefab, string name, Action<Transform> look) StandGood()
        {
            Item rope = Prefab().GetComponent<RopeItem>();
            MagicStonesBuilder.BuildCatalog(rope);
            return (rope, "Rope", Look);
        }

        private static GameObject Prefab()
        {
            EnsureFolder();
            var root = new GameObject("Rope");
            root.AddComponent<NetworkIdentity>();
            root.AddComponent<Rigidbody>().mass = 0.5f;
            root.AddComponent<BoxCollider>().size = new Vector3(0.24f, 0.08f, 0.24f);
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            Look(model);

            var sync = root.AddComponent<NetworkRigidbodyUnreliable>(); // Item switches it off while in the hand
            sync.target = root.transform;
            sync.syncDirection = SyncDirection.ServerToClient; // the server simulates items

            var rope = root.AddComponent<RopeItem>();
            rope.modelTransform = model;
            rope.gripPoint = new Vector3(-0.03f, -0.1f, -0.1f); // same resting place as a magic stone
            var serialized = new SerializedObject(rope);
            serialized.FindProperty("interactableName").stringValue = "Rope";
            serialized.FindProperty("tooltipMessage").stringValue = "[E] Pick Up";
            serialized.FindProperty("settings").objectReferenceValue = Settings();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Rope.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // A coil: stacked flat rings and a loose end.
        private static void Look(Transform model)
        {
            Material material = Mat();
            for (int i = 0; i < 3; i++)
                Part(model, "Coil " + i, new Vector3(0f, (i - 1) * 0.025f, 0f), new Vector3(0.22f - i * 0.02f, 0.012f, 0.22f - i * 0.02f),
                    Vector3.zero, material);
            Part(model, "End", new Vector3(0.1f, -0.03f, 0.05f), new Vector3(0.025f, 0.08f, 0.025f), new Vector3(0f, 30f, 80f), material);
        }

        private static void Part(Transform model, string name, Vector3 position, Vector3 scale, Vector3 euler, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(model, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Assign(Object component)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty("settings").objectReferenceValue = Settings();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RopeSettings Settings()
        {
            EnsureFolder();
            string path = Folder + "/RopeSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<RopeSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<RopeSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static Material Mat()
        {
            EnsureFolder();
            string path = Folder + "/Rope.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            material = new Material(Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit"));
            material.color = Settings().ropeColor;
            AssetDatabase.CreateAsset(material, path);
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
