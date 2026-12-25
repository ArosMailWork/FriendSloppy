// Builds the sports props of room 3 into the open scene: a basketball court and a baseball corner.
// Call from the scene builder; not calling a method = that part is off. Sizes live in SportsTuning.
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.ItemPush;
using FriendSloppy.Features.ItemSounds;
using FriendSloppy.Features.Sports;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class SportsBuilder
    {
        private const int RimSegments = 16;     // colliders forming one rim
        private const int NetStrands = 12;      // net lines per hoop
        private const float LineWidth = 0.08f;  // floor line width (m)
        private const float BatSpacing = 0.35f; // gap between bats in the rack (m)

        /// <summary>
        /// Court centred at `center` (on the floor), long side along Z, one hoop at each end and `balls` basketballs around the middle.
        /// Poles stand 0.6 m behind the end lines.
        /// </summary>
        public static GameObject BuildBasketball(Vector3 center, float length = 18f, float width = 11f, int balls = 3)
        {
            Transform root = new GameObject("BasketballCourt").transform;
            root.position = center;
            Material floor = Mat("CourtFloor", new Color(0.8f, 0.58f, 0.34f));
            Material line = Mat("CourtLine", Color.white);

            Flat(root, "Surface", center + Vector3.up * 0.003f, new Vector3(width, 0.004f, length), floor);
            float x = width * 0.5f, z = length * 0.5f;
            Line(root, center, new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), line);
            Line(root, center, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), line);
            Line(root, center, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), line);
            Line(root, center, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), line);
            Line(root, center, new Vector3(-x, 0f, 0f), new Vector3(x, 0f, 0f), line);
            Arc(root, center, Vector3.zero, 1.2f, 0f, 360f, line);

            foreach (float end in new[] { -1f, 1f })
            {
                Vector3 baseline = new Vector3(0f, 0f, end * z);
                Vector3 inward = new Vector3(0f, 0f, -end);
                Line(root, center, baseline + new Vector3(-1.4f, 0f, 0f), baseline + inward * 3.6f + new Vector3(-1.4f, 0f, 0f), line);
                Line(root, center, baseline + new Vector3(1.4f, 0f, 0f), baseline + inward * 3.6f + new Vector3(1.4f, 0f, 0f), line);
                Line(root, center, baseline + inward * 3.6f + new Vector3(-1.4f, 0f, 0f), baseline + inward * 3.6f + new Vector3(1.4f, 0f, 0f), line);
                Arc(root, center, baseline + inward * 0.5f, Mathf.Min(x - 0.3f, 5f), end > 0f ? 180f : 0f, 180f, line);
                BuildHoop(root, center + baseline, inward);
            }

            Material ball = Mat("Basketball", new Color(0.95f, 0.45f, 0.1f));
            PhysicsMaterial bounce = Bounce("Basketball", SportsTuning.BasketballBounce);
            for (int i = 0; i < balls; i++)
            {
                Vector3 p = center + new Vector3((i - (balls - 1) * 0.5f) * 0.8f, SportsTuning.BasketballRadius + 0.01f, -1.8f);
                BuildBall("Basketball " + i, "Basketball", p, SportsTuning.BasketballRadius, SportsTuning.BasketballMass, bounce, ball,
                    new Vector3(-0.05f, -0.1f, -0.15f));
            }

            return root.gameObject;
        }

        /// <summary>Rack with `bats` standing bats at `position` (on the floor, row along X) and a stand with `balls` baseballs 2 m to its +X.</summary>
        public static GameObject BuildBaseball(Vector3 position, int bats = 4, int balls = 6)
        {
            Transform root = new GameObject("BaseballCorner").transform;
            root.position = position;
            Material wood = Mat("RackWood", new Color(0.4f, 0.25f, 0.12f));
            Material batMat = Mat("Bat", new Color(0.8f, 0.55f, 0.3f));

            // Rack: two end posts, one rail behind the bats and one low lip in front. The bats do not lean on it.
            float half = bats * BatSpacing * 0.5f;
            Solid(root, "Post L", position + new Vector3(-half, 0.35f, 0.16f), new Vector3(0.06f, 0.7f, 0.06f), wood);
            Solid(root, "Post R", position + new Vector3(half, 0.35f, 0.16f), new Vector3(0.06f, 0.7f, 0.06f), wood);
            Solid(root, "Rail", position + new Vector3(0f, 0.55f, 0.16f), new Vector3(half * 2f, 0.05f, 0.05f), wood);
            Solid(root, "Lip", position + new Vector3(0f, 0.03f, -0.16f), new Vector3(half * 2f, 0.06f, 0.05f), wood);
            for (int i = 0; i < bats; i++)
            {
                Vector3 p = position + new Vector3((i - (bats - 1) * 0.5f) * BatSpacing, 0.01f, 0f);
                GameObject bat = FPSTestSceneBuilder.BuildBat(p, Quaternion.identity, batMat); // +Y up, knob on the floor
                bat.name = "Rack Bat " + i;
                bat.GetComponent<Rigidbody>().isKinematic = true; // until first taken, see RestUntilTaken
                bat.AddComponent<RestUntilTaken>();
            }

            // Ball stand: a post with a shallow tray, balls in a 3 wide grid.
            Vector3 stand = position + new Vector3(half + 2f, 0f, 0f);
            const float top = 0.45f;
            Solid(root, "Stand", stand + Vector3.up * (top * 0.5f), new Vector3(0.12f, top, 0.12f), wood);
            Solid(root, "Tray", stand + Vector3.up * (top + 0.02f), new Vector3(0.6f, 0.04f, 0.45f), wood);
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "Tray X", stand + new Vector3(side * 0.29f, top + 0.09f, 0f), new Vector3(0.02f, 0.1f, 0.45f), wood);
                Solid(root, "Tray Z", stand + new Vector3(0f, top + 0.09f, side * 0.215f), new Vector3(0.6f, 0.1f, 0.02f), wood);
            }

            Material ball = Mat("Baseball", new Color(0.95f, 0.95f, 0.9f));
            PhysicsMaterial bounce = Bounce("Baseball", SportsTuning.BaseballBounce);
            for (int i = 0; i < balls; i++)
            {
                Vector3 p = stand + new Vector3((i % 3 - 1) * 0.17f, top + 0.05f + SportsTuning.BaseballRadius, (i / 3) * 0.15f - 0.075f);
                GameObject go = BuildBall("Baseball " + i, "Baseball", p, SportsTuning.BaseballRadius, SportsTuning.BaseballMass, bounce, ball,
                    new Vector3(-0.02f, -0.04f, -0.07f));
                go.AddComponent<BattedBall>();
            }

            return root.gameObject;
        }

        // Same parts as the HandBall of the FPS test, plus bounce and continuous collision (no tunnelling through walls).
        private static GameObject BuildBall(string name, string label, Vector3 position, float radius, float mass,
            PhysicsMaterial physics, Material material, Vector3 gripPoint)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<NetworkIdentity>();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<SphereCollider>();
            col.radius = radius;
            col.sharedMaterial = physics;
            Transform model = Flat(go.transform, "Model", position, Vector3.one * radius * 2f, material, PrimitiveType.Sphere);
            model.localPosition = Vector3.zero;
            var nrb = go.AddComponent<NetworkRigidbodyUnreliable>();
            nrb.target = go.transform;
            nrb.syncDirection = SyncDirection.ServerToClient; // the server simulates items
            var item = go.AddComponent<Item>();
            item.gripPoint = gripPoint;
            FPSTestSceneBuilder.SetString(item, "interactableName", label);
            FPSTestSceneBuilder.SetString(item, "tooltipMessage", "[E] Pick Up");
            go.AddComponent<ItemSounds>(); // silent until a SoundLibrary exists
            go.AddComponent<PropImpactSound>();
            go.AddComponent<HeldItemPush>();
            return go;
        }

        // Pole, arm, backboard, ring of capsule colliders and a collider-free net. `baseline` is on the floor, `inward` points into the court.
        private static void BuildHoop(Transform parent, Vector3 baseline, Vector3 inward)
        {
            Transform hoop = new GameObject("Hoop").transform;
            hoop.SetParent(parent, false);
            hoop.position = baseline;
            Material pole = Mat("HoopPole", new Color(0.25f, 0.27f, 0.3f));
            Material board = Mat("HoopBoard", new Color(0.92f, 0.94f, 0.97f));
            Material red = Mat("HoopRim", new Color(0.9f, 0.3f, 0.1f));
            Material net = Mat("HoopNet", new Color(0.85f, 0.85f, 0.85f));

            float rim = SportsTuning.RimHeight, r = SportsTuning.RimRadius, tube = SportsTuning.RimTube * 2f;
            float poleHeight = rim + 0.3f;
            Solid(hoop, "Pole", baseline - inward * 0.6f + Vector3.up * (poleHeight * 0.5f), new Vector3(0.14f, poleHeight, 0.14f), pole);
            Solid(hoop, "Arm", baseline - inward * 0.3f + Vector3.up * poleHeight, new Vector3(0.1f, 0.1f, 0.6f), pole);
            Vector3 boardPos = baseline + Vector3.up * (rim + 0.3f);
            Solid(hoop, "Backboard", boardPos, new Vector3(1.2f, 0.8f, 0.05f), board);

            Vector3 centre = baseline + inward * (0.025f + 0.08f + r) + Vector3.up * rim;
            Solid(hoop, "Bracket", baseline + inward * 0.065f + Vector3.up * rim, new Vector3(0.2f, tube, 0.08f), red);
            float chord = 2f * r * Mathf.Sin(Mathf.PI / RimSegments);
            for (int i = 0; i < RimSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RimSegments;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 next = new Vector3(Mathf.Cos(a + Mathf.PI * 2f / RimSegments), 0f, Mathf.Sin(a + Mathf.PI * 2f / RimSegments));

                var segment = new GameObject("Rim " + i);
                segment.transform.SetParent(hoop, false);
                segment.transform.SetPositionAndRotation(centre + dir * r, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)));
                var capsule = segment.AddComponent<CapsuleCollider>();
                capsule.direction = 2; // along the ring
                capsule.radius = SportsTuning.RimTube;
                capsule.height = chord + tube;
                Stick(segment.transform, "Visual", centre + dir * r - (next - dir) * r * 0.5f, centre + dir * r + (next - dir) * r * 0.5f, tube, red);

                // Net: strands narrowing downwards plus a lower ring, visual only.
                if (i < NetStrands)
                {
                    float b = i * Mathf.PI * 2f / NetStrands;
                    float c = b + Mathf.PI * 2f / NetStrands;
                    Vector3 top = centre + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r;
                    Vector3 low = centre + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r * 0.65f + Vector3.down * 0.35f;
                    Vector3 lowNext = centre + new Vector3(Mathf.Cos(c), 0f, Mathf.Sin(c)) * r * 0.65f + Vector3.down * 0.35f;
                    Stick(hoop, "Net", top, low, 0.012f, net);
                    Stick(hoop, "Net ring", low, lowNext, 0.012f, net);
                }
            }
        }

        private static void Line(Transform parent, Vector3 center, Vector3 from, Vector3 to, Material material)
        {
            Vector3 lift = Vector3.up * 0.007f;
            Stick(parent, "Line", center + from + lift, center + to + lift, LineWidth, material, 0.002f);
        }

        // Degrees are measured from +X towards +Z around `offset`.
        private static void Arc(Transform parent, Vector3 center, Vector3 offset, float radius, float start, float sweep, Material material)
        {
            const int steps = 24;
            Vector3 Point(int i)
            {
                float a = (start + sweep * i / steps) * Mathf.Deg2Rad;
                return offset + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            }

            for (int i = 0; i < steps; i++) Line(parent, center, Point(i), Point(i + 1), material);
        }

        // Collider-free box from a to b.
        private static void Stick(Transform parent, string name, Vector3 a, Vector3 b, float width, Material material, float height = 0f)
        {
            Vector3 d = b - a;
            Transform t = Flat(parent, name, (a + b) * 0.5f, new Vector3(width, height > 0f ? height : width, d.magnitude), material);
            t.rotation = Quaternion.LookRotation(d);
        }

        private static Transform Flat(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            PrimitiveType type = PrimitiveType.Cube)
        {
            Transform t = Solid(parent, name, position, scale, material, type);
            Object.DestroyImmediate(t.GetComponent<Collider>());
            return t;
        }

        private static Transform Solid(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        private static Material Mat(string name, Color color)
        {
            EnsureGeneratedFolder();
            return FPSTestSceneBuilder.MakeMaterial(name, color);
        }

        private static PhysicsMaterial Bounce(string name, float bounciness)
        {
            EnsureGeneratedFolder();
            string path = Folder + "/" + name + ".physicMaterial";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m == null)
            {
                m = new PhysicsMaterial(name);
                AssetDatabase.CreateAsset(m, path);
            }

            m.bounciness = bounciness;
            m.bounceCombine = PhysicsMaterialCombine.Maximum; // the floor and walls have no material of their own
            EditorUtility.SetDirty(m);
            return m;
        }

        private const string Folder = "Assets/FriendSloppy/Samples/FPSTest/Generated/Materials";

        private static void EnsureGeneratedFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            System.IO.Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }
    }
}
