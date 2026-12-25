// Bakes the lighting of the generated mansion scene (menu or -executeMethod), a separate step after building it.
// A new piece of static scenery only has to sit under one of StaticRoots. See .claude/features/toon-baking.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mirror;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static class MansionBake
    {
        private const string SettingsPath = "Assets/FriendSloppy/Samples/Mansion/Generated/MansionLighting.lighting";
        private const string BakeRoot = "BakedLighting";
        private static readonly string[] StaticRoots = { "House", "Stairs", "Railings", "Furniture", "Decor" };

        private const float LampBoost = 1.3f;       // baked lamps vs realtime: the banded realtime light reads brighter
        private const float LampSoftness = 0.2f;    // metres, radius of a lamp for soft baked shadows
        private const float TexelsPerMetre = 12f;   // lightmap resolution
        private const float SmallSize = 0.2f;       // renderers thinner than this on two axes are lit by probes
        private const float ProbeSpacing = 2.5f;    // metres between probes on the floor plan
        private const float ProbeWallGap = 0.4f;    // keeps probes out of the walls
        private static readonly float[] ProbeHeights = { 0.4f, 1.7f, 2.8f }; // above each floor

        [MenuItem("Tools/FriendSloppy/Bake Mansion Lighting")]
        private static void BakeFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string report = Bake();
            if (report.StartsWith("OK")) Debug.Log(report);
            else Debug.LogError(report);
        }

        /// <summary>Batch mode entry (-executeMethod, without -nographics): exit code 1 when the bake failed.</summary>
        public static void BakeBatch()
        {
            bool ok = false;
            try
            {
                string report = Bake();
                ok = report.StartsWith("OK");
                if (ok) Debug.Log(report);
                else Debug.LogError(report);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Opens the built mansion scene, bakes it and saves it. The report starts with "OK" on success.</summary>
        public static string Bake()
        {
            if (!File.Exists(MansionSceneBuilder.ScenePath))
                return "FAILED: " + MansionSceneBuilder.ScenePath + " is missing. Run Tools/FriendSloppy/Build Mansion Scene first.";

            Scene scene = EditorSceneManager.OpenScene(MansionSceneBuilder.ScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            Light[] lamps = roots.Where(r => r.name == "Lights").SelectMany(r => r.GetComponentsInChildren<Light>()).ToArray();
            if (lamps.Length != MansionLighting.Lamps.Length)
                return "FAILED: the scene's lamps do not match MansionLighting. Rebuild the mansion scene.";

            foreach (GameObject old in roots.Where(r => r.name == BakeRoot)) Object.DestroyImmediate(old);
            string problem = MarkStatic(scene);
            if (problem != null) return "FAILED: " + problem;

            SetLamps(lamps, true);
            var bakeRoot = new GameObject(BakeRoot);
            bakeRoot.AddComponent<LightProbeGroup>().probePositions = ProbePositions().ToArray();
            Lightmapping.lightingSettings = Settings();
            EditorSceneManager.SaveScene(scene); // the lighting data is written to a folder next to the saved scene

            bool baked = false;
            try
            {
                baked = Lightmapping.Bake() && LightmapSettings.lightmaps.Length > 0
                    && LightmapSettings.lightProbes != null && LightmapSettings.lightProbes.count > 0;
                if (baked) bakeRoot.AddComponent<ToonBakedProbes>();
            }
            finally
            {
                if (!baked) SetLamps(lamps, false); // an unbaked Baked lamp gives no light at all
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }

            return baked
                ? "OK: mansion baked, " + LightmapSettings.lightmaps.Length + " lightmap(s), " + LightmapSettings.lightProbes.count + " probes."
                : "FAILED: Lightmapping.Bake produced no lightmaps or probes, see the log above. Lamps are realtime again.";
        }

        /// <summary>Probe grid for every level of every room, leaving out points buried in solid geometry.</summary>
        public static List<Vector3> ProbePositions()
        {
            var positions = new List<Vector3>();
            foreach (Room room in MansionLayout.Rooms)
                for (int level = 0; level < room.Levels; level++)
                    foreach (float height in ProbeHeights)
                        foreach (float x in Line(room.X0, room.X1))
                        foreach (float z in Line(room.Z0, room.Z1))
                        {
                            var at = new Vector3(x, room.BaseY + level * MansionLayout.LevelHeight + height, z);
                            if (!Buried(at)) positions.Add(at);
                        }

            return positions;
        }

        private static IEnumerable<float> Line(float from, float to)
        {
            from += ProbeWallGap;
            to -= ProbeWallGap;
            int count = Mathf.Max(2, Mathf.CeilToInt((to - from) / ProbeSpacing) + 1);
            for (int i = 0; i < count; i++) yield return Mathf.Lerp(from, to, (float)i / (count - 1));
        }

        private static bool Buried(Vector3 p)
        {
            foreach (Slab s in MansionLayout.Slabs)
                if (p.x >= s.X0 && p.x <= s.X1 && p.z >= s.Z0 && p.z <= s.Z1 && p.y <= s.TopY && p.y >= s.TopY - s.Thickness)
                    return true;

            foreach (Piece piece in MansionFurniture.Pieces)
            {
                Box3 box = MansionGeometry.BoxOf(piece);
                if (box.ContainsXZ(p.x, p.z) && p.y >= box.Y0 && p.y <= box.Y1) return true;
            }

            foreach (Stair s in MansionLayout.Stairs)
            {
                float t = Mathf.InverseLerp(s.ZFrom, s.ZTo, p.z);
                bool along = p.z >= Mathf.Min(s.ZFrom, s.ZTo) && p.z <= Mathf.Max(s.ZFrom, s.ZTo);
                if (along && Mathf.Abs(p.x - s.X) <= s.Width * 0.5f
                    && p.y >= Mathf.Min(s.YFrom, s.YTo) && p.y <= Mathf.Lerp(s.YFrom, s.YTo, t) + 0.2f)
                    return true;
            }

            return false;
        }

        /// <summary>Only scenery under StaticRoots takes part in the bake. Returns an error text or null.</summary>
        private static string MarkStatic(Scene scene)
        {
            var unwrapped = new HashSet<Mesh>();
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                bool scenery = StaticRoots.Contains(root.name)
                    && go.GetComponentInParent<NetworkIdentity>(true) == null && go.GetComponentInParent<Rigidbody>(true) == null;
                GameObjectUtility.SetStaticEditorFlags(go,
                    scenery ? flags | StaticEditorFlags.ContributeGI : flags & ~StaticEditorFlags.ContributeGI);
                if (!scenery || !go.TryGetComponent(out MeshRenderer renderer) || !go.TryGetComponent(out MeshFilter filter)
                    || filter.sharedMesh == null) continue;

                BakeEmission(renderer);
                Vector3 size = renderer.bounds.size;
                float middle = size.x + size.y + size.z - Mathf.Max(size.x, size.y, size.z) - Mathf.Min(size.x, size.y, size.z);
                renderer.receiveGI = middle < SmallSize ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;

                Mesh mesh = filter.sharedMesh;
                if (middle < SmallSize || !unwrapped.Add(mesh)) continue;
                string path = AssetDatabase.GetAssetPath(mesh);
                if (path.StartsWith("Library/")) continue; // built-in primitives ship with lightmap UVs
                if (AssetImporter.GetAtPath(path) is ModelImporter)
                {
                    if (mesh.uv2.Length == 0) return path + " has no lightmap UVs: enable 'Generate Lightmap UVs' in its import settings.";
                    continue;
                }

                // Generated and combined meshes: always unwrap, combining copies overlapping UVs from the parts.
                Unwrapping.GenerateSecondaryUVSet(mesh);
                if (mesh.uv2.Length != mesh.vertexCount) return "could not generate lightmap UVs for mesh '" + mesh.name + "' on " + go.name;
                EditorUtility.SetDirty(mesh);
            }

            return null;
        }

        /// <summary>A new material counts as "emission is black" for the lightmapper until told otherwise.</summary>
        private static void BakeEmission(Renderer renderer)
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null || !material.HasProperty("_EmissionStrength") || material.GetFloat("_EmissionStrength") <= 0f) continue;
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                EditorUtility.SetDirty(material);
            }
        }

        /// <summary>The builder creates the lamps in table order. Intensity comes from the table, so re-baking never stacks.</summary>
        private static void SetLamps(Light[] lamps, bool baked)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                Lamp data = MansionLighting.Lamps[i];
                Light light = lamps[i];
                light.lightmapBakeType = baked ? LightmapBakeType.Baked : LightmapBakeType.Realtime;
                light.intensity = data.Intensity * MansionLighting.Brightness * (baked ? LampBoost : 1f);
                // Baked shadows cost nothing at runtime, so every lamp gets them and light stops at walls.
                light.shadows = baked || data.Shadows ? LightShadows.Soft : LightShadows.None;
                light.shadowRadius = LampSoftness;
                EditorUtility.SetDirty(light);
            }
        }

        private static LightingSettings Settings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.directionalityMode = LightmapsMode.NonDirectional; // the toon shader reads colour only
            settings.lightmapResolution = TexelsPerMetre;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 64;
            settings.indirectSampleCount = 512;
            settings.environmentSampleCount = 32;
            settings.maxBounces = 2;
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
