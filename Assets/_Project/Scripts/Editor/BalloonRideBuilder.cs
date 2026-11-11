using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using YBR.Core;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// The balloon ride's own scene (docs/design/balloon_ride.md), opened on top of the World only while riding: the balloon (建模's SM_Balloon,
    /// full, its brazier and flame hidden: the book's fire is on the ground), where Dorothy stands in it, the way it flies, and the land past the
    /// tiles' edges, which from 35-50 m up would otherwise show the five tiles as a strip floating over nothing (docs/reviews/balloon-phase0-20261111).
    /// That land is only in this scene, so the view on foot is untouched. It is measured from the World and its tiles as built: the road for the
    /// way, the tiles' grounds for where the land must meet them. Its meshes are written in place (N-287), into one asset of this scene's alone.
    /// Colliders: none (nothing in it is walked on or bumped into; the balloon is in the sky).
    /// </summary>
    public static class BalloonRideBuilder
    {
        const string k_ScenePath = WorldLayout.Folder + "/" + ChapterFlow.RideScene + ".unity";
        const string k_LandPath = "Assets/_Project/Art/Graybox/BalloonRide_Land.asset";
        const string k_BalloonModel = "Assets/_Project/Art/Environment/Ch8/SM_Balloon.fbx";
        const string k_GroundMaterial = "Assets/_Project/Art/Graybox/Materials/Ch5_Meadow.mat";
        const string k_FarTrees = "Assets/_Project/Art/Environment/Forest/Far";
        const string k_FarMaterials = "Assets/_Project/Art/Graybox/Materials";
        const int k_IgnoreRaycastLayer = 2;
        /// <summary>Metres past a tile's edge within which the woods use the finer shell.</summary>
        const float k_NearWoods = 45f;

        /// <summary>The way: from over Chapter 5's road near its north end (the city behind; further north the land is only far shells) to over the Munchkins' village, a point every 2 m.</summary>
        const float k_North = 720f, k_South = 10f, k_Step = 2f;
        /// <summary>Beside the road rather than over it, so the road shows below the basket's rim.</summary>
        const float k_Aside = 8f;
        /// <summary>Above the ground: over open land, and over the woods of Chapters 3 and 4 (their crowns stand 25-30 m).</summary>
        const float k_OpenHeight = 37.5f, k_WoodHeight = 47.5f, k_WoodSouth = 289f, k_WoodNorth = 501f, k_WoodEase = 40f;

        /// <summary>The land past the tiles: how far it reaches (the camera's far clip is 400 m, and the way keeps near x 0), its grid, its blocks.</summary>
        const float k_West = -460f, k_East = 460f, k_LandSouth = -440f, k_LandNorth = 1200f, k_Grid = 8f, k_Block = 192f;

        static readonly (string kind, float weight, float low, float high)[] k_Trees =
        {
            ("Round", 0.3f, 9f, 13f), ("Pine", 0.3f, 12f, 18f), ("Tall", 0.2f, 16f, 22f), ("Birch", 0.15f, 10f, 14f), ("Fruit", 0.05f, 6f, 8f),
        };

        [MenuItem("YBR/Build/Balloon Ride")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[YBR] Balloon ride: not while playing.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.isDirty && !open.path.StartsWith(WorldLayout.Folder + "/"))
                {
                    Debug.LogWarning("[YBR] Balloon ride: not building over unsaved " + (string.IsNullOrEmpty(open.path) ? open.name : open.path));
                    return;
                }
            }
            EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
                EditorSceneManager.OpenScene(WorldLayout.TilePath(n), OpenSceneMode.Additive);
            var probes = new List<Collider>();
            try
            {
                var lands = Lands(probes);
                Physics.SyncTransforms();
                var road = Road();
                var path = Way(road, lands);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var root = new GameObject("BalloonRide");
                SceneManager.MoveGameObjectToScene(root, scene);
                var meshes = new List<Mesh>();
                int trees = BuildLand(root.transform, lands, road, meshes);
                var (balloon, stand) = BuildBalloon(root.transform);
                var director = root.AddComponent<BalloonRideDirector>();
                var so = new SerializedObject(director);
                so.FindProperty("m_Balloon").objectReferenceValue = balloon;
                so.FindProperty("m_Stand").objectReferenceValue = stand;
                var points = so.FindProperty("m_Path");
                points.arraySize = path.Count;
                for (int i = 0; i < path.Count; i++)
                    points.GetArrayElementAtIndex(i).vector3Value = path[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                SaveMeshes(meshes);
                EditorSceneManager.SaveScene(scene, k_ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                AddToBuild();
                float length = 0f;
                for (int i = 1; i < path.Count; i++)
                    length += Vector3.Distance(path[i - 1], path[i]);
                Debug.Log($"[YBR] Built balloon ride: way {length:F0} m in {path.Count} points, height {path.Min(p => p.y):F1}..{path.Max(p => p.y):F1} m; land {meshes.Count} meshes, {trees} trees instanced, {meshes.Sum(m => (long)m.vertexCount)} vertices, {meshes.Sum(m => (long)m.triangles.Length / 3)} triangles");
            }
            finally
            {
                foreach (var probe in probes)
                    if (probe != null)
                        Object.DestroyImmediate(probe);
                // Hand the editor back as TEAM §6 rule 11 asks: the World only, as saved.
                EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            }
        }

        // ---------------------------------------------------------------- What is there

        /// <summary>A surface of the tiles' land: its collider for heights (made here on a copy of its mesh, thrown away after), and the rectangle it covers.</summary>
        sealed class Land
        {
            public Collider Probe;
            public Rect Area;
        }

        /// <summary>The tiles' grounds, Chapter 4's land past its gulfs and Chapter 5's far meadow: what the new land must meet and stay under.</summary>
        static List<Land> Lands(List<Collider> probes)
        {
            var lands = new List<Land>();
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.name is not ("Ground" or "FarLand" or "FarGround" or "GulfFloor") || ChunkRoot.Of(renderer) == null)
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                var probe = renderer.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh = filter.sharedMesh;
                probes.Add(probe);
                var b = renderer.bounds;
                // The gulfs' floors are deep: what covers them is the land around; they only answer "how deep here".
                lands.Add(new Land { Probe = probe, Area = renderer.name == "GulfFloor" ? Rect.zero : Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z) });
            }
            return lands;
        }

        /// <summary>The highest land under a point, or NaN where none of it is (beyond the tiles, or over a gulf with no floor in reach).</summary>
        static float LandHeight(List<Land> lands, float x, float z)
        {
            float best = float.NaN;
            var ray = new Ray(new Vector3(x, 300f, z), Vector3.down);
            foreach (var land in lands)
                if (land.Probe.Raycast(ray, out var hit, 600f) && (float.IsNaN(best) || hit.point.y > best))
                    best = hit.point.y;
            return best;
        }

        static bool Covered(List<Land> lands, float x, float z, float margin)
        {
            foreach (var land in lands)
                if (land.Area.width > 0f && x > land.Area.xMin + margin && x < land.Area.xMax - margin && z > land.Area.yMin + margin && z < land.Area.yMax - margin)
                    return true;
            return false;
        }

        /// <summary>How far outside every covered rectangle a point lies (0 inside one), and the nearest point on the nearest one's edge.</summary>
        static float Outside(List<Land> lands, float x, float z, out Vector2 nearest)
        {
            float best = float.MaxValue;
            nearest = new Vector2(x, z);
            foreach (var land in lands)
            {
                if (land.Area.width <= 0f)
                    continue;
                var at = new Vector2(Mathf.Clamp(x, land.Area.xMin, land.Area.xMax), Mathf.Clamp(z, land.Area.yMin, land.Area.yMax));
                float d = Vector2.Distance(at, new Vector2(x, z));
                if (d < best)
                {
                    best = d;
                    nearest = at;
                }
            }
            return best;
        }

        /// <summary>The yellow brick road's middle line on the map, every point of every tile's yellow road, in world metres.</summary>
        static List<Vector2> Road()
        {
            var points = new List<Vector2>();
            foreach (var road in Object.FindObjectsByType<RoadPath>(FindObjectsSortMode.None))
            {
                if (!road.name.Contains("Yellow") || road.Points == null)
                    continue;
                var chunk = road.GetComponentInParent<ChunkRoot>();
                foreach (var p in road.Points)
                {
                    var world = new Vector3(p.x, 0f, p.y);
                    if (chunk != null)
                        world = chunk.ToWorld(world);
                    points.Add(new Vector2(world.x, world.z));
                }
            }
            return points;
        }

        static float RoadX(List<Vector2> road, float z)
        {
            float best = float.MaxValue, x = 0f;
            foreach (var p in road)
            {
                float d = Mathf.Abs(p.y - z);
                if (d < best)
                {
                    best = d;
                    x = p.x;
                }
            }
            return x;
        }

        // ---------------------------------------------------------------- The way

        /// <summary>North to south over the road, a little aside, smoothed into long easy curves, at the height the land below wants.</summary>
        static List<Vector3> Way(List<Vector2> road, List<Land> lands)
        {
            float top = road.Max(p => p.y), bottom = road.Min(p => p.y);
            var zs = new List<float>();
            for (float z = k_North; z >= k_South; z -= k_Step)
                zs.Add(z);
            var rawX = zs.Select(z => RoadX(road, Mathf.Clamp(z, bottom, top)) + k_Aside).ToArray();
            var x = Smooth(rawX, 25f / k_Step);
            var rawY = new float[zs.Count];
            for (int i = 0; i < zs.Count; i++)
            {
                float ground = 0f;
                for (float dx = -8f; dx <= 8f; dx += 4f)
                    for (float dz = -8f; dz <= 8f; dz += 4f)
                    {
                        float h = LandHeight(lands, x[i] + dx, zs[i] + dz);
                        if (!float.IsNaN(h))
                            ground = Mathf.Max(ground, h);
                    }
                float z = zs[i];
                float wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_WoodSouth - k_WoodEase, k_WoodSouth + k_WoodEase, z))
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_WoodNorth - k_WoodEase, k_WoodNorth + k_WoodEase, z)));
                rawY[i] = ground + Mathf.Lerp(k_OpenHeight, k_WoodHeight, wood);
            }
            var y = Smooth(rawY, 20f / k_Step);
            var path = new List<Vector3>();
            for (int i = 0; i < zs.Count; i++)
                path.Add(new Vector3(x[i], y[i], zs[i]));
            return path;
        }

        /// <summary>A Gaussian blur along a list, its ends held (the window shrinks there rather than pulling them in).</summary>
        static float[] Smooth(float[] values, float sigma)
        {
            int reach = Mathf.CeilToInt(sigma * 2.5f);
            var result = new float[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float sum = 0f, weights = 0f;
                for (int k = -reach; k <= reach; k++)
                {
                    int j = i + k;
                    if (j < 0 || j >= values.Length)
                        continue;
                    float w = Mathf.Exp(-0.5f * k * k / (sigma * sigma));
                    sum += values[j] * w;
                    weights += w;
                }
                result[i] = sum / weights;
            }
            return result;
        }

        // ---------------------------------------------------------------- The land past the tiles

        /// <summary>
        /// Ground in blocks out to the far clip, meeting each tile's ground at its edge and running under it (just under near the edge, so a
        /// tile not yet loaded shows plain meadow there, deeper further in), rolling gently further out; and woods on it, Chapter 4's way: the
        /// forest's far shells drawn instanced by kind and block, one tint (the haze takes the difference). Dense along the woods of Chapters 3 and 4,
        /// in groves by the meadows, and a belt further out that closes the view.
        /// </summary>
        static int BuildLand(Transform root, List<Land> lands, List<Vector2> road, List<Mesh> meshes)
        {
            var landRoot = new GameObject("Land") { layer = k_IgnoreRaycastLayer }.transform;
            landRoot.SetParent(root, false);
            var ground = AssetDatabase.LoadAssetAtPath<Material>(k_GroundMaterial);
            int columns = Mathf.RoundToInt((k_East - k_West) / k_Grid), rows = Mathf.RoundToInt((k_LandNorth - k_LandSouth) / k_Grid);
            var heights = new float[columns + 1, rows + 1];
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j <= rows; j++)
                    heights[i, j] = SkirtHeight(lands, k_West + i * k_Grid, k_LandSouth + j * k_Grid);
            int perBlock = Mathf.RoundToInt(k_Block / k_Grid);
            for (int bi = 0; bi < columns; bi += perBlock)
                for (int bj = 0; bj < rows; bj += perBlock)
                {
                    var vertices = new List<Vector3>();
                    var uvs = new List<Vector2>();
                    var triangles = new List<int>();
                    int ni = Mathf.Min(perBlock, columns - bi), nj = Mathf.Min(perBlock, rows - bj);
                    for (int j = 0; j <= nj; j++)
                        for (int i = 0; i <= ni; i++)
                        {
                            float x = k_West + (bi + i) * k_Grid, z = k_LandSouth + (bj + j) * k_Grid;
                            vertices.Add(new Vector3(x, heights[bi + i, bj + j], z));
                            uvs.Add(new Vector2(x / 140f, z / 140f));    // as Chapter 5's far meadow, the same picture at the same scale
                        }
                    for (int j = 0; j < nj; j++)
                        for (int i = 0; i < ni; i++)
                        {
                            float x = k_West + (bi + i + 0.5f) * k_Grid, z = k_LandSouth + (bj + j + 0.5f) * k_Grid;
                            // Well inside a tile's land, under it, nothing would ever be seen: no triangles there.
                            if (Covered(lands, x, z, 3f * k_Grid))
                                continue;
                            int a = j * (ni + 1) + i, c = a + ni + 1;
                            triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                        }
                    if (triangles.Count == 0)
                        continue;
                    var mesh = new Mesh { name = $"Ride_Ground_{bi / perBlock}_{bj / perBlock}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(vertices);
                    mesh.SetUVs(0, uvs);
                    mesh.SetTriangles(triangles, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    meshes.Add(mesh);
                    Show(mesh.name, landRoot, mesh, ground, false);
                }
            BuildFarLand(landRoot, ground, meshes);
            return PlantTrees(landRoot, lands, road, heights);
        }

        /// <summary>Past the land, far out on every side, coarse: the ride's camera sees to 2400 m (BalloonRideDirector.FarClip), so the haze, not the clip, ends the land.</summary>
        const float k_FarReach = 1700f, k_FarGrid = 50f;

        /// <summary>
        /// The plain beyond, in the haze: without it the picture under the horizon was the sky's own green past the 400 m clip, a bright band under
        /// the trees. One mesh, a hole where the land is, a metre lower than the land's far edge so the two never fight.
        /// </summary>
        static void BuildFarLand(Transform landRoot, Material ground, List<Mesh> meshes)
        {
            float west = k_West - k_FarReach, east = k_East + k_FarReach, south = k_LandSouth - k_FarReach, north = k_LandNorth + k_FarReach;
            int columns = Mathf.RoundToInt((east - west) / k_FarGrid), rows = Mathf.RoundToInt((north - south) / k_FarGrid);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= columns; i++)
                {
                    float x = west + i * k_FarGrid, z = south + j * k_FarGrid;
                    float y = 3.2f * (Mathf.PerlinNoise(x * 0.006f + 13.1f, z * 0.006f + 7.7f) - 0.5f) * 2f - 1f;
                    vertices.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(x / 140f, z / 140f));
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    float x0 = west + i * k_FarGrid, z0 = south + j * k_FarGrid;
                    if (x0 >= k_West && x0 + k_FarGrid <= k_East && z0 >= k_LandSouth && z0 + k_FarGrid <= k_LandNorth)
                        continue;
                    int a = j * (columns + 1) + i, c = a + columns + 1;
                    triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ride_FarLand", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            Show(mesh.name, landRoot, mesh, ground, false);
        }

        static float SkirtHeight(List<Land> lands, float x, float z)
        {
            float outside = Outside(lands, x, z, out var edge);
            if (outside <= 0f)
            {
                float under = LandHeight(lands, x, z);
                if (float.IsNaN(under))
                    return -30f;     // a gulf with no floor here: far down, out of sight
                // Near the edge only just under the tile's ground, so it meets it; further in, well under.
                return under - (Covered(lands, x, z, 2f * k_Grid) ? 2f : 0.35f);
            }
            var inside = edge + (edge - new Vector2(x, z)).normalized * 0.5f;
            float rim = LandHeight(lands, inside.x, inside.y);
            if (float.IsNaN(rim))
                rim = 0f;
            float far = 3.2f * (Mathf.PerlinNoise(x * 0.006f + 13.1f, z * 0.006f + 7.7f) - 0.5f) * 2f + 1.2f * (Mathf.PerlinNoise(x * 0.021f + 3.3f, z * 0.021f + 9.9f) - 0.5f) * 2f;
            return Mathf.Lerp(rim - 0.05f, far, Mathf.SmoothStep(0f, 1f, outside / 70f));
        }

        static float GridHeight(float[,] heights, float x, float z)
        {
            float fi = (x - k_West) / k_Grid, fj = (z - k_LandSouth) / k_Grid;
            int i = Mathf.Clamp(Mathf.FloorToInt(fi), 0, heights.GetLength(0) - 2), j = Mathf.Clamp(Mathf.FloorToInt(fj), 0, heights.GetLength(1) - 2);
            float u = fi - i, v = fj - j;
            return Mathf.Lerp(Mathf.Lerp(heights[i, j], heights[i + 1, j], u), Mathf.Lerp(heights[i, j + 1], heights[i + 1, j + 1], u), v);
        }

        static int PlantTrees(Transform landRoot, List<Land> lands, List<Vector2> road, float[,] heights)
        {
            // Each kind's far shell (the forest's own, SourceArt/blender/build/tree_far_lods.py) at its real height, and its first tint's material.
            var kinds = new List<(Mesh mesh, Matrix4x4 local, float height, Material material, float weight, float low, float high, Mesh near, Matrix4x4 nearLocal, Material nearMaterial)>();
            foreach (var (kind, weight, low, high) in k_Trees)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_FarTrees}/SM_Tree_{kind}.fbx");
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{k_FarMaterials}/Forest_TreeFar_{kind}_2_A.mat");
                if (model == null || material == null)
                    continue;
                var copy = Object.Instantiate(model);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var far = copy.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.EndsWith("_LOD2"));
                // The finer shell (about 600 triangles) for the nearest woods, just past the tiles' edges, where the camera comes within 60 m.
                var nearer = copy.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.EndsWith("_LOD1"));
                var nearMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_FarMaterials}/Forest_TreeFar_{kind}_1_A.mat");
                if (far != null)
                {
                    var bounds = far.GetComponent<Renderer>().bounds;
                    bool hasNear = nearer != null && nearMaterial != null;
                    kinds.Add((far.sharedMesh, far.transform.localToWorldMatrix, Mathf.Max(0.1f, bounds.size.y), material, weight, low, high,
                        hasNear ? nearer.sharedMesh : far.sharedMesh, hasNear ? nearer.transform.localToWorldMatrix : far.transform.localToWorldMatrix, hasNear ? nearMaterial : material));
                }
                Object.DestroyImmediate(copy);
            }
            if (kinds.Count == 0)
                return 0;
            float total = kinds.Sum(k => k.weight);
            var random = new System.Random(1900);
            float R() => (float)random.NextDouble();
            var piles = new Dictionary<(int kind, int bx, int bz), List<Matrix4x4>>();
            int planted = 0;
            const float spacing = 11f;
            for (float x = k_West + spacing / 2f; x < k_East; x += spacing)
                for (float z = k_LandSouth + spacing / 2f; z < k_LandNorth; z += spacing)
                {
                    float px = x + (R() - 0.5f) * spacing * 0.8f, pz = z + (R() - 0.5f) * spacing * 0.8f;
                    float outside = Outside(lands, px, pz, out _);
                    float roll = R();
                    // Not on any tile's land (it has its own trees), and clear of its edge.
                    if (outside < 4f)
                        continue;
                    float fromRoad = Mathf.Abs(px - RoadX(road, Mathf.Clamp(pz, -60f, 760f)));
                    bool woods = pz > k_WoodSouth - 30f && pz < k_WoodNorth + 30f;
                    float groves = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.62f, Mathf.PerlinNoise(px * 0.011f + 51.3f, pz * 0.011f + 17.9f)));
                    float density = woods ? 0.85f : 0.12f + 0.7f * groves;
                    // Further out, a belt that closes the view.
                    density = Mathf.Max(density, Mathf.SmoothStep(0f, 0.8f, Mathf.InverseLerp(220f, 300f, fromRoad)));
                    // Far past the clip on every side nothing is seen: thin there.
                    if (fromRoad > 380f)
                        density *= 0.3f;
                    if (roll > density)
                        continue;
                    float pick = R() * total;
                    int k = 0;
                    while (k < kinds.Count - 1 && (pick -= kinds[k].weight) > 0f)
                        k++;
                    var kind = kinds[k];
                    float height = Mathf.Lerp(kind.low, kind.high, R());
                    float scale = height / kind.height;
                    bool near = outside < k_NearWoods;
                    var place = Matrix4x4.TRS(new Vector3(px, GridHeight(heights, px, pz) - 0.2f, pz), Quaternion.Euler(0f, R() * 360f, 0f), Vector3.one * scale) * (near ? kind.nearLocal : kind.local);
                    var key = (k * 2 + (near ? 1 : 0), Mathf.FloorToInt((px - k_West) / k_Block), Mathf.FloorToInt((pz - k_LandSouth) / k_Block));
                    if (!piles.TryGetValue(key, out var pile))
                        piles[key] = pile = new List<Matrix4x4>();
                    pile.Add(place);
                    planted++;
                }
            // Drawn instanced from the forest's own shells (BalloonRideWoods): no new mesh data, only where each tree stands.
            var batches = new List<BalloonRideWoods.Batch>();
            foreach (var pair in piles.OrderBy(p => p.Key.kind).ThenBy(p => p.Key.bx).ThenBy(p => p.Key.bz))
            {
                var kind = kinds[pair.Key.kind / 2];
                bool nearPile = pair.Key.kind % 2 == 1;
                var mesh = nearPile ? kind.near : kind.mesh;
                var material = nearPile ? kind.nearMaterial : kind.material;
                var local = mesh.bounds;
                var bounds = new Bounds(pair.Value[0].MultiplyPoint3x4(local.center), Vector3.zero);
                foreach (var tree in pair.Value)
                    for (int c = 0; c < 8; c++)
                        bounds.Encapsulate(tree.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                for (int from = 0; from < pair.Value.Count; from += 1000)
                    batches.Add(new BalloonRideWoods.Batch { Mesh = mesh, Material = material, Bounds = bounds, Trees = pair.Value.Skip(from).Take(1000).ToArray() });
            }
            var woodsGo = new GameObject("Woods") { layer = k_IgnoreRaycastLayer };
            woodsGo.transform.SetParent(landRoot, false);
            woodsGo.AddComponent<BalloonRideWoods>().SetBatches(batches.ToArray());
            return planted;
        }

        static void Show(string name, Transform parent, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.isStatic = false;
        }

        /// <summary>
        /// The meshes into this scene's own asset, each written over the one of its name already there so its fileID stays (N-287); the asset's
        /// old meshes no longer made are removed.
        /// </summary>
        static void SaveMeshes(List<Mesh> made)
        {
            var old = AssetDatabase.LoadAllAssetsAtPath(k_LandPath).OfType<Mesh>().ToDictionary(m => m.name);
            bool exists = AssetDatabase.LoadMainAssetAtPath(k_LandPath) != null;
            var host = exists ? AssetDatabase.LoadMainAssetAtPath(k_LandPath) : null;
            foreach (var renderer in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var mesh = renderer.sharedMesh;
                if (mesh == null || !made.Contains(mesh))
                    continue;
                if (old.TryGetValue(mesh.name, out var kept))
                {
                    kept.Clear();
                    kept.indexFormat = mesh.indexFormat;
                    kept.SetVertices(mesh.vertices);
                    if (mesh.normals.Length > 0)
                        kept.SetNormals(mesh.normals);
                    kept.SetUVs(0, mesh.uv);
                    kept.SetTriangles(mesh.triangles, 0);
                    kept.RecalculateBounds();
                    renderer.sharedMesh = kept;
                    old.Remove(mesh.name);
                }
                else if (host == null)
                {
                    AssetDatabase.CreateAsset(mesh, k_LandPath);
                    host = mesh;
                }
                else
                    AssetDatabase.AddObjectToAsset(mesh, k_LandPath);
            }
            foreach (var stale in old.Values)
                if (stale != host)
                    Object.DestroyImmediate(stale, true);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- The balloon

        static (Transform balloon, Transform stand) BuildBalloon(Transform root)
        {
            var balloon = new GameObject("Balloon") { layer = k_IgnoreRaycastLayer }.transform;
            balloon.SetParent(root, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(k_BalloonModel);
            if (model != null)
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(model);
                copy.transform.SetParent(balloon, false);
                // Upright on the root, as Chapter 8 places it (the file's own root turn would lay the silk on its side).
                copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                // The book's fire is on the ground (Chapter 8 hides these the same way, Ch8Builder).
                foreach (var part in new[] { "Brazier", "Flame" })
                    if (copy.transform.Find(part) is { } piece)
                        piece.gameObject.SetActive(false);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                // Its silk full (the model's blend shapes start it laid out on the ground, as Chapter 8 needs).
                balloon.gameObject.AddComponent<BalloonFill>().Fill = 1f;
            }
            // Her feet on the basket's floor (3.5 cm, measured for Chapter 8), and a little, as her soles reach just under her root.
            var stand = new GameObject("Stand").transform;
            stand.SetParent(balloon, false);
            stand.localPosition = new Vector3(0f, 0.035f + 0.011f, 0f);
            return (balloon, stand);
        }

        static void AddToBuild()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == k_ScenePath))
                return;
            scenes.Add(new EditorBuildSettingsScene(k_ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
