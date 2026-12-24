// Tools/Proximity Voice/Export Package: writes Builds/ProximityVoice-<version>.unitypackage with Assets/ProximityVoice only.
// Batch mode: -batchmode -quit -executeMethod ProximityVoice.EditorTools.PackageExporter.Export
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProximityVoice.EditorTools
{
    public static class PackageExporter
    {
        private const string OutputFolder = "Builds";
        private const string GameName = "Friend" + "Sloppy"; // split so that this file does not match itself

        [MenuItem("Tools/Proximity Voice/Export Package")]
        public static void Export()
        {
            string output = $"{OutputFolder}/ProximityVoice-{ModuleInfo.Version}.unitypackage";
            if (File.Exists(output))
                throw new InvalidOperationException($"{output} already exists. Raise ModuleInfo.Version, or delete the file first.");

            string[] gameRefs = Files("*.cs").Concat(Files("*.asmdef")).Where(f => File.ReadAllText(f).Contains(GameName)).ToArray();
            if (gameRefs.Length > 0)
                throw new InvalidOperationException($"Module code must not reference {GameName}: {string.Join(", ", gameRefs)}");

            WriteFileList();

            // FMOD defines no symbol, so only the packaged asmdefs wait for one (added by Setup); the source project needs none.
            var originals = new Dictionary<string, string>();
            try
            {
                foreach (string asmdef in Files("*.asmdef"))
                {
                    string text = File.ReadAllText(asmdef);
                    if (!text.Contains("\"MIRROR\"") || text.Contains(ModuleInfo.FmodSymbol)) continue;
                    originals.Add(asmdef, text);
                    File.WriteAllText(asmdef, text.Replace("\"MIRROR\"", $"\"MIRROR\", \"{ModuleInfo.FmodSymbol}\""));
                }
                Directory.CreateDirectory(OutputFolder);
                AssetDatabase.ExportPackage(ModuleInfo.Root, output, ExportPackageOptions.Recurse);
            }
            finally
            {
                foreach (KeyValuePair<string, string> original in originals) File.WriteAllText(original.Key, original.Value);
            }

            if (!File.Exists(output)) throw new IOException($"Unity did not write {output}, see the console.");
            Debug.Log($"[ProximityVoice] exported {output}. Commit {ModuleInfo.FileList} if it changed.");
        }

        private static IEnumerable<string> Files(string pattern) =>
            Directory.GetFiles(ModuleInfo.Root, pattern, SearchOption.AllDirectories).Select(f => f.Replace('\\', '/'));

        // Current files with their guid, plus every path an earlier list had that is gone now (Setup shows those).
        private static void WriteFileList()
        {
            if (!File.Exists(ModuleInfo.FileList))
            {
                File.WriteAllText(ModuleInfo.FileList, "");
                AssetDatabase.ImportAsset(ModuleInfo.FileList);
            }

            int root = ModuleInfo.Root.Length + 1;
            var current = Files("*").Where(f => !f.EndsWith(".meta")).ToDictionary(f => f.Substring(root), AssetDatabase.AssetPathToGUID);
            var removed = File.ReadAllLines(ModuleInfo.FileList)
                .Where(l => l.Length > 2 && l[0] != '#')
                .Select(l => l.Substring(l.StartsWith("- ") ? 2 : 33))
                .Where(p => !current.ContainsKey(p))
                .Distinct()
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            var lines = new List<string> { "# Written by Export. \"guid path\" = file of this version, \"- path\" = removed since an earlier one." };
            lines.AddRange(current.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Value + " " + p.Key));
            lines.AddRange(removed.Select(p => "- " + p));
            File.WriteAllText(ModuleInfo.FileList, string.Join("\n", lines) + "\n");
            AssetDatabase.ImportAsset(ModuleInfo.FileList);
        }
    }
}
