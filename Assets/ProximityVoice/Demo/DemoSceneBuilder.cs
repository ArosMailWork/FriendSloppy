// Demo only: Tools/Proximity Voice/Create Demo Scene writes ProximityVoiceDemo.unity and DemoPlayer.prefab next to this file.
#if UNITY_EDITOR
using System.IO;
using kcp2k;
using Mirror;
using ProximityVoice.Icons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProximityVoice.Demo
{
    public static class DemoSceneBuilder
    {
        private const string Folder = "Assets/ProximityVoice/Demo";
        private const string ScenePath = Folder + "/ProximityVoiceDemo.unity";
        private const string PrefabPath = Folder + "/DemoPlayer.prefab";

        [MenuItem("Tools/Proximity Voice/Create Demo Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Proximity Voice", ScenePath + " exists. Rebuild it?", "Rebuild", "Cancel"))
                    return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); // 10 m per unit of scale
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(12f, 1f, 12f);

            // Something to see the distance by: a post every 10 m.
            for (int metres = 10; metres <= 50; metres += 10)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Post " + metres + " m";
                post.transform.position = new Vector3(3f, 1f, metres);
                post.transform.localScale = new Vector3(0.2f, 2f, 0.2f);
            }

            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.AddComponent<Camera>();
            camera.AddComponent<FMODUnity.StudioListener>(); // voices are heard from the camera
            camera.transform.SetPositionAndRotation(new Vector3(0f, 3f, -6f), Quaternion.Euler(15f, 0f, 0f));

            var network = new GameObject("NetworkManager");
            var transport = network.AddComponent<KcpTransport>();
            var manager = network.AddComponent<NetworkManager>();
            manager.transport = transport;
            manager.playerPrefab = BuildPlayerPrefab();
            manager.playerSpawnMethod = PlayerSpawnMethod.RoundRobin;

            foreach (float x in new[] { -1.5f, 1.5f })
            {
                var spawn = new GameObject("Spawn");
                spawn.transform.position = new Vector3(x, 0f, 0f);
                spawn.AddComponent<NetworkStartPosition>();
            }

            new GameObject("VoiceChatManager").AddComponent<VoiceChatManager>();
            new GameObject("VoiceHudIcon").AddComponent<VoiceHudIcon>();
            new GameObject("DemoMenu").AddComponent<DemoMenu>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (Resources.Load("TMP Settings") == null)
                Debug.LogWarning("[ProximityVoice] TextMeshPro essentials are missing: Window > TextMeshPro > Import TMP Essential Resources.");
            Debug.Log("[ProximityVoice] demo scene created: " + ScenePath);
        }

        private static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("DemoPlayer"); // pivot at the feet
            root.AddComponent<NetworkIdentity>();
            var controller = root.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 1f, 0f);
            controller.height = 2f;
            root.AddComponent<NetworkTransformReliable>().syncDirection = SyncDirection.ClientToServer;
            root.AddComponent<DemoPlayer>();

            AddShape(root, PrimitiveType.Capsule, new Vector3(0f, 1f, 0f), Vector3.one);
            AddShape(root, PrimitiveType.Cube, new Vector3(0f, 1.5f, 0.5f), new Vector3(0.5f, 0.2f, 0.2f)); // shows the facing

            var head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);

            var voice = new SerializedObject(root.AddComponent<VoicePlayer>());
            voice.FindProperty("voiceAnchor").objectReferenceValue = head;
            voice.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<VoiceSpeakingIcon>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // Visual only: the CharacterController is the collider.
        private static void AddShape(GameObject parent, PrimitiveType type, Vector3 position, Vector3 scale)
        {
            var shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent.transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
        }
    }
}
#endif
