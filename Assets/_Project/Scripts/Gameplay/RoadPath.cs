using UnityEngine;
using UnityEngine.Rendering;
using YBR.WorldMap;

namespace YBR.Gameplay
{
    /// <summary>
    /// A winding road over Oz's hills. Its course is a polyline (x, z); one straight brick module (made in
    /// Blender, 4 m long) is laid end to end along it, every vertex bent round the curve and set onto the
    /// ground mesh (OzLand.GroundHeight). The bent mesh is made when the road loads, so only the small module ships.
    /// It is cut into chunks of a few modules, each its own renderer, so the stretches off screen aren't drawn.
    /// In play each chunk also gets a MeshCollider, so feet (FootGrounder) and walkers stand on the bricks'
    /// tops, not on the ground a few centimetres below them.
    /// On the big map (docs/BIGMAP_DESIGN.md 1.3) the road lies in its tile: its course and the ground are in the
    /// chapter's own coordinates (ChunkRoot), the modules are stretched a little so a whole number of them ends
    /// exactly on each seam, and the World builds it a slice a frame. In a chapter's own scene none of that happens.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoadPath : MonoBehaviour
    {
        [SerializeField] Vector2[] m_Points;
        [Tooltip("One straight piece of road; its long axis runs along the road.")]
        [SerializeField] Mesh m_Module;
        [Tooltip("How far the brick tops stand above the ground.")]
        [SerializeField] float m_Lift = 0.05f;
        [SerializeField] float m_HalfWidth = 1.2f;
        [Tooltip("Modules per chunk (each chunk is culled on its own).")]
        [SerializeField] int m_ModulesPerChunk = 4;
        [Tooltip("If any: a chapter whose ground is its own, not OzLand's: its height on a grid over m_BakedArea, m_BakedCell metres apart, row by row (z). Outside the area, OzLand.")]
        [SerializeField] float[] m_BakedGround = System.Array.Empty<float>();
        [SerializeField] Rect m_BakedArea;
        [SerializeField] float m_BakedCell = 1f;
        [SerializeField] int m_BakedWidth;

        static readonly System.Collections.Generic.List<RoadPath> s_All = new();

        readonly System.Collections.Generic.List<GameObject> m_Chunks = new();
        float[] m_Run;
        int m_Generation;

        /// <summary>Every road now on the map (a tile's road comes and goes with its tile).</summary>
        public static System.Collections.Generic.IReadOnlyList<RoadPath> All => s_All;

        public Vector2[] Points => m_Points;
        public float HalfWidth => m_HalfWidth;
        public float Length => Runs[^1];

        float[] Runs
        {
            get
            {
                if (m_Run == null || m_Run.Length != m_Points.Length)
                {
                    m_Run = new float[m_Points.Length];
                    for (int i = 1; i < m_Points.Length; i++)
                        m_Run[i] = m_Run[i - 1] + Vector2.Distance(m_Points[i - 1], m_Points[i]);
                }
                return m_Run;
            }
        }

        /// <summary>
        /// The ground's height where it is not OzLand's (Chapter 5's river is cut into its own): `width` points a row, `cell`
        /// metres apart. Without it the road lies on OzLand, as ever.
        /// </summary>
        public void BakeGround(Rect area, float cell, int width, float[] heights)
        {
            m_BakedArea = area;
            m_BakedCell = cell;
            m_BakedWidth = width;
            m_BakedGround = heights ?? System.Array.Empty<float>();
            if (isActiveAndEnabled)
            {
                OnDisable();
                OnEnable();
            }
        }

        public void Configure(Vector2[] points, Mesh module, float halfWidth, float lift)
        {
            m_Points = points;
            m_Module = module;
            m_HalfWidth = halfWidth;
            m_Lift = lift;
            m_Run = null;
            if (isActiveAndEnabled)
            {
                OnDisable();
                OnEnable();
            }
        }

        /// <summary>How far along the road the point nearest p is, and how far p is from the road's middle.</summary>
        public float Locate(Vector3 p, out float across)
        {
            var tile = ChunkRoot.Of(this);
            if (tile != null)
                p = tile.ToLand(p);
            across = OzLand.DistanceToPolyline(new Vector2(p.x, p.z), m_Points, out float along);
            return along;
        }

        /// <summary>The point on the road's middle, on the ground, `along` metres from its start.</summary>
        public Vector3 PointAt(float along)
        {
            var tile = ChunkRoot.Of(this);
            var p = Sample(along, out _, tile);
            return tile != null ? tile.ToWorld(p) : p;
        }

        void OnEnable()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
            Build();
        }

