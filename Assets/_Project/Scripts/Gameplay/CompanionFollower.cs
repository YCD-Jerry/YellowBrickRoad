using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// NavMesh companion (Toto first, the Scarecrow and Tin Man later). Directors switch between
    /// following, going somewhere, and leading the player while waiting when they fall behind.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CompanionFollower : MonoBehaviour
    {
        public enum Mode
        {
            Idle,
            Follow,
            MoveTo,
            Lead,
        }

        [SerializeField] Transform m_Target;
        [SerializeField] float m_FollowDistance = 2.2f;
        [SerializeField] float m_CatchUpDistance = 6f;
        [SerializeField] float m_WalkSpeed = 2.6f;
        [SerializeField] float m_RunSpeed = 6f;
        [SerializeField] float m_RepathInterval = 0.2f;

        NavMeshAgent m_Agent;
        Mode m_Mode = Mode.Idle;
        Vector3 m_Destination;
        float m_LeadWaitDistance;
        float m_RepathTimer;

        public Mode CurrentMode => m_Mode;
        public NavMeshAgent Agent => m_Agent;

        /// <summary>True while leading and stopped to wait for the player.</summary>
        public bool IsWaiting { get; private set; }

        /// <summary>
        /// Measured against the destination itself: right after SetDestination,
        /// remainingDistance can read 0 before the path exists.
        /// </summary>
        public bool HasArrived
        {
            get
            {
                var offset = m_Destination - transform.position;
                offset.y = 0f;
                return offset.magnitude <= m_Agent.stoppingDistance + 0.35f;
            }
        }

        void Awake() => m_Agent = GetComponent<NavMeshAgent>();

        void Start() => SnapToNavMesh();

        public void SnapToNavMesh()
        {
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                m_Agent.Warp(hit.position);
        }

        public void Follow(Transform target)
        {
            m_Target = target;
            m_Mode = Mode.Follow;
            m_Agent.isStopped = false;
            IsWaiting = false;
        }

        public void MoveTo(Vector3 destination, bool run)
        {
            m_Mode = Mode.MoveTo;
            m_Destination = destination;
            m_Agent.isStopped = false;
            m_Agent.stoppingDistance = 0.2f;
            m_Agent.speed = run ? m_RunSpeed : m_WalkSpeed;
            if (m_Agent.isOnNavMesh)
                m_Agent.SetDestination(destination);
        }

        public void Lead(Vector3 destination, Transform waitFor, float waitDistance)
        {
            m_Mode = Mode.Lead;
            m_Destination = destination;
            m_Target = waitFor;
            m_LeadWaitDistance = waitDistance;
            m_Agent.stoppingDistance = 0.3f;
            m_Agent.speed = m_RunSpeed;
        }

        public void Stay()
        {
            m_Mode = Mode.Idle;
            IsWaiting = false;
            if (m_Agent.isOnNavMesh)
                m_Agent.ResetPath();
        }

        void Update()
        {
            if (!m_Agent.enabled || !m_Agent.isOnNavMesh)
                return;

            m_RepathTimer -= Time.deltaTime;
            bool repath = m_RepathTimer <= 0f;
            if (repath)
                m_RepathTimer = m_RepathInterval;

            switch (m_Mode)
            {
                case Mode.Follow:
                    UpdateFollow(repath);
                    break;
                case Mode.Lead:
                    UpdateLead(repath);
                    break;
            }
        }

        void UpdateFollow(bool repath)
        {
            if (m_Target == null)
                return;

            float distance = Vector3.Distance(transform.position, m_Target.position);
            if (distance > m_FollowDistance)
            {
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = m_FollowDistance * 0.7f;
                m_Agent.speed = distance > m_CatchUpDistance ? m_RunSpeed : m_WalkSpeed;
                if (repath)
                    m_Agent.SetDestination(m_Target.position);
            }
            else if (distance < m_FollowDistance * 0.7f && m_Agent.hasPath)
            {
                m_Agent.ResetPath();
            }
        }

        void UpdateLead(bool repath)
        {
            float playerDistance = m_Target != null ? Vector3.Distance(transform.position, m_Target.position) : 0f;
            IsWaiting = playerDistance > m_LeadWaitDistance;
            m_Agent.isStopped = IsWaiting;
            if (IsWaiting)
            {
                FaceTowards(m_Target.position);
                return;
            }

            if (repath)
                m_Agent.SetDestination(m_Destination);
        }

        void FaceTowards(Vector3 point)
        {
            var flat = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 360f * Time.deltaTime);
        }
    }
}
