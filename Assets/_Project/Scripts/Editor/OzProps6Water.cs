using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The water in the Emerald City's fountains (the user, N-81: they didn't play at all). The stone and the places the water
    /// comes from are the 建模 session's (EC2_Fountains.json: each bowl's surface, each jet's place, direction and kind);
    /// everything wet is made here from those. Each jet is worked out as a real fall, so it lands where it lands:
    /// spills over the bowls' notches, small arcs up into the bowl from the crystal's foot and in from the pool's rim, a
    /// spout straight up. One tube mesh (YBR/OzFountainStream), a surface for each bowl (YBR/OzFountainPool) that rings
    /// where the water lands, and three particle systems (YBR/OzWaterSpray): splashes, the spout's crown, a little mist.
    /// None of it is solid; ignored layer.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        [System.Serializable]
        class FountainPool { public float height, innerRadius, outerRadius; }

        [System.Serializable]
        class FountainJet { public string name, kind; public float[] position, direction; }

        [System.Serializable]
        class FountainData { public FountainPool[] pools; public FountainJet[] jets; }

        [System.Serializable]
        class FountainFile { public FountainData EC2_FountainCourt, EC2_FountainStreet; }

        const float k_WaterGravity = 9.81f;

        /// <summary>
        /// The water in the fountain <paramref name="part"/> (the key in the file), under <paramref name="fountain"/> at the model's own coordinates, times <paramref name="scale"/>: the falls are worked out at that size, not shrunk.
        /// <paramref name="assets"/> names what it saves, one name to one fountain: a second fountain under the same name deletes the first one's meshes and materials, and the first is left with no water (N-81's street fountain lost its so).
        /// </summary>
        public static void FountainWater(Transform fountain, string part, string json, float scale = 1f, string assets = null, bool perfume = false)
        {
            var file = JsonUtility.FromJson<FountainFile>(json);
            var data = part == "EC2_FountainCourt" ? file.EC2_FountainCourt : file.EC2_FountainStreet;
            if (data == null || data.pools == null || data.jets == null)
            {
                Debug.LogWarning($"[YBR] No water for {part}: nothing in the file");
                return;
            }
            assets ??= part;
            foreach (var pool in data.pools)
            {
                pool.height *= scale;
                pool.innerRadius *= scale;
                pool.outerRadius *= scale;
            }
            foreach (var jet in data.jets)
                for (int i = 0; i < jet.position.Length; i++)
                    jet.position[i] *= scale;
            // Spray doesn't shrink as far as what throws it: small drops off a small fountain still have to be seen.
            float spray = Mathf.Sqrt(scale);
            var drops = perfume ? new Color(0.72f, 1f, 0.8f) : Color.white;
            const string folder = "Assets/_Project/Art/Graybox/Ch6_Fountains";
            ProjectSetup.EnsureFolder(folder);
            float size = data.pools[0].outerRadius;
            var root = new GameObject("Water") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(fountain, false);

            var landings = new List<(int pool, Vector3 at, string kind)>();
            var apexes = new List<Vector3>();
            var tube = new TubeBuilder(0.09f * scale);
            foreach (var jet in data.jets)
            {
                var from = new Vector3(jet.position[0], jet.position[1], jet.position[2]);
                var way = new Vector3(jet.direction[0], jet.direction[1], jet.direction[2]).normalized;
                switch (jet.kind)
                {
                    case "spout":
                    {
                        float rise = size * 0.46f;
                        var top = from + Vector3.up * rise;
                        tube.Add(new[] { from, Vector3.Lerp(from, top, 0.5f), top }, size * 0.018f, size * 0.009f, 1f);
                        apexes.Add(top);
                        break;
                    }
                    case "arc":
                    {
                        // Its speed from where it should land: a third of the way to the middle from the rim, or just out into the bowl.
                        bool inward = Vector3.Dot(new Vector3(from.x, 0f, from.z), way) < 0f;
                        float reach = inward ? new Vector2(from.x, from.z).magnitude * 0.5f : data.pools[LowestPoolUnder(data, from)].innerRadius * 0.52f;
                        var path = Fall(data, from, way * ArcSpeed(way, reach, from.y - data.pools[LowestPoolUnder(data, from)].height), out int pool);
                        tube.Add(path, size * 0.011f, size * 0.009f, 1f);
                        landings.Add((pool, path[path.Count - 1], "arc"));
                        break;
                    }
                    default:
                    {
                        var path = Fall(data, from, way * 0.55f, out int pool);
                        // A flat sheet over the notch, drawing in as it falls.
                        var outward = new Vector3(from.x, 0f, from.z).normalized;
                        tube.Add(path, size * 0.05f, size * 0.022f, 0.3f, outward);
                        landings.Add((pool, path[path.Count - 1], "spill"));
                        break;
                    }
                }
            }
            var mesh = tube.Build($"{assets}_Streams");
            string meshPath = $"{folder}/{assets}_Water.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var streamLook = FountainMaterial($"{assets}_Stream", "YBR/OzFountainStream", look =>
            {
                look.SetFloat("_Wobble", look.GetFloat("_Wobble") * scale);
                if (perfume)
                {
                    look.SetColor("_Deep", new Color(0.42f, 0.88f, 0.58f));
                    look.SetColor("_Bright", new Color(0.86f, 1f, 0.9f));
                }
            });
            var streams = new GameObject("Streams", typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
            streams.transform.SetParent(root.transform, false);
            streams.GetComponent<MeshFilter>().sharedMesh = mesh;
            streams.GetComponent<MeshRenderer>().sharedMaterial = streamLook;
            streams.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int i = 0; i < data.pools.Length; i++)
            {
                var pool = data.pools[i];
                int index = i;
                var surface = PoolSurface(pool, $"{assets}_Pool{i}");
                AssetDatabase.AddObjectToAsset(surface, meshPath);
                var poolLook = FountainMaterial($"{assets}_Pool{i}", "YBR/OzFountainPool", look =>
                {
                    look.SetFloat("_WaveLength", look.GetFloat("_WaveLength") * scale);
                    look.SetFloat("_FoamSize", look.GetFloat("_FoamSize") * scale);
                    if (perfume)
                    {
                        look.SetColor("_Shallow", new Color(0.14f, 0.6f, 0.34f));
                        look.SetColor("_Sky", new Color(0.68f, 0.95f, 0.74f));
                    }
                    int slot = 0;
                    foreach (var kind in new[] { "spill", "arc" })
                    {
                        var here = landings.Where(l => l.pool == index && l.kind == kind).ToList();
                        if (here.Count == 0)
                            continue;
                        float radius = here.Average(l => new Vector2(l.at.x, l.at.z).magnitude);
                        float first = Mathf.Atan2(here[0].at.z, here[0].at.x);
                        look.SetVector(slot++ == 0 ? "_RingA" : "_RingB", new Vector4(radius, here.Count, first, kind == "spill" ? 1f : 0.7f));
                    }
                    if (apexes.Count > 0 && index == data.pools.Length - 1 && slot < 2)
                        look.SetVector(slot == 0 ? "_RingA" : "_RingB", new Vector4(0f, 1f, 0f, 0.6f));
                });
                var water = new GameObject($"Pool{i}", typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                water.transform.SetParent(root.transform, false);
                water.GetComponent<MeshFilter>().sharedMesh = surface;
                water.GetComponent<MeshRenderer>().sharedMaterial = poolLook;
                water.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var spots = landings.Select(l => l.at).ToArray();
            var sprayLook = FountainMaterial($"{assets}_Spray", "YBR/OzWaterSpray");
            var mistLook = FountainMaterial($"{assets}_Mist", "YBR/OzWaterSpray", look => look.SetFloat("_Softness", 1f));
            var emitters = PointsMesh(spots, Vector3.up, $"{assets}_Landings");
            AssetDatabase.AddObjectToAsset(emitters, meshPath);
            // Thrown up off where the water lands, and back down.
            FountainParticles(root.transform, "Splashes", emitters, sprayLook, 30f * spots.Length / 8f + 40f, new Vector2(0.28f, 0.55f), new Vector2(0.5f, 1.25f) * spray, new Vector2(0.012f, 0.034f) * spray, 0.85f, new Color(drops.r, drops.g, drops.b, 0.75f), true);
            FountainParticles(root.transform, "Mist", emitters, mistLook, 3f * spots.Length / 8f + 4f, new Vector2(0.8f, 1.5f), new Vector2(0.05f, 0.2f) * spray, new Vector2(0.18f, 0.42f) * spray, -0.01f, new Color(drops.r, drops.g, drops.b, 0.085f), false);
            if (apexes.Count > 0)
            {
                var crown = PointsMesh(apexes.ToArray(), Vector3.up, $"{assets}_Crown");
                AssetDatabase.AddObjectToAsset(crown, meshPath);
                FountainParticles(root.transform, "Crown", crown, sprayLook, 110f * size / 3f + 40f, new Vector2(0.4f, 0.75f), new Vector2(0.45f, 1.2f) * spray, new Vector2(0.014f, 0.038f) * spray, 0.85f, new Color(drops.r, drops.g, drops.b, 0.82f), true, 0.65f);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] {assets} water: {data.jets.Length} jets, {landings.Count} landings, {mesh.triangles.Length / 3} triangles of stream");
        }

        static int LowestPoolUnder(FountainData data, Vector3 from)
        {
            float radius = new Vector2(from.x, from.z).magnitude;
            int best = 0;
            for (int i = 0; i < data.pools.Length; i++)
                if (Mathf.Abs(data.pools[i].height - from.y) < 0.5f && radius < data.pools[i].outerRadius + 0.2f)
                    best = i;
            return best;
        }

        /// <summary>How fast to leave along <paramref name="way"/> to come down <paramref name="reach"/> away and <paramref name="drop"/> lower.</summary>
        static float ArcSpeed(Vector3 way, float reach, float drop)
        {
            float flat = new Vector2(way.x, way.z).magnitude;
            float climb = way.y / Mathf.Max(flat, 0.01f);
            return Mathf.Sqrt(k_WaterGravity * reach * reach / (2f * flat * flat * Mathf.Max(reach * climb + drop, 0.02f)));
        }

        /// <summary>A fall from here until it comes down on a bowl's water or, failing that, the ground.</summary>
        static List<Vector3> Fall(FountainData data, Vector3 from, Vector3 velocity, out int pool)
        {
            var path = new List<Vector3> { from };
            var at = from;
            pool = 0;
            const float step = 0.025f;
            for (int i = 0; i < 400; i++)
            {
                velocity += Vector3.down * k_WaterGravity * step;
                var next = at + velocity * step;
                float radius = new Vector2(next.x, next.z).magnitude;
                for (int p = data.pools.Length - 1; p >= 0; p--)
                    if (velocity.y < 0f && at.y >= data.pools[p].height && next.y <= data.pools[p].height && radius <= data.pools[p].outerRadius + 0.02f)
                    {
                        float k = (at.y - data.pools[p].height) / Mathf.Max(at.y - next.y, 1e-4f);
                        path.Add(Vector3.Lerp(at, next, k));
                        pool = p;
                        return path;
                    }
                path.Add(next);
                at = next;
                if (next.y < 0f)
                    break;
            }
            return path;
        }

        /// <summary>A disc at the bowl's water, as wide as its notches: wider, it comes through the shell-shaped bowl (建模's figures).</summary>
        static Mesh PoolSurface(FountainPool pool, string name)
        {
            const int around = 96, rings = 5;
            var vertices = new List<Vector3> { new(0f, pool.height, 0f) };
            var triangles = new List<int>();
            for (int r = 1; r <= rings; r++)
                for (int a = 0; a < around; a++)
                {
                    float angle = a * Mathf.PI * 2f / around;
                    float radius = pool.innerRadius * r / rings;
                    vertices.Add(new Vector3(radius * Mathf.Cos(angle), pool.height, radius * Mathf.Sin(angle)));
                }
            for (int a = 0; a < around; a++)
            {
                int next = (a + 1) % around;
                triangles.AddRange(new[] { 0, 1 + next, 1 + a });
                for (int r = 1; r < rings; r++)
                {
                    int i0 = 1 + (r - 1) * around + a, i1 = 1 + (r - 1) * around + next, o0 = i0 + around, o1 = i1 + around;
                    triangles.AddRange(new[] { i0, i1, o0, i1, o1, o0 });
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Its values go in before it is saved: set on the saved asset afterwards they stayed in memory, and only the first fountain built ever kept its rings.</summary>
        static Material FountainMaterial(string name, string shader, System.Action<Material> values = null)
        {
            string path = $"Assets/_Project/Art/Graybox/Ch6_Fountains/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            var look = new Material(Shader.Find(shader));
            values?.Invoke(look);
            AssetDatabase.CreateAsset(look, path);
            return look;
        }

        /// <summary>Points for a particle system to emit from: one small triangle's worth at each, all pointing up.</summary>
        static Mesh PointsMesh(Vector3[] points, Vector3 up, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(points.Select(_ => up).ToArray());
            mesh.SetTriangles(Enumerable.Range(0, points.Length).SelectMany(i => new[] { i, i, i }).ToArray(), 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        static void FountainParticles(Transform parent, string name, Mesh from, Material look, float rate, Vector2 life, Vector2 speed, Vector2 size, float gravity, Color colour, bool streak, float spread = 0.4f)
        {
            var go = new GameObject(name, typeof(ParticleSystem)) { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 4f;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = colour;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = Mathf.CeilToInt(rate * life.y) + 16;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Mesh;
            shape.meshShapeType = ParticleSystemMeshShapeType.Vertex;
            shape.mesh = from;
            shape.randomDirectionAmount = spread;
            shape.sphericalDirectionAmount = 0f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(streak ? 1f : 0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (streak)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.05f;
                renderer.lengthScale = 1.2f;
            }
            ps.Play(true);
        }

        /// <summary>Tubes along paths, in one mesh: oval if given a wide direction, narrowing or widening from start to end, closing at the end.</summary>
        sealed class TubeBuilder
        {
            const int k_Sides = 8;
            readonly List<Vector3> m_Vertices = new();
            readonly List<Vector3> m_Normals = new();
            readonly List<Vector2> m_Uvs = new();
            readonly List<Color32> m_Colours = new();
            readonly List<int> m_Triangles = new();
            readonly float m_Spacing;

            public TubeBuilder(float spacing)
            {
                m_Spacing = spacing;
            }

            public void Add(IList<Vector3> path, float startRadius, float endRadius, float flatness, Vector3 wide = default)
            {
                var points = Thin(path);
                float along = 0f, total = 0f;
                for (int i = 1; i < points.Count; i++)
                    total += Vector3.Distance(points[i - 1], points[i]);
                int first = m_Vertices.Count;
                float seed = Mathf.Abs(points[0].x * 13.1f + points[0].z * 7.7f) % 5f;
                for (int i = 0; i < points.Count; i++)
                {
                    if (i > 0)
                        along += Vector3.Distance(points[i - 1], points[i]);
                    var tangent = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                    var right = wide.sqrMagnitude > 0.01f ? Vector3.Cross(wide, tangent).normalized : Vector3.Cross(Vector3.up + Vector3.right * 0.01f, tangent).normalized;
                    var out2 = Vector3.Cross(tangent, right).normalized;
                    float k = total > 0f ? along / total : 0f;
                    float radius = Mathf.Lerp(startRadius, endRadius, Mathf.Sqrt(k));
                    float thin = wide.sqrMagnitude > 0.01f ? Mathf.Lerp(flatness, 0.8f, k) : 1f;
                    byte end = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((total - along) / Mathf.Max(total * 0.22f, 0.05f)));
                    for (int s = 0; s <= k_Sides; s++)
                    {
                        float angle = s * Mathf.PI * 2f / k_Sides;
                        var normal = right * Mathf.Cos(angle) + out2 * Mathf.Sin(angle);
                        m_Vertices.Add(points[i] + right * Mathf.Cos(angle) * radius + out2 * Mathf.Sin(angle) * radius * thin);
                        m_Normals.Add(normal);
                        m_Uvs.Add(new Vector2((float)s / k_Sides, along + seed));
                        m_Colours.Add(new Color32(255, 255, 255, end));
                    }
                }
                int row = k_Sides + 1;
                for (int i = 0; i < points.Count - 1; i++)
                    for (int s = 0; s < k_Sides; s++)
                    {
                        int a = first + i * row + s, b = a + row;
                        m_Triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
            }

            /// <summary>The fall's points, no closer than a short stretch, its ends kept.</summary>
            List<Vector3> Thin(IList<Vector3> path)
            {
                var kept = new List<Vector3> { path[0] };
                for (int i = 1; i < path.Count - 1; i++)
                    if (Vector3.Distance(kept[kept.Count - 1], path[i]) > m_Spacing)
                        kept.Add(path[i]);
                kept.Add(path[path.Count - 1]);
                return kept;
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(m_Vertices);
                mesh.SetNormals(m_Normals);
                mesh.SetUVs(0, m_Uvs);
                mesh.SetColors(m_Colours);
                mesh.SetTriangles(m_Triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
