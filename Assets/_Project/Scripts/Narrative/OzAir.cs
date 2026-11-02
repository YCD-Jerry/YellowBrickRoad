using UnityEngine;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Pollen and bright motes hanging in the sun round Dorothy, wherever she walks in Chapter 1's land (with SunShaft, the
    /// "land full of magic" of the user's 2026-11-02 note). Particles stay in the world as the box follows her.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class OzAir : MonoBehaviour
    {
        Transform m_Player;
        ParticleSystem m_Particles;

        void Update()
        {
            if (m_Player == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player == null)
                    return;
                m_Player = player.transform;
            }
            transform.position = m_Player.position + Vector3.up * 2f;
        }

        /// <summary>For an edit-mode sample: the air as it is after `seconds` round a point.</summary>
        public void SimulateAround(Vector3 point, float seconds)
        {
            m_Particles ??= GetComponent<ParticleSystem>();
            transform.position = point;
            m_Particles.Simulate(seconds, true, true, false);
        }
    }
}
