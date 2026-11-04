using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YBR.Core;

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
        [SerializeField] PoppyBed m_Bed;

        /// <summary>The real plant to here, the simplified one to the next; the head alone from there to the material's _FadeEnd.</summary>
        [SerializeField] float m_RealUntil = 6f;
        [SerializeField] float m_MidUntil = 22f;
        /// <summary>How far either way a plant's own change of model lies from those.</summary>
        [SerializeField] float m_Wander = 2.5f;

        const int k_Batch = 1023;
        const int k_Tiers = 3;

        sealed class Chunk
        {
            public bool IsBud;
            public Bounds Bounds;
            public float Radius;
            public float[] Ranks;
            public Matrix4x4[][] World;
            public MaterialPropertyBlock[] Blocks;
        }

        readonly List<Chunk> m_Chunks = new();
        readonly Material[] m_Looks = new Material[k_Tiers];
        readonly long[] m_TierTriangles = new long[k_Tiers];
        static readonly Plane[] s_Planes = new Plane[6];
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

        public void Configure(Mesh plant, Mesh bud, Mesh midPlant, Mesh midBud, Mesh farHead, Material material, PoppyBed bed)
        {
            m_Plant = plant;
            m_Bud = bud;
            m_MidPlant = midPlant;
            m_MidBud = midBud;
            m_FarHead = farHead;
            m_Material = material;
            m_Bed = bed;
        }

        void OnEnable()
        {
            Build();
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            m_Chunks.Clear();
            for (int i = 0; i < k_Tiers; i++)
            {
                if (m_Looks[i] != null)
                    DestroyImmediate(m_Looks[i]);
                m_Looks[i] = null;
            }
        }

        void Build()
        {
            m_Chunks.Clear();
            PlantCount = 0;
            if (m_Bed == null || m_Bed.Data == null || m_Plant == null || m_Material == null)
                return;
            if (!m_Material.enableInstancing)
                m_Material.enableInstancing = true;
            float jitter = m_Wander * 2f;
            float fadeEnd = m_Material.GetFloat(k_FadeEnd);
            var ranges = new[] { new Vector4(-100f, m_RealUntil, jitter, 0f), new Vector4(m_RealUntil, m_MidUntil, jitter, 0f), new Vector4(m_MidUntil, fadeEnd + 100f, jitter, 0f) };
            for (int i = 0; i < k_Tiers; i++)
            {
                m_Looks[i] = new Material(m_Material) { hideFlags = HideFlags.HideAndDontSave, enableInstancing = true };
                m_Looks[i].SetVector(k_Tier, ranges[i]);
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
                float stem = bud ? 0.95f + R() * 0.4f : 0.6f + R() * 0.65f;
                // Most middling, a few big blooms.
                float big = R();
                float size = 0.95f + big * big * 0.6f;
                var turn = Quaternion.Euler(-20f + R() * 40f, turnDegrees, -20f + R() * 40f);
                world.Add(toWorld * Matrix4x4.TRS(position, turn, Vector3.one * size));
                data.Add(new Vector4(rank, tint, bright, stem));
                PlantCount++;
            }
            if (world.Count > 0)
                m_Chunks.Add(MakeChunk(world, data, isBud));
        }

        static Chunk MakeChunk(List<Matrix4x4> plants, List<Vector4> plantData, bool isBud)
        {
            int batches = (plants.Count + k_Batch - 1) / k_Batch;
            var chunk = new Chunk { IsBud = isBud, Ranks = new float[plants.Count], World = new Matrix4x4[batches][], Blocks = new MaterialPropertyBlock[batches] };
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int b = 0; b < batches; b++)
            {
                int start = b * k_Batch, count = Mathf.Min(k_Batch, plants.Count - start);
                var world = new Matrix4x4[count];
                var data = new Vector4[count];
                for (int i = 0; i < count; i++)
                {
                    chunk.Ranks[start + i] = plantData[start + i].x;
                    world[i] = plants[start + i];
                    data[i] = plantData[start + i];
                    Vector3 root = world[i].GetColumn(3);
                    min = Vector3.Min(min, root);
                    max = Vector3.Max(max, root);
                }
                chunk.World[b] = world;
                chunk.Blocks[b] = new MaterialPropertyBlock();
                chunk.Blocks[b].SetVectorArray(k_PlantData, data);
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
            foreach (var chunk in m_Chunks)
            {
                if (!GeometryUtility.TestPlanesAABB(s_Planes, chunk.Bounds))
                    continue;
                float near = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                if (near > fadeEnd)
                    continue;
                float far = Vector3.Distance(chunk.Bounds.center, eye) + chunk.Radius;
                if (near < m_RealUntil + m_Wander)
                    Send(camera, chunk, chunk.IsBud ? m_Bud : m_Plant, 0, share);
                if (near < m_MidUntil + m_Wander && far > m_RealUntil - m_Wander)
                    Send(camera, chunk, chunk.IsBud ? m_MidBud : m_MidPlant, 1, share);
                // Far off the buds are too small to matter.
                if (far > m_MidUntil - m_Wander && !chunk.IsBud)
                {
                    // The share the shader keeps at the chunk's nearest point.
                    float keep = share * Mathf.Lerp(1f, farKeep, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(thinStart, thinEnd, near))) + 0.02f;
                    Send(camera, chunk, m_FarHead, 2, keep);
                }
            }
        }

        /// <summary>Draws a chunk's plants up to the rank <paramref name="keep"/>, in one tier's look.</summary>
        void Send(Camera camera, Chunk chunk, Mesh mesh, int tier, float keep)
        {
            if (mesh == null)
                return;
            int want = System.Array.BinarySearch(chunk.Ranks, keep);
            if (want < 0)
                want = ~want;
            for (int b = 0; b < chunk.World.Length && want > 0; b++)
            {
                int count = Mathf.Min(want, chunk.World[b].Length);
                Graphics.DrawMeshInstanced(mesh, 0, m_Looks[tier], chunk.World[b], count, chunk.Blocks[b],
                    ShadowCastingMode.Off, true, gameObject.layer, camera, LightProbeUsage.Off);
                want -= count;
                LastDrawn += count;
                long triangles = count * (long)mesh.GetIndexCount(0) / 3;
                LastTriangles += triangles;
                m_TierTriangles[tier] += triangles;
            }
        }
    }
}
