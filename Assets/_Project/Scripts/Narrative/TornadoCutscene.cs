using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The prologue's great shot, from the book: "The house whirled around two or three times and rose slowly through
    /// the air", in the still eye of the cyclone, "as easily as you could carry a feather". One unbroken crane: it starts
    /// low in the yard as the two winds meet and the house shudders, the house tears up with its clod of earth and turns
    /// slowly upward, the camera rises after it and comes level, and the last thing seen is a small house with a lit
    /// window under the eye, cloud wound round it on every side (YBR/StormVortex). The narration page after it (ART-053) answers that picture.
    /// Every frame is a pure function of its time (<see cref="Pose"/>), so it can be sampled in edit mode. The player can
    /// still look about a little.
    /// </summary>
    public class TornadoCutscene : MonoBehaviour
    {
        [SerializeField] Transform m_House;
        [SerializeField] GameObject m_Camera;
        [SerializeField] ParticleSystem m_Funnel;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] WindController m_Wind;
        [SerializeField] GameObject[] m_HideDuring;
        [SerializeField] float m_Duration = 18f;

        [Header("The cyclone")]
        [Tooltip("The sky all round (YBR/StormVortex): its eye leans into the last frame.")]
        [SerializeField] Transform m_Vortex;
        [SerializeField] Light m_Sun;
        [Tooltip("The dim glow up from the dust, which keeps the earth under the house from going black.")]
        [SerializeField] Light m_Bounce;
        [Tooltip("Boards, shingles and clods going round; children of this.")]
        [SerializeField] Transform m_Debris;

        [Header("The house")]
        [Tooltip("The earth it tears up with, under its floor, and the raw ground it leaves.")]
        [SerializeField] MeshFilter m_Clod;
        [SerializeField] MeshFilter m_Scar;
        [Tooltip("Earth falling from under it.")]
        [SerializeField] ParticleSystem m_Dirt;
        [Tooltip("The lamp in its windows.")]
        [SerializeField] Renderer[] m_Lamps;

        [Tooltip("Fog density scale while the camera is outside, so the house stays readable inside the storm.")]
        [SerializeField] float m_FogMultiplier = 0.25f;
        [SerializeField] float m_HighFogMultiplier = 0.1f;

        const float k_Tear = 3.2f;                  // the two winds have met: it comes off the ground
        const float k_Top = 100f;                   // how high it gets (m)
        const float k_Turns = 2f;                   // "two or three times"; whole turns, so the door and lit window end facing the camera
        const float k_Tilt = 7f;                    // degrees: it rides easily, it does not tumble
        const float k_Orbit = 42f;                  // degrees the camera goes round against the cloud
        const float k_StartFov = 50f, k_EndFov = 66f;
        const float k_EyeLean = 60f;                // degrees the vortex's eye leans into frame, above the house
        const float k_LookX = 26f, k_LookY = 16f;   // how far the player can look off the shot, degrees

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock m_LampBlock;
        CinemachineCamera m_VCam;
        Vector3 m_HouseStart, m_CameraStart;
        Quaternion m_HouseRotation, m_SunRotation;
        float m_CameraRadius, m_CameraAzimuth;

        public float Duration => m_Duration;

        /// <summary>The field of view of the frame last posed, for sampling.</summary>
        public float FieldOfView { get; private set; }

        public IEnumerator Play(Hud hud)
        {
            foreach (var go in m_HideDuring)
                go.SetActive(false);
            Prepare();
            m_Funnel.Play();
            m_Camera.SetActive(true);
            Pose(0f, Vector2.zero);

            // One frame for the brain to cut to the new camera before revealing it.
            yield return null;
            StartCoroutine(hud.FadeTo(0f, 0.8f));

            var look = Vector2.zero;
            bool torn = false, fadingOut = false;
            for (float t = 0f; t < m_Duration; t += Time.deltaTime)
            {
                var delta = GamePause.IsPaused ? Vector2.zero : GameInput.Look.ReadValue<Vector2>();
                look += delta * 0.05f;
                look = new Vector2(Mathf.Clamp(look.x, -k_LookX, k_LookX), Mathf.Clamp(look.y, -k_LookY, k_LookY));
                // Let go, and the shot slowly takes the view back.
                if (delta.sqrMagnitude < 0.01f)
                    look = Vector2.Lerp(look, Vector2.zero, 1f - Mathf.Exp(-Time.deltaTime * 0.9f));
                Pose(t, look);

                if (!torn && t >= k_Tear)
                {
                    torn = true;
                    AudioDirector.PlayFlat("SFX-16");
                    m_CameraFx.Shake(0.22f, 0.9f);
                }
                else if (!torn)
                {
                    m_CameraFx.Shake(0.015f + 0.05f * t / k_Tear, 0.2f);
                }
                if (!fadingOut && t > m_Duration - 1.7f)
                {
                    fadingOut = true;
                    StartCoroutine(hud.FadeTo(1f, 1.6f));
                }
                yield return null;
            }

            m_Camera.SetActive(false);
            Finish();
        }

        /// <summary>Everything the shot needs, from the scene as it stands: its meshes made, its cast switched on.</summary>
        public void Prepare()
        {
            m_VCam = m_Camera.GetComponent<CinemachineCamera>();
            m_HouseStart = m_House.position;
            m_HouseRotation = m_House.rotation;
            m_CameraStart = m_Camera.transform.position;
            m_CameraRadius = new Vector2(m_CameraStart.x, m_CameraStart.z).magnitude;
            m_CameraAzimuth = Mathf.Atan2(m_CameraStart.z, m_CameraStart.x);
            if (m_Sun != null)
                m_SunRotation = m_Sun.transform.rotation;
            m_LampBlock = new MaterialPropertyBlock();

            m_Bounce.gameObject.SetActive(true);
            var clod = ClodMesh();
            m_Clod.sharedMesh = clod;
            m_Clod.gameObject.SetActive(true);
            m_Scar.sharedMesh = clod;
            m_Scar.gameObject.SetActive(false);
            m_Debris.gameObject.SetActive(true);
            m_Funnel.gameObject.SetActive(true);
            m_Dirt.gameObject.SetActive(true);
            foreach (var lamp in m_Lamps)
                lamp.gameObject.SetActive(true);
            if (m_Wind != null)
                m_Wind.FogMultiplier = m_FogMultiplier;
        }

        /// <summary>The whole shot at time <paramref name="t"/>; <paramref name="look"/> is the player's look off it, in degrees.</summary>
        public void Pose(float t, Vector2 look)
        {
            float risen = Mathf.Clamp01((t - k_Tear) / (m_Duration - k_Tear));
            float height = HeightAt(risen);

            // The house. Before it goes, it strains: small and fast, growing. Afterwards, slow and easy.
            float strain = t < k_Tear ? Mathf.Pow(Mathf.Clamp01(t / k_Tear), 2f) : 0f;
            float easy = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Tear, k_Tear + 3f, t));
            float yaw = 360f * k_Turns * Mathf.SmoothStep(0f, 1f, risen);
            float pitch = k_Tilt * easy * Mathf.Sin(t * 0.83f) + strain * 0.9f * Mathf.Sin(t * 37f);
            float roll = k_Tilt * easy * Mathf.Sin(t * 1.17f + 1f) + strain * 0.7f * Mathf.Sin(t * 29f + 2f);
            var drift = new Vector3(Mathf.Cos(t * 0.7f), 0f, Mathf.Sin(t * 0.7f)) * (1.2f * easy);
            var shudder = new Vector3(Mathf.Sin(t * 41f), Mathf.Abs(Mathf.Sin(t * 53f)) * 0.8f, Mathf.Sin(t * 47f)) * (0.05f * strain);
            var house = m_HouseStart + Vector3.up * height + drift + shudder;
            m_House.SetPositionAndRotation(house, m_HouseRotation * Quaternion.Euler(pitch, yaw, roll));
            if (m_Scar.gameObject.activeSelf != t >= k_Tear)
                m_Scar.gameObject.SetActive(t >= k_Tear);

            // The camera: low in the yard, then a long crane up after it, falling behind as it goes.
            float along = Mathf.SmoothStep(0f, 1f, t / m_Duration);
            float crane = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.8f, 13f, t));
            float azimuth = m_CameraAzimuth + k_Orbit * Mathf.Deg2Rad * along;
            float radius = Mathf.Lerp(m_CameraRadius, 28f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, m_Duration, t)));
            float y = Mathf.Lerp(m_CameraStart.y, height - 3.5f, crane);
            var inward = -new Vector3(Mathf.Cos(azimuth), 0f, Mathf.Sin(azimuth));
            var from = new Vector3(-inward.x * radius, y, -inward.z * radius);
            var target = house + Vector3.up * Mathf.Lerp(2.2f, 5f, crane);
            var aim = Quaternion.LookRotation(target - from, Vector3.up) * Quaternion.Euler(-look.y, look.x, 0f);
            m_Camera.transform.SetPositionAndRotation(from, aim);
            FieldOfView = Mathf.Lerp(k_StartFov, k_EndFov, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Tear, 12f, t)));
            var lens = m_VCam.Lens;
            lens.FieldOfView = FieldOfView;
            m_VCam.Lens = lens;

            // The sky: the eye leans into frame, and its light comes down on the roof.
            float lean = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 14f, t));
            var eye = Vector3.Slerp(Vector3.up, Quaternion.AngleAxis(k_EyeLean, Vector3.Cross(Vector3.up, inward)) * Vector3.up, lean);
            if (m_Vortex != null)
                m_Vortex.rotation = Quaternion.FromToRotation(Vector3.up, eye);
            if (m_Sun != null)
            {
                float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 9f, t));
                // From high over the camera's shoulder: a little dishonest, and it shows the walls and the roof.
                var key = (Vector3.up * 0.75f - inward * 0.65f).normalized;
                m_Sun.transform.rotation = Quaternion.Slerp(m_SunRotation, Quaternion.LookRotation(-key), light);
                m_Sun.intensity = Mathf.Lerp(1f, 2.4f, light);
                m_Sun.color = Color.Lerp(m_Sun.color, new Color(1f, 0.9f, 0.74f), light);
            }

            m_Bounce.intensity = Mathf.Lerp(0f, 0.65f, Mathf.InverseLerp(k_Tear, k_Tear + 2f, t));
            PoseDebris(t, height);

            var dirt = m_Dirt.emission;
            dirt.rateOverTime = t < k_Tear ? 0f : Mathf.Lerp(260f, 0f, Mathf.InverseLerp(k_Tear, k_Tear + 8f, t));

            float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Tear + 1f, k_Tear + 5f, t));
            m_LampBlock.SetColor(k_BaseColor, new Color(2.6f, 1.75f, 0.85f) * lit);
            foreach (var lamp in m_Lamps)
                lamp.SetPropertyBlock(m_LampBlock);

            if (m_Wind != null)
                m_Wind.FogMultiplier = Mathf.Lerp(m_FogMultiplier, m_HighFogMultiplier, crane);
        }

        /// <summary>Slowly: a few metres by the time it has gone round once, most of the climb in the middle.</summary>
        static float HeightAt(float risen) => k_Top * risen * risen * (3f - 2f * risen);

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
                float radius = Mathf.Lerp(9f, 36f, Mathf.Pow(a, 0.7f));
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
            m_Bounce.gameObject.SetActive(false);
            m_Debris.gameObject.SetActive(false);
            m_Funnel.Stop();
            m_Dirt.Stop();
            if (m_Vortex != null)
                m_Vortex.rotation = Quaternion.identity;
            if (m_Sun != null)
                m_Sun.transform.rotation = m_SunRotation;
            if (m_Wind != null)
                m_Wind.FogMultiplier = 1f;
            var lens = m_VCam.Lens;
            lens.FieldOfView = k_StartFov;
            m_VCam.Lens = lens;
        }

        /// <summary>
        /// The earth under the house: flat on top, just under ground level so nothing shows until it lifts, a rough belly of
        /// soil beneath, wide enough to leave a torn rim of ground round the walls. Its UVs tile the prairie earth.
        /// </summary>
        static Mesh ClodMesh()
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
            var mesh = new Mesh { name = "HouseClod", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
