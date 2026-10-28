using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.WorldMap
{
    /// <summary>
    /// The big map's one sun, fog, sky and grading (docs/BIGMAP_DESIGN.md 1.5). The light follows the story,
    /// not the ground: when a chapter begins it eases from the last chapter's to this one's (a few seconds if
    /// she walked in across the seam, at once if the World started there), and walking back into a finished
    /// chapter's tile never turns the clock back. Directors that move the fog themselves (out of the forest)
    /// call StoryDirector.SetFog, which tells this to leave the fog alone.
    /// </summary>
    public class WorldAtmosphere : MonoBehaviour
    {
        [SerializeField] Light m_Sun;
        [SerializeField] Camera m_Camera;
        [Tooltip("Two global volumes: the chapter's grading crossfades from one to the other.")]
        [SerializeField] Volume m_VolumeA;
        [SerializeField] Volume m_VolumeB;
        [SerializeField] float m_WalkInSeconds = 6f;

        static WorldAtmosphere s_Instance;
        bool m_FogTaken;
        Coroutine m_Blend;

        void Awake() => s_Instance = this;

        void OnEnable() => WorldStory.Began += OnBegan;

        void OnDisable()
        {
            WorldStory.Began -= OnBegan;
            if (s_Instance == this)
                s_Instance = null;
        }

        void OnBegan(int chapter) => Switch(chapter, WorldStory.BegunBySeam(chapter) ? m_WalkInSeconds : 0f);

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
                    RenderSettings.skybox = to.Skybox;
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
