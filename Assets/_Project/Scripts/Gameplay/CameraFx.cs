using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Shake and slow sway layered on top of the Cinemachine result. Lives on the Main Camera
    /// and runs after the brain, so the brain overwrites the offset again next frame.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class CameraFx : MonoBehaviour
    {
        float m_ShakeAmplitude;
        float m_ShakeTimeLeft;
        float m_ShakeDuration;

        /// <summary>Degrees of slow roll, for the house rocking in the air.</summary>
        public float SwayDegrees { get; set; }
        public float SwayPeriod { get; set; } = 5f;

        void Awake()
        {
            // FXAA on the main camera, here as well as in the builder so scenes built before it get it too: the far
            // trees' leaf edges shimmered while walking with no anti-aliasing at all (measured -45%; TAA blurred).
            if (TryGetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(out var data))
                data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
        }

        public void Shake(float amplitude, float duration)
        {
            m_ShakeAmplitude = Mathf.Max(m_ShakeAmplitude * (m_ShakeTimeLeft / Mathf.Max(m_ShakeDuration, 0.0001f)), amplitude);
            m_ShakeDuration = duration;
            m_ShakeTimeLeft = duration;
        }

        void LateUpdate()
        {
            var position = transform.position;
            var rotation = transform.rotation;

            if (m_ShakeTimeLeft > 0f)
            {
                m_ShakeTimeLeft -= Time.deltaTime;
                float strength = m_ShakeAmplitude * Mathf.Clamp01(m_ShakeTimeLeft / m_ShakeDuration);
                float t = Time.time * 25f;
                position += transform.right * ((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * strength)
                          + transform.up * ((Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * strength);
            }

            if (SwayDegrees > 0f)
            {
                float phase = Time.time * 2f * Mathf.PI / SwayPeriod;
                float roll = Mathf.Sin(phase) * SwayDegrees;
                float pitch = Mathf.Sin(phase * 0.7f + 1.3f) * SwayDegrees * 0.35f;
                rotation *= Quaternion.Euler(pitch, 0f, roll);
            }

            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
