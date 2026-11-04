using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Chapter 3's rays of sun, and the forest's answer to Dorothy: each ray comes up as she nears it, and every joint she
    /// frees opens the crowns a little more (Lift). Breath sends one long stir of wind through the whole wood,
    /// crowns and grass together (_YBR_WindBreath, read by OzWind and OzGrass), with leaves coming down round her.
    /// </summary>
    public class Ch3SunShafts : MonoBehaviour
    {
        const float k_Near = 7f, k_Far = 24f;
        const float k_Quiet = 0.45f;            // how much of a ray shows from far off
        const float k_BreathRise = 1.6f, k_BreathFall = 6f;

        [SerializeField] Renderer[] m_Rays = new Renderer[0];
        [SerializeField] Light[] m_Pools = new Light[0];
        [SerializeField] float[] m_Strengths = new float[0];
        [SerializeField] ParticleSystem m_Leaves;

        static readonly int k_Strength = Shader.PropertyToID("_Strength");
        static readonly int k_Breath = Shader.PropertyToID("_YBR_WindBreath");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Shader.SetGlobalFloat("_YBR_WindBreath", 0f);     // globals outlive play mode (WindController)

        MaterialPropertyBlock m_Block;
        Transform m_Player;
        float[] m_PoolRest;
        float m_Lift, m_LiftTarget;
        float m_Breath, m_BreathTarget, m_BreathUntil;

        /// <summary>The one ray that falls on him, first in the list: where the story's light is.</summary>
        public Vector3 HisRay => m_Pools.Length > 0 ? m_Pools[0].transform.position : transform.position;

        public void Configure(Renderer[] rays, Light[] pools, float[] strengths, ParticleSystem leaves)
        {
            m_Rays = rays;
            m_Pools = pools;
            m_Strengths = strengths;
            m_Leaves = leaves;
        }

        /// <summary>0 at the start of the chapter, 1 with him free: the rays stand brighter.</summary>
        public void Lift(float amount) => m_LiftTarget = Mathf.Clamp01(amount);

        /// <summary>One stir of wind through the wood (0..1), and that many leaves down round `at`.</summary>
        public void Breath(float strength, Vector3 at)
        {
            m_BreathTarget = Mathf.Clamp01(strength);
            m_BreathUntil = Time.time + k_BreathRise + 1.2f;
            if (m_Leaves == null)
                return;
            var shape = m_Leaves.transform;
            shape.position = at + Vector3.up * 7f;
            m_Leaves.Emit(Mathf.RoundToInt(70f * strength));
        }

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            m_PoolRest = new float[m_Pools.Length];
            for (int i = 0; i < m_Pools.Length; i++)
                m_PoolRest[i] = m_Pools[i] != null ? m_Pools[i].intensity : 0f;
        }

        void OnDestroy() => Shader.SetGlobalFloat(k_Breath, 0f);

        void Update()
        {
            if (m_Player == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player == null)
                    return;
                m_Player = player.transform;
            }
            m_Lift = Mathf.MoveTowards(m_Lift, m_LiftTarget, Time.deltaTime / 2.5f);
            float wanted = Time.time < m_BreathUntil ? m_BreathTarget : 0f;
            m_Breath = Mathf.MoveTowards(m_Breath, wanted, Time.deltaTime / (wanted > m_Breath ? k_BreathRise : k_BreathFall));
            Shader.SetGlobalFloat(k_Breath, m_Breath);

            var at = m_Player.position;
            for (int i = 0; i < m_Rays.Length; i++)
            {
                if (m_Rays[i] == null)
                    continue;
                // Distance from her to the foot of the ray (its pool of light).
                var foot = m_Rays[i].transform.position - m_Rays[i].transform.up * (m_Rays[i].transform.lossyScale.y * 0.5f);
                foot.y = at.y;
                float near = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Near, k_Far, Vector3.Distance(foot, at)));
                float strength = m_Strengths[i] * Mathf.Lerp(k_Quiet, 1f, near) * (1f + 0.6f * m_Lift);
                m_Block.SetFloat(k_Strength, strength);
                m_Rays[i].SetPropertyBlock(m_Block);
                if (i < m_Pools.Length && m_Pools[i] != null)
                    m_Pools[i].intensity = m_PoolRest[i] * Mathf.Lerp(0.6f, 1f, near) * (1f + 0.6f * m_Lift);
            }
        }
    }
}
