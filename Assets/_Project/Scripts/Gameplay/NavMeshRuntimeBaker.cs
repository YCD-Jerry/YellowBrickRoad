using Unity.AI.Navigation;
using UnityEngine;
using YBR.WorldMap;

namespace YBR.Gameplay
{
    /// <summary>
    /// Graybox scenes are regenerated often, so bake the NavMesh on load instead of keeping baked data.
    /// Replace with a baked asset once a scene's layout is final. In a tile on the big map the tile bakes
    /// it in the background from its own colliders only (docs/BIGMAP_DESIGN.md 2.3). Two meshes: Toto's, and the
    /// wider, taller one everyone else walks on (<see cref="WalkerMesh"/>).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshRuntimeBaker : MonoBehaviour
    {
        void Awake()
        {
            var surface = GetComponent<NavMeshSurface>();
            var walkers = WalkerMesh.AddSurface(surface);
            if (ChunkRoot.Defers(this))
            {
                ChunkRoot.Of(this).BakeAsync(surface, walkers);
                return;
            }
            surface.BuildNavMesh();
            if (walkers != null)
                walkers.BuildNavMesh();
        }
    }
}
