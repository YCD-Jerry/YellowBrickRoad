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
        [Tooltip("With m_RunSpeed x 1.6 his legs run in the air while a script carries him.")]
        [SerializeField] float m_RunSpeed = 1.8f;
        [SerializeField] float m_MaxPlaybackRate = 2.6f;
        [SerializeField] float m_SpeedDamping = 0.12f;

        /// <summary>
        /// Toto's clips at 1x (BeastGaitBake): metres the body goes in a cycle, and the cycle in seconds. His legs are 17 cm, so the
        /// paws cover about 18 cm on the ground in any gait and he changes step by how long they stay down. Trot is his stroll's 1.5 m/s itself.
        /// </summary>
        public static readonly (string Clip, float Stride, float Cycle)[] Gaits = { ("Walk", 0.33f, 0.41f), ("Trot", 0.45f, 0.3f), ("Run", 0.67f, 0.25f) };

        /// <summary>How fast to play the blend at a travel speed so that a paw on the ground stays where it is. A blend's stride and its cycle each lie between its two clips'.</summary>
        public static float PlaybackRate(float speed)
        {
            if (speed <= Gaits[0].Stride / Gaits[0].Cycle)
                return 1f;
            for (int i = 1; i < Gaits.Length; i++)
            {
                float from = Gaits[i - 1].Stride / Gaits[i - 1].Cycle, to = Gaits[i].Stride / Gaits[i].Cycle;
                if (speed < to)
                {
                    float k = (speed - from) / (to - from);
                    return speed * Mathf.Lerp(Gaits[i - 1].Cycle, Gaits[i].Cycle, k) / Mathf.Lerp(Gaits[i - 1].Stride, Gaits[i].Stride, k);
                }
            }
            var last = Gaits[Gaits.Length - 1];
            return speed * last.Cycle / last.Stride;
        }

        NavMeshAgent m_Agent;
        Vector3 m_LastPosition;
        float m_WagUntil = -1f;
        bool m_Paddling;
        Transform m_LastCarrier;

        /// <summary>What he stands on while it moves (a raft): his walk is how fast he moves on it, not how fast it carries him (N-60).</summary>
        public Transform Carrier { get; set; }
        public bool Riding { get; set; }

        public void Configure(Animator animator) => m_Animator = animator;

        void Awake()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            m_LastPosition = transform.position;
            // Scenes built before 2026-10-30 hold 2.2.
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
            var here = Carrier != null ? Carrier.InverseTransformPoint(transform.position) : transform.position;
            float speed;
            if (m_Agent.enabled && m_Agent.isOnNavMesh)
                speed = m_Agent.velocity.magnitude;
            else
                speed = Time.deltaTime > 0f && Carrier == m_LastCarrier ? Vector3.Distance(here, m_LastPosition) / Time.deltaTime : 0f;
            m_LastPosition = here;
            m_LastCarrier = Carrier;
            if (Riding)
            {
                m_Animator.SetFloat(k_Speed, 0f);
                m_Animator.SetFloat(k_AnimSpeed, 1f);
                m_Animator.SetBool(k_Sit, true);
                m_Animator.SetBool(k_Wag, false);
                return;
            }
            if (m_Paddling)
                speed = m_RunSpeed * 1.6f;

            // Never slide along sitting down: moving off stands the dog up.
            if (speed > 0.4f)
                m_Animator.SetBool(k_Sit, false);
            m_Animator.SetFloat(k_Speed, speed, m_SpeedDamping, Time.deltaTime);
            m_Animator.SetFloat(k_AnimSpeed, Mathf.Min(PlaybackRate(speed), m_MaxPlaybackRate));
            m_Animator.SetBool(k_Wag, Time.time < m_WagUntil);
        }
    }
}
