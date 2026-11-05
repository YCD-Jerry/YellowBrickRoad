using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// A walking stick in a hand: it stands upright on the ground under the fist, and the fist slides on it as he walks, so it neither tips with the arm's swing nor goes through the ground.
    /// </summary>
    public class Ch7HeldUpright : MonoBehaviour
    {
        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Body;

        public void Configure(Transform hand, Transform body)
        {
            m_Hand = hand;
            m_Body = body;
            LateUpdate();
        }

        void LateUpdate()
        {
            var at = m_Hand.position;
            at.y = m_Body.position.y;
            transform.SetPositionAndRotation(at, m_Body.rotation);
        }
    }
}
