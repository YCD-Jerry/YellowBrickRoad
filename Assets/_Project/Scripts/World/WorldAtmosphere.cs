using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.WorldMap
{
    /// <summary>
    /// The big map's one sun, fog, sky and grading (docs/BIGMAP_DESIGN.md 1.5). It follows where Dorothy stands
    /// (the user, 2026-10-30: no visible join between chapters): inside a chapter its own light; within
    /// <see cref="SeamBlend.Band"/> metres of a seam a blend of the two chapters' by the same weight the ground and
    /// grass use, half and half on the seam (one sky over them all, which can't blend). The World's first frame
    /// takes the chapter's light at once. Directors that move the fog themselves (out of the forest) call
    /// StoryDirector.SetFog, which tells this to leave the fog alone until the next chapter begins; the fog then
    /// eases back to the blend instead of jumping.
    /// </summary>
    public class WorldAtmosphere : MonoBehaviour
    {
        [SerializeField] Light m_Sun;
        [SerializeField] Camera m_Camera;
        [Tooltip("Two global volumes: the chapter's grading crossfades from one to the other.")]
        [SerializeField] Volume m_VolumeA;
        [SerializeField] Volume m_VolumeB;
        [Tooltip("How fast the fog follows the blend (per second); it eases back after a director let it go.")]
        [SerializeField] float m_FogFollow = 1.5f;
        [Tooltip("The one sky over all four chapters, since a sky can't be blended and the chapters' skies don't match. Empty: each chapter's own, changing on the seam.")]
        [SerializeField] Material m_Sky;

        /// <summary>
        /// Chapter 1's sun stands beside the first look, not against it (the commander, 2026-11-03), so it holds all the way to
        /// the seam and only then turns back to the sun the later chapters share, over this many metres of Chapter 2.
        /// </summary>
        const float k_FirstSunTurn = 28f;

        static WorldAtmosphere s_Instance;
        bool m_FogTaken;
        Coroutine m_Blend;
        bool m_FogSettled;

        void Awake() => s_Instance = this;

        void OnEnable() => WorldStory.Began += OnBegan;

        void OnDisable()
        {
            WorldStory.Began -= OnBegan;
            if (s_Instance == this)
                s_Instance = null;
        }

        // A new chapter's story takes the fog back from the last one's director.
        void OnBegan(int chapter) => m_FogTaken = false;

        /// <summary>A director sets the fog from now until the next chapter.</summary>
        public static void TakeFog()
        {
            if (s_Instance != null)
                s_Instance.m_FogTaken = true;
        }

        /// <summary>Ease to the chapter's light over `seconds` (0: at once).</summary>
        public void Switch(int chapter, float seconds)
        {
            var chunk = ChunkRoot.ForChapter(chapter);
            var to = chunk != null ? chunk.GetComponent<ChunkAtmosphere>() : null;
            if (to == null)
                return;
            if (m_Blend != null)
                StopCoroutine(m_Blend);
            m_FogTaken = false;
            m_Blend = StartCoroutine(Blend(to, chunk.transform.rotation, seconds));
        }

        /// <summary>The light where Dorothy stands: one chapter's, or two blended across a seam.</summary>
        void LateUpdate()
        {
            var rig = WorldRig.Instance;
            if (m_Blend != null || rig == null || rig.Player == null)
                return;
            float z = rig.Player.transform.position.z;
            int here = WorldLayout.ChapterAt(z);
            int a = here, b = here;
            float w = 0f;
            if (SeamBlend.SeamAfter(here, out float after) && z > after - SeamBlend.Band)
            {
                b = here + 1;
                w = SeamBlend.Weight(z, after);
            }
            else if (SeamBlend.SeamAfter(here - 1, out float before) && z < before + SeamBlend.Band)
            {
                a = here - 1;
                w = SeamBlend.Weight(z, before);
            }
            var chunkA = ChunkRoot.ForChapter(a);
            var chunkB = ChunkRoot.ForChapter(b);
            var from = chunkA != null ? chunkA.GetComponent<ChunkAtmosphere>() : null;
            var to = chunkB != null ? chunkB.GetComponent<ChunkAtmosphere>() : null;
            if (from == null && to == null)
                return;
            if (from == null)
            {
                from = to;
                chunkA = chunkB;
            }
            if (to == null)
            {
                to = from;
                chunkB = chunkA;
            }
            float sunW = w;
            if (a == WorldLayout.First && b == a + 1 && SeamBlend.SeamAfter(a, out float first))
                sunW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(first, first + k_FirstSunTurn, z));
            Apply(from, chunkA.transform.rotation, to, chunkB.transform.rotation, w, sunW);
        }

        Material Sky(ChunkAtmosphere chapter) => m_Sky != null ? m_Sky : chapter.Skybox;

        void Apply(ChunkAtmosphere a, Quaternion turnA, ChunkAtmosphere b, Quaternion turnB, float w, float sunW)
        {
            if (m_Sun != null)
            {
                m_Sun.transform.rotation = Quaternion.Slerp(turnA * a.SunRotation, turnB * b.SunRotation, sunW);
                m_Sun.color = Color.Lerp(a.SunColor, b.SunColor, w);
                m_Sun.intensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, w);
                m_Sun.shadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, w);
            }
            var lead = w < 0.5f ? a : b;
            RenderSettings.ambientMode = lead.AmbientMode;
            RenderSettings.ambientLight = Color.Lerp(a.AmbientLight, b.AmbientLight, w);
            RenderSettings.ambientSkyColor = Color.Lerp(a.AmbientSky, b.AmbientSky, w);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.AmbientEquator, b.AmbientEquator, w);
            RenderSettings.ambientGroundColor = Color.Lerp(a.AmbientGround, b.AmbientGround, w);
            RenderSettings.ambientIntensity = Mathf.Lerp(a.AmbientIntensity, b.AmbientIntensity, w);
            if (!m_FogTaken)
            {
                RenderSettings.fog = lead.Fog;
                RenderSettings.fogMode = lead.FogMode;
                // Straight to the blend the first time; after that it follows, so a director's fog let go eases back.
                float k = m_FogSettled ? 1f - Mathf.Exp(-m_FogFollow * Time.deltaTime) : 1f;
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.Lerp(a.FogColor, b.FogColor, w), k);
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, Mathf.Lerp(a.FogDensity, b.FogDensity, w), k);
                RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, Mathf.Lerp(a.FogStart, b.FogStart, w), k);
                RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, Mathf.Lerp(a.FogEnd, b.FogEnd, w), k);
                m_FogSettled = true;
            }
            if (m_Camera != null)
            {
                m_Camera.clearFlags = lead.ClearFlags;
                m_Camera.backgroundColor = Color.Lerp(a.Background, b.Background, w);
            }
            // A sky can't be blended: if the chapters have their own, it changes on the seam, where the fog is half one, half the other.
            if (RenderSettings.skybox != Sky(lead))
            {
                RenderSettings.skybox = Sky(lead);
                DynamicGI.UpdateEnvironment();
            }
            // The two chapters' grading, crossfaded.
            if (m_VolumeA != null && m_VolumeB != null)
            {
                if (m_VolumeA.sharedProfile != a.Profile)
                    m_VolumeA.sharedProfile = a.Profile;
                if (m_VolumeB.sharedProfile != b.Profile)
                    m_VolumeB.sharedProfile = b.Profile;
                bool same = a.Profile == b.Profile;
                m_VolumeA.weight = same ? 1f : 1f - w;
                m_VolumeB.weight = same ? 0f : w;
            }
        }

        IEnumerator Blend(ChunkAtmosphere to, Quaternion turn, float seconds)
        {
            var sunFrom = m_Sun != null ? m_Sun.transform.rotation : Quaternion.identity;
            var sunTo = turn * to.SunRotation;
            var sunColor = m_Sun != null ? m_Sun.color : to.SunColor;
            float sunIntensity = m_Sun != null ? m_Sun.intensity : to.SunIntensity;
            float shadow = m_Sun != null ? m_Sun.shadowStrength : to.ShadowStrength;
            var ambient = RenderSettings.ambientLight;
            var sky = RenderSettings.ambientSkyColor;
            var equator = RenderSettings.ambientEquatorColor;
            var ground = RenderSettings.ambientGroundColor;
            float ambientIntensity = RenderSettings.ambientIntensity;
            var fogColor = RenderSettings.fogColor;
            float fogDensity = RenderSettings.fogDensity, fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance;
            var background = m_Camera != null ? m_Camera.backgroundColor : to.Background;

            // The incoming grading on the volume that is not showing; swap them as it fades in.
            var fading = m_VolumeA != null && m_VolumeA.weight >= 0.5f ? m_VolumeA : m_VolumeB;
            var rising = fading == m_VolumeA ? m_VolumeB : m_VolumeA;
            if (rising != null)
            {
                rising.sharedProfile = to.Profile;
                rising.weight = 0f;
            }
            RenderSettings.ambientMode = to.AmbientMode;
            RenderSettings.fog = to.Fog;
            RenderSettings.fogMode = to.FogMode;
            if (m_Camera != null)
                m_Camera.clearFlags = to.ClearFlags;

            bool skySwapped = false;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float k = seconds > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds)) : 1f;
                if (m_Sun != null)
                {
                    m_Sun.transform.rotation = Quaternion.Slerp(sunFrom, sunTo, k);
                    m_Sun.color = Color.Lerp(sunColor, to.SunColor, k);
                    m_Sun.intensity = Mathf.Lerp(sunIntensity, to.SunIntensity, k);
                    m_Sun.shadowStrength = Mathf.Lerp(shadow, to.ShadowStrength, k);
                }
                RenderSettings.ambientLight = Color.Lerp(ambient, to.AmbientLight, k);
                RenderSettings.ambientSkyColor = Color.Lerp(sky, to.AmbientSky, k);
                RenderSettings.ambientEquatorColor = Color.Lerp(equator, to.AmbientEquator, k);
                RenderSettings.ambientGroundColor = Color.Lerp(ground, to.AmbientGround, k);
                RenderSettings.ambientIntensity = Mathf.Lerp(ambientIntensity, to.AmbientIntensity, k);
                if (!m_FogTaken)
                {
                    RenderSettings.fogColor = Color.Lerp(fogColor, to.FogColor, k);
                    RenderSettings.fogDensity = Mathf.Lerp(fogDensity, to.FogDensity, k);
                    RenderSettings.fogStartDistance = Mathf.Lerp(fogStart, to.FogStart, k);
                    RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd, to.FogEnd, k);
                }
                if (m_Camera != null)
                    m_Camera.backgroundColor = Color.Lerp(background, to.Background, k);
                if (!skySwapped && k >= 0.5f)
                {
                    // A sky can't be blended; it changes halfway, under the fog's own change.
                    RenderSettings.skybox = Sky(to);
                    DynamicGI.UpdateEnvironment();
                    skySwapped = true;
                }
                if (rising != null && fading != null)
                {
                    rising.weight = k;
                    fading.weight = 1f - k;
                }
                if (k >= 1f)
                    break;
                yield return null;
            }
            m_Blend = null;
        }
    }
}
