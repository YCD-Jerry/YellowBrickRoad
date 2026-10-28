using System;
using System.Collections.Generic;
using UnityEngine;
using YBR.WorldMap;

namespace YBR.Gameplay
{
    /// <summary>
    /// Oz's meadow grass and wildflowers: thousands of little crossed cards from the grass atlas (dense
    /// blades, wild grass with seed heads, daisies, buttercups and purple spikes) sown over the hills
    /// round the house, thick near it and thinning out, kept off the roads, paths, brook and houses.
    /// Sown when the scene loads (a fixed seed, so always the same meadow) into chunks that are culled
    /// on their own; the OzGrass shader sways them in the wind. Walked through, so no collider.
    /// On the big map (docs/BIGMAP_DESIGN.md 1.4) it is sown in its tile's own coordinates, stops at the seams,
    /// and the World sows it a cell a frame; in a chapter's own scene none of that happens.
    /// </summary>
    [ExecuteAlways]
    public class GrassField : MonoBehaviour
    {
        /// <summary>A strip kept clear: a polyline and how far either side of it.</summary>
        [Serializable]
        public struct Lane
        {
            public Vector2[] Points;
            public float HalfWidth;
        }

        [SerializeField] Material m_Material;
        [SerializeField] int m_Seed = 21;
        [Tooltip("Tufts per square metre near the middle, and at the edge.")]
        [SerializeField] float m_DenseDensity = 9f;
        [SerializeField] float m_SparseDensity = 3f;
        [Tooltip("Thick out to here (m from the middle), thinning to nothing at the outer radius.")]
        [SerializeField] float m_InnerRadius = 22f;
        [SerializeField] float m_OuterRadius = 46f;
        [SerializeField] float m_ChunkSize = 16f;
        [SerializeField] Lane[] m_Lanes = Array.Empty<Lane>();
        [Tooltip("Round clearings: x, z, radius.")]
        [SerializeField] Vector3[] m_Clearings = Array.Empty<Vector3>();
        [Tooltip("Rectangular clearings (x, z, width, depth), e.g. a house.")]
        [SerializeField] Rect[] m_Boxes = Array.Empty<Rect>();
        [Tooltip("Flower banks: x, z, radius; more flowers there.")]
        [SerializeField] Vector3[] m_FlowerBanks = Array.Empty<Vector3>();
        [Tooltip("Chance a tuft is daisies, and buttercups with purple spikes, away from the banks.")]
        [SerializeField] float m_DaisyChance = 0.14f;
        [SerializeField] float m_ButtercupChance = 0.06f;
        [Tooltip("The middle the radii are measured from (x, z).")]
        [SerializeField] Vector2 m_Centre;
        [Tooltip("If any: sow only inside these (x, z, width, depth), e.g. wheat fields.")]
        [SerializeField] Rect[] m_OnlyIn = Array.Empty<Rect>();
        [Tooltip("Tuft size, times the usual (wheat stands about twice as tall as meadow grass).")]
        [SerializeField] float m_TuftScale = 1f;

        readonly List<GameObject> m_Chunks = new();
        Rect[] m_LaneBounds;
        int m_Generation;
        // On the big map: the tile this field lies in (its spots are in the chapter's own coordinates), else null.
        ChunkRoot m_Tile;

        /// <summary>
        /// Where and how thick, before Configure: a field centred elsewhere than the world's middle, or one sown
        /// only inside some rectangles (wheat). Leave it alone for the old round meadow round (0, 0).
        /// </summary>
        public void Shape(Vector2 centre, float innerRadius, float outerRadius, float dense, float sparse, Rect[] onlyIn, float daisies, float buttercups, int seed)
        {
            m_Centre = centre;
            m_InnerRadius = innerRadius;
            m_OuterRadius = outerRadius;
            m_DenseDensity = dense;
            m_SparseDensity = sparse;
            m_OnlyIn = onlyIn ?? Array.Empty<Rect>();
            m_DaisyChance = daisies;
            m_ButtercupChance = buttercups;
            m_Seed = seed;
        }

