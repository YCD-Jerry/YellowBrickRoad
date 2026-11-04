using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using YBR.WorldMap;

namespace YBR.Gameplay
{
    /// <summary>
    /// Oz's meadow grass and wildflowers: tufts of three crossed cards from the grass atlas (dense blades,
    /// wild grass with seed heads, daisies, buttercups and purple spikes) sown over the hills round the
    /// house, thick near it and thinning out, kept off the roads, paths, brook, houses and interaction points.
    /// Sown when the scene loads (a fixed seed, so always the same meadow) on a jittered grid, so the ground
    /// is covered evenly with no bald patches, into chunks drawn with GPU instancing (the grass review of
    /// 2026-10-29: the old static cards stood in separate clumps with bare ground between and hard bottoms).
    /// Each chunk's tufts are sorted by a random rank, so far off only the first few are drawn and the
    /// OzGrass shader grows the survivors a little and fades them toward the ground's own colour; their
    /// roots melt into the ground texture under them (found by raycasting the ground). The shader also bends
    /// them in wind waves rolling across the field, flutters each blade, and leans them aside where
    /// Dorothy, her friends and Toto walk (any CharacterController or NavMeshAgent). Walked through, so no
    /// collider.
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
        [Tooltip("Tufts per square metre near the middle, and at the edge (times k_Coverage for meadow grass).")]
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
        [Tooltip("Fields this one only tops up: it sows what they leave short of its own density (the big map's seam bands).")]
        [SerializeField] GrassField[] m_TopUp = Array.Empty<GrassField>();
        [Tooltip("If any: a grid over m_MaskArea, m_MaskCell metres a cell, row by row (z), 1 where grass may grow: open ground, not under a building, rock or paving (the big map's ground cover).")]
        [SerializeField] byte[] m_Mask = Array.Empty<byte>();
        [SerializeField] Rect m_MaskArea;
        [SerializeField] float m_MaskCell = 1f;
        [SerializeField] int m_MaskWidth;
        [Tooltip("If any: a chapter whose ground is its own, not OzLand's: its height on a grid over m_BakedArea, m_BakedCell metres apart, row by row (z). Outside the area, OzLand.")]
        [SerializeField] float[] m_BakedGround = Array.Empty<float>();
        [SerializeField] Rect m_BakedArea;
        [SerializeField] float m_BakedCell = 1f;
        [SerializeField] int m_BakedWidth;

        /// <summary>
        /// Meadow grass is sown this many times as thick as the builders ask (they were tuned for the old
        /// clumps); wheat, already sown solid in big tufts, is left as asked.
        /// </summary>
        const float k_Coverage = 1.7f;
        const int k_Batch = 1023;       // instances per draw
        /// <summary>Extra clearing round an interaction point with a solid collider (m).</summary>
        const float k_InteractionClear = 0.35f;

        sealed class Chunk
        {
            public Bounds LocalBounds;
            public Bounds Bounds;
            public float[] Ranks;                   // sorted
            public Matrix4x4[][] World;             // per batch (moved along when this object moves)
            public MaterialPropertyBlock[] Blocks;  // per batch: the tufts' atlas cells, tints and ranks, and the ground
        }

        readonly List<Chunk> m_Chunks = new();
        Rect[] m_LaneBounds;
        Vector3[] m_Interactions = Array.Empty<Vector3>();
        int m_Generation;
        Matrix4x4 m_LastToWorld;
        // On the big map: the tile this field lies in (its spots are in the chapter's own coordinates), else null.
        ChunkRoot m_Tile;
        // The ground under the field, for the roots' colour.
        Texture m_GroundMap;
        Color m_GroundColor;
        Vector4 m_GroundU, m_GroundV;
        float m_GroundBlend;

