using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Does every mesh a scene file points at still exist? Read from the saved files, so no scene is opened and it can run at the end of a build.
    /// A build that deletes and remakes a mesh file gives its meshes new ids, and whatever was built earlier from that file has lost them with no
    /// error (Chapter 4's scene lost 96 that way when its tile was built after it, 2026-11-05). Nothing is changed or saved.
    /// </summary>
    public static class MeshRefChecks
    {
        const string k_Ch4Scene = "Assets/_Project/Scenes/Ch4_CowardlyLion.unity";

        static readonly Regex k_Ref = new(@"\{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: \d+\}", RegexOptions.Compiled);

        [MenuItem("YBR/Check/Mesh References (scenes and tiles)")]
        public static void Menu()
        {
            var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" }).Select(AssetDatabase.GUIDToAssetPath);
            Report(scenes);
        }

        /// <summary>Both of Chapter 4's files: each build calls this, so a build that breaks the other one says so at once.</summary>
        public static void Ch4AfterBuild() => Report(new[] { k_Ch4Scene, TileExport.TilePath(4) });

        static void Report(IEnumerable<string> scenes)
        {
            var known = new Dictionary<string, HashSet<long>>();
            var lines = new List<string>();
            int broken = 0;
            foreach (string scene in scenes)
            {
                if (!File.Exists(scene))
                    continue;
                int found = Broken(scene, known, out int meshes, out string example);
                broken += found;
                lines.Add($"{Path.GetFileNameWithoutExtension(scene)} {found} of {meshes}{example}");
            }
            string text = $"[YBR] Mesh refs: {broken} broken | " + string.Join(" | ", lines);
            if (broken > 0)
                Debug.LogError(text);
            else
                Debug.Log(text);
        }

        static int Broken(string scene, Dictionary<string, HashSet<long>> known, out int meshes, out string example)
        {
            int broken = 0;
            meshes = 0;
            example = "";
            foreach (string line in File.ReadLines(scene))
            {
                if (!line.Contains("m_Mesh: "))
                    continue;
                var match = k_Ref.Match(line);
                // Unity's own primitives live in its built-in files, which no build can remake.
                if (!match.Success || match.Groups[2].Value.StartsWith("0000000000000000"))
                    continue;
                meshes++;
                string path = AssetDatabase.GUIDToAssetPath(match.Groups[2].Value);
                if (path.Length > 0 && File.Exists(path) && Ids(path, known).Contains(long.Parse(match.Groups[1].Value)))
                    continue;
                broken++;
                if (example.Length == 0)
                    example = $" (first: {(path.Length > 0 ? path : match.Groups[2].Value)} id {match.Groups[1].Value})";
            }
            return broken;
        }

        static HashSet<long> Ids(string path, Dictionary<string, HashSet<long>> known)
        {
            if (known.TryGetValue(path, out var ids))
                return ids;
            ids = new HashSet<long>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id))
                    ids.Add(id);
            return known[path] = ids;
        }
    }
}
