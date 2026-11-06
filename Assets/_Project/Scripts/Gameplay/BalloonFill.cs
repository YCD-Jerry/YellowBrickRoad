using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The balloon's silk from laid out on the ground to full (Chapter 8; SourceArt/blender/build/ch8/ch8_balloon.py). Its Bag carries three
    /// blend shapes, Deflated, Lying and Rising, its own shape being full; Fill goes through them a third of the way each, so that the
    /// silk first fills on the ground, then lifts, then stands. The Bag stays where it is; nothing is scaled.
    /// </summary>
    [ExecuteAlways]
    public class BalloonFill : MonoBehaviour
    {
        static readonly string[] k_Keys = { "Deflated", "Lying", "Rising" };

        [SerializeField, Range(0f, 1f)] float m_Fill = 1f;

        SkinnedMeshRenderer m_Bag;
        int[] m_Index;

        /// <summary>0 laid out on the ground, 1 full.</summary>
        public float Fill
        {
            get => m_Fill;
            set
            {
                m_Fill = Mathf.Clamp01(value);
                Apply();
            }
        }

        void OnEnable() => Apply();

        void OnValidate() => Apply();

        void Apply()
        {
            if (m_Bag == null)
            {
                m_Bag = GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (m_Bag == null || m_Bag.sharedMesh == null)
                    return;
                m_Index = new int[k_Keys.Length];
                for (int i = 0; i < k_Keys.Length; i++)
                    m_Index[i] = m_Bag.sharedMesh.GetBlendShapeIndex(k_Keys[i]);
            }
            float f = m_Fill * 3f;
            int from = Mathf.Min(2, (int)f);
            float t = f - from;
            for (int i = 0; i < k_Keys.Length; i++)
            {
                float w = i == from ? 1f - t : i == from + 1 ? t : 0f;
                if (m_Index[i] >= 0)
                    m_Bag.SetBlendShapeWeight(m_Index[i], w * 100f);
            }
        }
    }
}
