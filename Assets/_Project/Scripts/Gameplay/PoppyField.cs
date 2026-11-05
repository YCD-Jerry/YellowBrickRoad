using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YBR.Core;
using YBR.WorldMap;

namespace YBR.Gameplay
{
    /// <summary>
    /// The poppy field (the user, N-57, N-58: twice the land and twice as thick, red until you run through it): a million
    /// plants drawn by GPU instancing, as GrassField draws its tufts, by distance, so the frame holds them. Nearest the
    /// real Tripo plant; then the same plant simplified (same texture and shape); then its head alone, thinned and grown;
    /// past those a carpet (OzPoppyCarpet, built by the chapter) takes over. Each plant changes at a distance of its
    /// own, in the shader, so no line shows. Each chunk's plants are sorted by a random rank, so far off only the first
    /// few are drawn. OzPoppy takes its wind from OzGrass's numbers and the walkers from GrassField's _GrassPushers, so
    /// flowers and grass move as one field. Plant by plant the colour, brightness, size, lean and stem differ, the colour
    /// drifting across the field in broad patches from orange to crimson; about one in six is a stem still in bud.
    /// Walked through, so no collider.
    /// </summary>
    [ExecuteAlways]
    public class PoppyField : MonoBehaviour
    {
        [SerializeField] Mesh m_Plant;
        [SerializeField] Mesh m_Bud;
        [SerializeField] Mesh m_MidPlant;
        [SerializeField] Mesh m_MidBud;
        [SerializeField] Mesh m_FarHead;
        [SerializeField] Material m_Material;
        [Tooltip("The same, with the light worked out at the vertices (OZ_POPPY_CHEAP): the simplified plants and the heads.")]
        [SerializeField] Material m_CheapMaterial;
        [SerializeField] PoppyBed m_Bed;

        /// <summary>The real plant to here, the simplified one to the next; the head alone from there to the material's _FadeEnd.</summary>
        [SerializeField] float m_RealUntil = 5f;
        [SerializeField] float m_MidUntil = 14f;
        /// <summary>How far either way a plant's own change of model lies from those.</summary>
        [SerializeField] float m_Wander = 1.5f;

        const int k_Batch = 1023;
        const int k_PlantsAStep = 1000;
        const int k_Tiers = 3;

        sealed class Chunk
        {
            public bool IsBud;
            public Bounds Bounds;
            public float Radius;
            public float Near;
            public float[] Ranks;
            public Matrix4x4[] World;
            public Vector4[] Data;
        }

        readonly List<Chunk> m_Chunks = new();
        readonly Material[] m_Looks = new Material[k_Tiers];
        readonly long[] m_TierTriangles = new long[k_Tiers];
        // Each frame what the camera needs is gathered into full batches, a model at a time: far fewer draws than chunk by chunk.
        readonly Matrix4x4[] m_BatchWorld = new Matrix4x4[k_Batch];
        readonly Vector4[] m_BatchData = new Vector4[k_Batch];
        MaterialPropertyBlock m_BatchBlock;
        int m_BatchCount;
        readonly List<Chunk>[] m_Visible = { new(), new(), new(), new(), new() };
        Vector4 m_FarSettings;
        static readonly Plane[] s_Planes = new Plane[6];
        static readonly System.Comparison<Chunk> s_NearFirst = (a, b) => a.Near.CompareTo(b.Near);
        static readonly int k_PlantData = Shader.PropertyToID("_PlantData");
        static readonly int k_ThinStart = Shader.PropertyToID("_ThinStart");
        static readonly int k_ThinEnd = Shader.PropertyToID("_ThinEnd");
        static readonly int k_FarKeep = Shader.PropertyToID("_FarKeep");
        static readonly int k_FadeEnd = Shader.PropertyToID("_FadeEnd");
        static readonly int k_Share = Shader.PropertyToID("_Share");
        static readonly int k_Tier = Shader.PropertyToID("_Tier");

        /// <summary>How many plants were sown, and what the last camera sent to be drawn (for the report; a plant past its own change of model is sent and collapses in the shader).</summary>
        public int PlantCount { get; private set; }
        public int LastDrawn { get; private set; }
        public long LastTriangles { get; private set; }
        public IReadOnlyList<long> TierTriangles => m_TierTriangles;

