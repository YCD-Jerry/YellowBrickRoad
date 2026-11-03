using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>
    /// The poppy field (the user, 2026-11-02: as thick as the grass, the land full of them, every one the good
    /// model): one plant mesh drawn by GPU instancing, as GrassField draws its tufts. Each chunk's plants are
    /// sorted by a random rank, so far off only the first few are drawn and OzPoppy grows the survivors a little;
    /// the same mesh at every distance, nothing simplified. OzPoppy takes its wind from OzGrass's numbers and
    /// the walkers from GrassField's _GrassPushers, so flowers and grass move as one field. Plant by plant the
    /// colour, brightness, size, lean and stem differ, the colour drifting across the field in broad patches
    /// from orange to crimson; about one in five is a stem still in bud. The fluent quality level draws a quarter.
    /// Walked through, so no collider.
    /// </summary>
    [ExecuteAlways]
    public class PoppyField : MonoBehaviour
    {
        [SerializeField] Mesh m_Plant;
        [SerializeField] Mesh m_Bud;
        [SerializeField] Material m_Material;
        [SerializeField] PoppyBed m_Bed;
        [SerializeField] float m_ChunkSize = 10f;

        const int k_Batch = 1023;

        sealed class Chunk
        {
            public Mesh Mesh;
            public Bounds Bounds;
            public float[] Ranks;
            public Matrix4x4[][] World;
            public MaterialPropertyBlock[] Blocks;
        }

        readonly List<Chunk> m_Chunks = new();
        static readonly Plane[] s_Planes = new Plane[6];
        static readonly int k_PlantData = Shader.PropertyToID("_PlantData");
        static readonly int k_ThinStart = Shader.PropertyToID("_ThinStart");
        static readonly int k_ThinEnd = Shader.PropertyToID("_ThinEnd");
        static readonly int k_FarKeep = Shader.PropertyToID("_FarKeep");
        static readonly int k_FadeEnd = Shader.PropertyToID("_FadeEnd");
        static readonly int k_Share = Shader.PropertyToID("_Share");

        /// <summary>How many plants were sown, and how many the last camera drew (for the report).</summary>
        public int PlantCount { get; private set; }
        public int LastDrawn { get; private set; }
        public long LastTriangles { get; private set; }

        /// <summary>For a fixed-time look: the share of the field to draw, as a quality level would (below 0: as the settings say).</summary>
        [System.NonSerialized] public float TestShare = -1f;

        public void Configure(Mesh plant, Mesh bud, Material material, PoppyBed bed)
        {
            m_Plant = plant;
            m_Bud = bud;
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
        }

        void Build()
        {
            m_Chunks.Clear();
            PlantCount = 0;
            if (m_Bed == null || m_Plant == null || m_Material == null)
                return;
            if (!m_Material.enableInstancing)
                m_Material.enableInstancing = true;
            var cells = new Dictionary<(int, int, bool), List<(float rank, Matrix4x4 m, Vector4 data)>>();
            var toWorld = transform.localToWorldMatrix;
            var random = new System.Random(5);
            float R() => (float)random.NextDouble();
            foreach (var plant in m_Bed.Plants)
            {
                bool bud = plant.w >= 360f;
                var key = (Mathf.FloorToInt(plant.x / m_ChunkSize), Mathf.FloorToInt(plant.z / m_ChunkSize), bud);
                if (!cells.TryGetValue(key, out var list))
                    cells[key] = list = new List<(float, Matrix4x4, Vector4)>();
                float rank = R();
                // Broad patches of colour across the field, and each plant its own.
                float tint = Mathf.Clamp01(0.62f * Mathf.PerlinNoise(plant.x * 0.07f + 3f, plant.z * 0.07f + 8f) + 0.5f * R() - 0.06f);
                float bright = 0.76f + R() * 0.38f;
                float stem = bud ? 0.95f + R() * 0.4f : 0.6f + R() * 0.65f;
                // Most middling, a few big blooms.
                float big = R();
                float size = 0.95f + big * big * 0.6f;
                var turn = Quaternion.Euler(-20f + R() * 40f, plant.w, -20f + R() * 40f);
                var m = toWorld * Matrix4x4.TRS(new Vector3(plant.x, plant.y, plant.z), turn, Vector3.one * size);
                list.Add((rank, m, new Vector4(rank, tint, bright, stem)));
                PlantCount++;
            }
            foreach (var cell in cells)
            {
                cell.Value.Sort((a, b) => a.rank.CompareTo(b.rank));
                var chunk = MakeChunk(cell.Value);
                chunk.Mesh = cell.Key.Item3 && m_Bud != null ? m_Bud : m_Plant;
                m_Chunks.Add(chunk);
            }
        }

        Chunk MakeChunk(List<(float rank, Matrix4x4 m, Vector4 data)> plants)
        {
            int batches = (plants.Count + k_Batch - 1) / k_Batch;
            var chunk = new Chunk { Ranks = new float[plants.Count], World = new Matrix4x4[batches][], Blocks = new MaterialPropertyBlock[batches] };
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int b = 0; b < batches; b++)
            {
                int start = b * k_Batch, count = Mathf.Min(k_Batch, plants.Count - start);
                var world = new Matrix4x4[count];
                var data = new Vector4[count];
                for (int i = 0; i < count; i++)
                {
                    var plant = plants[start + i];
                    chunk.Ranks[start + i] = plant.rank;
                    world[i] = plant.m;
                    data[i] = plant.data;
                    Vector3 root = plant.m.GetColumn(3);
                    min = Vector3.Min(min, root);
                    max = Vector3.Max(max, root);
                }
                chunk.World[b] = world;
                chunk.Blocks[b] = new MaterialPropertyBlock();
                chunk.Blocks[b].SetVectorArray(k_PlantData, data);
            }
            // Room for the flower itself, grown far off, and the wind.
            chunk.Bounds = new Bounds((min + max) / 2f, max - min + new Vector3(2.4f, 3f, 2.4f));
            return chunk;
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (m_Chunks.Count == 0 || m_Material == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection)
                return;
            if ((camera.cullingMask & (1 << gameObject.layer)) == 0)
                return;
            float share = TestShare >= 0f ? TestShare : Application.isPlaying && GameSettings.Quality == 0 ? 0.25f : 1f;
            m_Material.SetFloat(k_Share, share);
            GeometryUtility.CalculateFrustumPlanes(camera, s_Planes);
            var eye = camera.transform.position;
            float thinStart = m_Material.GetFloat(k_ThinStart), thinEnd = m_Material.GetFloat(k_ThinEnd);
            float farKeep = m_Material.GetFloat(k_FarKeep), fadeEnd = m_Material.GetFloat(k_FadeEnd);
            LastDrawn = 0;
            LastTriangles = 0;
            foreach (var chunk in m_Chunks)
            {
                if (!GeometryUtility.TestPlanesAABB(s_Planes, chunk.Bounds))
                    continue;
                float distance = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                if (distance > fadeEnd)
                    continue;
                // The share the shader keeps at the chunk's nearest point.
                float keep = share * Mathf.Lerp(1f, farKeep, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(thinStart, thinEnd, distance))) + 0.02f;
                int want = System.Array.BinarySearch(chunk.Ranks, keep);
                if (want < 0)
                    want = ~want;
                for (int b = 0; b < chunk.World.Length && want > 0; b++)
                {
                    int count = Mathf.Min(want, chunk.World[b].Length);
                    Graphics.DrawMeshInstanced(chunk.Mesh, 0, m_Material, chunk.World[b], count, chunk.Blocks[b],
                        ShadowCastingMode.Off, true, gameObject.layer, camera, LightProbeUsage.Off);
                    want -= count;
                    LastDrawn += count;
                    LastTriangles += count * (long)chunk.Mesh.GetIndexCount(0) / 3;
                }
            }
        }
    }
}
