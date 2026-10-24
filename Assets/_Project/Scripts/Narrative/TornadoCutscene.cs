using System.Collections;
using UnityEngine;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The house seen from outside as the cyclone lifts it: "the house whirled around two or three
    /// times and rose slowly through the air." Graybox version driven by code; a Timeline can
    /// replace it once the art and camera work are final.
    /// </summary>
    public class TornadoCutscene : MonoBehaviour
    {
        [SerializeField] Transform m_House;
        [SerializeField] GameObject m_Camera;
        [SerializeField] ParticleSystem m_Funnel;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] WindController m_Wind;
        [SerializeField] GameObject[] m_HideDuring;
        [SerializeField] float m_Duration = 8f;
        [SerializeField] float m_RiseHeight = 18f;
        [SerializeField] float m_Turns = 2.5f;
        [SerializeField] float m_CameraRise = 7f;
        [Tooltip("Fog density scale while the camera is outside, so the house stays readable inside the storm.")]
        [SerializeField] float m_FogMultiplier = 0.25f;

        public IEnumerator Play(Hud hud)
        {
            foreach (var go in m_HideDuring)
                go.SetActive(false);

            m_Funnel.gameObject.SetActive(true);
            m_Funnel.Play();
            m_Camera.SetActive(true);
            if (m_Wind != null)
                m_Wind.FogMultiplier = m_FogMultiplier;

            // One frame for the brain to cut to the new camera before revealing it.
            yield return null;
            StartCoroutine(hud.FadeTo(0f, 0.8f));

            var houseStart = m_House.position;
            var houseRotation = m_House.rotation;
            var cameraStart = m_Camera.transform.position;
            bool fadingOut = false;

            for (float t = 0f; t < m_Duration; t += Time.deltaTime)
            {
                float k = t / m_Duration;

                // A beat of shaking on the ground, then a slow rise that keeps turning.
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.15f) / 0.85f));
                float spin = Mathf.Pow(k, 1.4f) * m_Turns * 360f;
                float wobble = Mathf.Sin(t * 3.1f) * 2.5f * (1f - lift * 0.5f);

                m_House.SetPositionAndRotation(
                    houseStart + Vector3.up * (lift * m_RiseHeight),
                    houseRotation * Quaternion.Euler(wobble, spin, Mathf.Cos(t * 2.3f) * 2f));
                m_Camera.transform.position = cameraStart + Vector3.up * (lift * m_CameraRise);

                if (k < 0.2f)
                    m_CameraFx.Shake(0.08f, 0.2f);

                if (!fadingOut && t > m_Duration - 1.4f)
                {
                    fadingOut = true;
                    StartCoroutine(hud.FadeTo(1f, 1.3f));
                }

                yield return null;
            }

            m_Camera.SetActive(false);
            m_Funnel.Stop();
            if (m_Wind != null)
                m_Wind.FogMultiplier = 1f;
        }
    }
}
