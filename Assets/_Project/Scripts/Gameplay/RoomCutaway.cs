using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.Gameplay
{
    /// <summary>
    /// Dollhouse view for small rooms: while the player is inside, the roof and any wall between the
    /// camera and the room stop drawing (their shadows stay), so the orbit camera never gets trapped
    /// behind a wall. Walls live on a layer the camera deoccluder ignores.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoomCutaway : MonoBehaviour
    {
        [SerializeField] Renderer[] m_Roof;
        [SerializeField] Renderer[] m_Walls;

        Transform m_Camera;
        Collider m_Player;
        bool m_Applied;

        // Deactivating the player (cutscenes) sends no trigger exit, so check that it is still there.
        public bool Inside => m_Player != null && m_Player.gameObject.activeInHierarchy;

        void Start()
        {
            if (Camera.main != null)
                m_Camera = Camera.main.transform;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() != null)
                m_Player = other;
        }

        void OnTriggerExit(Collider other)
        {
            if (other == m_Player)
                m_Player = null;
        }

        void OnDisable()
        {
            m_Player = null;
            Restore();
        }

        void LateUpdate()
        {
            if (!Inside || m_Camera == null)
            {
                Restore();
                return;
            }

            m_Applied = true;
            foreach (var roof in m_Roof)
                SetHidden(roof, true);

            var center = transform.position;
            foreach (var wall in m_Walls)
            {
                var wallCenter = wall.bounds.center;
                var outward = DominantAxis(wallCenter - center);
                SetHidden(wall, Vector3.Dot(m_Camera.position - wallCenter, outward) > 0f);
            }
        }

        void Restore()
        {
            if (!m_Applied)
                return;
            m_Applied = false;
            foreach (var roof in m_Roof)
                SetHidden(roof, false);
            foreach (var wall in m_Walls)
                SetHidden(wall, false);
        }

        static Vector3 DominantAxis(Vector3 v)
        {
            return Mathf.Abs(v.x) > Mathf.Abs(v.z)
                ? new Vector3(Mathf.Sign(v.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(v.z));
        }

        static void SetHidden(Renderer renderer, bool hidden)
        {
            if (renderer != null)
                renderer.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
