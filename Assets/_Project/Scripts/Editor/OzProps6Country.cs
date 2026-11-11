using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The country before the Emerald City (the commander, 2026-11-05: the first sight of the city stood on a bare green
    /// and the old pack's trees): the shared forest (ForestPlanting.cs) as Chapters 1-5, its undergrowth and mossy stones
    /// where she can walk, whole trees past the boundary and merged shells beyond them. The city is the 建模 session's and
    /// isn't touched. Solid: trunks, shrubs, logs, stumps and stones where she can walk. Past the boundary nothing is solid.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        static void BuildCh6Woods(Transform parent, System.Func<Vector3, bool> bare, int seed)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            var trees = new GameObject("Trees").transform;
            trees.SetParent(root);
            var forest = new Forest(trees, seed, (x, z) => OnGround6(x, z).y, new[] { s_Ch6Road }, bare);
            // Thin near the road (the view of the walls), thicker toward the edges; none in the line to the gate.
            int planted = 0;
            for (float z = -66f; z <= -14f; z += 5.5f)
                for (float x = -56f; x <= 56f; x += 5.5f)
                {
                    var p = new Vector3(x + Range(-2f, 2f), 0f, z + Range(-2f, 2f));
                    if (bare(p) || Mathf.Abs(p.x) < 9f)
                        continue;
                    float keep = Mathf.InverseLerp(10f, 40f, Mathf.Abs(p.x)) * 0.6f + Mathf.InverseLerp(-20f, -60f, p.z) * 0.4f;
                    if (R() > 0.15f + 0.7f * keep)
                        continue;
                    if (forest.Tree(p, Range(0.85f, 1.2f)) != null)
                        planted++;
                }
            forest.Understorey(new Vector2(-56f, -66f), new Vector2(56f, -8f), 180, p => Mathf.Abs(p.x) < 6f);
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(Range(-54f, 54f), 0f, Range(-64f, -10f));
                if (bare(p) || forest.FromRoad(p) < 4f)
                    continue;
                float across = Range(0.8f, 2.2f);
                var rock = MossyRock(rocks, OnGround6(p.x, p.z), across, Range(0f, 360f));
                if (rock != null)
                    rock.transform.position = OnGround6(p.x, p.z) + Vector3.down * 0.2f * across;
            }
            Debug.Log($"[YBR] Chapter 6 country: {planted} trees where she walks");
            if (City2Ready)
                BuildCh6FarForest(parent, seed + 1);
        }

        /// <summary>Past the boundary, only ever seen: whole trees close by, not solid; further out their far shells merged, in blocks the view can cull.</summary>
        static void BuildCh6FarForest(Transform parent, int seed)
        {
            var root = new GameObject("FarForest").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            // A way cut for the road going on south behind her (the user, N-106), wider the farther off.
            bool OnBackRoad(float x, float z) => z < -60f && YBR.Gameplay.OzLand.DistanceToPolyline(new Vector2(x, z), s_Ch6Road, out _) < 4.5f + (-60f - z) * 0.03f;
            var forest = new Forest(root, seed, (x, z) => OnGround6(x, z).y, null, null);
            int whole = 0;
            for (float z = -130f; z <= -8f; z += 5.5f)
                for (float x = -125f; x <= 125f; x += 5.5f)
                {
                    float px = x + Range(-2f, 2f), pz = z + Range(-2f, 2f);
                    if ((Mathf.Abs(px) < 60f && pz > -71f) || OnBackRoad(px, pz))
                        continue;
                    var tree = forest.Tree(new Vector3(px, 0f, pz), Range(0.95f, 1.5f));
                    if (tree == null)
                        continue;
                    foreach (var solid in tree.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(solid);
                    whole++;
                }
            var piles = new Dictionary<(Material, int, int), (List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)>();
            int merged = 0;
            for (float z = -200f; z <= 215f; z += 10f)
                for (float x = -255f; x <= 255f; x += 10f)
                {
                    float px = x + Range(-3f, 3f), pz = z + Range(-3f, 3f);
                    bool nearRows = Mathf.Abs(px) < 126f && pz > -131f && pz < -7f;
                    bool city = Mathf.Abs(px) < 150f && pz >= -7f;
                    if (nearRows || city || OnBackRoad(px, pz))
                        continue;
                    var tree = forest.Tree(new Vector3(px, 0f, pz), Range(1.1f, 1.9f));
                    if (tree == null)
                        continue;
                    var far = tree.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith(Mathf.Abs(px) < 170f && pz > -170f && pz < 60f ? "_LOD1" : "_LOD2"));
                    var look = far != null ? far.GetComponent<Renderer>().sharedMaterial : null;
                    // One tint of each model out here (the fog takes the difference): each tint would be a draw in every block.
                    if (look != null && !look.name.EndsWith("_A"))
                        look = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GetAssetPath(look).Replace(look.name + ".mat", look.name.Substring(0, look.name.LastIndexOf('_')) + "_A.mat")) ?? look;
                    if (far != null && look != null)
                    {
                        var key = (look, Mathf.FloorToInt(px / 80f), Mathf.FloorToInt(pz / 80f));
                        if (!piles.TryGetValue(key, out var pile))
                            piles[key] = pile = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                        var toWorld = far.transform.localToWorldMatrix;
                        int start = pile.v.Count;
                        var source = far.sharedMesh;
                        pile.v.AddRange(source.vertices.Select(v => toWorld.MultiplyPoint3x4(v)));
                        pile.n.AddRange(source.normals.Select(v => toWorld.MultiplyVector(v).normalized));
                        pile.u.AddRange(source.uv);
                        pile.t.AddRange(source.triangles.Select(i => start + i));
                        merged++;
                    }
                    tree.SetActive(false);
                    Object.DestroyImmediate(tree);
                }
            const string path = "Assets/_Project/Art/Graybox/Ch6_FarForest.asset";
            // Rebuilt in place (GeneratedMeshAsset): Chapter 8 builds this same forest, and a fresh asset each time left the other chapter's scene with no far trees (N-287).
            var saved = new GeneratedMeshAsset(path);
            int part = 0;
            foreach (var pair in piles)
            {
                var mesh = new Mesh { name = "Ch6_FarTrees" + part, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.v);
                mesh.SetNormals(pair.Value.n);
                mesh.SetUVs(0, pair.Value.u);
                mesh.SetTriangles(pair.Value.t, 0);
                mesh.RecalculateBounds();
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);     // a saved asset over 100 MB cannot go to GitHub
                mesh = saved.Put(mesh);
                var go = new GameObject("FarTrees" + part++, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                go.transform.SetParent(root);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<Renderer>().sharedMaterial = pair.Key.Item1;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            saved.Finish();
            Debug.Log($"[YBR] Ch6 far forest: {whole} whole trees, {merged} merged in {part} meshes");
        }
    }
}
