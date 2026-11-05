using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 4's gulfs as rock and what lies beyond the land. Each wall is real relief (the user, 2026-11-02: 「那个悬崖壁其实就是
    /// 一个贴图」): strata that step in and out, blocks, joints, ledges, on a dense grid. They fade to black with depth over a
    /// black floor (「万丈深渊」), and each gulf bends away either side of the road, so the eye stops at the bend (「只能看到那个
    /// 拐弯的地方」), and pinches out unseen in the woods. Past the land's edge the forest's far shells, a far line of crowns and
    /// hills that the fog takes (k_Ch4FarScenery). Generated like the land itself. Nothing here is solid except the first band
    /// of trees, which stands where she can walk.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch4LandscapePath = "Assets/_Project/Art/Environment/Ch4/SM_Ch4_Landscape.asset";
        /// <summary>Poly Haven's Marble Cliff 03 (CC0; SourceArt/textures/polyhaven/LICENSE.md), its colour taken down: horizontal strata, 5.7 m across in life.</summary>
        const string k_CliffStrata = "Assets/_Project/Art/Environment/Ch4/T_Ch4_CliffStrata.jpg";
        const string k_CliffStrataNormal = "Assets/_Project/Art/Environment/Ch4/T_Ch4_CliffStrata_N.jpg";
        /// <summary>Metres of wall one repeat of the strata covers.</summary>
        const float k_CliffTile = 7f;

        /// <summary>The woods beyond the land's edge (merged far trees, crowns and hills). The bends hide most of it from the road;
        /// kept on for the land's edge and the river. Off: nothing past the land but its ground and the far bank's.</summary>
        const bool k_Ch4FarScenery = true;

        /// <summary>Where a gulf begins to bend (m from the road's line), where the curve gives way to a straight run, and where it has pinched out.</summary>
        const float k_GulfBendFrom = 20f, k_GulfBendTo = 55f, k_GulfEnd = 95f;

        /// <summary>How far south a gulf has bent at x: nothing at the road, more than its own width by x 40, so its far wall closes the view along it.
        /// South on both sides: the two gulfs stay parallel, and neither runs into the river.</summary>
        static float GulfShift(float x)
        {
            const float curve = 0.0133f, run = 0.7f;
            float from = Mathf.Abs(x) - k_GulfBendFrom;
            if (from <= 0f)
                return 0f;
            float span = k_GulfBendTo - k_GulfBendFrom;
            return from < span ? -curve * from * from : -(curve * span * span + run * (from - span));
        }

        /// <summary>How much of its depth a gulf keeps at x: all of it on the land, none at its far ends.</summary>
        static float GulfKeeps(float x) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(76f, k_GulfEnd, Mathf.Abs(x)));

        /// <summary>How much of its width: it closes as it ends, a crack that pinches out.</summary>
        static float GulfNarrows(float x) => 0.15f + 0.85f * GulfKeeps(x);

        /// <summary>The far bank past the land: low rolling ground, with a shallow valley along the road and the hills either side of it.</summary>
        static float FarBankRise(float x, float z)
        {
            float flanks = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 42f, Mathf.Abs(x - FarRoadX(z))));
            float rolling = 1.5f + (Mathf.PerlinNoise(x * 0.019f + 3f, z * 0.019f + 7f) - 0.3f) * 11f;
            float small = (Mathf.PerlinNoise(x * 0.06f + 21f, z * 0.06f + 2f) - 0.5f) * 1.6f;
            return flanks * rolling + small * (0.3f + 0.7f * flanks);
        }

        /// <summary>The far road's line: it leaves the river straight on and wanders a little.</summary>
        static float FarRoadX(float z) => z <= 60f ? 0f : 2.6f * Mathf.Sin((z - 60f) * 0.026f) - 2.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 230f, z));

        /// <summary>The way the road and the view of the Emerald City go: no trees, widening with distance.</summary>
        static bool InFarCorridor(float x, float z) => z > 58f && Mathf.Abs(x - FarRoadX(z)) < 7f + (z - 60f) * 0.1f;

        /// <summary>The ground everywhere: Chapter 4's own on the land, and past its edges the same hills, rising a little, with the gulfs running on; past the river the far bank.</summary>
        static float Ch4FarGround(float x, float z)
        {
            if (z > OzLand.GroundNorth)
            {
                // Over the river lies Chapter 5's field, on its own flat ground (N-65, ChapterFarViews).
                float bank = Mathf.Lerp(Ch4FarGround(x, OzLand.GroundNorth - 0.01f), FarBankRise(x, z), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(OzLand.GroundNorth, 75f, z)));
                return Mathf.Lerp(bank, FieldGround(x, z), FieldKeeps(x, z));
            }
            if (Mathf.Abs(x) <= 70f && z >= OzLand.GroundSouth && z <= OzLand.GroundNorth)
                return Ch4Ground(x, z);
            float past = Mathf.Max(0f, Mathf.Abs(x) - 70f) / 90f;
            return OzLand.Height(x, z) + past * past * 6f - GulfDip(k_Gulf1, x, z) - GulfDip(k_Gulf2, x, z);
        }

        /// <summary>Is (x, z) in or at a gulf, on the land or past it?</summary>
        static bool InGulf(float x, float z, float margin)
        {
            if (GulfKeeps(x) <= 0.01f)
                return false;
            float shifted = z - GulfShift(x), narrow = GulfNarrows(x);
            return Mathf.Abs(shifted - k_Gulf1.Centre) < k_Gulf1.HalfWidth * narrow + margin || Mathf.Abs(shifted - k_Gulf2.Centre) < k_Gulf2.HalfWidth * narrow + margin;
        }

        /// <summary>The rock of the walls: world-space, so nothing of a repeat or a seam follows the mesh (Art/Shaders/YBRCh4Rock.shader).</summary>
        static Material CliffFaceMaterial()
        {
            var material = Mat("Ch4_CliffFace", Color.white);
            material.shader = Shader.Find("YBR/Ch4Rock");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(k_CliffStrata));
            if (AssetImporter.GetAtPath(k_CliffStrataNormal) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(k_CliffStrataNormal));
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

        /// <summary>The strata's thicknesses, metres, top down; they repeat below (and by then it is dark).</summary>
        static readonly float[] k_Strata = { 1.25f, 0.55f, 1.8f, 0.4f, 0.9f, 1.5f, 0.6f, 2.2f, 0.45f, 1.1f, 1.7f, 0.5f, 1.3f, 0.75f, 2f };
        /// <summary>Metres below the rim where a wall has gone fully black, and where the grid stops (over the black floor).</summary>
        const float k_GulfBlackAt = 15f, k_GulfFloorAt = 17f;

        /// <summary>
        /// One gulf's walls and black floor, in pieces of about 40 m so a view draws only those it looks at. A wall is a grid, fine where
        /// it can be seen: each corner goes in from the bank (never out, so the land's own cut stays behind it) by how far its stratum
        /// stands out, its block, its joints and a little noise.
        /// </summary>
        static void BuildGulfWalls(Transform root, Gulf gulf, int seed, Material rock, Material black, List<Object> saved, ref int triangles, System.Func<float, float, float> ground = null)
        {
            ground ??= Ch4FarGround;
            float Noise(float a, float b) => Mathf.PerlinNoise(a + seed * 13.7f, b + seed * 5.3f);
            var columns = new List<float>();
            for (float x = -k_GulfEnd; x <= k_GulfEnd + 0.01f; x += Mathf.Abs(x) < 72f ? 0.4f : 1.2f)
                columns.Add(x);
            var depths = new List<float> { 0f, 0.05f };
            for (float d = 0.2f; d < k_GulfBlackAt - 3f; d += 0.2f)
                depths.Add(d);
            for (float d = k_GulfBlackAt - 3f; d <= k_GulfFloorAt; d += 0.5f)
                depths.Add(d);
            int rowCount = depths.Count + 2;     // two rows of lip under the turf first, so a gap in the land's coarser cut shows rock
            foreach (float side in new[] { -1f, 1f })
            {
                var points = new Vector3[columns.Count, rowCount];
                var colors = new Color[columns.Count, rowCount];
                for (int c = 0; c < columns.Count; c++)
                {
                    float x = columns[c], keeps = GulfKeeps(x), narrow = GulfNarrows(x);
                    float centre = gulf.Centre + GulfShift(x), half = gulf.HalfWidth * narrow;
                    float rimZ = centre + side * (half + 0.02f);
                    float rimY = ground(x, centre + side * (half + 1.3f));
                    // The strata dip slowly along the wall, a little differently on each side.
                    float dip = 2.6f * (Noise(x * 0.016f, side * 3f) - 0.5f) + 0.5f * (Noise(x * 0.07f, side * 7f) - 0.5f);
                    float bulge = 0.75f * Noise(x * 0.05f, side * 11f) + 0.35f * Noise(x * 0.17f, side * 13f);
                    float room = Mathf.Max(0.25f, half - 1.1f);        // never closes the gulf
                    points[c, 0] = new Vector3(x, rimY - 0.1f, centre + side * (half + 1.3f));
                    points[c, 1] = new Vector3(x, rimY - 0.07f, centre + side * (half + 0.45f));
                    colors[c, 0] = colors[c, 1] = new Color(0.66f, 0.68f, 0.56f, 1f);
                    for (int r = 0; r < depths.Count; r++)
                    {
                        float d = depths[r], below = d + dip;
                        // Which stratum, and how far through it.
                        int layer = 0;
                        float top = -8f;       // above the rim, so dips never run out of strata
                        while (below >= top + k_Strata[layer % k_Strata.Length])
                        {
                            top += k_Strata[layer % k_Strata.Length];
                            layer++;
                        }
                        float thick = k_Strata[layer % k_Strata.Length], through = (below - top) / thick;
                        float Hash(float a) { float v = Mathf.Sin(a * 12.9898f + seed * 7.233f) * 43758.5453f; return v - Mathf.Floor(v); }
                        // How far this stratum stands out, varying slowly along its length. Soft rock (thin strata) is cut back.
                        float stands = Hash(layer + side) * 0.75f * (0.45f + 0.9f * Noise(x * 0.045f + layer * 3.3f, side)) + (thick < 0.7f ? -0.25f : 0.15f);
                        // Its blocks: a step every few metres, each out a little more or less.
                        float blockSize = 2.2f + 3.6f * Hash(layer * 1.7f + 4f), phase = Hash(layer * 2.3f + side) * blockSize;
                        float block = Mathf.Floor((x + phase) / blockSize);
                        float blockFrac = (x + phase) / blockSize - block;
                        float blockEdge = Mathf.Min(blockFrac, 1f - blockFrac) * blockSize;
                        stands += (Hash(block * 0.73f + layer * 5.1f + side) - 0.5f) * 0.55f * Mathf.SmoothStep(0f, 0.22f, blockEdge);
                        // The joint between blocks, and the bedding plane between strata, cut back to dark lines.
                        stands -= 0.28f * (1f - Mathf.SmoothStep(0f, 0.2f, blockEdge));
                        stands -= 0.32f * (1f - Mathf.SmoothStep(0f, 0.14f, Mathf.Min(through, 1f - through) * thick));
                        // Rough on a smaller scale.
                        stands += 0.34f * (Noise(x * 0.8f, below * 1.1f) - 0.5f) + 0.15f * (Noise(x * 2.4f, below * 2.9f) - 0.5f);
                        float inward = Mathf.Clamp(bulge * 0.7f + stands + 0.25f, 0.02f, room);
                        // At the rim it comes back to the bank; down in the dark it stops mattering.
                        inward *= Mathf.SmoothStep(0f, 0.9f, d);
                        float wander = (Noise(x * 0.13f, d * 0.33f) - 0.5f) * 0.5f * Mathf.SmoothStep(0f, 1f, d);
                        points[c, r + 2] = new Vector3(x + wander, rimY - 0.04f - d * keeps, rimZ - side * inward);
                        // Each stratum its own stone; the dark comes on with depth and is whole by k_GulfBlackAt.
                        float light = 0.62f + 0.5f * Hash(layer * 3.1f + 2f);
                        float warm = Hash(layer * 4.7f + 9f);
                        float gone = 1f - Mathf.SmoothStep(0f, 1f, d / k_GulfBlackAt);
                        colors[c, r + 2] = new Color(light * (0.95f + 0.12f * warm), light * (0.93f + 0.03f * warm), light * (0.86f - 0.08f * warm), gone * gone);
                    }
                }
                // Normals from the whole grid first, so the pieces meet without a crease.
                var normals = new Vector3[columns.Count, rowCount];
                for (int c = 0; c < columns.Count; c++)
                    for (int r = 0; r < rowCount; r++)
                    {
                        var along = points[Mathf.Min(c + 1, columns.Count - 1), r] - points[Mathf.Max(c - 1, 0), r];
                        var down = points[c, Mathf.Min(r + 1, rowCount - 1)] - points[c, Mathf.Max(r - 1, 0)];
                        var normal = Vector3.Cross(along, down).normalized * side;
                        normals[c, r] = normal;
                    }
                const int perPiece = 100;
                for (int start = 0; start < columns.Count - 1; start += perPiece)
                {
                    int end = Mathf.Min(start + perPiece, columns.Count - 1), span = end - start + 1;
                    var v = new List<Vector3>(span * rowCount);
                    var n = new List<Vector3>(span * rowCount);
                    var k = new List<Color>(span * rowCount);
                    var t = new List<int>((span - 1) * (rowCount - 1) * 6);
                    for (int c = start; c <= end; c++)
                        for (int r = 0; r < rowCount; r++)
                        {
                            v.Add(points[c, r]);
                            n.Add(normals[c, r]);
                            k.Add(colors[c, r]);
                        }
                    for (int c = 0; c < span - 1; c++)
                        for (int r = 0; r < rowCount - 1; r++)
                        {
                            int a = c * rowCount + r, b = a + 1, d = a + rowCount, e = d + 1;
                            if (side < 0f)
                                t.AddRange(new[] { a, b, d, b, e, d });
                            else
                                t.AddRange(new[] { a, d, b, b, d, e });
                        }
                    var mesh = new Mesh { name = $"Ch4_Wall{seed}_{(side > 0f ? "N" : "S")}{start}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.SetVertices(v);
                    mesh.SetNormals(n);
                    mesh.SetColors(k);
                    mesh.SetTriangles(t, 0);
                    mesh.RecalculateBounds();
                    triangles += t.Count / 3;
                    var wall = Show("GulfWall", root, mesh, rock, saved);
                    wall.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            // The floor: black, wall to wall, over the land's own cut far below.
            var fv = new List<Vector3>();
            var ft = new List<int>();
            for (float x = -k_GulfEnd; x <= k_GulfEnd + 0.01f; x += 2f)
            {
                float centre = gulf.Centre + GulfShift(x), half = gulf.HalfWidth * GulfNarrows(x);
                float y = ground(x, centre + half + 1.3f) - k_GulfFloorAt * GulfKeeps(x) + 0.1f;
                fv.Add(new Vector3(x, y, centre - half));
                fv.Add(new Vector3(x, y, centre + half));
                int i = fv.Count - 2;
                if (i > 0)
                    ft.AddRange(new[] { i - 2, i - 1, i, i, i - 1, i + 1 });
            }
            var floor = new Mesh { name = $"Ch4_Abyss{seed}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            floor.SetVertices(fv);
            floor.SetTriangles(ft, 0);
            floor.RecalculateNormals();
            floor.RecalculateBounds();
            Show("GulfFloor", root, floor, black, saved);
        }

        /// <summary>The land past both edges, its rows following the gulfs' bend, dense where they are cut.</summary>
        static Mesh FarLandMesh()
        {
            var rows = new List<float>();
            for (float z = -130f; z <= 200f; z += 6f)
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
                        // Past the river is FarBankMesh's.
                        if (rows[r] + GulfShift(columns[c]) > 59f)
                            continue;
                        // Into a gulf: the rock walls are what is seen there.
                        if (InGulf(side * columns[c], rows[r] + GulfShift(columns[c]), 1f) || InGulf(side * columns[c + 1], rows[r] + GulfShift(columns[c + 1]), 1f)
                            || InGulf(side * columns[c], rows[r + 1] + GulfShift(columns[c]), 1f) || InGulf(side * columns[c + 1], rows[r + 1] + GulfShift(columns[c + 1]), 1f))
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

        /// <summary>The land north of the river, one sheet from side to side, so no edge of it shows.</summary>
        static Mesh FarBankMesh()
        {
            var rows = new List<float>();
            for (float z = 59f; z < 110f; z += 3f)
                rows.Add(z);
            for (float z = 110f; z <= 290f; z += 6f)
                rows.Add(z);
            int columns = 0;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const float across = OzLand.GroundEast - OzLand.GroundWest, deep = OzLand.GroundNorth - OzLand.GroundSouth;
            for (float x = -172f; x <= 172f; x += 4f, columns++)
                foreach (float z in rows)
                {
                    vertices.Add(new Vector3(x, Ch4FarGround(x, z) - 0.02f, z));
                    uvs.Add(new Vector2((x - OzLand.GroundWest) / across, (z - OzLand.GroundSouth) / deep));
                }
            for (int c = 0; c + 1 < columns; c++)
                for (int r = 0; r + 1 < rows.Count; r++)
                {
                    int a = c * rows.Count + r, b = a + 1, d = a + rows.Count, e = d + 1;
                    triangles.AddRange(new[] { a, b, d, b, e, d });
                }
            var mesh = new Mesh { name = "Ch4_FarBank", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The road on, a ribbon lying on the far bank (the slab's ruled rectangle showed from the river).</summary>
        static Mesh FarRoadMesh()
        {
            const float half = 1.6f;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (float z = 58.5f; z <= 226f; z += 2f)
            {
                int first = vertices.Count;
                float x = FarRoadX(z);
                vertices.Add(new Vector3(x - half, Ch4FarGround(x - half, z) + 0.05f, z));
                vertices.Add(new Vector3(x + half, Ch4FarGround(x + half, z) + 0.05f, z));
                uvs.Add(new Vector2(0f, z / (2f * half)));
                uvs.Add(new Vector2(1f, z / (2f * half)));
                if (first > 0)
                    triangles.AddRange(new[] { first - 2, first, first - 1, first - 1, first, first + 1 });
            }
            var mesh = new Mesh { name = "Ch4_FarRoad", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A far line of round tops, a strip facing the road along both sides and across the north: from nearby it is nothing, at
        /// this distance the fog has it and only its outline against the sky is left. The north strip sinks round the Emerald City.
        /// </summary>
        static Mesh RidgeMesh(string name, float distance, float height, float bump, float bumpWidth, int seed, float north)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            {
                int first = vertices.Count, count = 0;
                for (float x = -distance - 30f; x <= distance + 30f; x += 3f)
                {
                    float z = north + 40f * Mathf.PerlinNoise(x * 0.008f + seed, 19f);
                    float lump = Mathf.Abs(Mathf.Sin(x / bumpWidth + 2.5f * Mathf.PerlinNoise(x * 0.012f, seed + 9f)));
                    float top = height * (0.72f + 0.45f * Mathf.PerlinNoise(x * 0.01f + 40f, seed)) + bump * Mathf.Sqrt(lump);
                    vertices.Add(new Vector3(x, -30f, z));
                    vertices.Add(new Vector3(x, top * Mathf.SmoothStep(0.15f, 1f, Mathf.InverseLerp(12f, 90f, Mathf.Abs(x - k_Ch4EmeraldSpot.x))), z));
                    count++;
                }
                for (int i = 0; i + 1 < count; i++)
                {
                    int a = first + i * 2;
                    triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                int first = vertices.Count, count = 0;
                for (float z = -320f; z <= north + 60f; z += 3f)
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

        /// <summary>A road laid this build, for the materials of the pieces at its broken ends.</summary>
        static RoadPath s_RoadEndKind;

        /// <summary>Everything in this file. Saves the meshes as one asset, the tile's its own: each build remakes its file and all the ids in it, so sharing one lost the other's meshes.</summary>
        static void BuildCh4Landscape(Transform parent)
        {
            var root = new GameObject("Landscape").transform;
            root.SetParent(parent);
            var saved = new List<Object>();

            int wallTriangles = 0;
            var rock = CliffFaceMaterial();
            var black = Mat("Ch4_Abyss", Color.black);
            black.shader = Shader.Find("YBR/Abyss");
            EditorUtility.SetDirty(black);
            BuildGulfWalls(root, k_Gulf1, 31, rock, black, saved, ref wallTriangles);
            BuildGulfWalls(root, k_Gulf2, 32, rock, black, saved, ref wallTriangles);

            var land = Show("FarLand", root, Ch4Joined ? MeshClip.ToBand(FarLandMesh(), root, new LandFrame { HasNorth = true, North = WorldLayout.Get(4).Exit.y }) : FarLandMesh(), s_Materials["Ch4_ForestFloor"], saved);
            land.GetComponent<MeshRenderer>().receiveShadows = false;
            if (!Ch4Joined)
            {
                Show("FarBank", root, FarBankMesh(), s_Materials["Ch4_ForestFloor"], saved);
                Show("FarRoad", root, FarRoadMesh(), s_Materials["Ch4_FarRoad"], saved);
                BuildCh5FarView(root);
            }
            if (s_RoadEndKind != null)
                BuildRoadEnds(root, s_RoadEndKind.GetComponent<MeshRenderer>().sharedMaterials, RoadModule($"{k_RoadModels}/SM_RoadYellow.fbx"), AssetDatabase.LoadAssetAtPath<GameObject>($"{k_RoadModels}/SM_RoadYellow.fbx").GetComponentInChildren<MeshRenderer>().sharedMaterials, saved);
            if (k_Ch4FarScenery && !Ch4Joined)
                Show("FarCrowns", root, RidgeMesh("Ch4_FarCrowns", 150f, 24f, 7f, 7f, 5, 262f), FarSilhouette("Ch4_FarCrowns", new Color(0.1f, 0.2f, 0.14f)), saved);
            if (k_Ch4FarScenery && !Ch4Joined)
                Show("FarHills", root, RidgeMesh("Ch4_FarHills", 330f, 56f, 14f, 22f, 9, 400f), FarSilhouette("Ch4_FarHills", new Color(0.16f, 0.26f, 0.24f)), saved);

            // ---- The woods past the land's edge ----
            int walkable = 0, beyond = 0;
            var trees = new Forest(root, 57, Ch4FarGround, new[] { s_Ch4RoadSouth, s_Ch4RoadMid, s_Ch4RoadNorth }, p => InGulf(p.x, p.z, 3f) || (p.z > k_RiverNear - 3f && p.z < k_FieldNorth + k_FieldFromCh4 + 2f && Mathf.Abs(p.x) < k_FieldEast + 4f) || InFarCorridor(p.x, p.z));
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
            // Past the wall, out of reach: the small shells merged into one mesh per material and block (a few draw calls, no LOD
            // switch, so nothing to flicker; a view pays only for the blocks it looks at).
            var merging = new Dictionary<(Material material, int column, int row), (List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)>();
            for (float z = -125f; z <= 165f; z += 9f)
                foreach (float side in new[] { -1f, 1f })
                    for (float ax = 72f; ax <= (k_Ch4FarScenery ? 132f : 0f); ax += 9f)
                        // Along the river the view is open and these are the nearest trees: the larger shell there (no view
                        // from the dark woods has them in it for long, so the densest views do not pay for it).
                        MergeTree(new Vector3(side * ax + Range(-2.5f, 2.5f), 0f, z + GulfShift(side * ax) + Range(-2.5f, 2.5f)), side, z > 36f && ax < 95f ? "_LOD1" : "_LOD2");
            void MergeTree(Vector3 at, float side, string level)
            {
                if (Ch4Joined && at.z > WorldLayout.Get(4).Exit.y)
                    return;
                var tree = trees.Tree(at, 1.25f);
                if (tree == null)
                    return;
                var far = tree.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith(level));
                var material = far != null ? far.GetComponent<Renderer>().sharedMaterial : null;
                // One tint of each model out here (the fog takes the difference): each tint would be a draw in every block.
                if (material != null && material.name.EndsWith("_A") == false)
                    material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GetAssetPath(material).Replace(material.name + ".mat", material.name[..^1] + "A.mat")) ?? material;
                if (far != null && material != null)
                {
                    // In blocks, so the view culls them: a whole side as one mesh counted in full whenever any of it was in view.
                    var key = (material, Mathf.Abs(at.x) > 69.5f ? (int)side * 100 : Mathf.FloorToInt(at.x / 72f), Mathf.FloorToInt(at.z / 80f));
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
            // Across the river, right down to the water: the tree line is what closes the view from the bank.
            for (float z = 122f; z <= 165f; z += 9f)
                for (float x = -72f; x <= 72f; x += 7.5f)
                    MergeTree(new Vector3(x + Range(-2.5f, 2.5f), 0f, z + Range(-2f, 2f)), Mathf.Sign(x), "_LOD2");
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

            string path = TileExport.IsBuilding ? k_Ch4LandscapePath.Replace(".asset", "_Tile.asset") : k_Ch4LandscapePath;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(saved[0], path);
            foreach (var mesh in saved.Skip(1))
                AssetDatabase.AddObjectToAsset(mesh, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Ch4 landscape: gulf walls {wallTriangles} tris, {walkable} shells she can reach, {beyond} merged far trees in {merging.Count} meshes");
        }

        /// <summary>
        /// The air of the place, so it is enchanted and not only dark: gold motes hanging in the woods all along the way, and past
        /// the first gulf fireflies low in the shade. Plain URP particles, not solid. Also the eyes in the dark, kept hidden: the
        /// director shows them when the first growl comes.
        /// </summary>
        static void BuildCh4Motes(Transform parent)
        {
            const string glowPath = "Assets/_Project/Art/Environment/Ch4/T_Ch4_Glow.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(glowPath) == null)
            {
                var soft = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Mathf.Clamp01(new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f);
                        float a = Mathf.Pow(1f - d, 2.4f);
                        soft.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                soft.Apply();
                System.IO.File.WriteAllBytes(glowPath, soft.EncodeToPNG());
                Object.DestroyImmediate(soft);
                AssetDatabase.ImportAsset(glowPath);
            }
            var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(glowPath);
            Material Additive(string name)
            {
                var material = Mat(name, Color.white);
                material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                material.SetTexture("_BaseMap", glow);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 2f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_ZWrite", 0);
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                EditorUtility.SetDirty(material);
                return material;
            }
            var air = new GameObject("Air").transform;
            air.SetParent(parent, false);
            air.gameObject.layer = k_IgnoreRaycastLayer;
            void Particles(string name, Material material, Vector3 centre, Vector3 size, int count, float life, Vector2 scale, Color colour, float wander, int pulses)
            {
                var go = new GameObject(name) { layer = k_IgnoreRaycastLayer };
                go.transform.SetParent(air, false);
                go.transform.position = centre;
                var particles = go.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.loop = true;
                main.prewarm = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(scale.x, scale.y);
                main.startColor = colour;
                main.maxParticles = count;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = particles.emission;
                emission.rateOverTime = count / life;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = size;
                var noise = particles.noise;
                noise.enabled = true;
                noise.strength = wander;
                noise.frequency = 0.25f;
                noise.scrollSpeed = 0.12f;
                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                var alphas = new List<GradientAlphaKey> { new(0f, 0f) };
                for (int i = 0; i < pulses; i++)
                {
                    float at = (i + 0.5f) / pulses;
                    alphas.Add(new GradientAlphaKey(1f, at));
                    if (i + 1 < pulses)
                        alphas.Add(new GradientAlphaKey(0.08f, (i + 1f) / pulses));
                }
                alphas.Add(new GradientAlphaKey(0f, 1f));
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphas.ToArray());
                fade.color = gradient;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.maxParticleSize = 0.05f;
                RoadClearance.Allow(go);
                particles.Play();
            }
            var motes = Additive("Ch4_Motes");
            Particles("GoldMotes", motes, new Vector3(0f, 3.4f, -8f), new Vector3(90f, 6f, 104f), 1400, 11f, new Vector2(0.05f, 0.12f), new Color(1f, 0.82f, 0.42f, 0.85f), 0.55f, 1);
            Particles("Fireflies", motes, new Vector3(0f, 1.5f, -28f), new Vector3(70f, 2.4f, 66f), 240, 7f, new Vector2(0.11f, 0.2f), new Color(0.72f, 1f, 0.32f, 1f), 1.1f, 3);

            // Eyes in the dark: two pairs back among the trunks, hidden till the growl.
            var eyes = new GameObject("EyesInTheDark").transform;
            eyes.SetParent(parent, false);
            eyes.gameObject.layer = k_IgnoreRaycastLayer;
            var eyeMaterial = Additive("Ch4_GlowEyes");
            eyeMaterial.SetColor("_BaseColor", k_EyeAmber);
            EditorUtility.SetDirty(eyeMaterial);     // Additive marked it white; unmarked, the amber never reached the file and the game showed white eyes
            // Where she can see them from the growl's spot: a clear line past the trunks, one pair each side of the road.
            Physics.SyncTransforms();
            var from = OnGround4(k_GrowlSpot.x, k_GrowlSpot.y, 1.5f);
            Vector3 Clear(float sign, float height)
            {
                const int solid = ~(1 << k_IgnoreRaycastLayer);
                for (float z = 16f; z >= 6f; z -= 0.5f)
                    for (float x = 2.5f; x <= 8f; x += 0.5f)
                    {
                        var at = OnGround4(sign * x, z, height);
                        // Well inside the view of someone looking on up the road, not at its edge; and open air round them and behind them,
                        // or they read as two lights on a stone (N-53, the user's report). Rocks and trees are on the ignored layer or not, so ask of both.
                        var away = (at - from).normalized;
                        // Never over a gulf: their ground is far down there (a pair sat 24 m under the rim).
                        if (!InGulf(at.x, at.z, 1.5f) && Mathf.Abs(at.x - from.x) < 0.55f * (at.z - from.z) && !Ch4Bare(new Vector3(at.x, 0f, at.z)) && !Physics.Linecast(from, at, solid)
                            && !Physics.CheckSphere(at, 0.9f, ~0) && !Physics.SphereCast(at, 0.5f, away, out _, 5f, ~0))
                            return at;
                    }
                // The trees are thick here: anywhere she can see them from, then, even close by a trunk.
                for (float z = 12f; z >= 6f; z -= 0.5f)
                    for (float x = 2.5f; x <= 8f; x += 0.5f)
                    {
                        var at = OnGround4(sign * x, z, height);
                        if (!InGulf(at.x, at.z, 1.5f) && Mathf.Abs(at.x - from.x) < 0.55f * (at.z - from.z) && !Physics.Linecast(from, at, solid) && !Physics.CheckSphere(at, 0.15f, ~0))
                            return at;
                    }
                return OnGround4(sign * 6f, 10f, height);
            }
            foreach (var at in new[] { Clear(-1f, 1.75f), Clear(1f, 1.55f) })
                foreach (float side in new[] { -1f, 1f })
                {
                    var eye = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(eye.GetComponent<Collider>());
                    eye.name = "Eye";
                    eye.layer = k_IgnoreRaycastLayer;
                    eye.transform.SetParent(eyes, false);
                    eye.transform.position = at + Vector3.right * (side * 0.085f);
                    eye.transform.localScale = Vector3.one * 0.11f;
                    var r = eye.GetComponent<MeshRenderer>();
                    r.sharedMaterial = eyeMaterial;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    RoadClearance.Allow(eye);
                }
            eyes.gameObject.SetActive(false);
            s_Ch4Eyes = eyes;
        }

        static Transform s_Ch4Eyes;
        /// <summary>The eyes in the dark; at 4.5 the bloom took them to white (N-53).</summary>
        static readonly Color k_EyeAmber = new(1.1f, 0.34f, 0.02f, 1f);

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
