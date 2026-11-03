using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A bird on a perch, its root at its feet (N-4: the feet stay where they stand): it dips to peck and turns a little
    /// now and then, about its feet. Step advances by a fixed amount of time, so edit-mode samples run the same numbers.
    /// </summary>
    public class StalkBird : MonoBehaviour
    {
        const float k_Dip = 26f;            // degrees, pecking
        const float k_DipSeconds = 0.32f;   // one peck, down and up
        const float k_TurnSpeed = 90f;      // degrees per second

        Quaternion m_Rest;
        System.Random m_Random;
        float m_Time, m_NextMove, m_DipAt = -10f, m_Yaw, m_WantYaw;
        int m_Pecks;
        bool m_Ready;

        void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            if (!m_Ready)
            {
                m_Ready = true;
                m_Rest = transform.localRotation;
                m_Random = new System.Random(Mathf.RoundToInt(transform.position.x * 100f));
                m_NextMove = Range(0.3f, 2f);
            }
            m_Time += dt;
            if (m_Time >= m_NextMove)
            {
                if (m_Pecks > 0)
                {
                    m_Pecks--;
                    m_DipAt = m_Time;
                    m_NextMove = m_Time + k_DipSeconds + Range(0.05f, 0.2f);
                }
                else if (Range(0f, 1f) < 0.4f)
                {
                    m_WantYaw = Range(-35f, 35f);
                    m_NextMove = m_Time + Range(1f, 2.5f);
                }
                else
                {
                    m_Pecks = m_Random.Next(1, 4);
                    m_NextMove = m_Time + Range(0.2f, 0.6f);
                }
            }
            m_Yaw = Mathf.MoveTowards(m_Yaw, m_WantYaw, k_TurnSpeed * dt);
            float dip = Mathf.Clamp01((m_Time - m_DipAt) / k_DipSeconds);
            transform.localRotation = m_Rest * Quaternion.Euler(k_Dip * Mathf.Sin(dip * Mathf.PI), m_Yaw, 0f);
        }

        float Range(float a, float b) => a + (float)m_Random.NextDouble() * (b - a);
    }
}
