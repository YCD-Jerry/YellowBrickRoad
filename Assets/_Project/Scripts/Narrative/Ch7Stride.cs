using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>A graybox figure's legs and, if it has them, wings: legs swing with how fast it is moving, wings beat all the time. For the box people and box monkeys until Tripo's come (docs/chapters/ch7_assets.md).</summary>
    public class Ch7Stride : MonoBehaviour
    {
        [SerializeField] Transform m_LegL, m_LegR, m_WingL, m_WingR;
        [SerializeField] float m_WingBeat = 14f;

        Vector3 m_Last;
        float m_Phase;

        public void Configure(Transform legL, Transform legR, Transform wingL, Transform wingR)
        {
            m_LegL = legL;
            m_LegR = legR;
            m_WingL = wingL;
            m_WingR = wingR;
        }

        void OnEnable() => m_Last = transform.position;

        void LateUpdate()
        {
            var moved = transform.position - m_Last;
            m_Last = transform.position;
            moved.y = 0f;
            float speed = Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
            m_Phase += speed * Time.deltaTime * 4f;
            float swing = Mathf.Sin(m_Phase) * Mathf.Clamp(speed * 16f, 0f, 38f);
            if (m_LegL != null)
                m_LegL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (m_LegR != null)
                m_LegR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            float wing = Mathf.Sin(Time.time * m_WingBeat) * 42f;
            if (m_WingL != null)
                m_WingL.localRotation = Quaternion.Euler(0f, 0f, wing);
            if (m_WingR != null)
                m_WingR.localRotation = Quaternion.Euler(0f, 0f, -wing);
        }
    }
}
