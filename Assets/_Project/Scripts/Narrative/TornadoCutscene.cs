using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The prologue's great shot: the house seen from outside as the cyclone takes it. It shudders on the ground, is torn up and tumbles
    /// round inside the funnel, then is flung away into the distance until it is a speck that twinkles once and is gone (the user, N-71:
    /// the flight it had before 973611c). One unbroken shot from one place, looking one way (N-27, "朝向也定死"; the only exception to never
    /// taking the camera away, this shot alone): the camera is set up by the builder and nothing moves it, no look, no shake, so the climb
    /// and the flight are lower than they were, to stay in its frame. The narration page after it (ART-053) follows.
    /// The house is a pure function of its time (<see cref="Pose"/>), so it can be sampled in edit mode; the star is the HUD's.
    /// A second version to compare (the user, N-86): <see cref="Earliest"/> plays the very first one that had the star (271800a2, 2e44a7f): its own camera on the
    /// ground that turns to follow the house, closes in and shakes; a higher climb and flight; none of the boards, the lamp or the light on the roof added since.
    /// </summary>
    public class TornadoCutscene : MonoBehaviour
    {
        [SerializeField] Transform m_House;
        [SerializeField] GameObject m_Camera;
        [Tooltip("The earliest version's camera: on the ground, turning to keep the house in frame.")]
        [SerializeField] GameObject m_EarliestCamera;
        [SerializeField] ParticleSystem m_Funnel;
        [Tooltip("The cyclone seen (Twister): stood round the house for the shot.")]
        [SerializeField] Twister m_Twister;
        [Tooltip("How much wider than out on the prairie it is here; it narrows onto the house's roof (Pinch), so this is its width higher up.")]
        [SerializeField] float m_TwisterGirth = 2.2f;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] WindController m_Wind;
        [SerializeField] GameObject[] m_HideDuring;
        [SerializeField] float m_Duration = 11f;

        [Header("The cyclone")]
        [SerializeField] Light m_Sun;
        [Tooltip("The dim glow up from the dust, which keeps the earth under the house from going black.")]
        [SerializeField] Light m_Bounce;
        [Tooltip("Boards, shingles and clods going round; children of this.")]
        [SerializeField] Transform m_Debris;

        [Header("The house")]
        [Tooltip("The raw ground it leaves.")]
        [SerializeField] MeshFilter m_Scar;
        [Tooltip("The lamp in its windows.")]
        [SerializeField] Renderer[] m_Lamps;

        [Tooltip("Fog density scale while the camera is outside, so the house stays readable inside the storm.")]
        [SerializeField] float m_FogMultiplier = 0.25f;
        [Tooltip("Fog density scale at the end, thin enough that the far-away house is still visible.")]
        [SerializeField] float m_FarFogMultiplier = 0.05f;
        [SerializeField] float m_TwinkleSeconds = 0.8f;

        const float k_TearAt = 0.1f, k_LiftedAt = 0.4f;     // of the shot: it comes off the ground, it has climbed
        const float k_SwirlEndsAt = 0.55f;
        const float k_FlingAt = 0.38f, k_FlungAt = 0.96f;
        const float k_LiftHeight = 10f;             // how high it climbs before it goes (m): the fixed frame's top is about 20 m up at the house
        const float k_SwirlRadius = 4f;             // how far it swings about the funnel's axis as it climbs
        const float k_TumbleDegrees = 45f;          // largest pitch and roll of the tumble
        const float k_FlingRolls = 1.25f;
        static readonly Vector3 k_FlingOffset = new(150f, 32f, 300f);   // where it ends, from where it stood: far enough for a speck, under the clouds' floor all the way

        // The earliest version's numbers, as they were.
        const float k_EarliestLift = 22f, k_EarliestSwirl = 6f, k_EarliestEndFov = 34f, k_EarliestCameraRises = 3f;
        static readonly Vector3 k_EarliestFling = new(150f, 130f, 300f);

        const string k_EarliestKey = "ybr.ch0.earliestFlight";

        /// <summary>Which version plays (N-86): the earliest unless switched off, by the menu YBR/Dev. Read as the shot starts.</summary>
        public static bool Earliest
        {
            get => PlayerPrefs.GetInt(k_EarliestKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(k_EarliestKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock m_LampBlock, m_FunnelBlock;
        Renderer m_FunnelRenderer;
        Vector3 m_HouseStart, m_CameraStart, m_FunnelStart, m_TwisterStart;
        float m_TwisterClock;
        Quaternion m_HouseRotation, m_SunRotation;
        bool m_Early;
        float m_StartFov;

        GameObject ShotCamera => m_Early && m_EarliestCamera != null ? m_EarliestCamera : m_Camera;

        public float Duration => m_Duration;

        /// <summary>Its field of view, set by the builder, for sampling.</summary>
        public float FieldOfView => ShotCamera.GetComponent<CinemachineCamera>().Lens.FieldOfView;

        /// <summary>The camera of the version playing, for sampling.</summary>
        public Transform CameraTransform => ShotCamera.transform;

        public IEnumerator Play(Hud hud)
        {
            foreach (var go in m_HideDuring)
                go.SetActive(false);
            Prepare();
            m_Funnel.Play();
            ShotCamera.SetActive(true);
            Pose(0f);

            // One frame for the brain to cut to the new camera before revealing it.
            yield return null;
            StartCoroutine(hud.FadeTo(0f, 0.8f));

            bool torn = false, twinkled = false, fadingOut = false;
            // The lurch's shake, what is left of it, ends here: nothing moves this camera.
            if (!m_Early)
                m_CameraFx.Shake(0f, 0.0001f);
            for (float t = 0f; t < m_Duration; t += Time.deltaTime)
            {
                Pose(t);

                if (m_Early && t < m_Duration * k_EarliestShakesUntil)
                    m_CameraFx.Shake(t < m_Duration * k_EarliestHardShakeUntil ? 0.08f : 0.04f, 0.2f);
                if (!torn && t >= m_Duration * k_TearAt)
                {
                    torn = true;
                    AudioDirector.PlayFlat("SFX-16");
                }
                if (!twinkled && t > m_Duration - k_TwinkleBefore)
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

            ShotCamera.SetActive(false);
            Finish();
        }

        /// <summary>Everything the shot needs, from the scene as it stands: its meshes made, its cast switched on.</summary>
        public void Prepare()
        {
            m_Early = Earliest;
            m_HouseStart = m_House.position;
            m_HouseRotation = m_House.rotation;
            m_CameraStart = ShotCamera.transform.position;
            m_StartFov = FieldOfView;
            m_FunnelStart = m_Funnel.transform.position;
            if (m_Sun != null)
                m_SunRotation = m_Sun.transform.rotation;
            m_LampBlock = new MaterialPropertyBlock();
            m_FunnelBlock = new MaterialPropertyBlock();
            m_FunnelRenderer = m_Funnel.GetComponent<Renderer>();

            m_Bounce.gameObject.SetActive(!m_Early);
            m_Scar.sharedMesh = ScarMesh();
            m_Scar.gameObject.SetActive(false);
            m_Debris.gameObject.SetActive(!m_Early);
            m_Funnel.gameObject.SetActive(true);
            if (m_Twister != null)
            {
                m_Twister.gameObject.SetActive(true);
                m_Twister.transform.position = new Vector3(m_HouseStart.x, m_Twister.transform.position.y, m_HouseStart.z);
                m_TwisterStart = m_Twister.transform.position;
                m_TwisterClock = m_Twister.Clock;
                m_Twister.Driven = true;
                m_Twister.Girth = m_TwisterGirth;
                m_Twister.Reach = 1f;
                // Over the house, not round it (v8-v10 stood a wall round it and the house was always behind a veil): it comes down onto the roof.
                m_Twister.Pinch = true;
            }
            foreach (var lamp in m_Lamps)
                lamp.gameObject.SetActive(!m_Early);
            if (m_Wind != null)
                m_Wind.FogMultiplier = m_FogMultiplier;
        }

        /// <summary>The whole shot at time <paramref name="t"/>. It never touches the fixed camera; the earliest version's rises and closes in.</summary>
        public void Pose(float t)
        {
            float k = t / m_Duration, tear = m_Duration * k_TearAt;

            // Torn up: it climbs in the funnel, swinging about its axis faster and faster.
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_TearAt, k_LiftedAt, k));
            float swirlAmount = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(k_TearAt, k_SwirlEndsAt, k));
            float swirlAngle = t * Mathf.Lerp(1.2f, 4.5f, k);
            var swirl = new Vector3(Mathf.Cos(swirlAngle), 0f, Mathf.Sin(swirlAngle)) * (swirlAmount * (m_Early ? k_EarliestSwirl : k_SwirlRadius));

            // Flung away along a curve, shrinking into the distance.
            float fling = EaseInOutCubic(Mathf.InverseLerp(k_FlingAt, k_FlungAt, k));
            var top = Vector3.up * (m_Early ? k_EarliestLift : k_LiftHeight);
            var path = (m_Early ? EarliestFlightAt(fling) : FlightAt(fling)) - top;

            // Tumbling: the yaw spins up, pitch and roll wander, and it rolls over as it is thrown.
            if (m_Early)
                PoseEarliestCamera(lift, fling);
            float tumble = k_TumbleDegrees * Mathf.SmoothStep(0.05f, 1f, Mathf.InverseLerp(0.08f, 0.5f, k));
            float pitch = tumble * (Mathf.PerlinNoise(t * 0.9f, 0.3f) * 2f - 1f);
            float roll = tumble * (Mathf.PerlinNoise(4.1f, t * 0.8f) * 2f - 1f) + Mathf.Pow(fling, 1.5f) * k_FlingRolls * 360f;
            float shudder = k < 0.12f ? Mathf.Sin(t * 31f) * 1.5f : 0f;
            var bob = Vector3.up * (Mathf.Sin(t * 2.7f) * 0.8f * tumble / k_TumbleDegrees);
            m_House.SetPositionAndRotation(
                m_HouseStart + top * lift + swirl * (1f - fling * 0.6f) + path + bob,
                m_HouseRotation * Quaternion.Euler(pitch + shudder, SpinAt(t), roll));
            if (m_Scar.gameObject.activeSelf != t >= tear)
                m_Scar.gameObject.SetActive(t >= tear);
            // The star takes its place.
            if (m_House.gameObject.activeSelf != t <= m_Duration - k_TwinkleBefore)
                m_House.gameObject.SetActive(t <= m_Duration - k_TwinkleBefore);

            // The dust swirls with it until it is thrown clear; then it thins out, so the flight is never hidden behind it.
            if (fling <= 0f)
                m_Funnel.transform.position = m_FunnelStart + Vector3.ProjectOnPlane(m_House.position - m_HouseStart, Vector3.up);
            else if (m_Funnel.isEmitting && (!m_Early || fling > 0.15f))
                m_Funnel.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            float clearing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.12f, fling));
            m_FunnelBlock.SetColor(k_BaseColor, new Color(1f, 1f, 1f, 1f - clearing));
            m_FunnelRenderer.SetPropertyBlock(m_FunnelBlock);
            if (m_Twister != null)
            {
                // Round the house as it climbs; thrown clear, it thins away the same as the dust, a little slower.
                if (fling <= 0f)
                    m_Twister.transform.position = m_TwisterStart + Vector3.ProjectOnPlane(m_House.position - m_HouseStart, Vector3.up) * 0.5f;
                m_Twister.Clock = m_TwisterClock + t;
                m_Twister.Opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.2f, fling));
                m_Twister.Pose();
            }

            var inward = Vector3.ProjectOnPlane(-m_CameraStart, Vector3.up).normalized;

            // The light comes down on the roof through the cloud.
            if (m_Sun != null && !m_Early)
            {
                float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 9f, t));
                // From high over the camera's shoulder: a little dishonest, and it shows the walls and the roof.
                var key = (Vector3.up * 0.75f - inward * 0.65f).normalized;
                m_Sun.transform.rotation = Quaternion.Slerp(m_SunRotation, Quaternion.LookRotation(-key), light);
                m_Sun.intensity = Mathf.Lerp(1.3f, 2.3f, light);
            }

            if (!m_Early)
            {
                m_Bounce.intensity = Mathf.Lerp(0f, 0.65f, Mathf.InverseLerp(tear, tear + 2f, t));
                PoseDebris(t, k_LiftHeight * lift);

                float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tear + 1f, tear + 5f, t));
                m_LampBlock.SetColor(k_BaseColor, new Color(2.6f, 1.75f, 0.85f) * lit);
                foreach (var lamp in m_Lamps)
                    lamp.SetPropertyBlock(m_LampBlock);
            }

            if (m_Wind != null)
                m_Wind.FogMultiplier = Mathf.Lerp(m_FogMultiplier, m_FarFogMultiplier, Mathf.SmoothStep(0f, 1f, fling * 5f));
        }

        /// <summary>The house's yaw at time <paramref name="t"/>: the turn it builds up, 30 degrees a second rising to 260 by 0.625 of the shot.</summary>
        float SpinAt(float t)
        {
            float span = m_Duration / 1.6f, x = Mathf.Min(1f, t / span);
            return 30f * t + 230f * (span * (x * x * x - x * x * x * x / 2f) + Mathf.Max(0f, t - span));
        }

        /// <summary>The flight, without the swirl, from where the house stood; 0 to 1 slow to start, then fast, slowing into the distance.</summary>
        public static Vector3 FlightAt(float fling)
        {
            var top = Vector3.up * k_LiftHeight;
            var bend = top + new Vector3(k_FlingOffset.x * 0.05f, k_FlingOffset.y * 0.5f, k_FlingOffset.z * 0.12f);
            float u = 1f - fling;
            return u * u * top + 2f * u * fling * bend + fling * fling * k_FlingOffset;
        }

        /// <summary>The earliest version's flight, from where the house stood.</summary>
        static Vector3 EarliestFlightAt(float fling)
        {
            var top = Vector3.up * k_EarliestLift;
            var bend = top + new Vector3(k_EarliestFling.x * 0.05f, k_EarliestFling.y * 0.45f, k_EarliestFling.z * 0.12f);
            float u = 1f - fling;
            return u * u * top + 2f * u * fling * bend + fling * fling * k_EarliestFling;
        }

        const float k_EarliestShakesUntil = 0.35f, k_EarliestHardShakeUntil = 0.12f;

        /// <summary>It rises a little and closes in as the house shrinks; its composer keeps turning it to the house.</summary>
        void PoseEarliestCamera(float lift, float fling)
        {
            ShotCamera.transform.position = m_CameraStart + Vector3.up * (lift * k_EarliestCameraRises);
            SetFov(Mathf.Lerp(m_StartFov, k_EarliestEndFov, fling));
        }

        void SetFov(float fieldOfView)
        {
            var vcam = ShotCamera.GetComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = fieldOfView;
            vcam.Lens = lens;
        }

        static float EaseInOutCubic(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;

        const float k_TwinkleBefore = 2f;       // seconds before the shot ends

        /// <summary>A small star flashes where the house vanished, with a chime.</summary>
        IEnumerator Twinkle(Hud hud)
        {
            var canvas = hud.GetComponentInParent<Canvas>();
            var camera = Camera.main;
            if (canvas == null || camera == null)
                yield break;

            var screenAtFlash = camera.WorldToScreenPoint(m_House.position);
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

        /// <summary>A soft four-pointed star drawn in code.</summary>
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

        /// <summary>
        /// Each piece keeps its own orbit about the axis, the near ones faster, and goes up off the ground at its own
        /// moment, up out of the ground, to its own height about the house.
        /// </summary>
        void PoseDebris(float t, float houseHeight)
        {
            int count = m_Debris.childCount;
            for (int i = 0; i < count; i++)
            {
                float a = Seed(i, 1f), b = Seed(i, 2f), c = Seed(i, 3f), d = Seed(i, 4f);
                float radius = Mathf.Lerp(9f, 22f, Mathf.Pow(a, 0.7f));
                float angle = b * Mathf.PI * 2f + t * 1.5f * Mathf.Sqrt(10f / radius);
                float lift = 0.4f + c * 6.5f;
                float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lift, lift + 6f, t));
                float wanted = Mathf.Max(0.6f, houseHeight + Mathf.Lerp(-26f, 30f, d));
                var piece = m_Debris.GetChild(i);
                piece.position = new Vector3(Mathf.Cos(angle) * radius, Mathf.Lerp(-2.5f, wanted + 3f * Mathf.Sin(t + i), up), Mathf.Sin(angle) * radius);
                piece.rotation = Quaternion.Euler((a * 360f) + t * (40f + 160f * b), (b * 360f) + t * (30f + 120f * c), (c * 360f) + t * (50f + 90f * d));
                piece.gameObject.SetActive(t >= lift);
            }
        }

        static float Seed(int i, float k)
        {
            float x = Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>Puts back what the shot borrowed. The house and the yard stay behind: Kansas is about to be switched off.</summary>
        public void Finish()
        {
            if (m_Early)
                SetFov(m_StartFov);
            m_Bounce.gameObject.SetActive(false);
            m_Debris.gameObject.SetActive(false);
            m_Funnel.Stop();
            if (m_Twister != null)
                m_Twister.Hide();
            if (m_Sun != null)
                m_Sun.transform.rotation = m_SunRotation;
            if (m_Wind != null)
                m_Wind.FogMultiplier = 1f;
        }

        /// <summary>
        /// The raw ground the house leaves, rough-edged, wider than the walls, flat. It also closes the cellar's hole in the
        /// ground, whose pit and ladder go before the shot. Its UVs tile the prairie earth.
        /// </summary>
        static Mesh ScarMesh()
        {
            const int sides = 96, rings = 16;
            const float wideX = 4.9f, wideZ = 4.4f, belly = 1.5f;
            float Rough(float angle, float k) => 1f + 0.1f * Mathf.Sin(angle * 5f + k * 7f) + 0.06f * Mathf.Sin(angle * 11f - k * 13f) + 0.025f * Mathf.Sin(angle * 23f + k * 19f);
            var vertices = new Vector3[2 * (sides + 1) * (rings + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[2 * sides * rings * 6];
            int v = 0, n = 0;
            for (int side = 0; side < 2; side++)
            {
                for (int r = 0; r <= rings; r++)
                {
                    float k = (float)r / rings;
                    for (int s = 0; s <= sides; s++)
                    {
                        float angle = Mathf.PI * 2f * s / sides, rough = Rough(s == sides ? 0f : angle, k);
                        float x = Mathf.Cos(angle) * wideX * k * rough, z = Mathf.Sin(angle) * wideZ * k * rough;
                        float y = side == 0 ? -0.03f : -0.03f - belly * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)) * rough;
                        vertices[v] = new Vector3(x, y, z);
                        uv[v++] = new Vector2(x + y * 0.7f, z - y * 0.7f) / 120f;
                    }
                }
            }
            for (int side = 0; side < 2; side++)
            {
                int start = side * (sides + 1) * (rings + 1);
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = start + r * (sides + 1) + s, b = a + sides + 1;
                        if (side == 0)
                        {
                            triangles[n++] = a; triangles[n++] = b; triangles[n++] = a + 1;
                            triangles[n++] = a + 1; triangles[n++] = b; triangles[n++] = b + 1;
                        }
                        else
                        {
                            triangles[n++] = a; triangles[n++] = a + 1; triangles[n++] = b;
                            triangles[n++] = a + 1; triangles[n++] = b + 1; triangles[n++] = b;
                        }
                    }
                }
            }
            var mesh = new Mesh { name = "HouseScar", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
