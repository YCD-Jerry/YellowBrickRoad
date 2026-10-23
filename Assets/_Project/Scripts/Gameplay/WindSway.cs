using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Leans a grass tuft with the storm. Tufts on the north and south sides lean opposite ways,
    /// like the book's two winds meeting at the house.
    /// </summary>
    public class WindSway : MonoBehaviour
    {
        [SerializeField] Vector3 m_WindDirection = Vector3.forward;
        [SerializeField] float m_CalmDegrees = 3f;
        [SerializeField] float m_StormDegrees = 28f;

        Quaternion m_Rest;
        float m_Offset;

        public void Configure(Vector3 windDirection) => m_WindDirection = windDirection;

        void Awake()
        {
            m_Rest = transform.localRotation;
            m_Offset = Random.value * 10f;
        }

        void Update()
        {
            float intensity = WindController.GlobalIntensity;
            float gust = Mathf.Sin((Time.time + m_Offset + transform.position.x * 0.15f) * Mathf.Lerp(1.5f, 6f, intensity)) * 0.5f + 0.5f;
            float angle = Mathf.Lerp(m_CalmDegrees, m_StormDegrees, intensity) * (0.4f + 0.6f * gust);
            var axis = Vector3.Cross(Vector3.up, m_WindDirection.normalized);
            transform.localRotation = Quaternion.AngleAxis(angle, axis) * m_Rest;
        }
    }
}
