using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The house seen from outside as the cyclone takes it. It shudders on the ground, is torn up and
    /// tumbles around inside the funnel, then is flung away into the distance until it is a speck that
    /// twinkles once and is gone (a cartoon "I'll be back" exit). Graybox version driven by code;
    /// a Timeline can replace it once the art and camera work are final.
    /// </summary>
    public class TornadoCutscene : MonoBehaviour
    {
        [SerializeField] Transform m_House;
        [SerializeField] GameObject m_Camera;
        [SerializeField] ParticleSystem m_Funnel;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] WindController m_Wind;
        [SerializeField] GameObject[] m_HideDuring;
        [SerializeField] float m_Duration = 11f;

        [Header("Torn up")]
        [SerializeField] float m_LiftHeight = 22f;
        [Tooltip("How far the house swings around the funnel's axis while it rises.")]
        [SerializeField] float m_SwirlRadius = 6f;
        [Tooltip("Largest pitch and roll of the tumble, in degrees.")]
        [SerializeField] float m_TumbleDegrees = 45f;

        [Header("Flung away")]
        [Tooltip("Where the house ends up, relative to where it stood. Far enough to shrink to a speck.")]
        [SerializeField] Vector3 m_FlingOffset = new(150f, 130f, 300f);
        [SerializeField] float m_FlingRolls = 1.25f;
        [SerializeField] float m_EndFieldOfView = 34f;

        [Tooltip("Fog density scale while the camera is outside, so the house stays readable inside the storm.")]
        [SerializeField] float m_FogMultiplier = 0.25f;
        [Tooltip("Fog density scale at the end, thin enough that the far-away house is still visible.")]
        [SerializeField] float m_FarFogMultiplier = 0.05f;
        [SerializeField] float m_TwinkleSeconds = 0.8f;

        public IEnumerator Play(Hud hud)
        {
            foreach (var go in m_HideDuring)
                go.SetActive(false);

            m_Funnel.gameObject.SetActive(true);
            m_Funnel.Play();
            m_Camera.SetActive(true);
            if (m_Wind != null)
                m_Wind.FogMultiplier = m_FogMultiplier;
            var vcam = m_Camera.GetComponent<CinemachineCamera>();
            float startFov = vcam.Lens.FieldOfView;

            // One frame for the brain to cut to the new camera before revealing it.
            yield return null;
            StartCoroutine(hud.FadeTo(0f, 0.8f));

            var houseStart = m_House.position;
            var houseRotation = m_House.rotation;
            var cameraStart = m_Camera.transform.position;
            var funnelStart = m_Funnel.transform.position;
            float spin = 0f;
            bool twinkled = false, fadingOut = false;

            for (float t = 0f; t < m_Duration; t += Time.deltaTime)
            {
                float k = t / m_Duration;

                // Torn up: rises inside the funnel, swinging around its axis faster and faster.
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.4f, k));
                float swirlAmount = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.1f, 0.55f, k));
                float swirlAngle = t * Mathf.Lerp(1.2f, 4.5f, k);
                var swirl = new Vector3(Mathf.Cos(swirlAngle), 0f, Mathf.Sin(swirlAngle)) * (swirlAmount * m_SwirlRadius);

                // Flung away along a curve, slow to start and then fast, shrinking into the distance.
                float fling = EaseInOutCubic(Mathf.InverseLerp(0.38f, 0.96f, k));
                var top = Vector3.up * m_LiftHeight;
                var bend = top + new Vector3(m_FlingOffset.x * 0.05f, m_FlingOffset.y * 0.45f, m_FlingOffset.z * 0.12f);
                var path = Bezier(top, bend, m_FlingOffset, fling) - top;

                // Tumbling: yaw spins up, pitch and roll wander wildly, and it rolls over as it is thrown.
                spin += Time.deltaTime * Mathf.Lerp(30f, 260f, Mathf.SmoothStep(0f, 1f, k * 1.6f));
                float tumble = m_TumbleDegrees * Mathf.SmoothStep(0.05f, 1f, Mathf.InverseLerp(0.08f, 0.5f, k));
                float pitch = tumble * (Mathf.PerlinNoise(t * 0.9f, 0.3f) * 2f - 1f);
                float roll = tumble * (Mathf.PerlinNoise(4.1f, t * 0.8f) * 2f - 1f) + Mathf.Pow(fling, 1.5f) * m_FlingRolls * 360f;
                float shudder = k < 0.12f ? Mathf.Sin(t * 31f) * 1.5f : 0f;
                var bob = Vector3.up * (Mathf.Sin(t * 2.7f) * 0.8f * tumble / Mathf.Max(1f, m_TumbleDegrees));

                m_House.SetPositionAndRotation(
                    houseStart + top * lift + swirl * (1f - fling * 0.6f) + path + bob,
                    houseRotation * Quaternion.Euler(pitch + shudder, spin, roll));

                // The dust column swirls with it until it is thrown clear; then the dust thins out, so the
                // flight into the distance is never hidden behind it.
                if (fling <= 0f)
                {
                    var housePlanar = m_House.position - houseStart;
                    m_Funnel.transform.position = funnelStart + new Vector3(housePlanar.x, 0f, housePlanar.z);
                }
                else if (fling > 0.15f && m_Funnel.isEmitting)
                {
                    m_Funnel.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                // The camera stays on the ground, rising a little and closing in on the lens as the house shrinks.
                m_Camera.transform.position = cameraStart + Vector3.up * (lift * 3f);
                var lens = vcam.Lens;
                lens.FieldOfView = Mathf.Lerp(startFov, m_EndFieldOfView, fling);
                vcam.Lens = lens;
                if (m_Wind != null)
                    m_Wind.FogMultiplier = Mathf.Lerp(m_FogMultiplier, m_FarFogMultiplier, fling);

                if (k < 0.12f)
                    m_CameraFx.Shake(0.08f, 0.2f);
                else if (k < 0.35f)
                    m_CameraFx.Shake(0.04f, 0.2f);

                if (!twinkled && t > m_Duration - 2f)
                {
                    twinkled = true;
                    StartCoroutine(Twinkle(hud));
                }
                if (!fadingOut && t > m_Duration - 1f)
                {
                    fadingOut = true;
                    StartCoroutine(hud.FadeTo(1f, 1f));
                }

                yield return null;
            }

            var endLens = vcam.Lens;
            endLens.FieldOfView = startFov;
            vcam.Lens = endLens;
            m_Camera.SetActive(false);
            m_Funnel.Stop();
            if (m_Wind != null)
                m_Wind.FogMultiplier = 1f;
        }

        /// <summary>A small star flashes where the house vanished, with a chime: a tiny gleam of color in the gray.</summary>
        IEnumerator Twinkle(Hud hud)
        {
            var canvas = hud.GetComponentInParent<Canvas>();
            var camera = Camera.main;
            if (canvas == null || camera == null)
                yield break;

            // The star takes the house's place: the speck vanishes the moment it flashes.
            var screenAtFlash = camera.WorldToScreenPoint(m_House.position);
            foreach (var r in m_House.GetComponentsInChildren<Renderer>())
                r.enabled = false;

            var go = new GameObject("Twinkle", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.sizeDelta = new Vector2(180f, 180f);
            var image = go.GetComponent<Image>();
            image.sprite = CreateStarSprite();
            image.color = new Color(1f, 0.9f, 0.62f);
            image.raycastTarget = false;

            var audio = gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = 0f;
            audio.PlayOneShot(ProceduralSfx.CreateChime(), 0.6f * GameSettings.Sfx);

            var canvasRect = (RectTransform)canvas.transform;
            for (float t = 0f; t < m_TwinkleSeconds; t += Time.deltaTime)
            {
                float k = t / m_TwinkleSeconds;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenAtFlash, null, out var local);
                rect.anchoredPosition = local;
                float pop = Mathf.Sin(Mathf.PI * k);
                rect.localScale = Vector3.one * (pop * pop * 1.2f);
                rect.localRotation = Quaternion.Euler(0f, 0f, k * 45f);
                yield return null;
            }

            Destroy(go);
            Destroy(audio, 1.5f);
        }

        /// <summary>A soft four-pointed star drawn in code, so the graybox needs no texture asset.</summary>
        static Sprite CreateStarSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float core = Mathf.Exp(-(u * u + v * v) * 22f);
                    float rays = Mathf.Exp(-Mathf.Abs(v) * 45f) * Mathf.Pow(1f - Mathf.Abs(u), 2f)
                               + Mathf.Exp(-Mathf.Abs(u) * 45f) * Mathf.Pow(1f - Mathf.Abs(v), 2f);
                    byte a = (byte)(Mathf.Clamp01(core + rays * 0.9f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        static float EaseInOutCubic(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
    }
}
