using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>A spear in a fist: it goes where the hand goes, but its lean is the man's, so it doesn't wave about with the arm's swing or go into the ground.</summary>
    public class Ch7HeldSpear : MonoBehaviour
    {
        const float k_Lean = -50f;      // degrees above level, point forward

        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Body;

        public void Configure(Transform hand, Transform body)
        {
            m_Hand = hand;
            m_Body = body;
            LateUpdate();
        }

        void LateUpdate() => transform.SetPositionAndRotation(m_Hand.position, m_Body.rotation * Quaternion.Euler(k_Lean, 0f, 0f));
    }
}
