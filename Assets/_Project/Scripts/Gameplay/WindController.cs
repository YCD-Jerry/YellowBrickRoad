using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// One 0..1 storm intensity drives fog, light, dust, wind audio, grass sway and how hard it is to walk.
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

        void Apply()
        {
            float i = m_Intensity;
            GlobalIntensity = i;

            RenderSettings.fogDensity = Mathf.Lerp(m_CalmFogDensity, m_StormFogDensity, i * i) * FogMultiplier;
            var fogColor = Color.Lerp(m_CalmFogColor, m_StormFogColor, i);
            RenderSettings.fogColor = fogColor;
            if (m_Camera != null)
                m_Camera.backgroundColor = fogColor;
            if (m_Sun != null)
                m_Sun.intensity = Mathf.Lerp(m_CalmSunIntensity, m_StormSunIntensity, i);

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
