using Unity.AI.Navigation;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Graybox scenes are regenerated often, so bake the NavMesh on load instead of keeping baked data.
    /// Replace with a baked asset once a scene's layout is final.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshRuntimeBaker : MonoBehaviour
    {
        void Awake() => GetComponent<NavMeshSurface>().BuildNavMesh();
    }
}
