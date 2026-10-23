using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>Trigger volume that pulls the orbit camera closer while the player is inside (rooms).</summary>
    [RequireComponent(typeof(Collider))]
    public class CameraRadiusZone : MonoBehaviour
    {
        [SerializeField] CameraLookDriver m_Driver;
        [SerializeField] float m_Radius = 3f;

        void OnTriggerEnter(Collider other)
        {
            if (m_Driver != null && other.GetComponent<PlayerController>() != null)
                m_Driver.SetRadius(m_Radius);
        }

        void OnTriggerExit(Collider other)
        {
            if (m_Driver != null && other.GetComponent<PlayerController>() != null)
                m_Driver.ResetRadius();
        }
    }
}
