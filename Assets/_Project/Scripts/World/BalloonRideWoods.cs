using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>
    /// The woods on the land past the tiles (BalloonRideBuilder): the forest's own far shells, drawn instanced by kind and block, so the ride's
    /// scene carries where each tree stands and no mesh of its own. A block is drawn only when the camera looks at it. In edit mode a caller
    /// draws them for its camera (Draw) before rendering it.
    /// </summary>
    [ExecuteAlways]
    public class BalloonRideWoods : MonoBehaviour
    {
        [System.Serializable]
        public class Batch
        {
            public Mesh Mesh;
            public Material Material;
            public Bounds Bounds;
            public Matrix4x4[] Trees;
        }

        [SerializeField] Batch[] m_Batches;
        readonly Plane[] m_Planes = new Plane[6];

        public void SetBatches(Batch[] batches) => m_Batches = batches;

        public int TreeCount
        {
            get
            {
                int n = 0;
                if (m_Batches != null)
                    foreach (var b in m_Batches)
                        n += b.Trees != null ? b.Trees.Length : 0;
                return n;
            }
        }

        void Update()
        {
            if (Application.isPlaying)
                Draw(Camera.main, false);
        }

        /// <summary>Queues the blocks in <paramref name="camera"/>'s view: for every camera this frame, or only for that one.</summary>
        public int Draw(Camera camera, bool onlyThatCamera = true)
        {
            if (camera == null || m_Batches == null)
                return 0;
            GeometryUtility.CalculateFrustumPlanes(camera, m_Planes);
            int drawn = 0;
            foreach (var batch in m_Batches)
            {
                if (batch.Mesh == null || batch.Material == null || batch.Trees == null || batch.Trees.Length == 0 || !GeometryUtility.TestPlanesAABB(m_Planes, batch.Bounds))
                    continue;
                var settings = new RenderParams(batch.Material)
                {
                    camera = onlyThatCamera ? camera : null,
                    layer = gameObject.layer,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = false,
                    worldBounds = batch.Bounds,
                };
                Graphics.RenderMeshInstanced(settings, batch.Mesh, 0, batch.Trees);
                drawn += batch.Trees.Length;
            }
            return drawn;
        }
    }
}
