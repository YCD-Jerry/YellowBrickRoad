using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Tells the river (YBR/OzRiver) where the raft lies, so the water round its hull is a dark waterline and not the
    /// pale edge the water gives a shore (the commander, 2026-11-05: it looked like a board under the raft). Off while the raft isn't there.
    /// </summary>
    public class WaterContact : MonoBehaviour
    {
        [SerializeField] Renderer m_Water;
        [SerializeField] Vector2 m_HalfSize = new Vector2(2.25f, 3.2f);

        static readonly int s_ToLocal = Shader.PropertyToID("_RaftToLocal");
        static readonly int s_Half = Shader.PropertyToID("_RaftHalf");
        MaterialPropertyBlock m_Block;

        void LateUpdate() => Send(m_HalfSize);

        void OnDisable() => Send(Vector2.zero);

        void Send(Vector2 half)
        {
            if (m_Water == null)
                return;
            m_Block ??= new MaterialPropertyBlock();
            m_Block.SetMatrix(s_ToLocal, transform.worldToLocalMatrix);
            m_Block.SetVector(s_Half, half);
            m_Water.SetPropertyBlock(m_Block);
        }
    }
}