        /// <summary>For a fixed-time look: the share of the field to draw, as a quality level would (below 0: as the settings say).</summary>
        [System.NonSerialized] public float TestShare = -1f;

        public void Configure(Mesh plant, Mesh bud, Mesh midPlant, Mesh midBud, Mesh farHead, Material material, Material cheapMaterial, PoppyBed bed)
        {
            m_Plant = plant;
            m_Bud = bud;
            m_MidPlant = midPlant;
            m_MidBud = midBud;
            m_FarHead = farHead;
            m_Material = material;
            m_CheapMaterial = cheapMaterial;
            m_Bed = bed;
        }

        void OnEnable()
        {
            // In a tile a little at a time (N-100: she is walking while it loads); in a chapter's own scene or the editor, at once.
            if (ChunkRoot.Defers(this))
                ChunkRoot.Of(this).Enqueue(this, BuildSteps());
            else
            {
                var steps = BuildSteps();
                while (steps.MoveNext()) { }
            }
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            m_BuildRun++;
            m_Chunks.Clear();
            for (int i = 0; i < k_Tiers; i++)
            {
                if (m_Looks[i] != null)
                    DestroyImmediate(m_Looks[i]);
                m_Looks[i] = null;
            }
        }

        int m_BuildRun;

        IEnumerator BuildSteps()
        {
            int run = ++m_BuildRun;
            m_Chunks.Clear();
            PlantCount = 0;
            if (m_Bed == null || m_Bed.Data == null || m_Plant == null || m_Material == null)
                yield break;
            if (!m_Material.enableInstancing)
                m_Material.enableInstancing = true;
            float jitter = m_Wander * 2f;
            float fadeEnd = m_Material.GetFloat(k_FadeEnd);
            var ranges = new[] { new Vector4(-100f, m_RealUntil, jitter, 0f), new Vector4(m_RealUntil, m_MidUntil, jitter, 0f), new Vector4(m_MidUntil, fadeEnd + 100f, jitter, 1f) };
            for (int i = 0; i < k_Tiers; i++)
            {
                m_Looks[i] = new Material(i == 0 || m_CheapMaterial == null ? m_Material : m_CheapMaterial) { hideFlags = HideFlags.HideAndDontSave, enableInstancing = true };
                // Nearest first and before the rest of the scene: what they hide costs nothing.
                m_Looks[i].renderQueue = 1990 + i;
                m_Looks[i].SetVector(k_Tier, ranges[i]);
                // Past the real plants nothing reads their exact depth closely; each pass over them is a frame's worth of vertices.
                m_Looks[i].SetShaderPassEnabled("DepthOnly", i == 0);
            }

            // The builder wrote them chunk by chunk, each sorted by rank.
            var bytes = m_Bed.Data.bytes;
            var toWorld = transform.localToWorldMatrix;
            var random = new System.Random(5);
            float R() => (float)random.NextDouble();
            ushort U16(int at) => (ushort)(bytes[at] | bytes[at + 1] << 8);
            var origin = m_Bed.Origin;
            var scale = m_Bed.Scale / 65535f;
            int chunkSize = m_Bed.ChunkSize;
            var world = new List<Matrix4x4>(4096);
            var data = new List<Vector4>(4096);
            int key = int.MinValue;
            bool isBud = false;
            int count = bytes.Length / PoppyBed.k_RecordBytes;
            for (int i = 0; i < count; i++)
            {
                int at = i * PoppyBed.k_RecordBytes;
                var position = new Vector3(origin.x + U16(at) * scale.x, origin.y + U16(at + 2) * scale.y, origin.z + U16(at + 4) * scale.z);
                float rank = U16(at + 6) / 65535f;
                int turnBud = U16(at + 8);
                bool bud = (turnBud & 0x8000) != 0;
                float turnDegrees = (turnBud & 0x7fff) / 32767f * 360f;
                int here = (Mathf.FloorToInt(position.x / chunkSize) * 4096 + Mathf.FloorToInt(position.z / chunkSize)) * 2 + (bud ? 1 : 0);
                if (here != key && world.Count > 0)
                {
                    m_Chunks.Add(MakeChunk(world, data, isBud));
                    world.Clear();
                    data.Clear();
                }
                key = here;
                isBud = bud;
                // Broad patches of colour across the field, and each plant its own.
                float tint = Mathf.Clamp01(0.62f * Mathf.PerlinNoise(position.x * 0.07f + 3f, position.z * 0.07f + 8f) + 0.5f * R() - 0.06f);
                float bright = 0.76f + R() * 0.38f;
                // Heads at three heights in a pattern neighbours don't share, so side by side they pass over and under each other (the user, N-102).
                float tier = Mathf.Repeat(Mathf.Floor(position.x * 7.3f) + Mathf.Floor(position.z * 8.1f) * 2f, 3f);
                float stem = bud ? 0.95f + R() * 0.4f : 0.62f + tier * 0.28f + R() * 0.08f;
                // Most middling, a few big blooms.
                float big = R();
                float size = 0.88f + big * big * 0.42f;
                var turn = Quaternion.Euler(-14f + R() * 28f, turnDegrees, -14f + R() * 28f);
                world.Add(toWorld * Matrix4x4.TRS(position, turn, Vector3.one * size));
                data.Add(new Vector4(rank, tint, bright, stem));
                PlantCount++;
                if (i % k_PlantsAStep == 0)
                {
                    yield return null;
                    if (run != m_BuildRun)
                        yield break;
                }
            }
            if (world.Count > 0)
                m_Chunks.Add(MakeChunk(world, data, isBud));
        }