        static Mesh s_Tuft;
        static readonly Plane[] s_Planes = new Plane[6];
        static readonly int k_TuftData = Shader.PropertyToID("_TuftData");
        static readonly int k_GroundMap = Shader.PropertyToID("_GroundMap");
        static readonly int k_GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int k_GroundU = Shader.PropertyToID("_GroundU");
        static readonly int k_GroundV = Shader.PropertyToID("_GroundV");
        static readonly int k_GroundBlend = Shader.PropertyToID("_GroundBlend");
        static readonly int k_FadeEnd = Shader.PropertyToID("_FadeEnd");
        static readonly int k_FadeStart = Shader.PropertyToID("_FadeStart");
        static readonly int k_ThinStart = Shader.PropertyToID("_ThinStart");
        static readonly int k_FarKeep = Shader.PropertyToID("_FarKeep");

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

        /// <summary>
        /// Sow only what these fields leave short of this one's density (the big map's seam bands, 2026-10-30):
        /// where the chapter's own meadow is already thick nothing is added, where it thins out this fills in.
        /// Call before Configure; the fields must share this one's spot coordinates (the same tile).
        /// </summary>
        public void TopUp(GrassField[] fields) => m_TopUp = fields ?? Array.Empty<GrassField>();

        /// <summary>
        /// Sow only where this grid says the ground is open (1): `open` row by row from area's min corner,
        /// `width` cells a row, `cell` metres each; outside the area nothing. Call before Configure.
        /// </summary>
        public void Mask(Rect area, float cell, int width, byte[] open)
        {
            m_MaskArea = area;
            m_MaskCell = cell;
            m_MaskWidth = width;
            m_Mask = open ?? Array.Empty<byte>();
        }

        /// <summary>
        /// The ground's height where it is not OzLand's (Chapter 5's river is cut into its own): `width` points a row, `cell`
        /// metres apart. Call before Configure. Without it the grass stands on OzLand, as ever.
        /// </summary>
        public void BakeGround(Rect area, float cell, int width, float[] heights)
        {
            m_BakedArea = area;
            m_BakedCell = cell;
            m_BakedWidth = width;
            m_BakedGround = heights ?? Array.Empty<float>();
        }

        bool BakedGround(float x, float z, out float height)
        {
            height = 0f;
            float gx = (x - m_BakedArea.x) / m_BakedCell, gz = (z - m_BakedArea.y) / m_BakedCell;
            int ci = Mathf.FloorToInt(gx), cj = Mathf.FloorToInt(gz);
            if (ci < 0 || cj < 0 || ci >= m_BakedWidth - 1 || (cj + 2) * m_BakedWidth > m_BakedGround.Length)
                return false;
            float fx = gx - ci, fz = gz - cj;
            int a = cj * m_BakedWidth + ci, c = a + m_BakedWidth;
            height = Mathf.Lerp(Mathf.Lerp(m_BakedGround[a], m_BakedGround[a + 1], fx), Mathf.Lerp(m_BakedGround[c], m_BakedGround[c + 1], fx), fz);
            return true;
        }