        /// <summary>Tuft size, times the usual; call before Configure.</summary>
        public void ScaleTufts(float scale) => m_TuftScale = scale;

        public void Configure(Material material, Lane[] lanes, Vector3[] clearings, Rect[] boxes, Vector3[] flowerBanks)
        {
            m_Material = material;
            m_Lanes = lanes;
            m_Clearings = clearings;
            m_Boxes = boxes;
            m_FlowerBanks = flowerBanks;
            if (isActiveAndEnabled)
            {
                OnDisable();
                Build();
            }
        }

        void OnEnable() => Build();

        void OnDisable()
        {
            m_Generation++;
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
        }

        /// <summary>How many tufts were sown (for checks).</summary>
        public int TuftCount { get; private set; }

        void Build()
        {
            if (ChunkRoot.Defers(this))
            {
                ChunkRoot.Of(this).Enqueue(this, BuildSteps());
                return;
            }
            var steps = BuildSteps();
            while (steps.MoveNext()) { }
        }

        /// <summary>The field, a few cells per step.</summary>
        System.Collections.IEnumerator BuildSteps()
        {
            if (m_Material == null)
                yield break;
            int generation = m_Generation;
            m_Tile = ChunkRoot.Of(this);
            // Spot coordinates to this object's own: as they are, or a tile's own through its root.
            var toLocal = m_Tile != null ? transform.worldToLocalMatrix * m_Tile.transform.localToWorldMatrix : Matrix4x4.identity;
            m_LaneBounds = new Rect[m_Lanes.Length];
            for (int i = 0; i < m_Lanes.Length; i++)
            {
                var points = m_Lanes[i].Points;
                if (points == null || points.Length == 0)
                    continue;
                var min = points[0];
                var max = points[0];
                foreach (var p in points)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                float pad = m_Lanes[i].HalfWidth;
                m_LaneBounds[i] = Rect.MinMaxRect(min.x - pad, min.y - pad, max.x + pad, max.y + pad);
            }

            var random = new System.Random(m_Seed);
            float R() => (float)random.NextDouble();
            TuftCount = 0;
            int cells = Mathf.CeilToInt(2f * m_OuterRadius / m_ChunkSize);
            float origin = -cells * m_ChunkSize / 2f;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color32>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int cx = 0; cx < cells; cx++)
            {
                for (int cz = 0; cz < cells; cz++)
                {
                    if (m_Tile != null && (cx > 0 || cz > 0))
                        yield return null;
                    if (generation != m_Generation)
                        yield break;
                    vertices.Clear();
                    uvs.Clear();
                    colours.Clear();
                    normals.Clear();
                    triangles.Clear();
                    float x0 = m_Centre.x + origin + cx * m_ChunkSize, z0 = m_Centre.y + origin + cz * m_ChunkSize;
                    int tries = Mathf.RoundToInt(m_ChunkSize * m_ChunkSize * m_DenseDensity);
                    for (int n = 0; n < tries; n++)
                    {
                        // Draw every number even for a rejected spot, so each chunk's meadow never
                        // depends on another's.
                        float x = x0 + R() * m_ChunkSize, z = z0 + R() * m_ChunkSize;
                        float keep = R(), yaw = R() * Mathf.PI, scale = (0.6f + R() * 0.75f) * m_TuftScale, kind = R(), tint = R();
                        var p = new Vector2(x, z);
                        float density = Density(p);
                        if (keep * m_DenseDensity >= density)
                            continue;
                        int cell = Cell(p, kind);
                        var root = m_Tile != null ? toLocal.MultiplyPoint3x4(new Vector3(x, OzLand.GroundHeight(x, z, m_Tile.Frame), z)) : new Vector3(x, OzLand.GroundHeight(x, z), z);
                        AddTuft(root, yaw, scale, cell, tint, vertices, uvs, colours, normals, triangles);
                        TuftCount++;
                    }
                    if (vertices.Count == 0)
                        continue;
                    var mesh = new Mesh { name = $"Grass_{cx}_{cz}", hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(vertices);
                    mesh.SetUVs(0, uvs);
                    mesh.SetColors(colours);
                    mesh.SetNormals(normals);
                    if (vertices.Count > 65535)
                        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetTriangles(triangles, 0);
                    mesh.RecalculateBounds();
                    var bounds = mesh.bounds;
                    bounds.Expand(new Vector3(0.6f, 0.2f, 0.6f));      // room for the wind
                    mesh.bounds = bounds;
                    var chunk = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                    chunk.transform.SetParent(transform, false);
                    chunk.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = chunk.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = m_Material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    m_Chunks.Add(chunk);
                }
            }
        }

