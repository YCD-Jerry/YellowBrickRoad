using UnityEngine;

namespace YBR.WorldMap
{
    public enum CastRole { Toto, Scarecrow, TinWoodman, Lion }

    /// <summary>
    /// Marks one of Dorothy's companions in a chapter's scene, so the big map keeps one of each across
    /// chapters (docs/BIGMAP_DESIGN.md 3.5). Does nothing in a chapter's own scene.
    /// </summary>
    public class CastMember : MonoBehaviour
    {
        [SerializeField] CastRole m_Role;

        public CastRole Role => m_Role;

        public void Configure(CastRole role) => m_Role = role;
    }
}
