// Builds Generated/Mansion.unity from the data tables (menu or -executeMethod). The player, network, voice and UI come
// from FPSTestSceneBuilder.BuildPlayableScene; this file adds the house: rooms, stairs, lights, spawns, markers.
using FriendSloppy.Features.Rope.Editor;
using FriendSloppy.Features.Npc.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Features.Expedition;
using FriendSloppy.Features.Expedition.Editor;
using FriendSloppy.Features.Ritual.Editor;
using FriendSloppy.Networking;
using FriendSloppy.Samples.FPSTest.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static partial class MansionSceneBuilder
    {
        private const string GeneratedDir = "Assets/FriendSloppy/Samples/Mansion/Generated";
        internal const string ScenePath = GeneratedDir + "/Mansion.unity";
        private const float SpawnHeight = 0.5f;  // player pivot above the floor (capsule radius + a little)
        private const float ChalkLift = 0.05f;   // half the chalk's height, so it rests on the furniture
        private const float CandleLift = 0.14f;  // same for the candle
        private const float StepRise = 0.25f;    // visual step height; walking happens on the invisible ramp
        private static readonly string[] SceneryRoots = { "House", "Stairs", "Railings", "Furniture", "Decor" }; // never move

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Tools/FriendSloppy/Build Mansion Scene")]
        private static void BuildFromMenu() => Debug.Log(Build());

        /// <summary>Batch mode entry (-executeMethod): logs the report, exit code 1 when the build aborted or failed.</summary>
        public static void BuildBatch()
        {
            string report = Build();
            Debug.Log(report);
            if (Application.isBatchMode) EditorApplication.Exit(report.StartsWith("OK") ? 0 : 1);
        }

        private static string Build()
        {
            List<string> problems = MansionChecks.Run();
            if (problems.Count > 0) return "ABORTED: fix the mansion data first:\n" + string.Join("\n", problems);
            return FPSTestSceneBuilder.BuildPlayableScene(ScenePath, "Mansion", BuildMansion, BuildRitual);
        }

        private static Camera BuildMansion(GameObject playerPrefab)
        {
            Materials.Clear();
            FPSTestSceneBuilder.EnsureFolder(GeneratedDir + "/Materials");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Parse(MansionLighting.Ambient);

            BuildRooms();
            BuildStairs();
            BuildRails();
            BuildFurniture();
            BuildProps();
            BuildMarkers();
            BuildLamps();
            BuildSpawnPoints();
            BuildRoomLights();

            return FPSTestSceneBuilder.BuildCamera(new Vector3(0f, 2f, MansionLayout.Spawns[0][1] - 1.5f), Color.black);
        }

        /// <summary>Ritual objects on the markers and the glue to the expedition. Needs the NetworkManager.</summary>
        private static void BuildRitual()
        {
            foreach (Marker marker in MansionProps.Markers)
            {
                Vector3 at = GameObject.Find("Markers").transform.Find(marker.Name).position;
                if (marker.Name == "MagicCircle") RitualBuilder.AddManaCircle(at);
                else if (marker.Name.StartsWith("SideCircle")) RitualBuilder.AddSideCircle(at);
                else if (marker.Name.StartsWith("Chalk")) RitualBuilder.AddChalk(at + Vector3.up * ChalkLift);
                else if (marker.Name.StartsWith("Candle")) RitualBuilder.AddCandle(at + Vector3.up * CandleLift);
            }

            RitualBuilder.AddManager();
            RitualBuilder.AddHud();
            MansionMagic.Build(); // stones and scanner gates, needs the NetworkManager
            BuildNpcs();
            MapCatalog.Entry map = ExpeditionBuilder.Catalog().maps.Find(e => e.scene == ScenePath);
            var glue = new GameObject("MansionRitual").AddComponent<MansionRitual>();
            if (map == null) return;

            var serialized = new SerializedObject(glue);
            serialized.FindProperty("defaultQuota").intValue = map.baseQuota;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // NPCs on the markers, their NavMesh (draggable props are left out), plus the bats.
        private static void BuildNpcs()
        {
            NpcBuilder.AddNavMesh(SceneryRoots.Select(GameObject.Find).ToArray());
            var batWood = FPSTestSceneBuilder.SaveMaterial(GeneratedDir + "/Materials/Bat.mat", FPSTestSceneBuilder.LitShader(),
                new Color(0.8f, 0.55f, 0.3f));
            foreach (Marker marker in MansionProps.Markers)
            {
                Vector3 at = GameObject.Find("Markers").transform.Find(marker.Name).position;
                if (marker.Name.StartsWith("HunterSpawn")) NpcBuilder.AddHunter(at);
                else if (marker.Name.StartsWith("NpcSpawn")) RopeBuilder.AddTieableToPrefabOf(NpcBuilder.AddWanderer(at));
                else if (marker.Name.StartsWith("Patrol")) NpcBuilder.AddPatrolPoint(at);
                else if (marker.Name.StartsWith("Bat_")) // the FPS test bat; it does not travel between maps
                    FPSTestSceneBuilder.BuildBat(at + Vector3.up * 0.12f, Quaternion.Euler(0f, 0f, 90f), batWood).name = marker.Name;
            }
        }

        private static void BuildRooms()
        {
            Transform house = Group("House");
            const float slab = MansionLayout.SlabThickness;
            foreach (Room room in MansionLayout.Rooms)
            {
                Transform parent = Child(house, room.Name);
                Solid(parent, "Floor", new Box3(room.X0, room.BaseY - slab, room.Z0, room.X1, room.BaseY, room.Z1), room.Floor);
                Solid(parent, "Ceiling", new Box3(room.X0, room.TopY, room.Z0, room.X1, room.TopY + slab, room.Z1), MansionLayout.Ceiling);
                foreach (Box3 wall in MansionGeometry.Walls(room)) Solid(parent, "Wall", wall, room.Wall);
            }

            foreach (Slab s in MansionLayout.Slabs)
                Solid(house.Find(s.Room), "Slab", new Box3(s.X0, s.TopY - s.Thickness, s.Z0, s.X1, s.TopY, s.Z1), MansionLayout.Wood);
        }

        private static void BuildStairs()
        {
            Transform parent = Group("Stairs");
            foreach (Stair s in MansionLayout.Stairs)
            {
                Transform stair = Child(parent, "Stair " + s.Room);
                bool up = s.YTo > s.YFrom;
                float zLow = up ? s.ZFrom : s.ZTo, zHigh = up ? s.ZTo : s.ZFrom;
                float yLow = Mathf.Min(s.YFrom, s.YTo), yHigh = Mathf.Max(s.YFrom, s.YTo);
                int count = Mathf.RoundToInt((yHigh - yLow) / StepRise);
                float rise = (yHigh - yLow) / count, depth = (zHigh - zLow) / count; // depth is negative when climbing towards -z
                float half = s.Width * 0.5f - 0.001f;

                for (int i = 0; i < count; i++)
                {
                    float za = zLow + depth * i, zb = za + depth;
                    float z0 = Mathf.Min(za, zb), z1 = Mathf.Max(za, zb);
                    GameObject step = Solid(stair, "Step " + i, new Box3(s.X - half, yLow, z0, s.X + half, yLow + rise * (i + 0.5f), z1), MansionLayout.Wood);
                    Object.DestroyImmediate(step.GetComponent<Collider>());

                    // Invisible filling under the ramp, so nobody walks in underneath the flight.
                    if (i == 0) continue;
                    var fill = Child(stair, "Fill " + i).gameObject.AddComponent<BoxCollider>();
                    fill.center = new Vector3(s.X, yLow + rise * i * 0.5f, (z0 + z1) * 0.5f);
                    fill.size = new Vector3(half * 2f, rise * i, z1 - z0);
                }

                // The ramp: its top face runs from the low end to the high end.
                var slope = new Vector3(0f, yHigh - yLow, zHigh - zLow);
                Quaternion rotation = Quaternion.LookRotation(slope, Vector3.up);
                const float thickness = 0.2f;
                Transform ramp = Child(stair, "Ramp");
                ramp.SetPositionAndRotation(
                    new Vector3(s.X, (yLow + yHigh) * 0.5f, (zLow + zHigh) * 0.5f) - rotation * Vector3.up * (thickness * 0.5f), rotation);
                ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(s.Width, thickness, slope.magnitude);
            }
        }

        private static void BuildRails()
        {
            Transform parent = Group("Railings");
            BuildStairRails(parent);
            const float height = MansionLayout.RailHeight;
            foreach (float[] r in MansionLayout.Rails.Concat(MansionLayout.LandingRails))
            {
                bool gallery = r.Length == 4; // hall gallery: MansionDecor replaces its look
                float y = (gallery ? 1f : r[4]) * MansionLayout.LevelHeight;
                var from = new Vector3(r[0], y, r[1]);
                var to = new Vector3(r[2], y, r[3]);
                bool alongX = r[1] == r[3];
                float length = Vector3.Distance(from, to);
                Vector3 mid = (from + to) * 0.5f;

                // One collider for the whole run, so nothing slips between the posts.
                Transform rail = Child(parent, gallery ? "Rail" : "Landing rail");
                var box = rail.gameObject.AddComponent<BoxCollider>();
                box.center = mid + Vector3.up * (height * 0.5f);
                box.size = alongX ? new Vector3(length, height, 0.1f) : new Vector3(0.1f, height, length);

                Visual(rail, PrimitiveType.Cube, mid + Vector3.up * (height - 0.05f),
                    alongX ? new Vector3(length, 0.1f, 0.12f) : new Vector3(0.12f, 0.1f, length), MansionLayout.Wood);
                int posts = Mathf.CeilToInt(length / 0.8f);
                for (int i = 0; i <= posts; i++)
                    Visual(rail, PrimitiveType.Cube, Vector3.Lerp(from, to, (float)i / posts) + Vector3.up * ((height - 0.1f) * 0.5f),
                        new Vector3(0.08f, height - 0.1f, 0.08f), MansionLayout.Wood);
            }
        }

        /// <summary>Colliders only; the visible balusters come from MansionDecor.</summary>
        private static void BuildStairRails(Transform parent)
        {
            foreach (Stair s in MansionLayout.Stairs)
            {
                if (!s.Railed) continue;
                Transform rail = Child(parent, "Stair rail");
                foreach (Box3 b in MansionGeometry.StairRails(s))
                {
                    var box = rail.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(b.X0 + b.X1, b.Y0 + b.Y1, b.Z0 + b.Z1) * 0.5f;
                    box.size = new Vector3(b.X1 - b.X0, b.Y1 - b.Y0, b.Z1 - b.Z0);
                }
            }
        }

        private static void BuildLamps()
        {
            Transform parent = Group("Lights");
            uint[] masks = MansionGeometry.LampMasks(MansionLighting.Lamps);
            for (int i = 0; i < MansionLighting.Lamps.Length; i++)
            {
                Lamp lamp = MansionLighting.Lamps[i];
                Transform t = Child(parent, lamp.Room + " light");
                t.position = new Vector3(lamp.X, MansionLayout.Find(lamp.Room).BaseY + lamp.Lift, lamp.Z);
                var light = t.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = lamp.Range;
                light.intensity = lamp.Intensity * MansionLighting.Brightness;
                light.color = Parse(lamp.Color);
                light.shadows = LightShadows.None; // NearLampShadows turns them on for the lamps near the player
                UniversalAdditionalLightData data = light.GetUniversalAdditionalLightData();
                data.renderingLayers = masks[i];   // lights its room and open neighbours only
                data.softShadowQuality = SoftShadowQuality.Low; // the toon shader sharpens the edge anyway
                var serialized = new SerializedObject(data); // the shadow resolution tier has no public setter
                serialized.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium; // 512 px per face
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Gives the scenery the light layers of its room and stores the rooms for RoomLights.</summary>
        private static void BuildRoomLights()
        {
            uint[] lampMasks = MansionGeometry.LampMasks(MansionLighting.Lamps);
            var areas = new RoomArea[MansionLayout.Rooms.Length];
            for (int i = 0; i < areas.Length; i++)
            {
                Room room = MansionLayout.Rooms[i];
                Box3 b = MansionGeometry.ShellOf(room);
                var bounds = new Bounds();
                bounds.SetMinMax(new Vector3(b.X0, b.Y0, b.Z0), new Vector3(b.X1, b.Y1, b.Z1));
                areas[i] = new RoomArea
                {
                    bounds = bounds,
                    mask = MansionGeometry.RoomMask(room.Name, MansionLighting.Lamps, lampMasks),
                    neighbours = MansionLayout.Doors.Where(d => d.A == room.Name || d.B == room.Name)
                        .Select(d => Array.FindIndex(MansionLayout.Rooms, r => r.Name == (d.A == room.Name ? d.B : d.A)))
                        .Distinct().ToArray(),
                };
            }

            Renderer[] scenery = SceneryRoots.SelectMany(name => GameObject.Find(name).GetComponentsInChildren<Renderer>(true)).ToArray();
            foreach (Renderer renderer in scenery)
            {
                int room = RoomLights.RoomAt(areas, renderer.bounds.center);
                if (room < 0) Debug.LogWarning("Mansion: " + renderer.name + " is outside every room, all lamps light it.");
                renderer.renderingLayerMask = room < 0 ? uint.MaxValue : areas[room].mask;
            }

            var lights = new GameObject("RoomLights");
            lights.AddComponent<RoomLights>().Configure(areas, scenery);
            lights.AddComponent<LightFloor>().Configure(Parse(MansionLighting.LightFloor));
            Light[] lamps = GameObject.Find("Lights").GetComponentsInChildren<Light>(); // in MansionLighting order
            lights.AddComponent<NearLampShadows>().Configure(lamps,
                MansionLighting.Lamps.Select(l => Array.FindIndex(MansionLayout.Rooms, r => r.Name == l.Room)).ToArray());
        }

        private static void BuildSpawnPoints()
        {
            Transform parent = Group("SpawnPoints");
            for (int i = 0; i < MansionLayout.Spawns.Length; i++)
            {
                Transform t = Child(parent, "SpawnPoint " + i);
                t.position = new Vector3(MansionLayout.Spawns[i][0], SpawnHeight, MansionLayout.Spawns[i][1]);
                t.gameObject.AddComponent<PlayerSpawnPoint>();
            }
        }

        private static void BuildMarkers()
        {
            Transform parent = Group("Markers");
            foreach (Marker m in MansionProps.Markers)
            {
                float y = m.Name.Contains("Circle") ? MansionLayout.Find(m.Room).BaseY : MansionGeometry.SurfaceY(m.Room, m.X, m.Z);
                Child(parent, m.Name).position = new Vector3(m.X, y, m.Z);
            }
        }

        // ---- helpers ----

        private static Transform Group(string name) => new GameObject(name).transform;

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Never moves: batched and used for occlusion culling. No lighting is baked.</summary>
        private static void MarkStatic(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go,
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

        /// <summary>A static box with a collider filling the given corners.</summary>
        private static GameObject Solid(Transform parent, string name, Box3 b, string color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((b.X0 + b.X1) * 0.5f, (b.Y0 + b.Y1) * 0.5f, (b.Z0 + b.Z1) * 0.5f);
            go.transform.localScale = new Vector3(b.X1 - b.X0, b.Y1 - b.Y0, b.Z1 - b.Z0);
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            MarkStatic(go);
            return go;
        }

        /// <summary>A primitive without collider; position and size are local to the parent.</summary>
        private static GameObject Visual(Transform parent, PrimitiveType type, Vector3 position, Vector3 size, string color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            if (type == PrimitiveType.Cylinder) size.y *= 0.5f; // the primitive cylinder is 2 tall
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            return go;
        }

        private static Material Mat(string color)
        {
            if (!Materials.TryGetValue(color, out Material mat))
                Materials[color] = mat = FPSTestSceneBuilder.SaveMaterial(
                    GeneratedDir + "/Materials/C" + color.Substring(1) + ".mat", FPSTestSceneBuilder.LitShader(), Parse(color));
            return mat;
        }

        private static Color Parse(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out Color color) ? color : throw new ArgumentException("Bad colour: " + hex);
    }
}
