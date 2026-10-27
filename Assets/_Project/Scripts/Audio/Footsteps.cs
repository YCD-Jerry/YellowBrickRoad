using UnityEngine;
using YBR.Gameplay;

namespace YBR.Audio
{
    /// <summary>
    /// Steps for anything that walks: every stride of travel plays a step whose sound follows the ground
    /// underneath, wooden floorboards (SFX-02), brick road (SFX-31, Chapter 1) or dirt and grass (SFX-01).
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] string m_GroundSound = "SFX-01";
        [SerializeField] string m_WoodSound = "SFX-02";
        [SerializeField] string m_BrickSound;            // empty: no brick roads in this scene
        [SerializeField] float m_Stride = 0.62f;
        [SerializeField] float m_Volume = 0.5f;
        [SerializeField] float m_MinSpeed = 0.4f;

        Vector3 m_Last;
        float m_Travel;
        RoadPath[] m_Roads;

        public void Configure(string ground, string wood, float stride, float volume, string brick = null)
        {
            m_GroundSound = ground;
            m_WoodSound = wood;
            m_BrickSound = brick;
            m_Stride = stride;
            m_Volume = volume;
        }

        void OnEnable()
        {
            m_Last = transform.position;
            m_Roads = string.IsNullOrEmpty(m_BrickSound) ? System.Array.Empty<RoadPath>() : FindObjectsByType<RoadPath>(FindObjectsSortMode.None);
        }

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
            AudioDirector.PlayAt(OnWood() ? m_WoodSound : OnBricks() ? m_BrickSound : m_GroundSound, transform.position, m_Volume);
        }

        // The roads have no colliders of their own (the ground mesh carries walking), so ask each road how far
        // across we are from its centre line.
        bool OnBricks()
        {
            foreach (var road in m_Roads)
            {
                if (road == null)
                    continue;
                road.Locate(transform.position, out float across);
                if (across <= road.HalfWidth)
                    return true;
            }
            return false;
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
