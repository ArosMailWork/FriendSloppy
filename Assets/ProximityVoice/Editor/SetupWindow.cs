// Tools/Proximity Voice/Setup: what the module needs, what is installed, and the buttons that fix what is missing.
// This assembly must reference none of UniVoice, Mirror or FMOD, so it opens when they are absent.
// A new requirement = one more row in OnGUI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEngine;

namespace ProximityVoice.EditorTools
{
    public class SetupWindow : EditorWindow
    {
        private const string Package = "com.adrenak.univoice", PackageVersion = "4.12.0";
        private const string RegistryName = "npmjs", RegistryUrl = "https://registry.npmjs.org", Scope = "com.adrenak";
        private const string Manifest = "Packages/manifest.json";

        private Vector2 _scroll;

        [MenuItem("Tools/Proximity Voice/Setup")]
        public static void Open() => GetWindow<SetupWindow>("Proximity Voice").minSize = new Vector2(440f, 320f);

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("Proximity Voice " + ModuleInfo.Version, EditorStyles.boldLabel);

            var univoice = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + Package);
            Row("UniVoice", univoice != null, univoice?.version, "Click the button below.");
            if (univoice == null && GUILayout.Button("Add UniVoice " + PackageVersion + " to " + Manifest)) AddUniVoice();

            string mirror = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName("Mirror");
            Row("Mirror", mirror != null, MirrorVersion(mirror), "Import Mirror from the Asset Store.");

            bool fmod = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName("FMODUnity") != null;
            Row("FMOD for Unity", fmod, FmodVersion(), "Import FMOD for Unity from the Asset Store.");
            FmodSymbolRow(fmod);

            EditorGUILayout.Space();
            ObsoleteFiles();

            EditorGUILayout.Space();
            if (GUILayout.Button("Open README"))
                AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<TextAsset>(ModuleInfo.Root + "/README.md"));
            EditorGUILayout.EndScrollView();
        }

        private static void Row(string name, bool found, string version, string fix) =>
            EditorGUILayout.HelpBox(found ? $"{name}: OK {version}" : $"{name}: missing. {fix}",
                found ? MessageType.Info : MessageType.Warning);

        private static void AddUniVoice()
        {
            if (!EditorUtility.DisplayDialog("Proximity Voice",
                    $"Add {Package} {PackageVersion} and the scoped registry {RegistryUrl} (scope {Scope}) to {Manifest}?\n" +
                    "Other entries are kept.", "Add", "Cancel")) return;
            try
            {
                string old = File.ReadAllText(Manifest);
                string text = ManifestJson.AddPackage(old, Package, PackageVersion, RegistryName, RegistryUrl, Scope);
                if (text != old) File.WriteAllText(Manifest, text);
                UnityEditor.PackageManager.Client.Resolve();
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is UnauthorizedAccessException)
            {
                EditorUtility.DisplayDialog("Proximity Voice", $"Could not change {Manifest}: {e.Message}\n" +
                    "Add the entries by hand (see README).", "OK");
            }
        }

        // The packaged asmdefs wait for this symbol because FMOD defines none of its own. The source project has no such constraint.
        private static void FmodSymbolRow(bool fmod)
        {
            if (!File.Exists(ModuleInfo.RuntimeAsmdef) || !File.ReadAllText(ModuleInfo.RuntimeAsmdef).Contains(ModuleInfo.FmodSymbol)) return;

            NamedBuildTarget current = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            bool set = Symbols(current).Contains(ModuleInfo.FmodSymbol);
            Row("Module switched on", set && fmod, "", fmod ? "Click the button below." : "FMOD is needed first.");
            if (fmod && !set && GUILayout.Button("Enable module (add " + ModuleInfo.FmodSymbol + ")")) SetSymbol(current, true);
            if (!fmod && set && GUILayout.Button("Remove " + ModuleInfo.FmodSymbol)) SetSymbol(current, false);
        }

        private static List<string> Symbols(NamedBuildTarget target) =>
            PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Where(s => s.Length > 0).ToList();

        private static void SetSymbol(NamedBuildTarget current, bool add)
        {
            if (!EditorUtility.DisplayDialog("Proximity Voice",
                    $"{(add ? "Add" : "Remove")} the define symbol {ModuleInfo.FmodSymbol} in Project Settings > Player?", "OK", "Cancel")) return;
            // All common targets, so switching platform later does not silently switch the module off.
            foreach (NamedBuildTarget target in new[] { current, NamedBuildTarget.Standalone, NamedBuildTarget.Server,
                         NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL }.Distinct())
            {
                List<string> symbols = Symbols(target);
                symbols.Remove(ModuleInfo.FmodSymbol);
                if (add) symbols.Add(ModuleInfo.FmodSymbol);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
            }
        }

        private static string MirrorVersion(string asmdef)
        {
            // Mirror keeps version.txt in its root folder, one or two levels above Mirror.asmdef.
            for (string dir = asmdef == null ? null : Path.GetDirectoryName(asmdef); !string.IsNullOrEmpty(dir); dir = Path.GetDirectoryName(dir))
                if (File.Exists(Path.Combine(dir, "version.txt"))) return File.ReadAllText(Path.Combine(dir, "version.txt")).Trim();
            return "";
        }

        private static string FmodVersion()
        {
            // 0x00020236 = 2.02.36
            object number = Type.GetType("FMOD.VERSION, FMODUnity")?.GetField("number")?.GetRawConstantValue();
            return number is int n ? $"{n >> 16:x}.{(n >> 8) & 0xff:x2}.{n & 0xff:x2}" : "";
        }

        // Importing an update never deletes files, so list those a newer version no longer has. Nothing is deleted here.
        private static void ObsoleteFiles()
        {
            if (!File.Exists(ModuleInfo.FileList)) return;
            string[] lines = File.ReadAllLines(ModuleInfo.FileList);
            // "guid path" = file of this version, "- path" = removed in some version. A moved file keeps its guid (and, in an
            // updated project, its old path), so it is not obsolete.
            var current = new HashSet<string>(lines.Where(l => l.Length > 33 && l[32] == ' ').Select(l => l.Substring(0, 32)));
            string[] obsolete = lines.Where(l => l.StartsWith("- ")).Select(l => ModuleInfo.Root + "/" + l.Substring(2))
                .Where(p => File.Exists(p) && !current.Contains(AssetDatabase.AssetPathToGUID(p))).ToArray();
            if (obsolete.Length == 0) return;

            EditorGUILayout.HelpBox("Left over from an older version. Check them and delete them yourself:", MessageType.Warning);
            foreach (string path in obsolete)
                if (GUILayout.Button(path, EditorStyles.linkLabel)) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path));
        }
    }
}