        static Chunk MakeChunk(List<Matrix4x4> plants, List<Vector4> plantData, bool isBud)
        {
            var chunk = new Chunk { IsBud = isBud, Ranks = new float[plants.Count], World = plants.ToArray(), Data = plantData.ToArray() };
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int i = 0; i < plants.Count; i++)
            {
                chunk.Ranks[i] = plantData[i].x;
                Vector3 root = plants[i].GetColumn(3);
                min = Vector3.Min(min, root);
                max = Vector3.Max(max, root);
            }
            // Room for the flower itself, grown far off, and the wind.
            chunk.Bounds = new Bounds((min + max) / 2f, max - min + new Vector3(2.4f, 3f, 2.4f));
            chunk.Radius = chunk.Bounds.extents.magnitude;
            return chunk;
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (m_Chunks.Count == 0 || m_Material == null || m_Looks[0] == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection)
                return;
            if ((camera.cullingMask & (1 << gameObject.layer)) == 0)
                return;
            float share = TestShare >= 0f ? TestShare : Application.isPlaying && GameSettings.Quality == 0 ? 0.25f : 1f;
            for (int i = 0; i < k_Tiers; i++)
                m_Looks[i].SetFloat(k_Share, share);
            GeometryUtility.CalculateFrustumPlanes(camera, s_Planes);
            var eye = camera.transform.position;
            float thinStart = m_Material.GetFloat(k_ThinStart), thinEnd = m_Material.GetFloat(k_ThinEnd);
            float farKeep = m_Material.GetFloat(k_FarKeep), fadeEnd = m_Material.GetFloat(k_FadeEnd);
            LastDrawn = 0;
            LastTriangles = 0;
            System.Array.Clear(m_TierTriangles, 0, k_Tiers);
            m_BatchBlock ??= new MaterialPropertyBlock();
            foreach (var list in m_Visible)
                list.Clear();
            foreach (var chunk in m_Chunks)
            {
                if (!GeometryUtility.TestPlanesAABB(s_Planes, chunk.Bounds))
                    continue;
                float near = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                if (near > fadeEnd)
                    continue;
                chunk.Near = near;
                float far = Vector3.Distance(chunk.Bounds.center, eye) + chunk.Radius;
                if (near < m_RealUntil + m_Wander)
                    m_Visible[chunk.IsBud ? 1 : 0].Add(chunk);
                if (near < m_MidUntil + m_Wander && far > m_RealUntil - m_Wander)
                    m_Visible[chunk.IsBud ? 3 : 2].Add(chunk);
                // Far off the buds are too small to matter.
                if (far > m_MidUntil - m_Wander && !chunk.IsBud)
                    m_Visible[4].Add(chunk);
            }
            // Nearest first, so what they hide costs nothing.
            for (int i = 0; i < 4; i++)
                m_Visible[i].Sort(s_NearFirst);
            // The nearer models cost most: only those truly within their reach go, plant by plant.
            float realReach = m_RealUntil + m_Wander + 0.6f, midFrom = Mathf.Max(0f, m_RealUntil - m_Wander - 0.6f), midReach = m_MidUntil + m_Wander + 0.6f;
            Gather(camera, m_Visible[0], m_Plant, 0, share, eye, 0f, realReach);
            Gather(camera, m_Visible[1], m_Bud, 0, share, eye, 0f, realReach);
            Gather(camera, m_Visible[2], m_MidPlant, 1, share, eye, midFrom, midReach);
            Gather(camera, m_Visible[3], m_MidBud, 1, share, eye, midFrom, midReach);
            m_FarSettings = new Vector4(thinStart, thinEnd, farKeep, share);
            Gather(camera, m_Visible[4], m_FarHead, 2, -1f, eye, 0f, 0f);
        }