        void OnDisable()
        {
            s_All.Remove(this);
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

        /// <summary>The road's chunk meshes (for checks).</summary>
        public System.Collections.Generic.IEnumerable<Mesh> Meshes
        {
            get
            {
                foreach (var chunk in m_Chunks)
                    if (chunk != null)
                        yield return chunk.GetComponent<MeshFilter>().sharedMesh;
            }
        }

        /// <summary>The road's middle `along` metres in, in its course's coordinates (a tile's own, or the world's).</summary>
        Vector3 Sample(float along, out Vector3 forward, ChunkRoot tile)
        {
            var runs = Runs;
            int last = m_Points.Length - 1;
            int i = 0;
            while (i < last - 1 && runs[i + 1] < along)
                i++;
            var a = m_Points[i];
            var b = m_Points[i + 1];
            float segment = runs[i + 1] - runs[i];
            // Past either end the road runs on straight.
            float t = segment > 0f ? (along - runs[i]) / segment : 0f;
            var p = Vector2.LerpUnclamped(a, b, t);
            // Blend the direction across each corner so the bricks turn smoothly.
            var here = (b - a).normalized;
            var next = i + 2 <= last ? (m_Points[i + 2] - b).normalized : here;
            var before = i > 0 ? (a - m_Points[i - 1]).normalized : here;
            var dir = t < 0.5f ? Vector2.Lerp(before, here, 0.5f + Mathf.Clamp01(t)) : Vector2.Lerp(here, next, Mathf.Clamp01(t) - 0.5f);
            forward = new Vector3(dir.x, 0f, dir.y).normalized;
            return new Vector3(p.x, Ground(p.x, p.y, tile), p.y);
        }

        float Ground(float x, float z, ChunkRoot tile)
        {
            if (m_BakedGround.Length > 0)
            {
                float gx = (x - m_BakedArea.x) / m_BakedCell, gz = (z - m_BakedArea.y) / m_BakedCell;
                int ci = Mathf.FloorToInt(gx), cj = Mathf.FloorToInt(gz);
                if (ci >= 0 && cj >= 0 && ci < m_BakedWidth - 1 && (cj + 2) * m_BakedWidth <= m_BakedGround.Length)
                {
                    float fx = gx - ci, fz = gz - cj;
                    int a = cj * m_BakedWidth + ci, c = a + m_BakedWidth;
                    return Mathf.Lerp(Mathf.Lerp(m_BakedGround[a], m_BakedGround[a + 1], fx), Mathf.Lerp(m_BakedGround[c], m_BakedGround[c + 1], fx), fz);
                }
            }
            return tile != null ? OzLand.GroundHeight(x, z, tile.Frame) : OzLand.GroundHeight(x, z);
        }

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

        /// <summary>The road, one chunk of modules per step.</summary>
        System.Collections.IEnumerator BuildSteps()
        {
            if (m_Module == null || m_Points == null || m_Points.Length < 2 || !m_Module.isReadable)
                yield break;
            int generation = m_Generation;
            var tile = ChunkRoot.Of(this);
            var source = m_Module.vertices;
            var bounds = m_Module.bounds;
            // Which of the module's axes is along the road (longest), across it, and up (thinnest)?
            var size = bounds.size;
            int alongAxis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int upAxis = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            int acrossAxis = 3 - alongAxis - upAxis;
            float moduleLength = size[alongAxis];
            // Brick tops sit near zero and the mortar bed hangs below; flip "up" if the module came in upside down.
            float upSign = Mathf.Abs(bounds.max[upAxis]) < Mathf.Abs(bounds.min[upAxis]) ? 1f : -1f;
            // Keep the mapping a proper rotation so faces stay facing out.
            bool evenPermutation = (acrossAxis, upAxis, alongAxis) is (0, 1, 2) or (1, 2, 0) or (2, 0, 1);
            float acrossSign = evenPermutation ? upSign : -upSign;
            float alongMin = bounds.min[alongAxis];
            float acrossMid = bounds.center[acrossAxis];

            int modules = Mathf.CeilToInt(Length / moduleLength);
            float stretch = 1f;
            if (tile != null)
            {
                // On the map: a whole number of modules, stretched a hair, so the road ends on its seams.
                modules = Mathf.Max(1, Mathf.RoundToInt(Length / moduleLength));
                stretch = Length / (modules * moduleLength);
            }
            var uv = m_Module.uv;
            bool hasUv = uv.Length == source.Length;
            var subTriangles = new int[m_Module.subMeshCount][];
            for (int sub = 0; sub < subTriangles.Length; sub++)
                subTriangles[sub] = m_Module.GetTriangles(sub);
            var origin = transform.position;
            // Course coordinates to this object's own: the world less where it stands, or a tile's own through its root.
            var toLocal = tile != null ? transform.worldToLocalMatrix * tile.transform.localToWorldMatrix : Matrix4x4.Translate(-origin);
            var materials = GetComponent<MeshRenderer>().sharedMaterials;
            GetComponent<MeshFilter>().sharedMesh = null;      // the chunks draw the road

            int perChunk = Mathf.Max(1, m_ModulesPerChunk);
            for (int first = 0; first < modules; first += perChunk)
            {
                if (first > 0)
                    yield return null;
                if (generation != m_Generation)
                    yield break;
                int count = Mathf.Min(perChunk, modules - first);
                var vertices = new Vector3[source.Length * count];
                var uvs = hasUv ? new Vector2[vertices.Length] : null;
                for (int m = 0; m < count; m++)
                {
                    for (int v = 0; v < source.Length; v++)
                    {
                        var s = source[v];
                        float along = ((first + m) * moduleLength + (s[alongAxis] - alongMin)) * stretch;
                        var middle = Sample(along, out var forward, tile);
                        var right = Vector3.Cross(Vector3.up, forward);
                        var world = middle + right * ((s[acrossAxis] - acrossMid) * acrossSign);
                        world.y = Ground(world.x, world.z, tile) + s[upAxis] * upSign + m_Lift;
                        vertices[m * source.Length + v] = tile != null ? toLocal.MultiplyPoint3x4(world) : world - origin;
                        if (uvs != null)
                            uvs[m * source.Length + v] = uv[v];
                    }
                }

                var mesh = new Mesh { name = $"{name}_{first / perChunk}", hideFlags = HideFlags.DontSave };
                if (vertices.Length > 65535)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = vertices;
                if (uvs != null)
                    mesh.uv = uvs;
                mesh.subMeshCount = subTriangles.Length;
                for (int sub = 0; sub < subTriangles.Length; sub++)
                {
                    var triangles = subTriangles[sub];
                    var all = new int[triangles.Length * count];
                    for (int m = 0; m < count; m++)
                        for (int k = 0; k < triangles.Length; k++)
                            all[m * triangles.Length + k] = triangles[k] + m * source.Length;
                    mesh.SetTriangles(all, sub, false);
                }
                mesh.RecalculateNormals();
                if (uvs != null)
                    mesh.RecalculateTangents();       // for the grain's normal map
                mesh.RecalculateBounds();

                var chunk = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                chunk.transform.SetParent(transform, false);
                chunk.GetComponent<MeshFilter>().sharedMesh = mesh;
                chunk.GetComponent<MeshRenderer>().sharedMaterials = materials;
                if (Application.isPlaying)
                    chunk.AddComponent<MeshCollider>().sharedMesh = mesh;
                m_Chunks.Add(chunk);
            }
        }
    }
}
