// Editor tool: FriendSloppy/Cosmetics/Build Assets generates the placeholder items (primitives + toon materials, no
// colliders) and the catalogue in Runtime/Generated. Idempotent: it updates its own entries and keeps any added by hand.
// Add a placeholder: write its parts in one more Item(...) block (here or in a CosmeticsAssetBuilder.*.cs part). Real art: just add an entry to the catalogue asset.
using System;
using FriendSloppy.Features.Cosmetics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.Cosmetics.Editor
{
    public static partial class CosmeticsAssetBuilder
    {
        private const string GeneratedDir = "Assets/FriendSloppy/Features/Cosmetics/Runtime/Generated";
        private const string CatalogPath = GeneratedDir + "/CosmeticCatalog.asset";
        private const string SunglassesId = "glasses.sunglasses";

        // ---- Palette (written only while the catalogue has none, so edits survive) ----
        private static readonly Color32[] Palette =
        {
            new Color32(50, 128, 230, 255),  // blue
            new Color32(230, 60, 60, 255),   // red
            new Color32(70, 190, 80, 255),   // green
            new Color32(250, 205, 40, 255),  // yellow
            new Color32(150, 80, 210, 255),  // purple
            new Color32(245, 135, 30, 255),  // orange
            new Color32(240, 110, 180, 255), // pink
            new Color32(40, 200, 205, 255),  // cyan
            new Color32(235, 235, 235, 255), // white
            new Color32(60, 60, 70, 255),    // charcoal
        };

        private static readonly Color Black = new Color(0.03f, 0.03f, 0.04f);
        private static readonly Color White = new Color(0.95f, 0.95f, 0.95f);
        private static readonly Color Red = new Color(0.8f, 0.1f, 0.12f);
        private static readonly Color Gold = new Color(1f, 0.75f, 0.15f);
        private static readonly Color Brown = new Color(0.35f, 0.18f, 0.08f);
        private static readonly Color Navy = new Color(0.12f, 0.16f, 0.35f);
        private static readonly Color Denim = new Color(0.2f, 0.35f, 0.65f);
        private static readonly Color Teal = new Color(0.1f, 0.6f, 0.55f);
        private static readonly Color Green = new Color(0.25f, 0.7f, 0.2f);
        private static readonly Color DarkGreen = new Color(0.12f, 0.45f, 0.12f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.1f);
        private static readonly Color Orange = new Color(0.95f, 0.45f, 0.05f);
        private static readonly Color Pink = new Color(0.95f, 0.4f, 0.65f);
        private static readonly Color LightPink = new Color(1f, 0.7f, 0.82f);
        private static readonly Color Purple = new Color(0.32f, 0.16f, 0.6f);
        private static readonly Color Cyan = new Color(0.1f, 0.8f, 0.85f);
        private static readonly Color Silver = new Color(0.65f, 0.68f, 0.72f);
        private static readonly Color Charcoal = new Color(0.18f, 0.19f, 0.22f);
        private static readonly Color Tan = new Color(0.65f, 0.42f, 0.2f);
        private static readonly Color Ivory = new Color(0.93f, 0.88f, 0.72f);

        private static bool _listOnly; // Item() records the entry without building anything (see Describe)

        [MenuItem("FriendSloppy/Cosmetics/Build Assets")]
        private static void BuildFromMenu() => Debug.Log("Cosmetics built: " + AssetDatabase.GetAssetPath(Build()));

        /// <summary>Adds PlayerCosmetics to a player being built and wires it (assets are built first).</summary>
        public static void AddTo(GameObject player, Renderer body, Transform bodyAnchor, Transform headAnchor, Transform viewPoint,
            Transform leftHand, Transform rightHand)
        {
            var so = new SerializedObject(player.AddComponent<PlayerCosmetics>());
            so.FindProperty("catalog").objectReferenceValue = Build();
            SerializedProperty tinted = so.FindProperty("tintedRenderers");
            tinted.arraySize = 1;
            tinted.GetArrayElementAtIndex(0).objectReferenceValue = body;
            so.FindProperty("bodyAnchor").objectReferenceValue = bodyAnchor;
            so.FindProperty("headAnchor").objectReferenceValue = headAnchor;
            so.FindProperty("viewPoint").objectReferenceValue = viewPoint;
            so.FindProperty("leftHand").objectReferenceValue = leftHand;
            so.FindProperty("rightHand").objectReferenceValue = rightHand;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The default glasses prefab (also worn by the stagger test dummies).</summary>
        public static GameObject Sunglasses() => Build().Find(SunglassesId).prefab;

        public static CosmeticCatalog Build()
        {
            EnsureFolder(GeneratedDir + "/Items");
            EnsureFolder(GeneratedDir + "/Materials");
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            if (catalog.palette.Count == 0) catalog.palette.AddRange(Palette);

            AddItems(catalog);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>In-memory list of every built item (no prefabs, writes no assets), for tests. Caller destroys it.</summary>
        public static CosmeticCatalog Describe()
        {
            var catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            _listOnly = true;
            try { AddItems(catalog); }
            finally { _listOnly = false; }
            return catalog;
        }

        // Existing items first in every slot, so the order players see only grows at the end.
        private static void AddItems(CosmeticCatalog catalog)
        {
            BuildHats(catalog);
            MoreHats(catalog);
            BuildClothes(catalog);
            MoreClothes(catalog);
            BuildGlasses(catalog);
            MoreGlasses(catalog);
            BuildNecklaces(catalog);
            MoreNecklaces(catalog);
            BuildShoes(catalog);
            MoreShoes(catalog);
            BuildHandItems(catalog);
            MoreHandItems(catalog);
            BuildFaces(catalog);
            MoreFaces(catalog);
        }

        // Head space: origin = centre of the capsule's upper sphere (radius 0.4), the eyes are at y = +0.1, +Z is forward.
        private static void BuildHats(CosmeticCatalog c)
        {
            Item(c, "hat.top", "Top Hat", CosmeticSlot.Hat, CosmeticAnchor.Head, t =>
            {
                Disc(t, new Vector3(0f, 0.36f, 0f), 0.64f, 0.035f, Black);
                Disc(t, new Vector3(0f, 0.51f, 0f), 0.4f, 0.28f, Black);
                Disc(t, new Vector3(0f, 0.41f, 0f), 0.41f, 0.06f, Red);
            });
            Item(c, "hat.cap", "Cap", CosmeticSlot.Hat, CosmeticAnchor.Head, t =>
            {
                Ball(t, new Vector3(0f, 0.3f, 0f), new Vector3(0.62f, 0.32f, 0.62f), Red);
                Box(t, new Vector3(0f, 0.31f, 0.36f), new Vector3(0.34f, 0.035f, 0.24f), Red);
                Ball(t, new Vector3(0f, 0.46f, 0f), Vector3.one * 0.07f, White);
            });
            Item(c, "hat.crown", "Crown", CosmeticSlot.Hat, CosmeticAnchor.Head, t =>
            {
                Disc(t, new Vector3(0f, 0.37f, 0f), 0.44f, 0.1f, Gold);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f;
                    Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.43f, 0.19f);
                    Box(t, p, new Vector3(0.08f, 0.08f, 0.03f), Gold, new Vector3(0f, a, 45f));
                }

                Ball(t, new Vector3(0f, 0.37f, 0.22f), Vector3.one * 0.06f, Red);
            });
        }

        // Body space: origin = pivot, capsule radius 0.4, straight part y 0..0.35, ground at y = -0.4, +Z is forward.
        private static void BuildClothes(CosmeticCatalog c)
        {
            Item(c, "clothes.shirt", "Striped Shirt", CosmeticSlot.Clothes, CosmeticAnchor.Body, t =>
            {
                Disc(t, new Vector3(0f, -0.05f, 0f), 0.83f, 0.38f, White);
                Disc(t, new Vector3(0f, 0.04f, 0f), 0.84f, 0.06f, Red);
                Disc(t, new Vector3(0f, -0.12f, 0f), 0.84f, 0.06f, Red);
            });
            Item(c, "clothes.overalls", "Overalls", CosmeticSlot.Clothes, CosmeticAnchor.Body, t =>
            {
                Disc(t, new Vector3(0f, -0.13f, 0f), 0.83f, 0.26f, Denim);
                Box(t, new Vector3(0f, 0.04f, 0.4f), new Vector3(0.34f, 0.18f, 0.04f), Denim);
                Box(t, new Vector3(-0.17f, 0.18f, 0.375f), new Vector3(0.06f, 0.18f, 0.04f), Denim, new Vector3(0f, -25f, 0f));
                Box(t, new Vector3(0.17f, 0.18f, 0.375f), new Vector3(0.06f, 0.18f, 0.04f), Denim, new Vector3(0f, 25f, 0f));
                Ball(t, new Vector3(-0.13f, 0.09f, 0.42f), Vector3.one * 0.05f, Gold);
                Ball(t, new Vector3(0.13f, 0.09f, 0.42f), Vector3.one * 0.05f, Gold);
            });
            Item(c, "clothes.suit", "Suit", CosmeticSlot.Clothes, CosmeticAnchor.Body, t =>
            {
                Disc(t, new Vector3(0f, -0.03f, 0f), 0.83f, 0.42f, Navy);
                Box(t, new Vector3(0f, 0.07f, 0.405f), new Vector3(0.18f, 0.22f, 0.025f), White);
                Box(t, new Vector3(0f, 0.04f, 0.42f), new Vector3(0.06f, 0.2f, 0.02f), Red);
            });
        }

        private static void BuildGlasses(CosmeticCatalog c)
        {
            // Two wrapped lenses, a bridge and two arms, just outside the capsule surface.
            Item(c, SunglassesId, "Sunglasses", CosmeticSlot.Glasses, CosmeticAnchor.Head, t =>
            {
                Box(t, new Vector3(-0.14f, 0.1f, 0.385f), new Vector3(0.24f, 0.13f, 0.05f), Black, new Vector3(0f, -20f, 0f));
                Box(t, new Vector3(0.14f, 0.1f, 0.385f), new Vector3(0.24f, 0.13f, 0.05f), Black, new Vector3(0f, 20f, 0f));
                Box(t, new Vector3(0f, 0.135f, 0.415f), new Vector3(0.07f, 0.03f, 0.04f), Black);
                Arms(t, Black);
            }, true);
            Item(c, "glasses.round", "Round Glasses", CosmeticSlot.Glasses, CosmeticAnchor.Head, t =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var turn = new Vector3(90f, side * 20f, 0f);
                    Disc(t, new Vector3(side * 0.13f, 0.1f, 0.39f), 0.19f, 0.03f, Red, turn);
                    Disc(t, new Vector3(side * 0.133f, 0.1f, 0.4f), 0.14f, 0.032f, new Color(0.6f, 0.85f, 1f), turn);
                }

                Box(t, new Vector3(0f, 0.12f, 0.415f), new Vector3(0.09f, 0.025f, 0.03f), Red);
                Arms(t, Red);
            });
            Item(c, "glasses.visor", "Visor", CosmeticSlot.Glasses, CosmeticAnchor.Head, t =>
            {
                Box(t, new Vector3(0f, 0.1f, 0.4f), new Vector3(0.24f, 0.11f, 0.04f), Gold);
                Box(t, new Vector3(-0.19f, 0.1f, 0.35f), new Vector3(0.18f, 0.11f, 0.04f), Gold, new Vector3(0f, -35f, 0f));
                Box(t, new Vector3(0.19f, 0.1f, 0.35f), new Vector3(0.18f, 0.11f, 0.04f), Gold, new Vector3(0f, 35f, 0f));
                Arms(t, Black);
            });
        }

        private static void Arms(Transform t, Color color)
        {
            Box(t, new Vector3(-0.29f, 0.135f, 0.24f), new Vector3(0.03f, 0.03f, 0.24f), color);
            Box(t, new Vector3(0.29f, 0.135f, 0.24f), new Vector3(0.03f, 0.03f, 0.24f), color);
        }

        private static void BuildNecklaces(CosmeticCatalog c)
        {
            Item(c, "necklace.pearls", "Pearls", CosmeticSlot.Necklace, CosmeticAnchor.Body, t => Beads(t, 28, 0.075f, White));
            Item(c, "necklace.chain", "Gold Chain", CosmeticSlot.Necklace, CosmeticAnchor.Body, t =>
            {
                Beads(t, 44, 0.05f, Gold);
                Disc(t, new Vector3(0f, 0.08f, 0.44f), 0.13f, 0.03f, Gold, new Vector3(90f, 0f, 0f));
            });
            Item(c, "necklace.scarf", "Scarf", CosmeticSlot.Necklace, CosmeticAnchor.Body, t =>
            {
                Disc(t, new Vector3(0f, 0.19f, 0f), 0.87f, 0.09f, Teal);
                Box(t, new Vector3(0.13f, 0.08f, 0.43f), new Vector3(0.11f, 0.24f, 0.035f), Teal, new Vector3(0f, 17f, 8f));
            });
        }

        // A ring of beads around the body that dips in front; the colours repeat along the ring.
        private static void Beads(Transform t, int count, float size, params Color[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                float dip = Mathf.Max(0f, Mathf.Cos(a));
                Ball(t, new Vector3(Mathf.Sin(a) * 0.42f, 0.23f - 0.1f * dip * dip, Mathf.Cos(a) * 0.42f), Vector3.one * size, colors[i % colors.Length]);
            }
        }

        private static void BuildShoes(CosmeticCatalog c)
        {
            Item(c, "shoes.sneakers", "Sneakers", CosmeticSlot.Shoes, CosmeticAnchor.Body, t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.32f, 0.17f), new Vector3(0.24f, 0.15f, 0.4f), Red);
                Box(t, new Vector3(x, -0.38f, 0.17f), new Vector3(0.21f, 0.04f, 0.36f), White);
            }));
            Item(c, "shoes.boots", "Boots", CosmeticSlot.Shoes, CosmeticAnchor.Body, t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.32f, 0.18f), new Vector3(0.25f, 0.16f, 0.42f), Brown);
                Disc(t, new Vector3(x * 1.25f, -0.27f, 0.13f), 0.22f, 0.22f, Brown);
                Box(t, new Vector3(x, -0.385f, 0.18f), new Vector3(0.22f, 0.03f, 0.38f), Black);
            }));
            Item(c, "shoes.clown", "Clown Shoes", CosmeticSlot.Shoes, CosmeticAnchor.Body, t => Pair(x =>
            {
                Ball(t, new Vector3(x * 1.2f, -0.34f, 0.27f), new Vector3(0.27f, 0.12f, 0.56f), Gold);
                Ball(t, new Vector3(x * 1.2f, -0.29f, 0.48f), Vector3.one * 0.11f, Red);
            }));
        }

        private static void Pair(Action<float> shoe)
        {
            shoe(-0.18f);
            shoe(0.18f);
        }

        // Hand space in metres: origin = hand centre (hand radius 0.125), -Z is the wrist. Symmetric: used for both hands.
        // Wrist items are thin rings of beads hugging the hand: a solid disc would face the owner and cover the view.
        private static void BuildHandItems(CosmeticCatalog c)
        {
            Item(c, "hands.gloves", "White Gloves", CosmeticSlot.Hands, CosmeticAnchor.Hands, t =>
            {
                Ball(t, Vector3.zero, Vector3.one * 0.258f, White);
                WristRing(t, -0.1f, 0.08f, 0.028f, Red, Red);
            });
            Item(c, "hands.ring", "Gem Ring", CosmeticSlot.Hands, CosmeticAnchor.Hands, t =>
            {
                Disc(t, Vector3.zero, 0.256f, 0.014f, Gold);
                Ball(t, new Vector3(0f, 0.012f, -0.127f), Vector3.one * 0.035f, Red);
            });
            Item(c, "hands.bracelet", "Bracelet", CosmeticSlot.Hands, CosmeticAnchor.Hands,
                t => WristRing(t, -0.095f, 0.085f, 0.022f, Teal, Gold));
        }

        // A ring of small balls around the wrist axis (Z), in two alternating colours.
        private static void WristRing(Transform t, float z, float radius, float bead, Color first, Color second)
        {
            const int Count = 18;
            for (int i = 0; i < Count; i++)
                Ball(t, Quaternion.Euler(0f, 0f, i * 360f / Count) * new Vector3(0f, radius, z), Vector3.one * bead,
                    i % 2 == 0 ? first : second);
        }

        // Face items stay below or behind the glasses (eyes end at z 0.40, the lenses are in front of that).
        private static void BuildFaces(CosmeticCatalog c)
        {
            Item(c, "face.eyes", "Big Eyes", CosmeticSlot.Face, CosmeticAnchor.Head, t =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var turn = new Vector3(90f, side * 18f, 0f);
                    Disc(t, new Vector3(side * 0.12f, 0.1f, 0.375f), 0.14f, 0.02f, White, turn);
                    Disc(t, new Vector3(side * 0.118f, 0.095f, 0.385f), 0.065f, 0.022f, Black, turn);
                }
            });
            Item(c, "face.moustache", "Moustache", CosmeticSlot.Face, CosmeticAnchor.Head, t =>
            {
                Ball(t, new Vector3(-0.08f, -0.03f, 0.4f), new Vector3(0.19f, 0.07f, 0.07f), Brown, new Vector3(0f, -12f, 15f));
                Ball(t, new Vector3(0.08f, -0.03f, 0.4f), new Vector3(0.19f, 0.07f, 0.07f), Brown, new Vector3(0f, 12f, -15f));
            });
            Item(c, "face.smile", "Smile", CosmeticSlot.Face, CosmeticAnchor.Head, t =>
            {
                Box(t, new Vector3(0f, -0.08f, 0.39f), new Vector3(0.13f, 0.035f, 0.02f), Black);
                Box(t, new Vector3(-0.09f, -0.055f, 0.38f), new Vector3(0.08f, 0.035f, 0.02f), Black, new Vector3(0f, -14f, -35f));
                Box(t, new Vector3(0.09f, -0.055f, 0.38f), new Vector3(0.08f, 0.035f, 0.02f), Black, new Vector3(0f, 14f, 35f));
                Ball(t, new Vector3(0f, -0.11f, 0.38f), new Vector3(0.07f, 0.05f, 0.04f), Red);
            });
        }

        // ------------------------------------------------------------------ helpers

        private static void Item(CosmeticCatalog catalog, string id, string displayName, CosmeticSlot slot, CosmeticAnchor anchor,
            Action<Transform> parts, bool wornByDefault = false)
        {
            if (_listOnly)
            {
                catalog.items.Add(new CosmeticItem
                    { id = id, displayName = displayName, slot = slot, anchor = anchor, wornByDefault = wornByDefault });
                return;
            }

            var root = new GameObject(id);
            parts(root.transform);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GeneratedDir + "/Items/" + id + ".prefab");
            Object.DestroyImmediate(root);

            CosmeticItem entry = catalog.Find(id);
            if (entry == null) catalog.items.Add(entry = new CosmeticItem { id = id });
            entry.displayName = displayName;
            entry.slot = slot;
            entry.anchor = anchor;
            entry.prefab = prefab;
            entry.wornByDefault = wornByDefault;
        }

        // Calls part(-1) and part(1): the left and right half of a symmetric item.
        private static void Sides(Action<int> part)
        {
            part(-1);
            part(1);
        }

        // Stacked discs tapering from one diameter to the other; a negative height points it down.
        private static void Cone(Transform t, Vector3 bottom, float height, float bottomDiameter, float topDiameter, int steps,
            Color color)
        {
            float step = height / steps;
            for (int i = 0; i < steps; i++)
                Disc(t, bottom + Vector3.up * (step * (i + 0.5f)), Mathf.Lerp(bottomDiameter, topDiameter, i / (steps - 1f)),
                    Mathf.Abs(step), color);
        }

        // A level ring of balls around the vertical axis through centre.
        private static void Ring(Transform t, Vector3 centre, float radius, int count, float size, Color color)
        {
            for (int i = 0; i < count; i++)
                Ball(t, centre + Quaternion.Euler(0f, i * 360f / count, 0f) * new Vector3(0f, 0f, radius), Vector3.one * size, color);
        }

        private static void Box(Transform t, Vector3 pos, Vector3 size, Color color, Vector3 euler = default) =>
            Part(PrimitiveType.Cube, t, pos, size, color, euler);

        private static void Ball(Transform t, Vector3 pos, Vector3 size, Color color, Vector3 euler = default) =>
            Part(PrimitiveType.Sphere, t, pos, size, color, euler);

        private static void Disc(Transform t, Vector3 pos, float diameter, float height, Color color, Vector3 euler = default) =>
            Part(PrimitiveType.Cylinder, t, pos, new Vector3(diameter, height * 0.5f, diameter), color, euler); // cylinder is 2 tall

        private static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color color, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // visual only
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = Material(color);
        }

        private static Material Material(Color color)
        {
            string path = GeneratedDir + "/Materials/C_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_AmbientColor")) mat.SetColor("_AmbientColor", new Color(0.4f, 0.4f, 0.4f, 1f));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
