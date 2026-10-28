using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.EditorTools
{
    /// <summary>
    /// Fair-weather cumulus for every chapter's sky (ART-136/137: big white clouds over Oz; the procedural
    /// sky, OzSky.mat, has none and stays as it is). Each cloud is one mesh of soft camera-facing puffs drawn by
    /// the YBR/OzCloud shader: a flat base, a heaped body and two or three cauliflower towers on top, lit from
    /// the sun on one side and by the chapter's ambient sky on the other, soft and see-through at the edges,
    /// drifting and changing shape slowly (the user, 2026-10-28: the old clouds of white spheres were too
    /// plain). Spread over the whole sky, overhead too, the far ones thinned by the fog. On the ignored layer:
    /// no collider, no shadows cast or received, never in the NavMesh. Called once by each chapter's builder
    /// (and the big map's); the root is named "Clouds" (the big map's tiles leave theirs out by that name).
    /// </summary>
    public static class OzClouds
    {
        const string k_MaterialPath = "Assets/_Project/Art/Graybox/Materials/OzCloud.mat";
        const int k_IgnoreRaycast = 2;
        /// <summary>The shader's drift run (m): a cloud's mesh bounds must cover it.</summary>
        const float k_DriftRun = 160f;

        /// <summary>
        /// `count` clouds over the sky round `parent`'s origin, out to about `radius` metres (a few overhead,
        /// most towards the horizon), their bases `height` metres up give or take, higher the farther out.
        /// The same seed makes the same sky.
        /// </summary>
        public static Transform Build(Transform parent, int seed, float radius, float height, int count)
        {
            var root = new GameObject("Clouds") { layer = k_IgnoreRaycast }.transform;
            root.SetParent(parent, false);
            var material = CloudMaterial();
            var random = new System.Random(seed);
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

            // A few more clouds than asked for the overhead ones, so the horizon keeps its ring.
            int total = count + Mathf.Max(3, count / 3);
            for (int c = 0; c < total; c++)
            {
                bool overhead = c >= count;
                float angle = overhead ? Range(0f, Mathf.PI * 2f) : (c + Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                float distance = overhead ? radius * Range(0.05f, 0.55f) : radius * Range(0.75f, 1.3f);
                float up = height * Range(1.15f, 1.6f) + distance * 0.08f;
                var cloud = new GameObject("Cloud", typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycast };
                cloud.transform.SetParent(root, false);
                cloud.transform.SetLocalPositionAndRotation(new Vector3(Mathf.Cos(angle) * distance, up, Mathf.Sin(angle) * distance),
                    Quaternion.Euler(0f, Range(0f, 360f), 0f));
                float width = overhead ? Range(45f, 75f) : Range(55f, 105f);
                cloud.GetComponent<MeshFilter>().sharedMesh = CumulusMesh(random, width);
                var renderer = cloud.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return root;
        }

        struct Puff
        {
            public Vector3 Centre;
            public float Radius;
        }

        /// <summary>
        /// One cumulus `width` metres across, origin at the middle of its flat base: a base layer of wide low
        /// puffs, a heaped body under a dome profile, and cauliflower towers of shrinking puffs with small
        /// bumps round their tops. Four vertices a puff (the shader turns them to face the camera).
        /// </summary>
        static Mesh CumulusMesh(System.Random random, float width)
        {
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
            float a = width / 2f, b = a * Range(0.5f, 0.7f), tall = width * Range(0.32f, 0.48f);
            var puffs = new List<Puff>();
            void Add(Vector3 centre, float radius) => puffs.Add(new Puff { Centre = centre, Radius = radius });
            Vector2 InEllipse(float shrink)
            {
                float t = Range(0f, Mathf.PI * 2f), s = Mathf.Sqrt(Range(0f, 1f)) * shrink;
                return new Vector2(Mathf.Cos(t) * a * s, Mathf.Sin(t) * b * s);
            }
            float Dome(Vector2 p) => Mathf.Clamp01(1f - (p.x * p.x) / (a * a) - (p.y * p.y) / (b * b));

            // The base: wide, low, overlapping, their bottoms cut flat by the shader.
            int baseCount = Mathf.RoundToInt(width / 7f);
            for (int i = 0; i < baseCount; i++)
            {
                var p = InEllipse(0.9f);
                float radius = width * Range(0.13f, 0.19f);
                Add(new Vector3(p.x, radius * 0.45f, p.y), radius);
            }
            // The body under a dome.
            int bodyCount = Mathf.RoundToInt(width / 5f);
            for (int i = 0; i < bodyCount; i++)
            {
                var p = InEllipse(0.85f);
                float u = Dome(p);
                float radius = width * Range(0.1f, 0.17f) * (0.65f + 0.35f * u);
                Add(new Vector3(p.x, tall * Mathf.Pow(u, 0.75f) * Range(0.45f, 0.85f) + radius * 0.3f, p.y), radius);
            }
            // Cauliflower towers: stacks of shrinking puffs, with small bumps round each top.
            int towers = random.Next(2, 4);
            for (int k = 0; k < towers; k++)
            {
                var p = InEllipse(0.5f);
                float y = tall * Mathf.Pow(Dome(p), 0.75f) * 0.55f;
                float radius = width * Range(0.12f, 0.16f);
                int levels = random.Next(2, 4);
                for (int level = 0; level < levels; level++)
                {
                    var centre = new Vector3(p.x + Range(-0.15f, 0.15f) * radius, y, p.y + Range(-0.15f, 0.15f) * radius);
                    Add(centre, radius);
                    if (level == levels - 1)
                        for (int bump = 0; bump < 4; bump++)
                        {
                            var dir = new Vector3(Range(-1f, 1f), Range(0.25f, 1f), Range(-1f, 1f)).normalized;
                            Add(centre + dir * radius * 0.55f, radius * Range(0.55f, 0.7f));
                        }
                    y += radius * Range(0.7f, 0.95f);
                    radius *= Range(0.7f, 0.85f);
                }
            }

            // Inner puffs first, outer ones over them (the shader blends without depth).
            var core = new Vector3(0f, tall * 0.3f, 0f);
            puffs = puffs.OrderBy(p => Vector3.Scale(p.Centre - core, new Vector3(1f / a, 1f / tall, 1f / b)).sqrMagnitude).ToList();

            int n = puffs.Count;
            var vertices = new Vector3[n * 4];
            var normals = new Vector3[n * 4];
            var corners = new Vector2[n * 4];
            var data = new Vector4[n * 4];
            var indices = new int[n * 6];
            var cornerOf = new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
            float maxRadius = 0f;
            for (int i = 0; i < n; i++)
            {
                var puff = puffs[i];
                var outward = puff.Centre - core;
                outward.y *= 1.4f;          // tops face up, the base faces down
                outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.up;
                float height = Mathf.Clamp01(puff.Centre.y / (tall * 1.4f));
                float seed = Range(0f, 1f);
                for (int v = 0; v < 4; v++)
                {
                    vertices[i * 4 + v] = puff.Centre;
                    normals[i * 4 + v] = outward;
                    corners[i * 4 + v] = cornerOf[v];
                    data[i * 4 + v] = new Vector4(puff.Radius, height, 0f, seed);
                }
                indices[i * 6] = i * 4;
                indices[i * 6 + 1] = i * 4 + 1;
                indices[i * 6 + 2] = i * 4 + 2;
                indices[i * 6 + 3] = i * 4;
                indices[i * 6 + 4] = i * 4 + 2;
                indices[i * 6 + 5] = i * 4 + 3;
                maxRadius = Mathf.Max(maxRadius, puff.Radius);
            }
            var mesh = new Mesh { name = "Cumulus" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, data);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            // Bounds for the billboards, the puffs' swell and the wind's drift (either way along its run).
            var bounds = new Bounds(new Vector3(0f, tall * 0.6f, 0f), new Vector3(width, tall * 1.6f, width));
            bounds.Expand(maxRadius * 2.5f + k_DriftRun);
            mesh.bounds = bounds;
            return mesh;
        }

        static Material CloudMaterial()
        {
            var shader = Shader.Find("YBR/OzCloud");
            var material = AssetDatabase.LoadAssetAtPath<Material>(k_MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, k_MaterialPath);
            }
            material.shader = shader;
            material.shaderKeywords = System.Array.Empty<string>();
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            // The look, set here every build (the material keeps whatever it was made with otherwise).
            material.SetColor("_LitColor", new Color(1f, 0.97f, 0.92f));
            material.SetColor("_ShadeColor", new Color(0.72f, 0.79f, 0.95f));     // a little cool grey-blue
            material.SetFloat("_ShadeFloor", 0.3f);
            material.SetFloat("_Brightness", 1.05f);
            material.SetFloat("_Silver", 0.8f);
            material.SetFloat("_Softness", 0.24f);
            material.SetFloat("_NoiseScale", 1.6f);
            material.SetFloat("_Opacity", 0.97f);
            material.SetFloat("_BaseFade", 6f);
            material.SetFloat("_FogScale", 0.35f);
            material.SetVector("_Wind", new Vector4(0.35f, 0f, 0.12f, 0f));
            material.SetFloat("_Morph", 0.08f);
            material.SetFloat("_DriftRun", k_DriftRun);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
