using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 4's gulfs as rock and what lies beyond the land (the user, 2026-11-02: 「下面的大石块比较丑，另外远方空空如也」):
    /// one continuous cliff face down each wall, following the ground's own cut, with ledges and a moss band; a dark bed under
    /// thin mist; the gulfs running on past the land's edge, bending away into the woods; and past the edge the forest's
    /// far shells, a far line of crowns and hills that the fog takes. Generated like the land itself. Nothing here is solid
    /// except the first band of trees, which stands where she can walk.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch4LandscapePath = "Assets/_Project/Art/Environment/Ch4/SM_Ch4_Landscape.asset";

        /// <summary>Where a gulf stops being cut (m from the road's line) and how far it has bent aside by then.</summary>
        const float k_GulfBendFrom = 70f, k_GulfEnd = 170f, k_GulfBend = 45f;

        /// <summary>The gulfs' sideways bend past the land's edge: the same for both, so they stay parallel and the far land's rows can follow them.</summary>
        static float GulfShift(float x)
        {
            float past = Mathf.Max(0f, Mathf.Abs(x) - k_GulfBendFrom) / (k_GulfEnd - k_GulfBendFrom);
            return Mathf.Sign(x) * past * past * k_GulfBend;
        }

        /// <summary>How much of its depth a gulf keeps at x: all of it on the land, none at its far ends.</summary>
        static float GulfKeeps(float x) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_GulfBendFrom + 25f, k_GulfEnd - 5f, Mathf.Abs(x)));

        /// <summary>The ground everywhere: Chapter 4's own on the land, and past its edges the same hills, rising a little, with the gulfs running on.</summary>
        static float Ch4FarGround(float x, float z)
        {
            if (Mathf.Abs(x) <= 70f && z >= OzLand.GroundSouth && z <= OzLand.GroundNorth)
                return Ch4Ground(x, z);
            float past = Mathf.Max(0f, Mathf.Abs(x) - 70f) / 90f;
            float shifted = z - GulfShift(x);
            return OzLand.Height(x, z) + past * past * 6f - (GulfDip(k_Gulf1, shifted) + GulfDip(k_Gulf2, shifted)) * GulfKeeps(x);
        }

        /// <summary>Is (x, z) in or at a gulf, on the land or past it?</summary>
        static bool InGulf(float x, float z, float margin)
        {
            if (GulfKeeps(x) <= 0.01f)
                return false;
            float shifted = z - GulfShift(x);
            return Mathf.Abs(shifted - k_Gulf1.Centre) < k_Gulf1.HalfWidth + margin || Mathf.Abs(shifted - k_Gulf2.Centre) < k_Gulf2.HalfWidth + margin;
        }

        /// <summary>The inverse of SmoothStep(0, 1, u).</summary>
        static float InverseSmooth(float s) => 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * Mathf.Clamp01(s)) / 3f);

        /// <summary>Triangles with flat faces and a colour at each corner.</summary>
        sealed class FacetMesh
        {
            readonly List<Vector3> m_Vertices = new();
            readonly List<Vector2> m_Uvs = new();
            readonly List<Color> m_Colors = new();

            public int Triangles => m_Vertices.Count / 3;

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Color ca, Color cb, Color cc)
            {
                m_Vertices.Add(a); m_Vertices.Add(b); m_Vertices.Add(c);
                m_Uvs.Add(ua); m_Uvs.Add(ub); m_Uvs.Add(uc);
                m_Colors.Add(ca); m_Colors.Add(cb); m_Colors.Add(cc);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(m_Vertices);
                mesh.SetUVs(0, m_Uvs);
                mesh.SetColors(m_Colors);
                mesh.SetTriangles(Enumerable.Range(0, m_Vertices.Count).ToArray(), 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>The cliff stone, tinted corner by corner (the lit particle shader multiplies in the mesh's colours).</summary>
        static Material CliffFaceMaterial()
        {
            var material = Mat("Ch4_CliffFace", Color.white);
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch4/T_Ch4_CliffStone.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material GulfMistMaterial()
        {
            var material = Mat("Ch4_GulfMist", Color.white);
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.SetColor("_BaseColor", new Color(0.17f, 0.25f, 0.22f, 1f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material FarSilhouette(string name, Color color)
        {
            var material = Mat(name, color);
            material.shader = Shader.Find("Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject Show(string name, Transform parent, Mesh mesh, Material material, List<Object> saved)
        {
            saved.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            RoadClearance.Allow(go);    // bigger than anything it could be told apart from: it runs under and past the roads
            return go;
        }

        /// <summary>One gulf's two walls and its bed, x from one far end to the other.</summary>
        static void GulfFaces(FacetMesh mesh, Gulf gulf, int seed)
        {
            const float step = 1.5f;
            const int rows = 11;
            float NoiseAt(float a, float b) => Mathf.PerlinNoise(a + seed * 13.7f, b + seed * 5.3f);
            int columns = Mathf.CeilToInt(2f * k_GulfEnd / step);
            foreach (float side in new[] { -1f, 1f })
            {
                var points = new Vector3[columns + 1, rows + 1];
                var colors = new Color[columns + 1, rows + 1];
                var uvs = new Vector2[columns + 1, rows + 1];
                for (int c = 0; c <= columns; c++)
                {
                    float x = -k_GulfEnd + c * step;
                    float centre = gulf.Centre + GulfShift(x);
                    float mossLine = 0.16f + 0.24f * NoiseAt(x * 0.13f, side);
                    float down = 0f;
                    for (int r = 0; r <= rows; r++)
                    {
                        float t = (float)r / rows;
                        // Down the cut in equal drops, so a row's height follows the ground's own profile.
                        float across = gulf.BedHalf + InverseSmooth(1f - t) * (gulf.HalfWidth - gulf.BedHalf);
                        if (r == 0)
                            across = gulf.HalfWidth + 0.25f;
                        float groundZ = centre + side * across;
                        float y = Ch4FarGround(x, groundZ);
                        // Ledges: the face steps out from the cut in three uneven bands, a little different along its length.
                        float band = Mathf.Repeat(t * 3.2f + 0.8f * NoiseAt(x * 0.07f, side * 3f), 1f);
                        float ledge = r == 0 ? 0.02f : 0.14f + 0.6f * band * GulfKeeps(x) + 0.3f * NoiseAt(x * 0.3f, t * 5f);
                        // Each corner wanders in all three directions, so no courses or columns show.
                        float rove = r == 0 ? 0f : 1f;
                        var p = new Vector3(x + rove * (NoiseAt(x * 0.9f, t * 9f) - 0.5f) * 1.3f, y + (r == 0 ? 0.05f : rove * (NoiseAt(x * 0.6f + 9f, t * 7f) - 0.5f) * 0.9f * GulfKeeps(x)), groundZ - side * ledge);
                        points[c, r] = p;
                        // Along the wall and down its surface: slopes and ledges keep the stone's scale; nothing stretches.
                        down += r == 0 ? 0f : Vector3.Distance(p, points[c, r - 1]);
                        uvs[c, r] = new Vector2(c * step / 5.5f, down / 5.5f + side * 0.37f);
                        // Dark with depth, in uneven strata, moss hanging from the top and lying on the ledges.
                        float light = Mathf.Lerp(1f, 0.2f, Mathf.Pow(t, 1.15f)) * (0.8f + 0.4f * NoiseAt(x * 0.05f, p.y * 1.7f));
                        var colour = new Color(0.86f * light, 0.86f * light, 0.8f * light);
                        float moss = Mathf.Max(1f - Mathf.SmoothStep(mossLine * 0.7f, mossLine * 1.25f, t), 0.5f * Mathf.SmoothStep(0.72f, 0.95f, band) * (1f - t * 0.6f) * NoiseAt(x * 0.2f, t * 3f) * 2f);
                        colors[c, r] = Color.Lerp(colour, new Color(0.34f * light + 0.02f, 0.56f * light + 0.03f, 0.2f * light + 0.01f), Mathf.Clamp01(moss));
                    }
                }
                for (int c = 0; c < columns; c++)
                    for (int r = 0; r < rows; r++)
                    {
                        // Faces turned to the gulf's middle, the diagonal changing so the facets do not read as a grid.
                        var (a, b, d, e) = (new Vector2Int(c, r), new Vector2Int(c + 1, r), new Vector2Int(c, r + 1), new Vector2Int(c + 1, r + 1));
                        void Face(Vector2Int i, Vector2Int j, Vector2Int k)
                        {
                            if (side > 0f)
                                (j, k) = (k, j);
                            mesh.Tri(points[i.x, i.y], points[j.x, j.y], points[k.x, k.y], uvs[i.x, i.y], uvs[j.x, j.y], uvs[k.x, k.y], colors[i.x, i.y], colors[j.x, j.y], colors[k.x, k.y]);
                        }
                        if (Mathf.Repeat((c * 12.9898f + r * 78.233f) * 43.758f, 1f) < 0.5f)
                        {
                            Face(a, d, b);
                            Face(b, d, e);
                        }
                        else
                        {
                            Face(a, d, e);
                            Face(a, e, b);
                        }
                    }
            }
            // The bed, dark, under the mist.
            for (int c = 0; c < columns; c += 2)
            {
                float x0 = -k_GulfEnd + c * step, x1 = x0 + 2f * step;
                Vector3 At(float x, float s)
                {
                    float z = gulf.Centre + GulfShift(x) + s * gulf.BedHalf;
                    return new Vector3(x, Ch4FarGround(x, z) + 0.05f, z);
                }
                var dark = new Color(0.13f, 0.17f, 0.13f);
                var (p00, p01, p10, p11) = (At(x0, -1f), At(x0, 1f), At(x1, -1f), At(x1, 1f));
                Vector2 Uv(Vector3 v) => new(v.x / 5.5f, v.z / 5.5f);
                mesh.Tri(p00, p01, p11, Uv(p00), Uv(p01), Uv(p11), dark, dark, dark);
                mesh.Tri(p00, p11, p10, Uv(p00), Uv(p11), Uv(p10), dark, dark, dark);
            }
        }

        /// <summary>Thin sheets of mist low in a gulf, fading out towards the walls and along it in patches.</summary>
        static void GulfMist(FacetMesh mesh, Gulf gulf, int seed)
        {
            const float step = 4f;
            foreach (var (above, strength) in new[] { (0.7f, 0.42f), (1.7f, 0.26f), (2.9f, 0.13f) })
                for (float x = -k_GulfEnd + 12f; x < k_GulfEnd - 12f; x += step)
                {
                    float[] across = { -1f, -0.45f, 0.45f, 1f };
                    float[] weight = { 0f, 1f, 1f, 0f };
                    Vector3 At(float px, float s)
                    {
                        float centre = gulf.Centre + GulfShift(px);
                        float half = gulf.BedHalf + (gulf.HalfWidth - gulf.BedHalf) * Mathf.Clamp01(above / gulf.Depth);
                        return new Vector3(px, Ch4FarGround(px, centre) + above * GulfKeeps(px), centre + s * half);
                    }
                    Color Tint(float px, float w)
                    {
                        float patch = Mathf.PerlinNoise(px * 0.05f + seed, above * 3f);
                        return new Color(1f, 1f, 1f, strength * w * (0.45f + patch) * GulfKeeps(px));
                    }
                    for (int s = 0; s < 3; s++)
                    {
                        var (a, b, c, d) = (At(x, across[s]), At(x + step, across[s]), At(x, across[s + 1]), At(x + step, across[s + 1]));
                        var (ca, cb, cc, cd) = (Tint(x, weight[s]), Tint(x + step, weight[s]), Tint(x, weight[s + 1]), Tint(x + step, weight[s + 1]));
                        mesh.Tri(a, c, d, Vector2.zero, Vector2.zero, Vector2.zero, ca, cc, cd);
                        mesh.Tri(a, d, b, Vector2.zero, Vector2.zero, Vector2.zero, ca, cd, cb);
                    }
                }
        }

        /// <summary>The land past both edges, its rows following the gulfs' bend, dense where they are cut.</summary>
        static Mesh FarLandMesh()
        {
            var rows = new List<float>();
            for (float z = -130f; z <= 170f; z += 6f)
                if (!(z > k_Gulf1.Centre - k_Gulf1.HalfWidth - 2f && z < k_Gulf1.Centre + k_Gulf1.HalfWidth + 2f) && !(z > k_Gulf2.Centre - k_Gulf2.HalfWidth - 2f && z < k_Gulf2.Centre + k_Gulf2.HalfWidth + 2f))
                    rows.Add(z);
            foreach (var gulf in new[] { k_Gulf1, k_Gulf2 })
                for (float d = -gulf.HalfWidth - 2f; d <= gulf.HalfWidth + 2f; d += 0.75f)
                    rows.Add(gulf.Centre + d);
            rows.Sort();
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const float across = OzLand.GroundEast - OzLand.GroundWest, deep = OzLand.GroundNorth - OzLand.GroundSouth;
            foreach (float side in new[] { -1f, 1f })
            {
                int first = vertices.Count;
                var columns = new List<float>();
                for (float x = 69f; x <= 165f; x += 4f)
                    columns.Add(x);
                foreach (float ax in columns)
                    foreach (float row in rows)
                    {
                        float x = side * ax, z = row + GulfShift(x);
                        vertices.Add(new Vector3(x, Ch4FarGround(x, z) - 0.02f, z));
                        uvs.Add(new Vector2((x - OzLand.GroundWest) / across, (z - OzLand.GroundSouth) / deep));
                    }
                for (int c = 0; c + 1 < columns.Count; c++)
                    for (int r = 0; r + 1 < rows.Count; r++)
                    {
                        // Not over the far side's meadow (BuildRiver's own plane).
                        if (columns[c] < 112f && rows[r] > 59f)
                            continue;
                        int a = first + c * rows.Count + r, b = a + 1, d = a + rows.Count, e = d + 1;
                        if (side > 0f)
                            triangles.AddRange(new[] { a, b, d, b, e, d });
                        else
                            triangles.AddRange(new[] { a, d, b, b, d, e });
                    }
            }
            var mesh = new Mesh { name = "Ch4_FarLand", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A far line of round tops, a strip facing the road along both sides: from nearby it is nothing, at this distance the
        /// fog has it and only its outline against the sky is left.
        /// </summary>
        static Mesh RidgeMesh(string name, float distance, float height, float bump, float bumpWidth, int seed)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (float side in new[] { -1f, 1f })
            {
                int first = vertices.Count, count = 0;
                for (float z = -320f; z <= 420f; z += 3f)
                {
                    float wander = Mathf.PerlinNoise(z * 0.008f + seed, side * 7f);
                    float x = side * (distance + 30f * wander);
                    float lump = Mathf.Abs(Mathf.Sin(z / bumpWidth + 2.5f * Mathf.PerlinNoise(z * 0.012f, seed + side)));
                    float top = height * (0.72f + 0.45f * Mathf.PerlinNoise(z * 0.01f + 40f, seed)) + bump * Mathf.Sqrt(lump);
                    vertices.Add(new Vector3(x, -30f, z));
                    vertices.Add(new Vector3(x, top, z));
                    count++;
                }
                for (int i = 0; i + 1 < count; i++)
                {
                    int a = first + i * 2;
                    triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                }
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Everything in this file. Saves the meshes as one asset, so the scene and the tile only point at them.</summary>
        static void BuildCh4Landscape(Transform parent)
        {
            var root = new GameObject("Landscape").transform;
            root.SetParent(parent);
            var saved = new List<Object>();

            var faces = new FacetMesh();
            GulfFaces(faces, k_Gulf1, 31);
            GulfFaces(faces, k_Gulf2, 32);
            Show("GulfCliffs", root, faces.Build("Ch4_GulfCliffs"), CliffFaceMaterial(), saved);
            var mist = new FacetMesh();
            GulfMist(mist, k_Gulf1, 41);
            GulfMist(mist, k_Gulf2, 42);
            Show("GulfMist", root, mist.Build("Ch4_GulfMist"), GulfMistMaterial(), saved);

            var land = Show("FarLand", root, FarLandMesh(), s_Materials["Ch4_ForestFloor"], saved);
            land.GetComponent<MeshRenderer>().receiveShadows = false;
            Show("FarCrowns", root, RidgeMesh("Ch4_FarCrowns", 150f, 24f, 7f, 7f, 5), FarSilhouette("Ch4_FarCrowns", new Color(0.1f, 0.2f, 0.14f)), saved);
            Show("FarHills", root, RidgeMesh("Ch4_FarHills", 330f, 56f, 14f, 22f, 9), FarSilhouette("Ch4_FarHills", new Color(0.16f, 0.26f, 0.24f)), saved);

            // ---- The woods past the land's edge ----
            int walkable = 0, beyond = 0;
            var trees = new Forest(root, 57, Ch4FarGround, new[] { s_Ch4RoadSouth, s_Ch4RoadMid, s_Ch4RoadNorth }, p => InGulf(p.x, p.z, 3f) || (p.z > k_RiverNear - 3f && Mathf.Abs(p.x) < 76f));
            var random = new System.Random(57);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            // The strip she can still walk to (the land's trees stop at 56 m, its wall stands at 68.5 m): the forest's far
            // shells only, with their solid trunks, so the densest views cost little more.
            for (float z = -60f; z <= 40f; z += 5f)
                foreach (float side in new[] { -1f, 1f })
                    for (float ax = 59f; ax <= 67f; ax += 4.5f)
                    {
                        var tree = trees.Tree(new Vector3(side * ax + Range(-1.2f, 1.2f), 0f, z + Range(-1.5f, 1.5f)), 1.2f);
                        if (tree != null && ShellsOnly(tree))
                            walkable++;
                    }
            // Past the wall, out of reach: the small shells merged into one mesh per material and side, the river's apart (a few
            // draw calls, no LOD switch, so nothing to flicker; a view pays only for the side and stretch it looks at).
            var merging = new Dictionary<(Material material, float side, bool river), (List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)>();
            for (float z = -125f; z <= 165f; z += 9f)
                foreach (float side in new[] { -1f, 1f })
                    for (float ax = 72f; ax <= 132f; ax += 9f)
                    {
                        var tree = trees.Tree(new Vector3(side * ax + Range(-2.5f, 2.5f), 0f, z + GulfShift(side * ax) + Range(-2.5f, 2.5f)), 1.25f);
                        if (tree == null)
                            continue;
                        // Along the river the view is open and these are the nearest trees: the larger shell there (no view
                        // from the dark woods has them in it for long, so the densest views do not pay for it).
                        string level = z > 36f && ax < 95f ? "_LOD1" : "_LOD2";
                        var far = tree.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith(level));
                        var material = far != null ? far.GetComponent<Renderer>().sharedMaterial : null;
                        if (far != null && material != null)
                        {
                            var key = (material, side, z > 36f);
                            if (!merging.TryGetValue(key, out var pile))
                                merging[key] = pile = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                            var toWorld = far.transform.localToWorldMatrix;
                            int start = pile.v.Count;
                            var source = far.sharedMesh;
                            pile.v.AddRange(source.vertices.Select(v => toWorld.MultiplyPoint3x4(v)));
                            pile.n.AddRange(source.normals.Select(v => toWorld.MultiplyVector(v).normalized));
                            pile.u.AddRange(source.uv);
                            pile.t.AddRange(source.triangles.Select(i => start + i));
                            beyond++;
                        }
                        Object.DestroyImmediate(tree);
                    }
            int part = 0;
            foreach (var pair in merging)
            {
                var mesh = new Mesh { name = "Ch4_FarTrees" + part, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.v);
                mesh.SetNormals(pair.Value.n);
                mesh.SetUVs(0, pair.Value.u);
                mesh.SetTriangles(pair.Value.t, 0);
                mesh.RecalculateBounds();
                Show("FarTrees" + part++, root, mesh, pair.Key.material, saved);
            }

            AssetDatabase.DeleteAsset(k_Ch4LandscapePath);
            AssetDatabase.CreateAsset(saved[0], k_Ch4LandscapePath);
            foreach (var mesh in saved.Skip(1))
                AssetDatabase.AddObjectToAsset(mesh, k_Ch4LandscapePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Ch4 landscape: cliffs {faces.Triangles} tris, mist {mist.Triangles}, {walkable} shells she can reach, {beyond} merged far trees in {merging.Count} meshes");
        }

        /// <summary>A forest tree with its near model taken away: only the far shells, for where nobody looks closely.</summary>
        static bool ShellsOnly(GameObject tree)
        {
            if (!tree.TryGetComponent<LODGroup>(out var lods))
                return true;
            var levels = lods.GetLODs();
            if (levels.Length < 3)
                return true;
            foreach (var renderer in levels[0].renderers)
                if (renderer != null)
                    Object.DestroyImmediate(renderer.gameObject);
            lods.SetLODs(new[] { new LOD(0.35f, levels[1].renderers), new LOD(0.006f, levels[2].renderers) });
            return true;
        }
    }
}
