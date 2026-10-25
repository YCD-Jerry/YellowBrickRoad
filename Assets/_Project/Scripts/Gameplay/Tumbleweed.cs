using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A tumbleweed blown across the prairie: it rolls downwind, faster as the storm builds, with
    /// little hops, and starts again upwind once it has crossed the plain or reached the house
    /// (where the book's two winds meet). The model is a child, so its spin never tilts this root.
    /// </summary>
    public class Tumbleweed : MonoBehaviour
    {
        [SerializeField] Transform m_Model;
        [SerializeField] Vector3 m_Wind = Vector3.forward;
        [SerializeField] float m_Radius = 0.45f;
        [SerializeField] float m_CalmSpeed = 0.5f;
        [SerializeField] float m_StormSpeed = 7f;
        [SerializeField] float m_PlainRadius = 46f;      // past this it starts over upwind
        [SerializeField] float m_HouseClearance = 7f;

        float m_Phase;
        float m_SpeedScale;
        Vector3 m_Drift;

        public void Configure(Transform model, Vector3 wind, float radius)
        {
            m_Model = model;
            m_Wind = wind.normalized;
            m_Radius = radius;
        }

        void Awake() => Reset(fromStart: false);

        void Reset(bool fromStart)
        {
            m_Phase = Random.value * 10f;
            m_SpeedScale = Random.Range(0.75f, 1.25f);
            // A little sideways drift so they don't all run on rails.
            m_Drift = Vector3.Cross(Vector3.up, m_Wind) * Random.Range(-0.25f, 0.25f);
            if (!fromStart)
                return;
            var side = Vector3.Cross(Vector3.up, m_Wind);
            var position = -m_Wind * Random.Range(m_PlainRadius * 0.75f, m_PlainRadius) + side * Random.Range(-30f, 30f);
            transform.position = new Vector3(position.x, 0f, position.z);
        }

        void Update()
        {
            float wind = WindController.GlobalIntensity;
            float speed = Mathf.Lerp(m_CalmSpeed, m_StormSpeed, wind) * m_SpeedScale;
            // Gusts: it nearly stops, then bowls along.
            float gust = 0.35f + 0.65f * Mathf.PerlinNoise(Time.time * 0.6f, m_Phase);
            var step = (m_Wind + m_Drift).normalized * (speed * gust * Time.deltaTime);
            var position = transform.position + step;

            float hop = Mathf.Abs(Mathf.Sin((Time.time + m_Phase) * Mathf.Lerp(1.6f, 4.5f, wind))) * Mathf.Lerp(0.05f, 0.6f, wind) * gust;
            transform.position = new Vector3(position.x, 0f, position.z);
            if (m_Model != null)
            {
                m_Model.localPosition = Vector3.up * (m_Radius + hop);
                var axis = Vector3.Cross(Vector3.up, m_Wind);
                m_Model.Rotate(axis, step.magnitude / m_Radius * Mathf.Rad2Deg, Space.World);
            }

            var flat = new Vector3(position.x, 0f, position.z);
            bool pastPlain = Vector3.Dot(flat, m_Wind) > m_PlainRadius || flat.magnitude > m_PlainRadius + 8f;
            if (pastPlain || flat.magnitude < m_HouseClearance)
                Reset(fromStart: true);
        }
    }
}
