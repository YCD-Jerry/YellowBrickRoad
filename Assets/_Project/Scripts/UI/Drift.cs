using UnityEngine;

namespace YBR.UI
{
    /// <summary>A painting that breathes: a very slow push-in and back, so a still picture never looks frozen.</summary>
    public class Drift : MonoBehaviour
    {
        [SerializeField] float m_Zoom = 0.05f;
        [SerializeField] float m_Seconds = 40f;

        void Update()
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / m_Seconds);
            transform.localScale = Vector3.one * (1f + m_Zoom * t);
        }
    }
}
