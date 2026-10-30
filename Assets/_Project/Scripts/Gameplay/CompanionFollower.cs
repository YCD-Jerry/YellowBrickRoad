using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// NavMesh companion (Toto, the Scarecrow, the Tin Woodman, the Lion). Directors switch between
    /// following, going somewhere, and leading the player while waiting when they fall behind.
    /// Following is a stroll of his own (<see cref="PartyStroll"/>): a spot near her, ahead, beside or
    /// behind, changed every few seconds, at a walk, a jog or a stop to look round, by his temper; too far
    /// behind he runs to catch up. <see cref="Spread"/> 0 is the old tight follow (narrow places).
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
        [Tooltip("Tight follow (Spread 0) only: how close he keeps.")]
        [SerializeField] float m_FollowDistance = 2.2f;
        [Tooltip("Tight follow (Spread 0) only: farther than this and he runs.")]
        [SerializeField] float m_CatchUpDistance = 6f;
        [SerializeField] float m_WalkSpeed = 2.6f;
        [Tooltip("His full run (catching up); the stroll's walk and jog are slower.")]
        [SerializeField] float m_RunSpeed = 6f;
        [SerializeField] float m_RepathInterval = 0.2f;
        [Tooltip("How he walks with her; Auto takes it from his name.")]
        [SerializeField] PartyStroll.Temper m_Temper = PartyStroll.Temper.Auto;

        static readonly List<CompanionFollower> s_Party = new();
        static readonly List<Vector3> s_KeepClear = new();
        static float s_KeepClearTime = -1f;

        NavMeshAgent m_Agent;
        Mode m_Mode = Mode.Idle;
        Vector3 m_Destination;
        float m_LeadWaitDistance;
        float m_RepathTimer;
        PartyStroll m_Stroll;
        Vector3 m_HerLast;
        Vector3 m_HerVelocity;
        Vector3 m_Heading = Vector3.forward;
        Vector3 m_LookAt;
        bool m_WasPaused;
        bool m_SteppingOut;
        bool m_MakingWay;
        float m_MakingWayUntil;
        readonly List<Vector3> m_Others = new();

        public Mode CurrentMode => m_Mode;

        /// <summary>His run when sent somewhere at a run (Toto's is a small dog's, 3.5 m/s: the user, 2026-10-30).</summary>
        float RunSpeed => Mathf.Min(m_RunSpeed, m_Stroll.MaxRun);

        /// <summary>His fastest, catching up with her (Toto 4.5 m/s for a short burst).</summary>
        float CatchSpeed => Mathf.Min(m_RunSpeed, m_Stroll.CatchRun);
        public NavMeshAgent Agent => m_Agent;

        /// <summary>How wide he strolls round her while following: 1 the full circle, 0 the old tight follow.</summary>
        public float Spread { get; set; } = 1f;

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

        void Awake()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            var temper = m_Temper == PartyStroll.Temper.Auto ? PartyStroll.FromName(name) : m_Temper;
            m_Stroll = new PartyStroll(temper, GetInstanceID());
        }

        void OnEnable() => s_Party.Add(this);

        void OnDisable() => s_Party.Remove(this);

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
            if (target != null)
            {
                // She is no agent, so the companions' avoidance cannot see her: a small obstacle (not
                // carving the mesh) makes them step round her instead of brushing through.
                if (!target.TryGetComponent<NavMeshObstacle>(out _) && !target.TryGetComponent<NavMeshAgent>(out _))
                {
                    var obstacle = target.gameObject.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Capsule;
                    obstacle.radius = 0.4f;
                    obstacle.height = 1.6f;
                    obstacle.center = new Vector3(0f, 0.8f, 0f);
                    obstacle.carving = false;
                }
                m_HerLast = target.position;
                var forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
                if (forward.sqrMagnitude > 0.01f)
                    m_Heading = forward.normalized;
            }
        }

        public void MoveTo(Vector3 destination, bool run)
        {
            m_Mode = Mode.MoveTo;
            m_Destination = destination;
            m_Agent.isStopped = false;
            m_Agent.stoppingDistance = 0.2f;
            m_Agent.speed = run ? RunSpeed : m_WalkSpeed;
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
            m_Agent.speed = RunSpeed;
        }

        public void Stay()
        {
            m_Mode = Mode.Idle;
            IsWaiting = false;
            if (m_Agent.isOnNavMesh)
            {
                m_Agent.isStopped = false;
                m_Agent.ResetPath();
            }
        }

        void Update()
        {
            if (m_Mode == Mode.Follow && m_Target != null)
                TrackHer();
            if (!m_Agent.enabled || !m_Agent.isOnNavMesh)
                return;

            m_RepathTimer -= Time.deltaTime;
            bool repath = m_RepathTimer <= 0f;
            if (repath)
                m_RepathTimer = m_RepathInterval;

            switch (m_Mode)
            {
                case Mode.Follow:
                    if (MakeWayForHer())
                        break;
                    if (StepOutOfHerWay(repath))
                        break;
                    if (Spread > 0.01f)
                        UpdateStroll(repath);
                    else
                        UpdateFollow(repath);
                    break;
                case Mode.Lead:
                    UpdateLead(repath);
                    break;
            }
        }

        /// <summary>Her speed and heading, smoothed (the heading stays put while she stands).</summary>
        void TrackHer()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            var moved = m_Target.position - m_HerLast;
            moved.y = 0f;
            m_HerLast = m_Target.position;
            m_HerVelocity = Vector3.Lerp(m_HerVelocity, moved / dt, Mathf.Clamp01(dt * 4f));
            if (m_HerVelocity.magnitude > 0.5f)
                m_Heading = Vector3.Slerp(m_Heading, m_HerVelocity.normalized, Mathf.Clamp01(dt * 2.5f)).normalized;
        }

        void UpdateStroll(bool repath)
        {
            if (m_Target == null)
                return;
            float herSpeed = m_HerVelocity.magnitude;
            if (repath)
            {
                m_Others.Clear();
                foreach (var other in s_Party)
                    if (other != this && other.m_Mode == Mode.Follow && other.isActiveAndEnabled)
                        m_Others.Add(other.m_Stroll.Goal);
                m_Stroll.Tick(Time.time, m_Target.position, m_Heading, herSpeed, transform.position, m_Others, KeepClear(),
                    p => NavMesh.SamplePosition(p, out _, 1.2f, NavMesh.AllAreas), Mathf.Clamp01(Spread));
            }

            bool paused = m_Stroll.Current == PartyStroll.Gait.Pause;
            if (paused)
            {
                if (!m_WasPaused)
                {
                    // Something to look at while he stands: her, the way ahead, or off to one side.
                    float roll = Random.value;
                    var side = Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * m_Heading;
                    m_LookAt = roll < 0.35f ? m_Target.position : transform.position + (roll < 0.65f ? m_Heading : side) * 5f;
                }
                m_Agent.isStopped = true;
                FaceTowards(m_LookAt, 120f);
            }
            else
            {
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.4f;
                m_Agent.speed = m_Stroll.Speed(herSpeed, m_RunSpeed);
                if (repath && NavMesh.SamplePosition(m_Stroll.Goal, out var hit, 2f, NavMesh.AllAreas))
                    m_Agent.SetDestination(hit.position);
            }
            m_WasPaused = paused;
        }

        /// <summary>Every live interaction point (doors included), refreshed once a second for the whole party.</summary>
        static List<Vector3> KeepClear()
        {
            if (Time.time - s_KeepClearTime < 1f && s_KeepClearTime >= 0f)
                return s_KeepClear;
            s_KeepClearTime = Time.time;
            s_KeepClear.Clear();
            foreach (var point in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
                if (point.isActiveAndEnabled)
                    s_KeepClear.Add(point.transform.position);
            return s_KeepClear;
        }

        /// <summary>
        /// Never under her feet: she walks through companions, so she can end up standing on him, and then
        /// her obstacle and his avoidance push him to and fro on the spot (the user, 2026-10-29: Toto stuck
        /// flickering under her skirt). Closer than 0.6 m he walks out to 1.2 m on his own side (beside her
        /// if he is right on top of her) and keeps on until he is 1.1 m clear. True while he does.
        /// </summary>
        /// <summary>
        /// She is walking at him: he steps to the side of her line at a jog (PartyStroll.MakeWay), on the
        /// NavMesh, the other side if his own is not walkable. True while he does (and for 0.4 s after, so he
        /// does not turn straight back into her path).
        /// </summary>
        bool MakeWayForHer()
        {
            if (m_Target == null)
                return false;
            if (PartyStroll.MakeWay(m_Target.position, m_HerVelocity, transform.position, out var aside, out float speed))
            {
                if (!NavMesh.SamplePosition(aside, out var hit, 1f, NavMesh.AllAreas))
                {
                    // His side is not walkable: the mirror point across her line.
                    var mirror = m_Target.position + Vector3.Reflect(aside - m_Target.position, Vector3.Cross(Vector3.up, m_HerVelocity.normalized));
                    if (!NavMesh.SamplePosition(mirror, out hit, 1f, NavMesh.AllAreas))
                        return false;
                }
                m_MakingWay = true;
                m_MakingWayUntil = Time.time + 0.4f;
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.1f;
                m_Agent.speed = Mathf.Min(speed, CatchSpeed);
                m_Agent.SetDestination(hit.position);
                return true;
            }
            if (m_MakingWay && Time.time < m_MakingWayUntil)
                return true;
            m_MakingWay = false;
            return false;
        }

        bool StepOutOfHerWay(bool repath)
        {
            if (m_Target == null)
                return false;
            var away = transform.position - m_Target.position;
            away.y = 0f;
            float distance = away.magnitude;
            if (!m_SteppingOut && distance >= 0.6f)
                return false;
            if (m_SteppingOut && distance > 1.1f)
            {
                m_SteppingOut = false;
                return false;
            }
            m_SteppingOut = true;
            m_Agent.isStopped = false;
            m_Agent.stoppingDistance = 0.1f;
            m_Agent.speed = Mathf.Max(m_WalkSpeed, 1.6f);
            if (repath)
            {
                var side = Vector3.Cross(Vector3.up, m_Heading);
                var out1 = distance > 0.15f ? away / distance : side;
                foreach (var direction in new[] { out1, -side, side, -m_Heading })
                    if (NavMesh.SamplePosition(m_Target.position + direction * 1.2f, out var hit, 0.8f, NavMesh.AllAreas)
                        && Vector3.Distance(hit.position, m_Target.position) > 0.9f)
                    {
                        m_Agent.SetDestination(hit.position);
                        break;
                    }
            }
            return true;
        }

        void UpdateFollow(bool repath)
        {
            if (m_Target == null)
                return;

            float distance = Vector3.Distance(transform.position, m_Target.position);
            if (distance > m_FollowDistance)
            {
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.3f;
                m_Agent.speed = distance > m_CatchUpDistance ? CatchSpeed : m_WalkSpeed;
                if (repath)
                {
                    // A step short of her, on his side of her: never her own feet.
                    var toHim = transform.position - m_Target.position;
                    toHim.y = 0f;
                    var spot = m_Target.position + (toHim.sqrMagnitude > 0.01f ? toHim.normalized : -m_Heading) * m_FollowDistance * 0.8f;
                    m_Agent.SetDestination(NavMesh.SamplePosition(spot, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : spot);
                }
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
                FaceTowards(m_Target.position, 360f);
                return;
            }

            if (repath)
                m_Agent.SetDestination(m_Destination);
        }

        void FaceTowards(Vector3 point, float degreesPerSecond)
        {
            var flat = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), degreesPerSecond * Time.deltaTime);
        }
    }
}
