using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapters 4 and 5 in sight of each other, each in its own scene (N-65; the user: 「第四章的尽头应该完全能看到第五章的 assets，只是你没法接近」,
    /// the commander: not merged). From Chapter 4's river bank, over the water, Chapter 5's field: its own carpet on its own
    /// ground, river laid on river (<see cref="k_FieldFromCh4"/>), two draws; its forest the far trees already there. From Chapter 5's south edge, Chapter 4's second gulf with the Kalidahs' woods behind it and
    /// the road going on: the walls are Chapter 4's own builder, the rocks along the rim are why she stops. Nothing here is solid but the rocks.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        /// <summary>Chapter 5's z + this = Chapter 4's z, so the two rivers lie one on the other.</summary>
        const float k_FieldFromCh4 = 47f;
        const string k_FarPoppies = "Assets/_Project/Art/Graybox/Ch4_FarPoppies";

        /// <summary>Chapter 5's south edge: the same gulf as Chapter 4's second, just past its land.</summary>
        static readonly Gulf k_Ch5BackGulf = new() { Centre = -65.5f, HalfWidth = 5f, BedHalf = 4.2f, Depth = 26f };

        /// <summary>The field's ground, seen from Chapter 4: 1 inside it, falling to 0 where Chapter 4's far bank takes over.</summary>
        static float FieldKeeps(float x, float z) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_FieldEast + 12f, k_FieldEast, Mathf.Abs(x))) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_FieldNorth + k_FieldFromCh4 + 12f, k_FieldNorth + k_FieldFromCh4, z));

        static float FieldGround(float x, float z) => Ch5Ground(x, Mathf.Max(z - k_FieldFromCh4, k_Ch5FlatStart));

        const float k_Ch5FlatStart = 15f;

        /// <summary>Chapter 4: the field over the river, from copies of Chapter 5's carpet, since building Chapter 5 deletes and remakes its own.</summary>
        static void BuildCh5FarView(Transform parent)
        {
            var root = new GameObject("Ch5FarView").transform;
            root.SetParent(parent);
            ProjectSetup.EnsureFolder(k_FarPoppies);
            s_Ch5RoadNorth ??= Curve(k_Ch5RoadNorthBends);
            // As Chapter 5's own carpet (BuildPoppyCarpet), but finer: that one starts 38 m from her, this one 16 m, over the water.
            const float cell = 1f;
            float west = -k_FieldEast, south = Ch5NorthBank - 1f;
            int across = Mathf.CeilToInt(2f * k_FieldEast / cell) + 1, deep = Mathf.CeilToInt((k_FieldNorth - south) / cell) + 1;
            var vertices = new Vector3[across * deep];
            var colours = new Color32[across * deep];
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    float x = west + i * cell, z = south + j * cell, at = z + k_FieldFromCh4;
                    vertices[j * across + i] = new Vector3(x, Ch4FarGround(x, at), at);
                    float tint = Mathf.Clamp01(0.62f * Mathf.PerlinNoise(x * 0.07f + 3f, z * 0.07f + 8f) + 0.19f);
                    float full = Mathf.InverseLerp(0.15f, 0.8f, PoppyDensity(x, z)) * Mathf.InverseLerp(2.4f, 3.6f, OzLand.DistanceToPolyline(new Vector2(x, z), s_Ch5RoadNorth, out _));
                    colours[j * across + i] = new Color(tint, full, 0f, 1f);
                }
            var triangles = new List<int>();
            for (int j = 0; j < deep - 1; j++)
                for (int i = 0; i < across - 1; i++)
                {
                    int a = j * across + i, c = a + across;
                    if (colours[a].g + colours[a + 1].g + colours[c].g + colours[c + 1].g > 0)
                        triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ch4_FarCarpet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vertices, colors32 = colours };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.up * 2f);
            mesh = KeptCopy(mesh, $"{k_FarPoppies}/SM_FarCarpet.asset");
            foreach (var (name, lift) in new[] { ("Low", 0.42f), ("High", 0.6f) })
            {
                var look = KeptCopy(AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch5_PoppyCarpet{name}.mat"), $"{k_FarPoppies}/Ch4_FarCarpet{name}.mat");
                // There is no plant to hand over from out here: all in, from the nearest she can stand.
                look.SetFloat("_FadeFrom", 0f);
                look.SetFloat("_FadeTo", 0.01f);
                look.SetFloat("_CellSize", 0.52f);
                EditorUtility.SetDirty(look);
                var layer = new GameObject("FarCarpet" + name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                layer.transform.SetParent(root);
                layer.transform.position = Vector3.up * lift;
                layer.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = look;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                RoadClearance.Allow(layer);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>A copy that keeps its file and id from build to build: a scene and a tile built at different times both still find it.</summary>
        static T KeptCopy<T>(T source, string path) where T : Object
        {
            if (source == null)
                return null;
            var kept = AssetDatabase.LoadAssetAtPath<T>(path);
            if (kept == null)
            {
                kept = Object.Instantiate(source);
                kept.name = System.IO.Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(kept, path);
                return kept;
            }
            EditorUtility.CopySerialized(source, kept);
            kept.name = System.IO.Path.GetFileNameWithoutExtension(path);
            EditorUtility.SetDirty(kept);
            return kept;
        }

        /// <summary>Is (x, z) in the gulf south of Chapter 5, or on its rim, or in the way the road goes on past it?</summary>
        static bool InCh5BackGulf(float x, float z) => z < -56f && z > -82f && GulfKeeps(x) > 0.01f && Mathf.Abs(z - k_Ch5BackGulf.Centre - GulfShift(x)) < k_Ch5BackGulf.HalfWidth * GulfNarrows(x) + 2.5f;

        static bool OnCh5BackRoad(float x, float z) => z < -70f && Mathf.Abs(x - Ch5BackRoadX(z)) < 4f + (-70f - z) * 0.05f;

        static float Ch5BackRoadX(float z) => 0.5f + 2.2f * Mathf.Sin((z + 70f) * 0.03f);

        /// <summary>Chapter 5: the gulf at its south edge, the road going on beyond it, and the rocks along the rim that stop her before the wall does.</summary>
        static void BuildCh4BackView(Transform parent)
        {
            var root = new GameObject("Ch4BackView").transform;
            root.SetParent(parent);
            var saved = new List<Object>();
            int triangles = 0;
            var rock = CliffFaceMaterial();
            var black = Mat("Ch4_Abyss", Color.black);
            black.shader = Shader.Find("YBR/Abyss");
            EditorUtility.SetDirty(black);
            BuildGulfWalls(root, k_Ch5BackGulf, 53, rock, black, saved, ref triangles, Ch5Ground);

            // The road on, a ribbon on the far side, as Chapter 4's own far road is.
            var road = Mat("Ch4_FarRoad", new Color(1f, 0.95f, 0.8f));
            road.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch4/T_Ch4_FarBrick.png"));
            EditorUtility.SetDirty(road);
            var v = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            float farRim = k_Ch5BackGulf.Centre - k_Ch5BackGulf.HalfWidth - 0.6f;
            for (float z = farRim; z >= -150f; z -= 2f)
            {
                float x = Ch5BackRoadX(z), half = 1.6f;
                v.Add(new Vector3(x - half, Ch5Ground(x - half, z) + 0.04f, z));
                v.Add(new Vector3(x + half, Ch5Ground(x + half, z) + 0.04f, z));
                u.Add(new Vector2(0f, z * 0.25f));
                u.Add(new Vector2(1f, z * 0.25f));
                int i = v.Count - 2;
                if (i > 0)
                    t.AddRange(new[] { i - 2, i - 1, i, i - 1, i + 1, i });
            }
            var ribbon = new Mesh { name = "Ch5_BackRoad" };
            ribbon.SetVertices(v);
            ribbon.SetUVs(0, u);
            ribbon.SetTriangles(t, 0);
            ribbon.RecalculateNormals();
            ribbon.RecalculateBounds();
            Show("BackRoad", root, ribbon, road, saved);

            const string path = "Assets/_Project/Art/Graybox/Ch5_BackView.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(saved[0], path);
            for (int i = 1; i < saved.Count; i++)
                AssetDatabase.AddObjectToAsset(saved[i], path);
            AssetDatabase.SaveAssets();

            // Solid rocks, unevenly, so the wall a step behind them is never what she walks into first.
            var rim = new GameObject("RimRocks").transform;
            rim.SetParent(root);
            var random = new System.Random(53);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            for (float x = OzLand.GroundWest + 3f; x < OzLand.GroundEast - 3f; x += Range(2.4f, 5f))
                Ch5MossyRock(rim, x, Range(-59.6f, -57.4f), Range(0.9f, 2.1f), Range(0f, 360f));
            Debug.Log($"[YBR] Ch5 back view: gulf walls {triangles} tris");
        }
    }
}
