using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>Keeps the slate's lower corner at the palm, facing the listener after Humanoid retargeting.</summary>
    public sealed class HandHeldSlate : MonoBehaviour
    {
        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Figure;

        public void Configure(Transform hand, Transform figure)
        {
            m_Hand = hand;
            m_Figure = figure;
            RefreshPose();
        }

        // Animator updates the hand first; a bind-pose-only offset can turn the slate into the gown.
        void LateUpdate() => RefreshPose();

        public void RefreshPose()
        {
            if (m_Hand == null || m_Figure == null)
                return;
            var facing = m_Figure.rotation * Quaternion.Euler(-20f, 0f, 0f);
            transform.SetPositionAndRotation(m_Hand.position - m_Figure.right * 0.20f
                + facing * Vector3.up * 0.12f, facing);
        }
    }
}
