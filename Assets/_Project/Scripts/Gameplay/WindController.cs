using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// One 0..1 storm intensity drives fog, light, dust, wind audio, grass sway and how hard it is to walk.
    /// With m_StormLook the scene's own lighting is the calm end, and the sky, clouds and colour go with it, the
    /// vortex (m_Vortex, YBR/StormVortex) closing over the sky until it wraps the house on every side.
    /// </summary>
    public class WindController : MonoBehaviour
    {
        [SerializeField] Light m_Sun;
        [SerializeField] Camera m_Camera;
        [SerializeField] ParticleSystem m_Dust;
        [SerializeField] AudioSource m_WindLoop;
        [SerializeField] PlayerController m_Player;
        [SerializeField] float m_CalmFogDensity = 0.006f;
        [SerializeField] float m_StormFogDensity = 0.045f;
        [SerializeField] Color m_CalmFogColor = new(0.68f, 0.68f, 0.66f);
        [SerializeField] Color m_StormFogColor = new(0.32f, 0.32f, 0.33f);
        [SerializeField] float m_CalmSunIntensity = 1.2f;
        [SerializeField] float m_StormSunIntensity = 0.35f;
        [SerializeField] float m_MaxDustRate = 500f;
        [SerializeField] float m_MaxSlowdown = 0.2f;

        [Header("Storm look (the golden prologue): the calm end is the scene as built")]
        [SerializeField] bool m_StormLook;
        [SerializeField] Transform m_Clouds;
        [Tooltip("The vortex's sphere round the camera.")]
        [SerializeField] Renderer m_Vortex;
        [SerializeField] ColorGrade m_Grade;
        [SerializeField] Color m_StormSunColor = new(0.58f, 0.64f, 0.7f);
        [SerializeField] Color m_StormAmbientSky = new(0.42f, 0.45f, 0.46f);
        [SerializeField] Color m_StormAmbientEquator = new(0.44f, 0.45f, 0.4f);
        [SerializeField] Color m_StormAmbientGround = new(0.3f, 0.29f, 0.25f);
        [SerializeField] Color m_StormFogLook = new(0.42f, 0.36f, 0.29f);
        [SerializeField] Color m_StormSkyTint = new(0.34f, 0.38f, 0.34f);
        [SerializeField] float m_StormSkyExposure = 0.6f;
        [Tooltip("A thick atmosphere turns the procedural sky a sick yellow-green, which the drained colour makes a storm sky.")]
        [SerializeField] float m_StormSkyAtmosphere = 1.7f;
        [SerializeField] Color m_StormCloudLit = new(0.34f, 0.36f, 0.36f);
        [SerializeField] Color m_StormCloudShade = new(0.2f, 0.22f, 0.25f);
        [SerializeField] float m_StormSaturation = -38f;

        Color m_CalmSunColor, m_CalmAmbientSky, m_CalmAmbientEquator, m_CalmAmbientGround, m_CalmSkyTint, m_CalmCloudLit, m_CalmCloudShade;
        float m_CalmSkyExposure, m_CalmSkyAtmosphere;
        float m_CalmCloudOpacity;
        Material m_Sky, m_CloudMaterial, m_VortexMaterial;

        float m_Intensity;
        float m_Target;
        float m_RampSpeed;

        /// <summary>Shared so props like grass can sway without a reference.</summary>
        public static float GlobalIntensity { get; private set; }

        public float Intensity => m_Intensity;

        /// <summary>Scales fog density, so a cutscene can see through the storm it is showing.</summary>
        public float FogMultiplier { get; set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => GlobalIntensity = 0f;

        static readonly int k_WindStorm = Shader.PropertyToID("_YBR_WindStorm");

        void OnDestroy() => Shader.SetGlobalFloat(k_WindStorm, 0f);

        void Awake()
        {
            if (!m_StormLook)
                return;
            m_CalmFogDensity = RenderSettings.fogDensity;
            m_CalmFogColor = RenderSettings.fogColor;
            m_CalmSunIntensity = m_Sun.intensity;
            m_CalmSunColor = m_Sun.color;
            m_CalmAmbientSky = RenderSettings.ambientSkyColor;
            m_CalmAmbientEquator = RenderSettings.ambientEquatorColor;
            m_CalmAmbientGround = RenderSettings.ambientGroundColor;
            // Copies, so play mode never edits the assets on disk.
            m_Sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = m_Sky;
            m_CalmSkyTint = m_Sky.GetColor("_SkyTint");
            m_CalmSkyExposure = m_Sky.GetFloat("_Exposure");
            m_CalmSkyAtmosphere = m_Sky.GetFloat("_AtmosphereThickness");
            var clouds = m_Clouds.GetComponentsInChildren<Renderer>(true);
            m_CloudMaterial = new Material(clouds[0].sharedMaterial);
            foreach (var cloud in clouds)
                cloud.sharedMaterial = m_CloudMaterial;
            m_CalmCloudLit = m_CloudMaterial.GetColor("_LitColor");
            m_CalmCloudShade = m_CloudMaterial.GetColor("_ShadeColor");
            m_CalmCloudOpacity = m_CloudMaterial.GetFloat("_Opacity");
            m_StormFogColor = m_StormFogLook;
            if (m_Vortex != null)
            {
                m_VortexMaterial = new Material(m_Vortex.sharedMaterial);
                m_Vortex.sharedMaterial = m_VortexMaterial;
                m_Vortex.enabled = false;
            }
        }

        void Start()
        {
            if (m_WindLoop != null)
            {
                if (m_WindLoop.clip == null)
                    m_WindLoop.clip = Core.ProceduralSfx.CreateWindLoop();
                m_WindLoop.loop = true;
                m_WindLoop.Play();
            }
            Apply();
        }

        public void RampTo(float target, float seconds)
        {
            m_Target = Mathf.Clamp01(target);
            m_RampSpeed = seconds <= 0f ? float.MaxValue : Mathf.Abs(m_Target - m_Intensity) / seconds;
        }

        public void SetImmediate(float value)
        {
            m_Intensity = m_Target = Mathf.Clamp01(value);
            Apply();
        }

        void Update()
        {
            if (!Mathf.Approximately(m_Intensity, m_Target))
                m_Intensity = Mathf.MoveTowards(m_Intensity, m_Target, m_RampSpeed * Time.deltaTime);
            Apply();
        }

        void LateUpdate()
        {
            if (m_VortexMaterial != null && m_Vortex.enabled && m_Camera != null)
                m_Vortex.transform.position = m_Camera.transform.position;
        }

        /// <summary>The golden evening closing in: the light goes cold and low, the sky and clouds bruise, the colour drains.</summary>
        void ApplyStormLook(float t)
        {
            m_Sun.color = Color.Lerp(m_CalmSunColor, m_StormSunColor, t);
            RenderSettings.ambientSkyColor = Color.Lerp(m_CalmAmbientSky, m_StormAmbientSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(m_CalmAmbientEquator, m_StormAmbientEquator, t);
            RenderSettings.ambientGroundColor = Color.Lerp(m_CalmAmbientGround, m_StormAmbientGround, t);
            m_Sky.SetColor("_SkyTint", Color.Lerp(m_CalmSkyTint, m_StormSkyTint, t));
            m_Sky.SetFloat("_Exposure", Mathf.Lerp(m_CalmSkyExposure, m_StormSkyExposure, t));
            m_Sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(m_CalmSkyAtmosphere, m_StormSkyAtmosphere, t));
            m_CloudMaterial.SetColor("_LitColor", Color.Lerp(m_CalmCloudLit, m_StormCloudLit, t));
            m_CloudMaterial.SetColor("_ShadeColor", Color.Lerp(m_CalmCloudShade, m_StormCloudShade, t));
            // The vortex closes over the sky, and the fair-weather clouds go into it.
            float closing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.9f, t));
            m_CloudMaterial.SetFloat("_Opacity", m_CalmCloudOpacity * (1f - closing));
            if (m_VortexMaterial != null)
            {
                m_Vortex.enabled = closing > 0.001f;
                m_VortexMaterial.SetFloat("_Alpha", closing);
                m_VortexMaterial.SetColor("_Horizon", RenderSettings.fogColor);
            }
            if (m_Grade != null)
                m_Grade.SetSaturation(m_StormSaturation * t);
        }

        void Apply()
        {
            float i = m_Intensity;
            GlobalIntensity = i;
            Shader.SetGlobalFloat(k_WindStorm, i);      // the plants on YBR/OzFoliage

            RenderSettings.fogDensity = Mathf.Lerp(m_CalmFogDensity, m_StormFogDensity, i * i) * FogMultiplier;
            var fogColor = Color.Lerp(m_CalmFogColor, m_StormFogColor, i);
            RenderSettings.fogColor = fogColor;
            if (m_Camera != null)
                m_Camera.backgroundColor = fogColor;
            if (m_Sun != null)
                m_Sun.intensity = Mathf.Lerp(m_CalmSunIntensity, m_StormSunIntensity, i);
            if (m_StormLook)
                ApplyStormLook(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.8f, i)));

            if (m_Dust != null)
            {
                var emission = m_Dust.emission;
                emission.rateOverTime = m_MaxDustRate * Mathf.Pow(i, 1.5f);
            }

            if (m_WindLoop != null)
            {
                m_WindLoop.volume = Mathf.Lerp(0.08f, 0.9f, i) * Core.GameSettings.Sfx;
                m_WindLoop.pitch = Mathf.Lerp(0.8f, 1.25f, i);
            }

            if (m_Player != null)
                m_Player.SpeedMultiplier = 1f - m_MaxSlowdown * i;
        }
    }
}