        /// <summary>
        /// Draws these chunks' plants as one model in full batches. <paramref name="keep"/>: up to which rank (below 0: by distance, as
        /// the shader thins them). <paramref name="reach"/> above 0: only the plants from <paramref name="inner"/> to this far.
        /// </summary>
        void Gather(Camera camera, List<Chunk> chunks, Mesh mesh, int tier, float keep, Vector3 eye, float inner, float reach)
        {
            if (mesh == null)
                return;
            m_BatchCount = 0;
            float reachSquared = reach * reach, innerSquared = inner * inner;
            foreach (var chunk in chunks)
            {
                float rank = keep;
                if (keep < 0f)
                {
                    // The share the shader keeps at the chunk's nearest point.
                    float near = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                    rank = m_FarSettings.w * Mathf.Lerp(1f, m_FarSettings.z, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(m_FarSettings.x, m_FarSettings.y, near))) + 0.02f;
                }
                int want = System.Array.BinarySearch(chunk.Ranks, rank);
                if (want < 0)
                    want = ~want;
                if (reach > 0f)
                {
                    for (int i = 0; i < want; i++)
                    {
                        var m = chunk.World[i];
                        float dx = m.m03 - eye.x, dy = m.m13 - eye.y, dz = m.m23 - eye.z;
                        float squared = dx * dx + dy * dy + dz * dz;
                        if (squared > reachSquared || squared < innerSquared || OutOfView(m))
                            continue;
                        m_BatchWorld[m_BatchCount] = m;
                        m_BatchData[m_BatchCount++] = chunk.Data[i];
                        if (m_BatchCount == k_Batch)
                            Flush(camera, mesh, tier);
                    }
                    continue;
                }
                int from = 0;
                while (from < want)
                {
                    int count = Mathf.Min(want - from, k_Batch - m_BatchCount);
                    System.Array.Copy(chunk.World, from, m_BatchWorld, m_BatchCount, count);
                    System.Array.Copy(chunk.Data, from, m_BatchData, m_BatchCount, count);
                    m_BatchCount += count;
                    from += count;
                    if (m_BatchCount == k_Batch)
                        Flush(camera, mesh, tier);
                }
            }
            Flush(camera, mesh, tier);
        }

        /// <summary>Wholly outside the view, flower and all (a metre and a half round its root), by the four sides of the frustum.</summary>
        static bool OutOfView(in Matrix4x4 plant)
        {
            var root = new Vector3(plant.m03, plant.m13, plant.m23);
            for (int i = 0; i < 4; i++)
                if (s_Planes[i].GetDistanceToPoint(root) < -1.5f)
                    return true;
            return false;
        }

        void Flush(Camera camera, Mesh mesh, int tier)
        {
            if (m_BatchCount == 0)
                return;
            m_BatchBlock.SetVectorArray(k_PlantData, m_BatchData);
            Graphics.DrawMeshInstanced(mesh, 0, m_Looks[tier], m_BatchWorld, m_BatchCount, m_BatchBlock,
                ShadowCastingMode.Off, true, gameObject.layer, camera, LightProbeUsage.Off);
            LastDrawn += m_BatchCount;
            long triangles = m_BatchCount * (long)mesh.GetIndexCount(0) / 3;
            LastTriangles += triangles;
            m_TierTriangles[tier] += triangles;
            m_BatchCount = 0;
        }
    }
}
