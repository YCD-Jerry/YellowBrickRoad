using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// Drives a companion's Animator from its NavMeshAgent: walk and run follow how fast the agent really
    /// moves, and the story can ask for sitting, a happy wag, or paddling legs while it is carried by script.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CompanionAnimator : MonoBehaviour
    {
        static readonly int k_Speed = Animator.StringToHash("Speed");
        static readonly int k_AnimSpeed = Animator.StringToHash("AnimSpeed");
        static readonly int k_Sit = Animator.StringToHash("Sit");
        static readonly int k_Wag = Animator.StringToHash("Wag");

        [SerializeField] Animator m_Animator;
        [Tooltip("Travel speed (m/s) the run cycle matches; faster than this the cycle plays faster.")]
        [SerializeField] float m_RunSpeed = 1.8f;
        [SerializeField] float m_MaxPlaybackRate = 2.6f;
        [SerializeField] float m_SpeedDamping = 0.12f;

        NavMeshAgent m_Agent;
        Vector3 m_LastPosition;
        float m_WagUntil = -1f;
        bool m_Paddling;

        public void Configure(Animator animator) => m_Animator = animator;

        void Awake()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            m_LastPosition = transform.position;
            // Scenes built before 2026-10-30 hold 2.2: Toto's 4.5 m/s catch-up needs 2.5x of the 1.8 m/s cycle,
            // or his feet slide.
            m_MaxPlaybackRate = Mathf.Max(m_MaxPlaybackRate, 2.6f);
        }

        public void SetSitting(bool sitting) => m_Animator.SetBool(k_Sit, sitting);

        /// <summary>A happy wag for a few seconds (tail, rump wiggle, a little bounce).</summary>
        public void WagFor(float seconds) => m_WagUntil = Time.time + seconds;

        /// <summary>Legs running in the air while a script carries the dog (falling, dangling).</summary>
        public void SetPaddling(bool paddling) => m_Paddling = paddling;

        void Update()
        {
            // The agent's velocity when it walks itself; otherwise how fast scripts move the transform.
            float speed;
            if (m_Agent.enabled && m_Agent.isOnNavMesh)
                speed = m_Agent.velocity.magnitude;
            else
                speed = Time.deltaTime > 0f ? Vector3.Distance(transform.position, m_LastPosition) / Time.deltaTime : 0f;
            m_LastPosition = transform.position;
            if (m_Paddling)
                speed = m_RunSpeed * 1.6f;

            // Never slide along sitting down: moving off stands the dog up.
            if (speed > 0.4f)
                m_Animator.SetBool(k_Sit, false);
            m_Animator.SetFloat(k_Speed, speed, m_SpeedDamping, Time.deltaTime);
            m_Animator.SetFloat(k_AnimSpeed, Mathf.Clamp(speed / m_RunSpeed, 1f, m_MaxPlaybackRate));
            m_Animator.SetBool(k_Wag, Time.time < m_WagUntil);
        }
    }
}
