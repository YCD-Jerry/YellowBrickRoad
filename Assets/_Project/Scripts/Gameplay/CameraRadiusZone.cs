using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Trigger volume for rooms: while the player is inside, the orbit camera comes in close and keeps
    /// below the ceiling, so it stays in the room (the deoccluder keeps it off the walls), and outdoor sound is muffled.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CameraRadiusZone : MonoBehaviour
    {
        [SerializeField] CameraLookDriver m_Driver;
        [SerializeField] float m_Radius = 3f;
        [Tooltip("Highest camera pitch above the player while inside, in degrees.")]
        [SerializeField] float m_MaxPitch = 30f;

        void OnTriggerEnter(Collider other)
        {
            if (m_Driver != null && other.GetComponent<PlayerController>() != null)
            {
                m_Driver.SetRadius(m_Radius);
                m_Driver.SetMaxPitch(m_MaxPitch);
                Audio.AudioDirector.Instance?.SetIndoors(true);
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (m_Driver != null && other.GetComponent<PlayerController>() != null)
            {
                m_Driver.ResetRadius();
                m_Driver.ResetMaxPitch();
                Audio.AudioDirector.Instance?.SetIndoors(false);
            }
        }
    }
}
