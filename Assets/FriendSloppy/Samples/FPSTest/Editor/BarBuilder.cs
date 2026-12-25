// The bar of room 2 (counter, shelf, stools, breakable bottles) from primitives, plus the player part of the Drunk
// feature. Footprint around the counter centre: x -2.05..2.05, z -0.85 (stools, customer side)..1.35 (shelf).
using System.IO;
using FriendSloppy.Features.Drunk;
using FriendSloppy.Features.ItemPush;
using FriendSloppy.Features.ItemSounds;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class BarBuilder
    {
        private const string MaterialDir = "Assets/FriendSloppy/Samples/FPSTest/Generated/Materials";
        private const float CounterTop = 1.1f;   // height of the counter surface (m)
        private const float ShelfTop = 1.25f;    // height of the upper shelf surface (m)
        private const float BottleHeight = 0.32f;

        /// <summary>Builds the bar into the open scene. <paramref name="position"/> = floor point under the counter
        /// centre; customers stand on its local -z side. Bottles are scene objects under the returned root.</summary>
        public static GameObject Build(Vector3 position, Quaternion rotation)
        {
            Material wood = Mat("BarWood", new Color(0.42f, 0.24f, 0.12f));
            Material top = Mat("BarTop", new Color(0.2f, 0.11f, 0.06f));
            Material seat = Mat("BarSeat", new Color(0.65f, 0.12f, 0.1f));
            Material[] glass =
            {
                Mat("BarGlassGreen", new Color(0.15f, 0.5f, 0.2f)),
                Mat("BarGlassBrown", new Color(0.5f, 0.27f, 0.08f)),
                Mat("BarGlassBlue", new Color(0.3f, 0.55f, 0.7f))
            };

            var root = new GameObject("Bar").transform;
            root.SetPositionAndRotation(position, rotation);

            Box(root, "Counter", new Vector3(0f, (CounterTop - 0.08f) * 0.5f, 0f), new Vector3(4f, CounterTop - 0.08f, 0.5f), wood);
            Box(root, "CounterTop", new Vector3(0f, CounterTop - 0.04f, 0f), new Vector3(4.1f, 0.08f, 0.66f), top);

            Box(root, "ShelfBack", new Vector3(0f, 1f, 1.31f), new Vector3(3.6f, 2f, 0.08f), wood);
            Box(root, "ShelfLow", new Vector3(0f, ShelfTop - 0.55f, 1.15f), new Vector3(3.6f, 0.05f, 0.24f), top);
            Box(root, "ShelfHigh", new Vector3(0f, ShelfTop - 0.025f, 1.15f), new Vector3(3.6f, 0.05f, 0.24f), top);

            for (int i = 0; i < 4; i++) Stool(root, new Vector3(-1.35f + i * 0.9f, 0f, -0.67f), top, seat);

            float[] counterX = { -1.3f, -0.45f, 0.45f, 1.3f };
            for (int i = 0; i < counterX.Length; i++) Bottle(root, new Vector3(counterX[i], CounterTop, 0.05f), glass[i % glass.Length]);
            Bottle(root, new Vector3(-0.6f, ShelfTop, 1.14f), glass[1]);
            Bottle(root, new Vector3(0.6f, ShelfTop, 1.14f), glass[2]);
            return root.gameObject;
        }

        /// <summary>Lets the player get drunk: call on the player prefab (root) before or after it is saved.</summary>
        public static void AddDrunkEffect(GameObject playerPrefab)
        {
            if (playerPrefab.GetComponent<DrunkEffect>()) return;
            playerPrefab.AddComponent<DrunkEffect>();
            EditorUtility.SetDirty(playerPrefab);
        }

        private static void Stool(Transform root, Vector3 position, Material leg, Material seat)
        {
            Box(root, "StoolLeg", position + new Vector3(0f, 0.35f, 0f), new Vector3(0.09f, 0.7f, 0.09f), leg);
            Box(root, "StoolFoot", position + new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.04f, 0.32f), leg);
            Transform round = Visual(root, "StoolSeat", PrimitiveType.Cylinder, position + new Vector3(0f, 0.74f, 0f),
                new Vector3(0.36f, 0.04f, 0.36f), seat);
            round.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.8f, 2f, 0.8f); // local units of the cylinder
        }

        private static void Bottle(Transform root, Vector3 standingOn, Material glass)
        {
            var go = new GameObject("Bottle");
            go.transform.SetParent(root, false);
            go.transform.localPosition = standingOn + Vector3.up * (BottleHeight * 0.5f + 0.005f);
            go.AddComponent<NetworkIdentity>();
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.6f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // thrown, small
            go.AddComponent<BoxCollider>().size = new Vector3(0.085f, BottleHeight, 0.085f);

            var model = new GameObject("Model").transform; // Item needs a child with this name
            model.SetParent(go.transform, false);
            Visual(model, "Body", PrimitiveType.Cylinder, new Vector3(0f, -0.06f, 0f), new Vector3(0.09f, 0.1f, 0.09f), glass);
            Visual(model, "Shoulder", PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0f), new Vector3(0.09f, 0.07f, 0.09f), glass);
            Visual(model, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.11f, 0f), new Vector3(0.035f, 0.05f, 0.035f), glass);

            var nrb = go.AddComponent<NetworkRigidbodyUnreliable>();
            nrb.target = go.transform;
            nrb.syncDirection = SyncDirection.ServerToClient; // the server simulates items

            var bottle = go.AddComponent<Bottle>();
            bottle.gripPoint = new Vector3(0f, -0.08f, 0f);
            var serialized = new SerializedObject(bottle);
            serialized.FindProperty("interactableName").stringValue = "Bottle";
            serialized.FindProperty("tooltipMessage").stringValue = "[E] Pick Up";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<FriendSloppy.Features.ItemSounds.ItemSounds>();
            go.AddComponent<PropImpactSound>();
            go.AddComponent<HeldItemPush>();
        }

        // A static block with a collider.
        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            Visual(parent, name, PrimitiveType.Cube, position, size, material).gameObject.AddComponent<BoxCollider>();

        private static Transform Visual(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        // Same toon material setup as FPSTestSceneBuilder.
        private static Material Mat(string name, Color color)
        {
            Shader shader = Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = MaterialDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                if (!AssetDatabase.IsValidFolder(MaterialDir))
                {
                    Directory.CreateDirectory(MaterialDir);
                    AssetDatabase.Refresh();
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_AmbientColor")) material.SetColor("_AmbientColor", new Color(0.4f, 0.4f, 0.4f, 1f));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
