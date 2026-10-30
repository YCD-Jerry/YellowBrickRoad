using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>
    /// A tile's ground near its seams (<see cref="SeamBlend"/>): TileExport splits the ground mesh there into strips
    /// <see cref="SeamBlend.Strip"/> metres wide, one sub-mesh each, and this gives every strip the colour the blend
    /// asks for at its middle (the ground material is shared; each strip gets its own property block). It tells the
    /// blend this chapter's ground colour, so the neighbour's strips and the grass blend towards it. Runs in the
    /// editor too, so shots taken there show it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    public class GroundTint : MonoBehaviour
    {
        [SerializeField] int m_Chapter;
        [SerializeField] Color m_Own = Color.white;
        [Tooltip("World z of each sub-mesh's middle; NaN for the ground away from the seams (sub-mesh 0).")]
        [SerializeField] float[] m_StripZ = new float[0];

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock m_Block;

        public void Configure(int chapter, Color own, float[] stripZ)
        {
            m_Chapter = chapter;
            m_Own = own;
            m_StripZ = stripZ;
        }

        void OnEnable()
        {
            SeamBlend.Changed += Apply;
            SeamBlend.SetGround(m_Chapter, m_Own);
            Apply();
        }

        void OnDisable()
        {
            SeamBlend.Changed -= Apply;
            SeamBlend.RemoveGround(m_Chapter);
        }

        void Apply()
        {
            if (this == null || !TryGetComponent<MeshRenderer>(out var r))
                return;
            m_Block ??= new MaterialPropertyBlock();
            int count = Mathf.Min(m_StripZ.Length, r.sharedMaterials.Length);
            for (int i = 0; i < count; i++)
            {
                if (float.IsNaN(m_StripZ[i]))
                    continue;
                r.GetPropertyBlock(m_Block, i);
                m_Block.SetColor(k_BaseColor, SeamBlend.GroundAt(m_Chapter, m_StripZ[i], m_Own));
                r.SetPropertyBlock(m_Block, i);
            }
        }
    }
}
