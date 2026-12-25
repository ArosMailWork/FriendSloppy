// Bakes the lamp shadows of the generated mansion scene (menu or -executeMethod), a separate step after building it.
// Lamp light stays realtime (same toon bands); only shadows are stored (Shadowmask mode).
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

        private const float LampSoftness = 0.05f;   // metres, radius of a lamp: small = sharp shadow edges
        private const float TexelsPerMetre = 16f;   // shadow resolution; 24 took ~15 min on a house half this size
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

            var bakeRoot = new GameObject(BakeRoot);
            bakeRoot.AddComponent<LightProbeGroup>().probePositions = ProbePositions().ToArray();
            Lightmapping.lightingSettings = Settings();
            EditorSceneManager.SaveScene(scene); // the lighting data is written to a folder next to the saved scene

            // Unity hands out the 4 shadow channels in its own order, so a planned lamp can still end up fully baked
            // (smooth light). Then give up the shadow of the least important lamp in its way and bake again.
            var givenUp = new HashSet<int>();
            int[] channels = null;
            string failure = "Lightmapping.Bake did not finish, see the log above.";
            try
            {
                while (true)
                {
                    channels = MansionGeometry.ShadowChannels(MansionLighting.Lamps, givenUp);
                    SetLamps(lamps, channels);
                    EditorSceneManager.SaveScene(scene);
                    if (!Lightmapping.Bake() || LightmapSettings.lightmaps.Length == 0 || LightmapSettings.lightmaps[0].shadowMask == null
                        || LightmapSettings.lightProbes == null || LightmapSettings.lightProbes.count == 0) break;

                    int drop = LampToGiveUp(lamps, channels);
                    if (drop < 0)
                    {
                        failure = null;
                        break;
                    }

                    Debug.Log("Mansion bake: no channel left, retrying without the shadow of lamp " + drop + " " + lamps[drop].name);
                    givenUp.Add(drop);
                }
            }
            finally
            {
                if (failure != null) SetLamps(lamps, null);
                // The toon shader reads the baked shadows only, so URP must not spend time on shadow maps for these lamps.
                else
                    for (int i = 0; i < lamps.Length; i++)
                        if (channels[i] >= 0) lamps[i].shadowStrength = 0f;

                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }

            return failure == null
                ? "OK: mansion baked, " + LightmapSettings.lightmaps.Length + " lightmap(s), " + LightmapSettings.lightProbes.count
                    + " probes. " + Summary(lamps)
                : "FAILED: " + failure + " Lamps are unbaked again.";
        }

        /// <summary>-1 when every planned lamp got its shadow channel; else the lamp to leave out of the next bake.</summary>
        private static int LampToGiveUp(Light[] lamps, int[] channels)
        {
            bool Ok(int i)
            {
                LightBakingOutput o = lamps[i].bakingOutput;
                return o.isBaked && o.lightmapBakeType == LightmapBakeType.Mixed
                    && o.mixedLightingMode == MixedLightingMode.Shadowmask && o.occlusionMaskChannel >= 0;
            }

            List<int> order = MansionGeometry.ShadowPriority(MansionLighting.Lamps);
            int failed = order.FindIndex(i => channels[i] >= 0 && !Ok(i));
            if (failed < 0) return -1;

            int lamp = order[failed];
            List<int> near = order.Where(i => i != lamp && channels[i] >= 0 && Ok(i)
                && MansionGeometry.LampsOverlap(MansionLighting.Lamps[i], MansionLighting.Lamps[lamp])).ToList();
            // Leaving out a lamp that holds its channel alone frees that channel.
            int alone = near.FindLastIndex(i => near.Count(j =>
                lamps[j].bakingOutput.occlusionMaskChannel == lamps[i].bakingOutput.occlusionMaskChannel) == 1);
            return alone >= 0 && order.IndexOf(near[alone]) > failed ? near[alone] : lamp;
        }

        private static string Summary(Light[] lamps)
        {
            var lines = lamps.Select((l, i) => "\n  " + i + " " + l.name + " at " + l.transform.position + ": "
                + (l.lightmapBakeType == LightmapBakeType.Mixed ? "shadow channel " + l.bakingOutput.occlusionMaskChannel : "no shadow"));
            return lamps.Length + " realtime lamps, " + lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed)
                + " with baked shadows." + string.Concat(lines);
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

        /// <summary>Lamps with a shadow channel become Mixed; the others stay as built. channels == null undoes it.</summary>
        private static void SetLamps(Light[] lamps, int[] channels)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                bool mixed = channels != null && channels[i] >= 0;
                Light light = lamps[i];
                light.lightmapBakeType = mixed ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;
                light.shadows = mixed || MansionLighting.Lamps[i].Shadows ? LightShadows.Soft : LightShadows.None;
                light.shadowStrength = 1f; // the lightmapper needs it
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
            settings.mixedBakeMode = MixedLightingMode.Shadowmask;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.directionalityMode = LightmapsMode.NonDirectional; // the toon shader reads colour only
            settings.lightmapResolution = TexelsPerMetre;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 64;
            settings.indirectSampleCount = 8; // bounce light is not shown: the toon look has none
            settings.environmentSampleCount = 8;
            settings.maxBounces = 0;
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
