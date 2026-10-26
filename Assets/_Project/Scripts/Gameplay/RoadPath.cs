using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.Gameplay
{
    /// <summary>
    /// A winding road over Oz's hills. Its course is a polyline (x, z); one straight brick module (made in
    /// Blender, 4 m long) is laid end to end along it, every vertex bent round the curve and set onto the
    /// ground mesh (OzLand.GroundHeight). The bent mesh is made when the road loads, so only the small module ships.
    /// Walked on, so no collider: the ground under it carries everyone.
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

        Mesh m_Mesh;
        float[] m_Run;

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
                Build();
            }
        }

        /// <summary>How far along the road the point nearest p is, and how far p is from the road's middle.</summary>
        public float Locate(Vector3 p, out float across)
        {
            across = OzLand.DistanceToPolyline(new Vector2(p.x, p.z), m_Points, out float along);
            return along;
        }

        /// <summary>The point on the road's middle, on the ground, `along` metres from its start.</summary>
        public Vector3 PointAt(float along) => Sample(along, out _);

        void OnEnable() => Build();

        void OnDisable()
        {
            if (m_Mesh != null)
            {
                if (Application.isPlaying)
                    Destroy(m_Mesh);
                else
                    DestroyImmediate(m_Mesh);
            }
            m_Mesh = null;
        }

        Vector3 Sample(float along, out Vector3 forward)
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
            return new Vector3(p.x, OzLand.GroundHeight(p.x, p.y), p.y);
        }

        void Build()
        {
            if (m_Module == null || m_Points == null || m_Points.Length < 2 || !m_Module.isReadable)
                return;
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
            var vertices = new Vector3[source.Length * modules];
            var uv = m_Module.uv;
            var uvs = uv.Length == source.Length ? new Vector2[vertices.Length] : null;
            var origin = transform.position;
            for (int m = 0; m < modules; m++)
            {
                for (int v = 0; v < source.Length; v++)
                {
                    var s = source[v];
                    float along = m * moduleLength + (s[alongAxis] - alongMin);
                    var middle = Sample(along, out var forward);
                    var right = Vector3.Cross(Vector3.up, forward);
                    var world = middle + right * ((s[acrossAxis] - acrossMid) * acrossSign);
                    world.y = OzLand.GroundHeight(world.x, world.z) + s[upAxis] * upSign + m_Lift;
                    vertices[m * source.Length + v] = world - origin;
                    if (uvs != null)
                        uvs[m * source.Length + v] = uv[v];
                }
            }

            m_Mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            m_Mesh.vertices = vertices;
            if (uvs != null)
                m_Mesh.uv = uvs;
            m_Mesh.subMeshCount = m_Module.subMeshCount;
            for (int sub = 0; sub < m_Module.subMeshCount; sub++)
            {
                var triangles = m_Module.GetTriangles(sub);
                var all = new int[triangles.Length * modules];
                for (int m = 0; m < modules; m++)
                    for (int k = 0; k < triangles.Length; k++)
                        all[m * triangles.Length + k] = triangles[k] + m * source.Length;
                m_Mesh.SetTriangles(all, sub, false);
            }
            m_Mesh.RecalculateNormals();
            if (uvs != null)
                m_Mesh.RecalculateTangents();       // for the grain's normal map
            m_Mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = m_Mesh;
        }
    }
}
