using UnityEngine;

namespace YBR.Audio
{
    /// <summary>Plays a sound when this rigidbody hits something hard enough, e.g. the thrown stick landing (SFX-05).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ImpactSound : MonoBehaviour
    {
        [SerializeField] string m_Sound = "SFX-05";
        [SerializeField] float m_MinSpeed = 1.2f;
        [SerializeField] float m_Volume = 0.8f;

        float m_LastTime = -1f;

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < m_MinSpeed || Time.time - m_LastTime < 0.15f)
                return;
            m_LastTime = Time.time;
            AudioDirector.PlayAt(m_Sound, collision.GetContact(0).point, m_Volume * Mathf.Clamp01(speed / 6f + 0.3f));
        }
    }
}
