using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// Drives a humanoid's locomotion Animator (Idle / Walk / Run blended by "Speed") from how fast the
    /// figure really moves: the player's CharacterController, an NPC's NavMeshAgent, or, when scripts move
    /// the transform directly, its change in position. Clips play in place; the mover does the moving.
    /// </summary>
    public class HumanoidAnimator : MonoBehaviour
    {
        static readonly int k_Speed = Animator.StringToHash("Speed");
        const float k_DeadZone = 0.1f;               // m/s; below this the figure is standing

        [SerializeField] Animator m_Animator;
        [SerializeField] float m_SpeedDamping = 0.1f;

        CharacterController m_Controller;
        NavMeshAgent m_Agent;
        Vector3 m_LastPosition;

        public void Configure(Animator animator)
        {
            m_Animator = animator;
            Ground();
        }

        /// <summary>Feet on the real ground, not the flat plane the clips were made on (FootGrounder).</summary>
        void Ground()
        {
            if (m_Animator != null && m_Animator.isHuman && !m_Animator.TryGetComponent<FootGrounder>(out _))
                m_Animator.gameObject.AddComponent<FootGrounder>();
        }

        void Awake()
        {
            Ground();
            m_Controller = GetComponent<CharacterController>();
            m_Agent = GetComponent<NavMeshAgent>();
            m_LastPosition = transform.position;
        }

        void OnEnable() => m_LastPosition = transform.position;

        /// <summary>What he stands on while it moves (a raft): his walk is how fast he moves on it, not how fast it carries him (N-60).</summary>
        public Transform Carrier { get; set; }
        Transform m_LastCarrier;

        void Update()
        {
            if (m_Animator == null || m_Animator.runtimeAnimatorController == null)
                return;
            var here = Carrier != null ? Carrier.InverseTransformPoint(transform.position) : transform.position;
            Vector3 velocity;
            if (m_Controller != null && m_Controller.enabled)
                velocity = m_Controller.velocity;
            else if (m_Agent != null && m_Agent.enabled && m_Agent.isOnNavMesh)
                velocity = m_Agent.velocity;
            else
                velocity = Time.deltaTime > 0f && Carrier == m_LastCarrier ? (here - m_LastPosition) / Time.deltaTime : Vector3.zero;
            m_LastPosition = here;
            m_LastCarrier = Carrier;

            velocity.y = 0f;
            // Dead zone: controller and agent velocities jitter a few cm/s while standing, which pulled a
            // little Walk into the blend and swung the idle legs side to side (user, 2026-10-28).
            float speed = velocity.magnitude < k_DeadZone ? 0f : velocity.magnitude;
            m_Animator.SetFloat(k_Speed, speed, m_SpeedDamping, Time.deltaTime);
        }
    }
}
