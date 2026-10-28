using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The Prologue's Kansas prairie: sun-burnt grass from the house out to the horizon (the user,
    /// 2026-10-28: "一望无垠，远去看都是草"). Crossed cards from the prairie atlas
    /// (SourceArt/tools/prairie_atlas.py) on flat ground, sown in rings: short and thin in the trodden
    /// yard, thick where Dorothy can walk, then ever larger and sparser tufts out to a few hundred metres,
    /// where the fog takes over. A ring's tufts grow with distance, so far off a few big cards still close
    /// the ground the way thousands of small ones do near by. Sown at load (fixed seed) into chunks culled
    /// on their own; the OzGrass shader sways them. Walked through, so no collider.
    /// Unlike GrassField (Oz's rolling meadow on OzLand), the ground here is the flat plane at y = 0.
    /// </summary>
    [ExecuteAlways]
    public class PrairieGrass : MonoBehaviour
    {
        /// <summary>A band round the centre: how thick (tufts per m²) and how big, from its inner to its outer edge.</summary>
        [Serializable]
        public struct Ring
        {
            public float Inner, Outer;
            public float Density;
            public float ScaleInner, ScaleOuter;
            public float ChunkSize;
            [Tooltip("Metres over which the ring thins out at each edge (not the inner edge at the middle), so overlapping rings cross-fade.")]
            public float Fade;
        }

        [SerializeField] Material m_Material;
        [SerializeField] int m_Seed = 31;
        [SerializeField] Ring[] m_Rings = Array.Empty<Ring>();
        [Tooltip("Rectangular clearings (x, z, width, depth): the house, the barn, the pump.")]
        [SerializeField] Rect[] m_Boxes = Array.Empty<Rect>();
        [Tooltip("Where the grass thins (x, z, radius): the yard round the house. Full grass from twice the radius.")]
        [SerializeField] Vector3[] m_Trodden = Array.Empty<Vector3>();

        [Tooltip("Wind at the tips and how fast it rolls, calm and in the full storm (WindController.GlobalIntensity).")]
        [SerializeField] Vector2 m_WindStrength = new(0.16f, 0.5f);
        [SerializeField] Vector2 m_WindSpeed = new(1.3f, 3.2f);

        readonly List<GameObject> m_Chunks = new();
        Material m_Runtime;
        float m_LastStorm = -1f;

        public void Configure(Material material, Ring[] rings, Rect[] boxes, Vector3[] trodden)
        {
            m_Material = material;
            m_Rings = rings;
            m_Boxes = boxes;
            m_Trodden = trodden;
            if (isActiveAndEnabled)
            {
                OnDisable();
                Build();
            }
        }

        /// <summary>How many tufts were sown (for checks).</summary>
        public int TuftCount { get; private set; }

        void OnEnable() => Build();

        void OnDisable()
        {
            foreach (var chunk in m_Chunks)
            {
                if (chunk == null)
                    continue;
                var mesh = chunk.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying)
                {
                    Destroy(mesh);
                    Destroy(chunk);
                }
                else
                {
                    DestroyImmediate(mesh);
                    DestroyImmediate(chunk);
                }
            }
            m_Chunks.Clear();
            if (m_Runtime != null)
            {
                Destroy(m_Runtime);
                m_Runtime = null;
            }
        }

        /// <summary>When the cyclone comes the grass heaves like water: stronger, faster wind as the storm rises.</summary>
        void Update()
        {
            if (m_Runtime == null)
                return;
            float storm = WindController.GlobalIntensity;
            if (Mathf.Abs(storm - m_LastStorm) < 0.002f)
                return;
            m_LastStorm = storm;
            m_Runtime.SetFloat("_WindStrength", Mathf.Lerp(m_WindStrength.x, m_WindStrength.y, storm));
            m_Runtime.SetFloat("_WindSpeed", Mathf.Lerp(m_WindSpeed.x, m_WindSpeed.y, storm));
        }

        void Build()
        {
            if (m_Material == null)
                return;
            // In play a copy of the material, so the storm's wind never writes into the asset.
            if (Application.isPlaying)
            {
                m_Runtime = new Material(m_Material) { name = m_Material.name + " (storm)" };
                m_LastStorm = -1f;
            }
            var material = m_Runtime != null ? m_Runtime : m_Material;
            TuftCount = 0;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color32>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int ringIndex = 0; ringIndex < m_Rings.Length; ringIndex++)
            {
                var ring = m_Rings[ringIndex];
                // Each ring its own numbers, so changing one never reshuffles another.
                var random = new System.Random(m_Seed + 977 * ringIndex);
                float R() => (float)random.NextDouble();
                int cells = Mathf.CeilToInt(2f * ring.Outer / ring.ChunkSize);
                float origin = -cells * ring.ChunkSize / 2f;
                for (int cx = 0; cx < cells; cx++)
                {
                    for (int cz = 0; cz < cells; cz++)
                    {
                        float x0 = origin + cx * ring.ChunkSize, z0 = origin + cz * ring.ChunkSize;
                        // Skip chunks wholly inside the ring's hole or outside its edge (corners checked).
                        float near = new Vector2(Mathf.Max(0f, Mathf.Max(x0, -(x0 + ring.ChunkSize))), Mathf.Max(0f, Mathf.Max(z0, -(z0 + ring.ChunkSize)))).magnitude;
                        float far = new Vector2(Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x0 + ring.ChunkSize)), Mathf.Max(Mathf.Abs(z0), Mathf.Abs(z0 + ring.ChunkSize))).magnitude;
                        if (near >= ring.Outer || far <= ring.Inner)
                            continue;
                        vertices.Clear();
                        uvs.Clear();
                        colours.Clear();
                        normals.Clear();
                        triangles.Clear();
                        int tries = Mathf.RoundToInt(ring.ChunkSize * ring.ChunkSize * ring.Density);
                        for (int n = 0; n < tries; n++)
                        {
                            // Draw every number even for a rejected spot, so each chunk never depends on another's.
                            float x = x0 + R() * ring.ChunkSize, z = z0 + R() * ring.ChunkSize;
                            float keep = R(), yaw = R() * Mathf.PI, size = R(), kind = R(), tint = R();
                            var p = new Vector2(x, z);
                            float r = p.magnitude;
                            if (r < ring.Inner || r >= ring.Outer || keep >= Share(p) * Edge(ring, r))
                                continue;
                            float t = Mathf.InverseLerp(ring.Inner, ring.Outer, r);
                            float scale = Mathf.Lerp(ring.ScaleInner, ring.ScaleOuter, t) * (0.7f + 0.6f * size) * Trodden(p, 0.55f);
                            AddTuft(new Vector3(x, 0f, z), yaw, scale, Cell(kind, r), tint, vertices, uvs, colours, normals, triangles);
                            TuftCount++;
                        }
                        if (vertices.Count == 0)
                            continue;
                        var mesh = new Mesh { name = $"Prairie_{ringIndex}_{cx}_{cz}", hideFlags = HideFlags.DontSave };
                        if (vertices.Count > 65535)
                            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        mesh.SetVertices(vertices);
                        mesh.SetUVs(0, uvs);
                        mesh.SetColors(colours);
                        mesh.SetNormals(normals);
                        mesh.SetTriangles(triangles, 0);
                        mesh.RecalculateBounds();
                        var bounds = mesh.bounds;
                        bounds.Expand(new Vector3(0.8f, 0.2f, 0.8f));      // room for the wind
                        mesh.bounds = bounds;
                        var chunk = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                        chunk.transform.SetParent(transform, false);
                        chunk.GetComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = chunk.GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = material;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        m_Chunks.Add(chunk);
                    }
                }
            }
        }

        /// <summary>The share kept at distance r for the ring's soft edges.</summary>
        static float Edge(Ring ring, float r)
        {
            if (ring.Fade <= 0f)
                return 1f;
            float outer = Mathf.Clamp01((ring.Outer - r) / ring.Fade);
            float inner = ring.Inner > 0f ? Mathf.Clamp01((r - ring.Inner) / ring.Fade) : 1f;
            return Mathf.Min(inner, outer);
        }

        /// <summary>The share of tries kept at p: none in the boxes, thin in the trodden yard.</summary>
        float Share(Vector2 p)
        {
            foreach (var box in m_Boxes)
                if (box.Contains(p))
                    return 0f;
            return Trodden(p, 0.15f);
        }

        /// <summary>1 away from the trodden yards, falling to `least` at their middle.</summary>
        float Trodden(Vector2 p, float least)
        {
            float f = 1f;
            foreach (var yard in m_Trodden)
            {
                float d = Vector2.Distance(p, new Vector2(yard.x, yard.y));
                f = Mathf.Min(f, Mathf.Lerp(least, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yard.z, yard.z * 2f, d))));
            }
            return f;
        }

        /// <summary>Which atlas cell: 0 bunch grass, 1 bluestem, 2 short dry grass, 3 foxtail. Short grass near the house, tall far off.</summary>
        static int Cell(float roll, float r)
        {
            float shortShare = Mathf.Lerp(0.45f, 0.1f, Mathf.InverseLerp(8f, 40f, r));
            if (roll < shortShare)
                return 2;
            roll = (roll - shortShare) / (1f - shortShare);
            return roll < 0.5f ? 0 : roll < 0.78f ? 3 : 1;
        }

        static readonly Vector2[] k_CellOrigins = { new(0f, 0f), new(0.5f, 0f), new(0f, 0.5f), new(0.5f, 0.5f) };

        static void AddTuft(Vector3 root, float yaw, float scale, int cell, float tint, List<Vector3> vertices, List<Vector2> uvs,
            List<Color32> colours, List<Vector3> normals, List<int> triangles)
        {
            float height = (cell == 1 || cell == 3 ? 0.62f : cell == 2 ? 0.34f : 0.48f) * scale;
            float width = height * 1.2f;
            var o = k_CellOrigins[cell];
            // A little variety: some tufts paler and drier, some a touch browner.
            var colour = Color.Lerp(new Color(0.9f, 0.88f, 0.82f), new Color(1.05f, 1.0f, 0.9f), tint);
            byte r = (byte)Mathf.Clamp(colour.r * 230f, 0f, 255f), g = (byte)Mathf.Clamp(colour.g * 230f, 0f, 255f), b = (byte)Mathf.Clamp(colour.b * 230f, 0f, 255f);
            for (int card = 0; card < 2; card++)
            {
                float a = yaw + card * Mathf.PI * 0.5f;
                var across = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (width / 2f);
                int start = vertices.Count;
                vertices.Add(root - across);
                vertices.Add(root + across);
                vertices.Add(root - across + Vector3.up * height);
                vertices.Add(root + across + Vector3.up * height);
                uvs.Add(o + new Vector2(0.005f, 0.002f));
                uvs.Add(o + new Vector2(0.495f, 0.002f));
                uvs.Add(o + new Vector2(0.005f, 0.498f));
                uvs.Add(o + new Vector2(0.495f, 0.498f));
                colours.Add(new Color32(r, g, b, 0));
                colours.Add(new Color32(r, g, b, 0));
                colours.Add(new Color32(r, g, b, 255));
                colours.Add(new Color32(r, g, b, 255));
                for (int k = 0; k < 4; k++)
                    normals.Add(Vector3.up);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 1);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }
    }
}
