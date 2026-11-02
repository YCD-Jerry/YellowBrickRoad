using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A small creature's run, for a figure with no rig that the director slides along the ground (the wildcat, the
    /// mice): its body hops and rocks at a step rate that goes with how fast it is moved, and is still when it stands.
    /// </summary>
    public class Scurry : MonoBehaviour
    {
        [SerializeField] float m_Hop = 0.02f;
        [SerializeField] float m_StepsPerMetre = 10f;
        [SerializeField] float m_Rock = 8f;

        Transform m_Body;
        Vector3 m_Rest;
        Quaternion m_RestTurn;
        Vector3 m_Last;
        float m_Phase;
        float m_Going;

        public void Configure(float hop, float stepsPerMetre, float rock)
        {
            m_Hop = hop;
            m_StepsPerMetre = stepsPerMetre;
            m_Rock = rock;
        }

        void OnEnable()
        {
            m_Last = transform.position;
            if (m_Body == null && transform.childCount > 0)
            {
                m_Body = transform.GetChild(0);
                m_Rest = m_Body.localPosition;
                m_RestTurn = m_Body.localRotation;
            }
        }

        void LateUpdate()
        {
            if (m_Body == null || Time.deltaTime <= 0f)
                return;
            float moved = Vector3.Distance(transform.position, m_Last);
            m_Last = transform.position;
            float speed = moved / Time.deltaTime;
            m_Going = Mathf.MoveTowards(m_Going, speed > 0.05f ? 1f : 0f, Time.deltaTime * 6f);
            m_Phase += moved * m_StepsPerMetre * Mathf.PI * 2f;
            m_Body.localPosition = m_Rest + Vector3.up * (Mathf.Abs(Mathf.Sin(m_Phase)) * m_Hop * m_Going);
            m_Body.localRotation = m_RestTurn * Quaternion.Euler(Mathf.Sin(m_Phase * 2f) * m_Rock * m_Going, 0f, 0f);
        }
    }
}
