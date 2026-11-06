using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Dorothy wears one hat at a time (N-175): the Golden Cap "instead of my sunbonnet" (book XIV), till she gives it to Glinda. Her sunbonnet is part of her Tripo mesh, so with the Cap on the
    /// body takes the 建模 session's bare-headed mesh (same bones, a second sub-mesh for her hair) and the Cap sits on its own mount. Chapters 7 and 8 both use it; a body that changes clothes
    /// (chapter 8's stockings) gives it the matching pair with <see cref="SetBodies"/>.
    /// </summary>
    public class DorothyCap : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer m_Body;
        [SerializeField] Mesh m_WithBonnet, m_BareHead;
        [SerializeField] Material[] m_WithBonnetLooks, m_BareHeadLooks;
        [SerializeField] GameObject m_Cap;

        public bool Wearing { get; private set; }

        public void Configure(SkinnedMeshRenderer body, Mesh bareHead, Material hair, GameObject cap)
        {
            m_Body = body;
            m_WithBonnet = body.sharedMesh;
            m_WithBonnetLooks = body.sharedMaterials;
            m_BareHead = bareHead;
            m_BareHeadLooks = new[] { m_WithBonnetLooks[0], hair };
            m_Cap = cap;
        }

        /// <summary>The Cap on and the bonnet off, or the other way round.</summary>
        public void Wear(bool cap)
        {
            Wearing = cap;
            m_Body.sharedMesh = cap ? m_BareHead : m_WithBonnet;
            m_Body.sharedMaterials = cap ? m_BareHeadLooks : m_WithBonnetLooks;
            if (m_Cap != null)
                m_Cap.SetActive(cap);
        }

        /// <summary>Another pair of bodies (with and without the bonnet), in whichever hat she has on now.</summary>
        public void SetBodies(Mesh withBonnet, Mesh bareHead)
        {
            m_WithBonnet = withBonnet;
            m_BareHead = bareHead;
            Wear(Wearing);
        }
    }
}