        public Lane[] Lanes => m_Lanes;
        public Vector3[] Clearings => m_Clearings;
        public Rect[] Boxes => m_Boxes;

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
                Clear();
                Build();
            }
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Draw;
            Build();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            Clear();
        }

        void Clear()
        {
            m_Generation++;
            m_Chunks.Clear();
            m_NearValid = false;
        }

        /// <summary>How many tufts were sown (for checks).</summary>
        public int TuftCount { get; private set; }

        /// <summary>How many tufts the last camera drew, over every field (for the frame-time estimate).</summary>
        public static int LastDrawn { get; private set; }
        static int s_DrawnFrame = -1;
        static Camera s_DrawnCamera;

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

        /// <summary>The field, a chunk per step.</summary>
        System.Collections.IEnumerator BuildSteps()
        {
            if (m_Material == null)
                yield break;
            if (!m_Material.enableInstancing)
                m_Material.enableInstancing = true;
            int generation = m_Generation;
            m_Tile = ChunkRoot.Of(this);
            // Spot coordinates to this object's own: as they are, or a tile's own through its root.
            var toLocal = m_Tile != null ? transform.worldToLocalMatrix * m_Tile.transform.localToWorldMatrix : Matrix4x4.identity;
            var spotToWorld = transform.localToWorldMatrix * toLocal;
            m_LastToWorld = transform.localToWorldMatrix;
            m_NearValid = false;
            LaneBounds();
            FindInteractions(spotToWorld.inverse);
            FindGround(spotToWorld);

            TuftCount = 0;
            float coverage = m_TuftScale > 1.5f ? 1f : k_Coverage;
            float dense = m_DenseDensity * coverage;
            // A jittered grid a tuft a cell at the densest; thinner places keep fewer of the cells.
            float step = 1f / Mathf.Sqrt(Mathf.Max(dense, 0.01f));
            int perSide = Mathf.Max(1, Mathf.RoundToInt(m_ChunkSize / step));
            step = m_ChunkSize / perSide;
            int cells = Mathf.CeilToInt(2f * m_OuterRadius / m_ChunkSize);
            float origin = -cells * m_ChunkSize / 2f;
            var tufts = new List<(float rank, Matrix4x4 local, Vector4 data)>();
            bool first = true;
            for (int cx = 0; cx < cells; cx++)
            {
                for (int cz = 0; cz < cells; cz++)
                {
                    float x0 = m_Centre.x + origin + cx * m_ChunkSize, z0 = m_Centre.y + origin + cz * m_ChunkSize;
                    // A chunk where nothing could grow costs nothing, not even a frame (the seam bands' fields are a
                    // big circle cut down to a strip: 4096 chunks walked a frame each, a tile not ready for minutes).
                    if (Barren(new Rect(x0, z0, m_ChunkSize, m_ChunkSize)))
                        continue;
                    if (m_Tile != null && !first)
                        yield return null;
                    first = false;
                    if (generation != m_Generation)
                        yield break;
                    // Each chunk its own numbers, so no chunk's meadow depends on another's.
                    var random = new System.Random(m_Seed * 7919 + cx * 131 + cz);
                    float R() => (float)random.NextDouble();
                    tufts.Clear();
                    NearLanes(new Rect(x0, z0, m_ChunkSize, m_ChunkSize));
                    for (int gx = 0; gx < perSide; gx++)
                    {
                        // A chunk is 50-300 ms of work: on the map it goes a few rows a frame.
                        if (m_Tile != null && gx > 0 && gx % k_RowsPerStep == 0)
                        {
                            yield return null;
                            if (generation != m_Generation)
                                yield break;
                        }
                        for (int gz = 0; gz < perSide; gz++)
                        {
                            float x = x0 + (gx + R()) * step, z = z0 + (gz + R()) * step;
                            float keep = R(), yaw = R() * 360f, size = (0.6f + R() * 0.75f) * m_TuftScale, kind = R(), tint = R(), rank = R();
                            var p = new Vector2(x, z);
                            if (keep * dense >= Density(p) * coverage)
                                continue;
                            int cell = Cell(p, kind);
                            // Flowers stand a bit taller than the plain grass; wild grass tallest.
                            float height = (cell == 1 ? 0.56f : cell >= 2 ? 0.5f : 0.4f) * size;
                            if (m_BakedGround.Length == 0 || !BakedGround(x, z, out float ground))
                                ground = m_Tile != null ? OzLand.GroundHeight(x, z, m_Tile.Frame) : OzLand.GroundHeight(x, z);
                            // Roots a little under the ground, so slopes never show a card's bottom edge.
                            var root = toLocal.MultiplyPoint3x4(new Vector3(x, ground - 0.04f * height, z));
                            var local = Matrix4x4.TRS(root, Quaternion.Euler(0f, yaw, 0f), new Vector3(height * 1.15f, height, height * 1.15f));
                            var o = k_CellOrigins[cell];
                            tufts.Add((rank, local, new Vector4(o.x, o.y, 1f + tint, 1f + rank)));      // 0 would mean "not a tuft" (OzGrass)
                        }
                    }
                    if (tufts.Count == 0)
                        continue;
                    TuftCount += tufts.Count;
                    tufts.Sort((a, b) => a.rank.CompareTo(b.rank));
                    m_Chunks.Add(MakeChunk(tufts));
                }
            }
        }

        Chunk MakeChunk(List<(float rank, Matrix4x4 local, Vector4 data)> tufts)
        {
            int batches = (tufts.Count + k_Batch - 1) / k_Batch;
            var chunk = new Chunk
            {
                Ranks = new float[tufts.Count],
                World = new Matrix4x4[batches][],
                Blocks = new MaterialPropertyBlock[batches],
            };
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int b = 0; b < batches; b++)
            {
                int start = b * k_Batch, count = Mathf.Min(k_Batch, tufts.Count - start);
                var local = new Matrix4x4[count];
                var data = new Vector4[count];
                for (int i = 0; i < count; i++)
                {
                    var t = tufts[start + i];
                    chunk.Ranks[start + i] = t.rank;
                    local[i] = t.local;
                    data[i] = t.data;
                    Vector3 root = t.local.GetColumn(3);
                    min = Vector3.Min(min, root);
                    max = Vector3.Max(max, root);
                }
                chunk.World[b] = local;
                var block = new MaterialPropertyBlock();
                block.SetVectorArray(k_TuftData, data);
                block.SetTexture(k_GroundMap, m_GroundMap);
                block.SetColor(k_GroundColor, m_GroundColor);
                block.SetVector(k_GroundU, m_GroundU);
                block.SetVector(k_GroundV, m_GroundV);
                block.SetFloat(k_GroundBlend, m_GroundBlend);
                chunk.Blocks[b] = block;
            }
            // Room for the tufts themselves, the wind and a lean underfoot.
            chunk.LocalBounds = new Bounds((min + max) / 2f, max - min + new Vector3(1.6f, 2.2f, 1.6f) * Mathf.Max(1f, m_TuftScale));
            // Placed where the field stood when the others were (Draw moves them all on together).
            Move(chunk, m_LastToWorld);
            chunk.Bounds = TransformBounds(m_LastToWorld, chunk.LocalBounds);
            return chunk;
        }

        /// <summary>Every tuft of a chunk moved by a change of this object's place (one copy of the matrices, not two).</summary>
        static void Move(Chunk chunk, Matrix4x4 by)
        {
            foreach (var world in chunk.World)
                for (int i = 0; i < world.Length; i++)
                    world[i] = by * world[i];
        }

        static Bounds TransformBounds(Matrix4x4 m, Bounds b)
        {
            var centre = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            var extents = new Vector3(
                Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            return new Bounds(centre, extents * 2f);
        }

        /// <summary>Every visible chunk for this camera, thinned by distance like the shader does.</summary>
        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (m_Chunks.Count == 0 || m_Material == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection)
                return;
            if ((camera.cullingMask & (1 << gameObject.layer)) == 0)
                return;
            if (s_DrawnFrame != Time.frameCount || s_DrawnCamera != camera)
            {
                s_DrawnFrame = Time.frameCount;
                s_DrawnCamera = camera;
                LastDrawn = 0;
            }
            Pushers.Refresh();
            if (transform.localToWorldMatrix != m_LastToWorld)
            {
                var by = transform.localToWorldMatrix * m_LastToWorld.inverse;
                m_LastToWorld = transform.localToWorldMatrix;
                foreach (var chunk in m_Chunks)
                {
                    Move(chunk, by);
                    chunk.Bounds = TransformBounds(m_LastToWorld, chunk.LocalBounds);
                }
            }
            var mesh = Tuft();
            GeometryUtility.CalculateFrustumPlanes(camera, s_Planes);
            var eye = camera.transform.position;
            float fadeStart = m_Material.GetFloat(k_FadeStart), fadeEnd = m_Material.GetFloat(k_FadeEnd);
            float thinStart = m_Material.GetFloat(k_ThinStart), farKeep = m_Material.GetFloat(k_FarKeep);
            int layer = gameObject.layer;
            foreach (var chunk in m_Chunks)
            {
                if (!GeometryUtility.TestPlanesAABB(s_Planes, chunk.Bounds))
                    continue;
                float distance = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                if (distance > fadeEnd)
                    continue;
                // The share the shader keeps at the chunk's nearest point, and a little over for its shrinking band.
                float keep = Mathf.Lerp(1f, farKeep, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(thinStart, fadeStart, distance))) + 0.07f;
                int want = Array.BinarySearch(chunk.Ranks, keep);
                if (want < 0)
                    want = ~want;
                for (int b = 0; b < chunk.World.Length && want > 0; b++)
                {
                    int count = Mathf.Min(want, chunk.World[b].Length);
                    Graphics.DrawMeshInstanced(mesh, 0, m_Material, chunk.World[b], count, chunk.Blocks[b],
                        ShadowCastingMode.Off, true, layer, camera, LightProbeUsage.Off);
                    want -= count;
                    LastDrawn += count;
                }
            }
        }

        /// <summary>
        /// The one tuft every instance draws: three cards a unit wide and high, 60° apart, each in two rows so
        /// the wind bends it in a curve. Vertex colour a is the height up the card; uv covers atlas cell 0 (the
        /// instance moves it to its own cell).
        /// </summary>
        static Mesh Tuft()
        {
            if (s_Tuft != null)
                return s_Tuft;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color32>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int card = 0; card < 3; card++)
            {
                float a = card * Mathf.PI / 3f;
                var across = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
                int start = vertices.Count;
                for (int row = 0; row < 3; row++)
                {
                    float h = row / 2f;
                    vertices.Add(-across + Vector3.up * h);
                    vertices.Add(across + Vector3.up * h);
                    uvs.Add(new Vector2(0.005f, Mathf.Lerp(0.002f, 0.498f, h)));
                    uvs.Add(new Vector2(0.495f, Mathf.Lerp(0.002f, 0.498f, h)));
                    var colour = new Color32(255, 255, 255, (byte)(h * 255f));
                    colours.Add(colour);
                    colours.Add(colour);
                    normals.Add(Vector3.up);
                    normals.Add(Vector3.up);
                }
                for (int row = 0; row < 2; row++)
                {
                    int i = start + row * 2;
                    triangles.Add(i);
                    triangles.Add(i + 2);
                    triangles.Add(i + 1);
                    triangles.Add(i + 1);
                    triangles.Add(i + 2);
                    triangles.Add(i + 3);
                }
            }
            s_Tuft = new Mesh { name = "GrassTuft", hideFlags = HideFlags.HideAndDontSave };
            s_Tuft.SetVertices(vertices);
            s_Tuft.SetUVs(0, uvs);
            s_Tuft.SetColors(colours);
            s_Tuft.SetNormals(normals);
            s_Tuft.SetTriangles(triangles, 0);
            s_Tuft.RecalculateBounds();
            return s_Tuft;
        }

        /// <summary>
        /// The ground under the field, for the shader to fade the roots into: its texture, colour and how
        /// world x, z map to its uv, read by raycasting three points close together (any rotation or tiling).
        /// Without one, the roots fade toward a plain meadow green.
        /// </summary>
        void FindGround(Matrix4x4 spotToWorld)
        {
            m_GroundMap = Texture2D.whiteTexture;
            m_GroundColor = new Color(0.36f, 0.5f, 0.24f);
            m_GroundU = new Vector4(1f / 6f, 0f, 0f, 0f);
            m_GroundV = new Vector4(0f, 1f / 6f, 0f, 0f);
            m_GroundBlend = 0.6f;
            Physics.SyncTransforms();
            var tries = new[] { Vector2.zero, new Vector2(12f, 5f), new Vector2(-9f, 11f), new Vector2(7f, -13f), new Vector2(-14f, -6f), new Vector2(25f, 0f), new Vector2(0f, -25f) };
            foreach (var offset in tries)
            {
                var spot = m_Centre + offset;
                if (!Ground(spotToWorld, spot, out var hit0, out var material) || !Ground(spotToWorld, spot + new Vector2(2f, 0f), out var hitX, out var mx)
                    || !Ground(spotToWorld, spot + new Vector2(0f, 2f), out var hitZ, out var mz) || mx != material || mz != material)
                    continue;
                // uv = A (x, z) + b, solved from the three hits in world space.
                Vector2 p0 = new(hit0.point.x, hit0.point.z), px = new(hitX.point.x, hitX.point.z), pz = new(hitZ.point.x, hitZ.point.z);
                Vector2 e1 = px - p0, e2 = pz - p0;
                float det = e1.x * e2.y - e1.y * e2.x;
                Vector2 d1 = hitX.textureCoord - hit0.textureCoord, d2 = hitZ.textureCoord - hit0.textureCoord;
                if (Mathf.Abs(det) < 1e-4f || (d1.sqrMagnitude < 1e-10f && d2.sqrMagnitude < 1e-10f))
                    continue;
                // Columns of A: d/dx and d/dz of uv.
                var ddx = (d1 * e2.y - d2 * e1.y) / det;
                var ddz = (d2 * e1.x - d1 * e2.x) / det;
                var b = hit0.textureCoord - ddx * p0.x - ddz * p0.y;
                // The material's own tiling and offset on top.
                var scale = material.HasProperty("_BaseMap") ? material.GetTextureScale("_BaseMap") : Vector2.one;
                var shift = material.HasProperty("_BaseMap") ? material.GetTextureOffset("_BaseMap") : Vector2.zero;
                m_GroundU = new Vector4(ddx.x * scale.x, ddz.x * scale.x, b.x * scale.x + shift.x, 0f);
                m_GroundV = new Vector4(ddx.y * scale.y, ddz.y * scale.y, b.y * scale.y + shift.y, 0f);
                var map = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                m_GroundMap = map != null ? map : Texture2D.whiteTexture;
                m_GroundColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                m_GroundBlend = 1f;
                return;
            }
        }

        /// <summary>The ground's hit at a spot: the lowest mesh collider with a textured material.</summary>
        static bool Ground(Matrix4x4 spotToWorld, Vector2 spot, out RaycastHit ground, out Material material)
        {
            ground = default;
            material = null;
            var top = spotToWorld.MultiplyPoint3x4(new Vector3(spot.x, OzLand.GroundHeight(spot.x, spot.y) + 6f, spot.y));
            float best = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(top, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is not MeshCollider || hit.point.y >= best)
                    continue;
                var renderer = hit.collider.GetComponent<Renderer>();
                if (renderer == null || renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty("_BaseMap"))
                    continue;
                best = hit.point.y;
                ground = hit;
                material = renderer.sharedMaterial;
            }
            return material != null;
        }

        /// <summary>Interaction points with a solid collider in this field's scene (and tile): no grass through them.</summary>
        void FindInteractions(Matrix4x4 worldToSpot)
        {
            var found = new List<Vector3>();
            foreach (var interactable in FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (interactable.gameObject.scene != gameObject.scene || ChunkRoot.Of(interactable) != m_Tile)
                    continue;
                var bounds = new Bounds();
                bool any = false;
                foreach (var collider in interactable.GetComponentsInChildren<Collider>())
                {
                    if (collider.isTrigger)
                        continue;
                    if (any)
                        bounds.Encapsulate(collider.bounds);
                    else
                        bounds = collider.bounds;
                    any = true;
                }
                if (!any)
                    continue;
                var spot = worldToSpot.MultiplyPoint3x4(bounds.center);
                found.Add(new Vector3(spot.x, spot.z, Mathf.Max(bounds.extents.x, bounds.extents.z) + k_InteractionClear));
            }
            m_Interactions = found.ToArray();
        }

        /// <summary>Each lane's box, for the quick test before measuring the distance to it.</summary>
        void LaneBounds()
        {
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
        }

        /// <summary>Tufts per square metre wanted at p, less what the fields it tops up already sow there.</summary>
        float Density(Vector2 p)
        {
            float d = OwnDensity(p);
            if (d <= 0f || m_TopUp.Length == 0)
                return d;
            foreach (var field in m_TopUp)
                if (field != null && field != this)
                    d -= field.OwnDensity(p);
            return Mathf.Max(0f, d);
        }

        /// <summary>Rows of a chunk's grid sown per step on the map.</summary>
        const int k_RowsPerStep = 8;

        // The lane segments near the chunk being sown: the only ones a point there can be close enough to for the
        // road to thin or clear the grass (half its width and 0.5 m), so measuring to them alone gives the same
        // answer as to the whole road, for a few of its hundreds of points (Density was most of a tile's load).
        Rect m_NearArea;
        bool m_NearValid;
        readonly List<Vector2> m_NearA = new(), m_NearB = new();
        int[] m_NearFrom = Array.Empty<int>();

        void NearLanes(Rect area)
        {
            m_NearA.Clear();
            m_NearB.Clear();
            if (m_NearFrom.Length != m_Lanes.Length + 1)
                m_NearFrom = new int[m_Lanes.Length + 1];
            for (int i = 0; i < m_Lanes.Length; i++)
            {
                m_NearFrom[i] = m_NearA.Count;
                var points = m_Lanes[i].Points;
                if (points == null)
                    continue;
                float reach = m_Lanes[i].HalfWidth + 0.5f;
                for (int j = 0; j + 1 < points.Length; j++)
                {
                    Vector2 a = points[j], b = points[j + 1];
                    if (Mathf.Max(a.x, b.x) < area.xMin - reach || Mathf.Min(a.x, b.x) > area.xMax + reach
                        || Mathf.Max(a.y, b.y) < area.yMin - reach || Mathf.Min(a.y, b.y) > area.yMax + reach)
                        continue;
                    m_NearA.Add(a);
                    m_NearB.Add(b);
                }
            }
            m_NearFrom[m_Lanes.Length] = m_NearA.Count;
            m_NearArea = area;
            m_NearValid = true;
        }

        /// <summary>Distance to lane i's near segments (as OzLand.DistanceToPolyline; far ones can't matter).</summary>
        float NearDistance(Vector2 p, int lane)
        {
            float best = float.MaxValue;
            for (int s = m_NearFrom[lane]; s < m_NearFrom[lane + 1]; s++)
            {
                var a = m_NearA[s];
                var ab = m_NearB[s] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (length * length)) : 0f;
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>Nothing can grow anywhere in this rect: past the outer circle, or outside every OnlyIn rect.</summary>
        bool Barren(Rect area)
        {
            var nearest = new Vector2(Mathf.Clamp(m_Centre.x, area.xMin, area.xMax), Mathf.Clamp(m_Centre.y, area.yMin, area.yMax));
            if ((nearest - m_Centre).magnitude >= m_OuterRadius)
                return true;
            if (m_Mask.Length > 0 && !m_MaskArea.Overlaps(area))
                return true;
            if (m_OnlyIn.Length == 0)
                return false;
            foreach (var field in m_OnlyIn)
                if (field.xMin <= area.xMax && field.xMax >= area.xMin && field.yMin <= area.yMax && field.yMax >= area.yMin)
                    return false;
            return true;
        }

        /// <summary>Tufts per square metre this field wants at p (soft edges along roads and clearings).</summary>
        float OwnDensity(Vector2 p)
        {
            if (m_LaneBounds == null || m_LaneBounds.Length != m_Lanes.Length)
                LaneBounds();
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
            if (m_Mask.Length > 0)
            {
                int ix = Mathf.FloorToInt((p.x - m_MaskArea.xMin) / m_MaskCell), iz = Mathf.FloorToInt((p.y - m_MaskArea.yMin) / m_MaskCell);
                int at = iz * m_MaskWidth + ix;
                if (ix < 0 || iz < 0 || ix >= m_MaskWidth || at >= m_Mask.Length || m_Mask[at] == 0)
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
            foreach (var c in m_Interactions)
                if (Vector2.Distance(p, new Vector2(c.x, c.y)) < c.z)
                    return 0f;
            bool near = m_NearValid && p.x >= m_NearArea.xMin && p.x <= m_NearArea.xMax && p.y >= m_NearArea.yMin && p.y <= m_NearArea.yMax;
            for (int i = 0; i < m_Lanes.Length; i++)
            {
                var lane = m_Lanes[i];
                if (lane.Points == null || lane.Points.Length < 2 || !m_LaneBounds[i].Contains(p))
                    continue;
                float gap = (near ? NearDistance(p, i) : OzLand.DistanceToPolyline(p, lane.Points, out _)) - lane.HalfWidth;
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
            // Sown thicker than the builders asked, so fewer of the tufts are flowers (about as many as before).
            float fewer = m_TuftScale > 1.5f ? 1f : 0.35f;
            float daisy = m_DaisyChance * fewer, buttercup = m_ButtercupChance * fewer;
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
            return roll < daisy + buttercup + 0.05f ? 1 : 0;      // wild grass, its white seed heads speckle the meadow if there are more
        }

        static readonly Vector2[] k_CellOrigins = { new(0f, 0f), new(0.5f, 0f), new(0f, 0.5f), new(0.5f, 0.5f) };

        /// <summary>
        /// Whoever walks through the grass (Dorothy, her friends, Toto: any CharacterController or NavMeshAgent),
        /// up to eight, handed to the OzGrass shader once a frame as _GrassPushers (feet x, y, z, radius) so the
        /// grass leans away from them. Rescanned once a second; nothing in edit mode.
        /// </summary>
        static class Pushers
        {
            const int k_Max = 8;
            static readonly List<(Transform transform, float radius)> s_Walkers = new();
            static readonly Vector4[] s_Data = new Vector4[k_Max];
            static readonly int k_Pushers = Shader.PropertyToID("_GrassPushers");
            static readonly int k_PusherCount = Shader.PropertyToID("_GrassPusherCount");
            static int s_Frame = -1;
            static float s_NextScan;

            public static void Refresh()
            {
                if (s_Frame == Time.frameCount)
                    return;
                s_Frame = Time.frameCount;
                int n = 0;
                if (Application.isPlaying)
                {
                    if (Time.unscaledTime >= s_NextScan)
                    {
                        s_NextScan = Time.unscaledTime + 1f;
                        s_Walkers.Clear();
                        foreach (var controller in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
                            s_Walkers.Add((controller.transform, controller.radius * controller.transform.lossyScale.x + 0.3f));
                        foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
                            s_Walkers.Add((agent.transform, agent.radius + 0.25f));
                    }
                    foreach (var (walker, radius) in s_Walkers)
                    {
                        if (n == k_Max)
                            break;
                        if (walker == null || !walker.gameObject.activeInHierarchy)
                            continue;
                        var p = walker.position;
                        s_Data[n++] = new Vector4(p.x, p.y, p.z, radius);
                    }
                }
                Shader.SetGlobalVectorArray(k_Pushers, s_Data);
                Shader.SetGlobalFloat(k_PusherCount, n);
            }
        }
    }
}
