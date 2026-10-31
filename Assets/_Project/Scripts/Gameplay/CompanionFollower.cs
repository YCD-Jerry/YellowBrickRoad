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
        bool m_MovePending;
        float m_LeadWaitDistance;
        float m_RepathTimer;
        PartyStroll m_Stroll;
        Vector3 m_HerLast;
        Vector3 m_HerVelocity;
        Vector3 m_Heading = Vector3.forward;
        Vector3 m_LookAt;
        bool m_WasPaused;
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

        /// <summary>
        /// His agent is on and standing on a NavMesh: only then may it be stopped, started or sent anywhere (on the
        /// big map agents stay off until their tile's NavMesh is baked; Unity throws "Resume can only be called on
        /// an active agent that has been placed on a NavMesh"). Orders given before then are kept and carried
        /// out by Update once he is on it.
        /// </summary>
        bool Walkable => m_Agent.isActiveAndEnabled && m_Agent.isOnNavMesh;

        public void SnapToNavMesh()
        {
            if (m_Agent.isActiveAndEnabled && NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                m_Agent.Warp(hit.position);
        }

        public void Follow(Transform target)
        {
            m_Target = target;
            m_Mode = Mode.Follow;
            if (Walkable)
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
            m_Agent.stoppingDistance = 0.2f;
            m_Agent.speed = run ? RunSpeed : m_WalkSpeed;
            m_MovePending = !Walkable;
            if (!m_MovePending)
            {
                m_Agent.isStopped = false;
                m_Agent.SetDestination(destination);
            }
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
            if (Walkable)
            {
                m_Agent.isStopped = false;
                m_Agent.ResetPath();
            }
        }

        void Update()
        {
            if (m_Target != null)
                TrackHer();
            if (!Walkable)
                return;
            // Sent somewhere before he stood on a NavMesh: go now.
            if (m_MovePending && m_Mode == Mode.MoveTo)
            {
                m_Agent.isStopped = false;
                m_Agent.SetDestination(m_Destination);
            }
            m_MovePending = false;

            m_RepathTimer -= Time.deltaTime;
            bool repath = m_RepathTimer <= 0f;
            if (repath)
                m_RepathTimer = m_RepathInterval;

            switch (m_Mode)
            {
                case Mode.Follow:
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
                if (repath && NavMesh.SamplePosition(KeptOut(m_Stroll.Goal), out var hit, 2f, NavMesh.AllAreas))
                    m_Agent.SetDestination(KeptOut(hit.position));
            }
            m_WasPaused = paused;
        }

        /// <summary>A destination of his own, moved out of her circle and out from under her next 0.3 s of steps.</summary>
        Vector3 KeptOut(Vector3 point) => PartyStroll.KeepOut(point, m_Target.position, m_HerVelocity, PartyStroll.k_HerBody + m_Stroll.Body + 0.15f);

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
        /// He and she never overlap (the user, 2026-10-30: "they may come close, just never let Toto get stuck
        /// in Dorothy's legs"). She passes through companions' colliders (so none can block a door), so after
        /// both have moved each frame, if his circle and hers (her skirt) intersect he is pushed straight out
        /// from her centre until they just touch: ahead of her that carries him along her way, beside her it
        /// slides him half a step aside; along the NavMesh edge if the mesh stops him. Whatever his mode, while
        /// his agent walks him (a script carrying him, agent off, is left alone).
        /// </summary>
        void LateUpdate()
        {
            if (!m_Agent.enabled || !m_Agent.isOnNavMesh)
                return;
            KeepOffEveryone();
            if (m_Target == null)
                return;
            // Riding (she sits on the Lion, or he is carried by her) or one above the other: not side by side.
            if (m_Target.IsChildOf(transform) || transform.IsChildOf(m_Target) || Mathf.Abs(m_Target.position.y - transform.position.y) > 1.2f)
                return;
            float need = PartyStroll.k_HerBody + m_Stroll.Body;
            var corrected = PartyStroll.Separate(m_Target.position, transform.position, need, m_HerVelocity);
            var push = corrected - transform.position;
            push.y = 0f;
            if (push.sqrMagnitude < 1e-8f)
                return;
            m_Agent.Move(push);
            // The mesh edge stopped him (a wall, a fence): slide round her along it instead.
            var rel = transform.position - m_Target.position;
            rel.y = 0f;
            float short_ = need - rel.magnitude;
            if (short_ > 0.01f)
            {
                var along = Vector3.Cross(Vector3.up, rel.sqrMagnitude > 1e-4f ? rel.normalized : m_Heading);
                if (Vector3.Dot(along, m_HerVelocity) > 0f)
                    along = -along;
                m_Agent.Move(along * short_ * 1.5f);
            }
        }

        /// <summary>How far round him other characters are looked for (m).</summary>
        const float k_NearbyRadius = 1.5f;

        /// <summary>Added to another character's capsule for robes, skirts and arms (the capsule is the body only).</summary>
        const float k_ClothesMargin = 0.1f;

        static readonly Collider[] s_Nearby = new Collider[32];
        static readonly Dictionary<Collider, bool> s_IsCharacter = new();

        /// <summary>
        /// Nobody overlaps him either (the user, 2026-10-31, Toto under the Witch of the North's skirt: "nobody should
        /// ever overlap Toto"): every character near him (story figures, the Munchkins, the Witches, companions, any
        /// chapter's people) pushes him straight out of its circle, its capsule plus a margin for clothes. A character
        /// is a capsule or character controller on something with an Animator or a NavMeshAgent, so tree trunks,
        /// doors and zones are not. Her (his target) is left to the step after, which knows her skirt and pace;
        /// another companion moves half the way, as it does the other half.
        /// </summary>
        void KeepOffEveryone()
        {
            var centre = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(centre, k_NearbyRadius, s_Nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = s_Nearby[i];
                if (other == null || !IsCharacter(other))
                    continue;
                var them = other.transform;
                if (them.IsChildOf(transform) || transform.IsChildOf(them) || (m_Target != null && (them.IsChildOf(m_Target) || m_Target.IsChildOf(them))))
                    continue;
                float radius = (other is CapsuleCollider capsule ? capsule.radius : ((CharacterController)other).radius)
                    * Mathf.Max(Mathf.Abs(them.lossyScale.x), Mathf.Abs(them.lossyScale.z));
                var at = other.bounds.center;
                if (Mathf.Abs(other.bounds.min.y - transform.position.y) > 1.2f)
                    continue;
                float need = radius + k_ClothesMargin + m_Stroll.Body;
                var corrected = PartyStroll.Separate(at, transform.position, need, transform.forward);
                var push = corrected - transform.position;
                push.y = 0f;
                if (push.sqrMagnitude < 1e-8f)
                    continue;
                if (other.GetComponentInParent<CompanionFollower>() != null)
                    push *= 0.5f;
                m_Agent.Move(push);
            }
        }

        static bool IsCharacter(Collider collider)
        {
            if (s_IsCharacter.TryGetValue(collider, out bool known))
                return known;
            if (s_IsCharacter.Count > 512)
                s_IsCharacter.Clear();      // scenes and tiles come and go; destroyed colliders need not stay
            bool shaped = collider is CapsuleCollider || collider is CharacterController;
            bool alive = shaped && (collider.GetComponentInChildren<Animator>(true) != null || collider.GetComponentInParent<NavMeshAgent>() != null);
            s_IsCharacter[collider] = alive;
            return alive;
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
                    m_Agent.SetDestination(KeptOut(NavMesh.SamplePosition(spot, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : spot));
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
