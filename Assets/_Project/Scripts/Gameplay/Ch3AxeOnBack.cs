using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Where the Tin Woodman carries his axe once he walks (the user, 2026-10-28, like the great swords on
    /// Genshin's claymore users): it hangs in the air a hand's breadth behind his back, head up past his right
    /// shoulder, and drifts gently up and down. On the carrying point, a child of his root; whatever is parented
    /// to it bobs with it. Chapter 3's file (Ch3Builder adds it).
    /// </summary>
    public class Ch3AxeOnBack : MonoBehaviour
    {
        [Tooltip("How far it drifts up and down (m).")]
        [SerializeField] float m_Bob = 0.025f;
        [Tooltip("One drift up and down every this many seconds.")]
        [SerializeField] float m_Period = 2.4f;
        [Tooltip("A little roll in time with the drift (degrees).")]
        [SerializeField] float m_Roll = 2.5f;

        Vector3 m_Home;
        Quaternion m_HomeRotation;

        void Awake()
        {
            m_Home = transform.localPosition;
            m_HomeRotation = transform.localRotation;
        }

        void LateUpdate()
        {
            float phase = Time.time * Mathf.PI * 2f / m_Period;
            transform.localPosition = m_Home + Vector3.up * (Mathf.Sin(phase) * m_Bob);
            transform.localRotation = Quaternion.AngleAxis(Mathf.Sin(phase - 0.8f) * m_Roll, Vector3.forward) * m_HomeRotation;
        }
    }
}
