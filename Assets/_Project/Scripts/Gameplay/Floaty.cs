using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>Gentle bob and tilt for loose objects drifting in the flying house.</summary>
    public class Floaty : MonoBehaviour
    {
        [SerializeField] float m_Height = 0.15f;
        [SerializeField] float m_TiltDegrees = 6f;
        [SerializeField] float m_Period = 3.5f;

        Vector3 m_RestPosition;
        Quaternion m_RestRotation;
        float m_Offset;

        public float Strength { get; set; } = 1f;

        void Awake()
        {
            m_RestPosition = transform.localPosition;
            m_RestRotation = transform.localRotation;
            m_Offset = Random.value * 10f;
        }

        void Update()
        {
            float phase = (Time.time + m_Offset) * 2f * Mathf.PI / m_Period;
            float lift = (Mathf.Sin(phase) * 0.5f + 0.5f) * m_Height * Strength;
            transform.localPosition = m_RestPosition + Vector3.up * lift;
            transform.localRotation = m_RestRotation * Quaternion.Euler(
                Mathf.Sin(phase * 0.8f) * m_TiltDegrees * Strength, 0f, Mathf.Cos(phase * 0.6f) * m_TiltDegrees * Strength);
        }
    }
}
