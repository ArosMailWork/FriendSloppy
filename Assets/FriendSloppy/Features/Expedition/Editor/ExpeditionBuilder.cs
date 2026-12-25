// Builds the truck and the map board of the waiting room in the open scene (scene objects, saved with the scene).
// Extend: more car parts = more Part calls; map entries are data in the MapCatalog asset.
using FriendSloppy.Features.Interact;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.Expedition.Editor
{
    public static class ExpeditionBuilder
    {
        private const string Folder = "Assets/FriendSloppy/Features/Expedition";
        private const string CatalogPath = Folder + "/Data/MapCatalog.asset";

        /// <summary>
        /// Box truck about 3.1 x 7.2 m, cab towards local +Z, open rear with a ramp; <paramref name="position"/> is on the floor.
        /// </summary>
        public static GameObject AddCar(Vector3 position, Quaternion rotation, TMP_FontAsset font = null)
        {
            var root = Root("Expedition Truck", position, rotation);
            Transform t = root.transform;

            Material body = Flat("CarBody", new Color(0.85f, 0.45f, 0.12f));
            Material box = Flat("TruckBox", new Color(0.8f, 0.8f, 0.76f));
            Material metal = Flat("TruckFloor", new Color(0.3f, 0.3f, 0.33f));
            Material glass = Flat("CarGlass", new Color(0.2f, 0.35f, 0.5f));
            Material tyre = Flat("CarTyre", new Color(0.08f, 0.08f, 0.08f));
            Material front = Flat("CarHeadlight", new Color(1f, 0.95f, 0.6f));
            Material rear = Flat("CarTaillight", new Color(0.8f, 0.05f, 0.05f));

            // Cargo bed: floor top at 0.45, 2.9 wide, 2.2 high inside, open towards -Z.
            Solid(t, "Floor", new Vector3(0f, 0.35f, -0.5f), new Vector3(3.1f, 0.2f, 4f), metal);
            foreach (float x in new[] { -1.5f, 1.5f })
                Solid(t, "Side", new Vector3(x, 1.55f, -0.5f), new Vector3(0.1f, 2.2f, 4f), box);
            Solid(t, "Front", new Vector3(0f, 1.55f, 1.45f), new Vector3(2.9f, 2.2f, 0.1f), box);
            Solid(t, "Roof", new Vector3(0f, 2.7f, -0.5f), new Vector3(3.1f, 0.1f, 4f), box);
            // 1.4 m long, 0.45 m high: its top edge meets the floor.
            Solid(t, "Ramp", new Vector3(0f, 0.187f, -3.188f), new Vector3(2.6f, 0.08f, 1.47f), metal)
                .localRotation = Quaternion.Euler(-17.8f, 0f, 0f);

            Solid(t, "Cab", new Vector3(0f, 1.2f, 2.4f), new Vector3(3f, 1.9f, 1.8f), body);
            Part(t, "Windscreen", new Vector3(0f, 1.6f, 3.31f), new Vector3(2.6f, 0.7f, 0.04f), glass);

            foreach (float x in new[] { -1.45f, 1.45f })
            {
                foreach (float z in new[] { -1.8f, -0.9f, 2.4f })
                    Part(t, "Wheel", new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.15f, 0.8f), tyre, PrimitiveType.Cylinder)
                        .localRotation = Quaternion.Euler(0f, 0f, 90f);
                Part(t, "Headlight", new Vector3(x * 0.7f, 0.75f, 3.32f), new Vector3(0.4f, 0.2f, 0.04f), front);
                Part(t, "Taillight", new Vector3(x, 0.6f, -2.52f), new Vector3(0.16f, 0.25f, 0.04f), rear);
            }

            var truck = root.AddComponent<ExpeditionCar>();
            Set(truck, "sign", Text(t, "Sign", new Vector3(0f, 3.25f, -2.5f), new Vector2(3f, 0.9f), 2.5f, font));
            // Inner face of the front wall; identity rotation = readable from the bed.
            Set(truck, "insideSign", Text(t, "InsideSign", new Vector3(0f, 1.9f, 1.39f), new Vector2(2.6f, 1f), 2.5f, font));
            // Inside the bed, a little short of the rear edge: standing on the ramp does not count.
            var serialized = new SerializedObject(truck);
            serialized.FindProperty("zoneCenter").vector3Value = new Vector3(0f, 1.5f, -0.45f);
            serialized.FindProperty("zoneSize").vector3Value = new Vector3(2.8f, 1.8f, 3.7f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        /// <summary>Board on two posts, readable from its local +Z side; <paramref name="position"/> is on the floor.</summary>
        public static GameObject AddMapBoard(Vector3 position, Quaternion rotation, TMP_FontAsset font = null)
        {
            var root = Root("Map Board", position, rotation);
            Transform t = root.transform;

            Material wood = Flat("BoardWood", new Color(0.4f, 0.25f, 0.13f));
            Material paper = Flat("BoardFace", new Color(0.1f, 0.14f, 0.18f));
            foreach (float x in new[] { -0.85f, 0.85f })
                Part(t, "Post", new Vector3(x, 0.6f, -0.05f), new Vector3(0.1f, 1.2f, 0.1f), wood);
            Part(t, "Frame", new Vector3(0f, 1.55f, -0.03f), new Vector3(1.9f, 1.3f, 0.06f), wood);
            Part(t, "Face", new Vector3(0f, 1.55f, 0.01f), new Vector3(1.75f, 1.15f, 0.04f), paper);
            Box(root, new Vector3(0f, 1.55f, 0f), new Vector3(1.9f, 1.3f, 0.1f));

            var board = root.AddComponent<MapBoard>();
            Set(board, "catalog", Catalog());
            TMP_Text text = Text(t, "Text", new Vector3(0f, 1.55f, 0.04f), new Vector2(1.6f, 1f), 1.2f, font);
            text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // TMP reads from its -Z side
            Set(board, "text", text);
            Name(board, "Map board", "[E] Choose map");
            return root;
        }

        /// <summary>The map list asset; created with the default entry the first time, never overwritten.</summary>
        public static MapCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);
            if (catalog != null) return catalog;

            EnsureFolder(Folder, "Data");
            catalog = ScriptableObject.CreateInstance<MapCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            return catalog;
        }

        private static GameObject Root(string name, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            root.AddComponent<NetworkIdentity>();
            return root;
        }

        private static Transform Part(Transform parent, string name, Vector3 local, Vector3 scale, Material material,
            PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        // A part players stand on or bump into: keeps the primitive's collider.
        private static Transform Solid(Transform parent, string name, Vector3 local, Vector3 size, Material material)
        {
            Transform part = Part(parent, name, local, size, material);
            part.gameObject.AddComponent<BoxCollider>();
            return part;
        }

        private static void Box(GameObject root, Vector3 center, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static TMP_Text Text(Transform parent, string name, Vector3 local, Vector2 size, float fontSize, TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }

        private static Material Flat(string name, Color color)
        {
            string path = $"{Folder}/Generated/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            EnsureFolder(Folder, "Generated");
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        private static void Name(InteractableBase target, string name, string tooltip)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty("interactableName").stringValue = name;
            serialized.FindProperty("tooltipMessage").stringValue = tooltip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
