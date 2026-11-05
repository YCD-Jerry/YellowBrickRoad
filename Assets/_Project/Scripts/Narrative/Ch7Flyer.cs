using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// A Monkey's body in the air: it leans into the way it's going and rises and falls with each beat of its wings (WingBeat beats them, at the same rate). On the ground it stands.
    /// A pure function of the time and how fast it is moving; the lean eases, the beat doesn't stop.
    /// </summary>
    public class Ch7Flyer : MonoBehaviour
    {
        const float k_AirFrom = 0.15f, k_Beat = 8.5f, k_Rise = 0.09f, k_Lean = 34f, k_LeanSpeed = 8f, k_Ease = 0.25f;

        [SerializeField] Transform m_Visual;
        [SerializeField] float m_Middle = 0.66f;

        Vector3 m_Last;
        float m_Lean, m_Air, m_Seed;

        public void Configure(Transform visual, float middle)
        {
            m_Visual = visual;
            m_Middle = middle;
        }

        void OnEnable()
        {
            m_Last = transform.position;
            m_Seed = transform.GetSiblingIndex() * 1.3f;
            // Its wings (WingBeat, 建模) beat in time with the body's rise and fall.
            var wings = GetComponentInChildren<YBR.Gameplay.WingBeat>(true);
            if (wings)
                wings.TimeOffset = m_Seed;
        }

        void LateUpdate()
        {
            var moved = transform.position - m_Last;
            m_Last = transform.position;
            moved.y = 0f;
            float speed = Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
            float ease = Time.deltaTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime / k_Ease) : 0f;
            m_Air = Mathf.Lerp(m_Air, transform.position.y > k_AirFrom ? 1f : 0f, ease);
            m_Lean = Mathf.Lerp(m_Lean, Mathf.Clamp01(speed / k_LeanSpeed) * k_Lean, ease);
            var pose = FlyingPose(Time.time + m_Seed, m_Lean, m_Air, m_Middle);
            m_Visual.SetLocalPositionAndRotation(pose.at, pose.turn);
        }

        /// <summary>Where the body rides over its pivot at this time, about its middle. Public for fixed-time samples.</summary>
        public static (Vector3 at, Quaternion turn) FlyingPose(float t, float lean, float air, float middle)
        {
            var turn = Quaternion.Euler((lean + 6f * Mathf.Sin(t * k_Beat - 0.8f)) * air, 0f, 3f * Mathf.Sin(t * k_Beat * 0.5f) * air);
            var mid = Vector3.up * middle;
            return (mid - turn * mid + Vector3.up * (k_Rise * Mathf.Sin(t * k_Beat) * air), turn);
        }
    }
}
