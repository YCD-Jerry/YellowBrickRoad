using UnityEngine;

namespace YBR.Audio
{
    /// <summary>
    /// Steps for anything that walks: every stride of travel plays a step whose sound follows the ground
    /// underneath, wooden floorboards (SFX-02) or prairie dirt and grass (SFX-01).
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] string m_GroundSound = "SFX-01";
        [SerializeField] string m_WoodSound = "SFX-02";
        [SerializeField] float m_Stride = 0.62f;
        [SerializeField] float m_Volume = 0.5f;
        [SerializeField] float m_MinSpeed = 0.4f;

        Vector3 m_Last;
        float m_Travel;

        public void Configure(string ground, string wood, float stride, float volume)
        {
            m_GroundSound = ground;
            m_WoodSound = wood;
            m_Stride = stride;
            m_Volume = volume;
        }

        void OnEnable() => m_Last = transform.position;

        void Update()
        {
            var delta = transform.position - m_Last;
            m_Last = transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            // Teleports and script moves (cutscenes, the trap door) are not steps.
            if (distance > 1f || Time.deltaTime <= 0f || distance / Time.deltaTime < m_MinSpeed)
                return;
            m_Travel += distance;
            if (m_Travel < m_Stride)
                return;
            m_Travel = 0f;
            AudioDirector.PlayAt(OnWood() ? m_WoodSound : m_GroundSound, transform.position, m_Volume);
        }

        bool OnWood()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            var name = hit.collider.name;
            return name.StartsWith("Floor") || name.StartsWith("Doorstep") || name.StartsWith("Plug");
        }
    }
}