        /// <summary>Tufts per square metre wanted at p (soft edges along roads and clearings).</summary>
        float Density(Vector2 p)
        {
            float r = (p - m_Centre).magnitude;
            if (r >= m_OuterRadius)
                return 0f;
            if (m_Tile != null && !m_Tile.Frame.Contains(p.y))
                return 0f;      // nothing past the seams: the next chapter's field takes over there
            if (m_OnlyIn.Length > 0)
            {
                bool inside = false;
                foreach (var field in m_OnlyIn)
                    inside |= field.Contains(p);
                if (!inside)
                    return 0f;
            }
            float d = r <= m_InnerRadius ? m_DenseDensity
                : Mathf.Lerp(m_DenseDensity, m_SparseDensity, Mathf.InverseLerp(m_InnerRadius, m_OuterRadius - 4f, r));
            if (r > m_OuterRadius - 4f)
                d *= Mathf.InverseLerp(m_OuterRadius, m_OuterRadius - 4f, r);
            foreach (var box in m_Boxes)
                if (box.Contains(p))
                    return 0f;
            foreach (var c in m_Clearings)
            {
                float gap = Vector2.Distance(p, new Vector2(c.x, c.y)) - c.z;
                if (gap < 0f)
                    return 0f;
                if (gap < 0.6f)
                    d *= gap / 0.6f;
            }
            for (int i = 0; i < m_Lanes.Length; i++)
            {
                var lane = m_Lanes[i];
                if (lane.Points == null || lane.Points.Length < 2 || !m_LaneBounds[i].Contains(p))
                    continue;
                float gap = OzLand.DistanceToPolyline(p, lane.Points, out _) - lane.HalfWidth;
                if (gap < 0f)
                    return 0f;
                if (gap < 0.5f)
                    d *= 0.35f + 0.65f * gap / 0.5f;      // a little grass creeps to the road's edge
            }
            return d;
        }

        /// <summary>Which atlas cell: 0 dense grass, 1 wild grass, 2 daisies, 3 buttercups and spikes.</summary>
        int Cell(Vector2 p, float roll)
        {
            float daisy = m_DaisyChance, buttercup = m_ButtercupChance;
            foreach (var bank in m_FlowerBanks)
            {
                float t = 1f - Vector2.Distance(p, new Vector2(bank.x, bank.y)) / bank.z;
                if (t > 0f)
                {
                    daisy += 0.35f * t;
                    buttercup += 0.25f * t;
                }
            }
            if (roll < daisy)
                return 2;
            if (roll < daisy + buttercup)
                return 3;
            return roll < daisy + buttercup + 0.1f ? 1 : 0;
        }

        static readonly Vector2[] k_CellOrigins = { new(0f, 0f), new(0.5f, 0f), new(0f, 0.5f), new(0.5f, 0.5f) };

        static void AddTuft(Vector3 root, float yaw, float scale, int cell, float tint, List<Vector3> vertices, List<Vector2> uvs,
            List<Color32> colours, List<Vector3> normals, List<int> triangles)
        {
            // Flowers stand a bit taller than the plain grass; wild grass tallest.
            float height = (cell == 1 ? 0.56f : cell >= 2 ? 0.5f : 0.4f) * scale;
            float width = height * 1.15f;
            var o = k_CellOrigins[cell];
            // A little variety in the greens: some tufts fresher, some more golden.
            var colour = Color.Lerp(new Color(0.92f, 0.96f, 0.86f), new Color(1.06f, 1.0f, 0.82f), tint);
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
