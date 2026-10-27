using System.Collections;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A door leaf on a hinge that swings open, and shut again, each time F is pressed on its Interactable
    /// (Chapter 3's cottage, the user, 2026-10-28: "门不能开、进不去"). Its collider moves with it, so it
    /// is solid shut and open. Ease in and out over a moment; a press while it swings is ignored.
    /// </summary>
    public class SwingDoor : MonoBehaviour
    {
        [SerializeField] Transform m_Hinge;
        [SerializeField] Interactable m_Handle;
        [Tooltip("How far it opens, degrees about the hinge's up (positive swings inward).")]
        [SerializeField] float m_OpenAngle = 100f;
        [SerializeField] float m_Seconds = 0.7f;

        Quaternion m_Shut;
        bool m_Open, m_Moving;

        public bool IsOpen => m_Open;

        public void Configure(Transform hinge, Interactable handle, float openAngle)
        {
            m_Hinge = hinge;
            m_Handle = handle;
            m_OpenAngle = openAngle;
        }

        void Awake()
        {
            if (m_Hinge != null)
                m_Shut = m_Hinge.localRotation;
        }

        void OnEnable()
        {
            if (m_Handle != null)
                m_Handle.Interacted += OnInteracted;
        }

        void OnDisable()
        {
            if (m_Handle != null)
                m_Handle.Interacted -= OnInteracted;
        }

        void OnInteracted(Interactable _)
        {
            if (!m_Moving && m_Hinge != null)
                StartCoroutine(Swing(!m_Open));
        }

        IEnumerator Swing(bool open)
        {
            m_Moving = true;
            var from = m_Hinge.localRotation;
            var to = open ? m_Shut * Quaternion.Euler(0f, m_OpenAngle, 0f) : m_Shut;
            for (float t = 0f; t < m_Seconds; t += Time.deltaTime)
            {
                m_Hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / m_Seconds));
                yield return null;
            }
            m_Hinge.localRotation = to;
            m_Open = open;
            m_Moving = false;
        }
    }
}
