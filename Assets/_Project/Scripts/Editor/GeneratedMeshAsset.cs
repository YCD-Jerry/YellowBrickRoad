using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Meshes a builder makes, saved into one .asset so that each keeps its sub-asset (and its fileID) from one rebuild to the next:
    /// a mesh already in the asset under the same name is overwritten in place, a new one is added, and those not put this time
    /// are reported (and kept) at <see cref="Finish"/>. Deleting and recreating the asset gave every mesh a new fileID on each rebuild, so a
    /// scene built earlier (or committed without the new asset) pointed at nothing: Chapter 8's rebuild took Chapter 6's far forest
    /// and fountain water away (N-287, 2026-11-11). Names must be unique within one asset.
    /// </summary>
    public sealed class GeneratedMeshAsset
    {
        readonly string m_Path;
        readonly Dictionary<string, Mesh> m_Existing = new();
        readonly HashSet<string> m_Put = new();
        bool m_Exists;

        public GeneratedMeshAsset(string path)
        {
            m_Path = path;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Mesh m && !m_Existing.ContainsKey(m.name))
                    m_Existing[m.name] = m;
            // A file left from before, with something other than meshes as its main object, is started afresh.
            m_Exists = AssetDatabase.LoadMainAssetAtPath(path) is Mesh;
            if (!m_Exists && AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
                m_Existing.Clear();
            }
        }

        /// <summary>The mesh to use from now on: the saved one, with <paramref name="mesh"/>'s data (which is then destroyed), or <paramref name="mesh"/> itself, now saved.</summary>
        public Mesh Put(Mesh mesh)
        {
            if (!m_Put.Add(mesh.name))
                Debug.LogError($"[YBR] {m_Path}: two meshes named {mesh.name}; the second gets a new fileID each rebuild");
            if (m_Existing.TryGetValue(mesh.name, out var saved) && saved != null && saved != mesh)
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(saved);
                return saved;
            }
            if (!m_Exists)
            {
                AssetDatabase.CreateAsset(mesh, m_Path);
                m_Exists = true;
            }
            else
                AssetDatabase.AddObjectToAsset(mesh, m_Path);
            m_Existing[mesh.name] = mesh;
            return mesh;
        }

        /// <summary>
        /// Saves the asset. Meshes from an earlier rebuild that were not put this time are only reported, unless <paramref name="removeUnused"/>:
        /// two scenes share some of these assets (Chapters 6 and 8), and a mesh one of them did not put may be one the other still uses.
        /// </summary>
        public void Finish(bool removeUnused = false)
        {
            var main = AssetDatabase.LoadMainAssetAtPath(m_Path);
            var unused = new List<string>();
            foreach (var pair in m_Existing)
                if (!m_Put.Contains(pair.Key) && pair.Value != null && pair.Value != main)
                {
                    unused.Add(pair.Key);
                    if (removeUnused)
                    {
                        AssetDatabase.RemoveObjectFromAsset(pair.Value);
                        Object.DestroyImmediate(pair.Value, true);
                    }
                }
            if (unused.Count > 0)
                Debug.LogWarning($"[YBR] {m_Path}: {unused.Count} meshes from an earlier rebuild not put this time, {(removeUnused ? "removed" : "kept")}: {string.Join(", ", unused)}");
            AssetDatabase.SaveAssets();
        }
    }
}
