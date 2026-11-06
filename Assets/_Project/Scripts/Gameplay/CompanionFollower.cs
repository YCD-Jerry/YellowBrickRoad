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
    /// All but Toto walk on the wider <see cref="WalkerMesh"/>. Lost (too far, or no way to her), he is brought
    /// up where the camera can't see it happen. Dorothy can't shove him: <see cref="ClipHerStep"/>.
    /// While she walks a road he walks it with her (<see cref="UpdateRoadWalk"/>). Shaking on the spot is noticed within a
    /// second and stopped (<see cref="ResolveShaking"/>).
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
        NavMeshQueryFilter m_Filter;
        Camera m_Camera;
        readonly Plane[] m_View = new Plane[6];
        float m_ViewFrame = -1f;
        float m_UnseenFor;
        float m_StuckFor;
        Vector3 m_LastSpot;
        float m_LostCheck;
        Vector3 m_EdgePush;
        float m_EdgeRestUntil;
        float m_PressedAt = -10f;
        float m_PressedFor;
        Vector3 m_PressedStep;
        Vector3 m_PressedFrom;
        bool m_LetHerThrough;
        float m_GivingWayUntil = -10f;
        RoadPath m_Road;
        float m_OnRoadFor, m_OffRoadFor, m_StoodFor;
        bool m_RoadWalking;
        readonly JitterWatch m_Shaking = new();
        float m_CalmUntil = -10f, m_LastShaking = -10f;
        bool m_Calming;

        public Mode CurrentMode => m_Mode;

        /// <summary>Everyone walking on an agent just now.</summary>
        public static IReadOnlyList<CompanionFollower> Party => s_Party;

        /// <summary>One of the party, not a townsman who happens to walk the same way.</summary>
        public bool IsCompanion => PartyStroll.IsCompanionName(name);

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
            UseOwnMesh(temper);
        }

        /// <summary>
        /// Everyone but Toto on the walkers' mesh, set here so no scene needs rebuilding. The smaller give way to the
        /// larger in the agents' own avoidance (Unity's is reciprocal velocity obstacles already, so no RVO library).
        /// </summary>
        void UseOwnMesh(PartyStroll.Temper temper)
        {
            m_Agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            m_Agent.avoidancePriority = temper switch
            {
                PartyStroll.Temper.Lively => 70,
                PartyStroll.Temper.Roamer => 50,
                PartyStroll.Temper.Steady => 45,
                _ => 30,
            };
            if (temper != PartyStroll.Temper.Lively && WalkerMesh.Exists)
            {
                bool on = m_Agent.enabled;
                m_Agent.enabled = false;
                m_Agent.agentTypeID = WalkerMesh.k_TypeId;
                m_Agent.enabled = on;
            }
            m_Filter = new NavMeshQueryFilter { agentTypeID = m_Agent.agentTypeID, areaMask = NavMesh.AllAreas };
        }

        void OnEnable() => s_Party.Add(this);

        void OnDisable() => s_Party.Remove(this);

        void Start()
        {
            SnapToNavMesh();
            GiveSteps();
        }

        /// <summary>
        /// The Scarecrow's straw, the Tin Woodman's joints and the Lion's pads (docs/audio/sfx_gaps_20261106.md, P0 #2). Added here,
        /// not in every Builder, and only where the scene has the clips, so a scene built before them sounds as it did.
        /// </summary>
        void GiveSteps()
        {
            if (TryGetComponent<Audio.Footsteps>(out _))
                return;
            string lower = name.ToLowerInvariant();
            string sound = lower.Contains("scarecrow") ? "SFX-120" : lower.Contains("tin") ? "SFX-121" : lower.Contains("lion") ? "SFX-122" : null;
            if (sound == null || !Audio.AudioDirector.Has(sound))
                return;
            bool lion = sound == "SFX-122";
            gameObject.AddComponent<Audio.Footsteps>().Configure(sound, sound, lion ? 0.9f : 0.62f, lion ? 0.5f : 0.4f);
        }

        /// <summary>
        /// His agent is on and standing on a NavMesh: only then may it be stopped, started or sent anywhere (on the
        /// big map agents stay off until their tile's NavMesh is baked; Unity throws "Resume can only be called on
        /// an active agent that has been placed on a NavMesh"). Orders given before then are kept and carried
        /// out by Update once he is on it.
        /// </summary>
        bool Walkable => m_Agent.isActiveAndEnabled && m_Agent.isOnNavMesh;

        public void SnapToNavMesh()
        {
            if (m_Agent.isActiveAndEnabled && NavMesh.SamplePosition(transform.position, out var hit, 3f, m_Filter))
                m_Agent.Warp(hit.position);
        }

        public void Follow(Transform target)
        {
            m_InTalk = false;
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
            m_InTalk = false;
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
            m_InTalk = false;
            m_Mode = Mode.Lead;
            m_Destination = destination;
            m_Target = waitFor;
            m_LeadWaitDistance = waitDistance;
            m_Agent.stoppingDistance = 0.3f;
            m_Agent.speed = RunSpeed;
        }

        public void Stay()
        {
            m_InTalk = false;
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

            if (Time.time < m_CalmUntil)
            {
                m_Calming = true;
                m_Agent.isStopped = true;
                return;
            }
            if (m_Calming)
            {
                m_Calming = false;
                m_Agent.isStopped = false;
                if (m_Mode == Mode.MoveTo && !HasArrived)
                    m_Agent.SetDestination(m_Destination);
            }

            if (GiveWay(repath))
                return;
            if (m_InTalk)
            {
                UpdateTalk(repath);
                return;
            }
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
                m_RoadWalking = WalkingTheRoad(herSpeed);
            if (m_RoadWalking && m_Road != null)
            {
                UpdateRoadWalk(repath, herSpeed);
                return;
            }
            if (repath)
            {
                m_Others.Clear();
                foreach (var other in s_Party)
                    if (other != this && other.m_Mode == Mode.Follow && other.isActiveAndEnabled)
                        m_Others.Add(other.m_Stroll.Goal);
                m_Stroll.Tick(Time.time, m_Target.position, m_Heading, herSpeed, transform.position, m_Others, KeepClear(),
                    ClearLine, InView, Mathf.Clamp01(Spread));
                WatchForLost();
            }

            bool paused = m_Stroll.Current == PartyStroll.Gait.Pause;
            if (paused)
                StandAndLook();
            else
            {
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.4f;
                m_Agent.speed = m_Stroll.Speed(herSpeed, m_RunSpeed);
                if (repath && NavMesh.SamplePosition(KeptOut(m_Stroll.Goal), out var hit, 2f, m_Filter))
                    m_Agent.SetDestination(OffEdge(KeptOut(hit.position)));
            }
            m_WasPaused = paused;
        }

        void StandAndLook()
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

        // ---- Round whoever is talking (N-51) ----

        /// <summary>Near a talk means this close and no closer than the ring (m); the user: 「不一定要靠太近，但不能太远」.</summary>
        public const float k_TalkNear = 3f, k_TalkFar = 5f;
        /// <summary>How long a walk over may be (m); across a gulf or a river he stays where he is.</summary>
        const float k_TalkWalkLimit = 30f;
        /// <summary>He stays this far from the others in the ring, and from the camera's line to the talk (m).</summary>
        const float k_TalkSpacing = 1.7f, k_TalkCameraClear = 1.3f;

        bool m_InTalk, m_TalkWalking;
        Vector3 m_TalkSpot;

        /// <summary>
        /// A conversation is on round <paramref name="hub"/>: he stops strolling and, if he is far off or between the camera
        /// and the talk, walks to a free place in the ring. Only standing about or following; a director's walk carries on.
        /// His place is added to <paramref name="taken"/>. Whatever the director tells him next ends this.
        /// </summary>
        public bool TalkGather(Vector3 hub, List<Vector3> taken)
        {
            if (!Walkable || (m_Mode != Mode.Follow && m_Mode != Mode.Idle))
                return false;
            m_InTalk = true;
            m_TalkWalking = false;
            m_Agent.isStopped = true;
            var here = transform.position;
            float now = Vector3.ProjectOnPlane(here - hub, Vector3.up).magnitude;
            if (now <= k_TalkFar && !OnCameraLine(here, hub) && !Crowding(here, taken))
            {
                taken.Add(here);
                return true;
            }
            if (TalkSpot(hub, taken, out var spot))
            {
                m_TalkSpot = spot;
                m_TalkWalking = true;
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.2f;
                m_Agent.speed = Vector3.Distance(here, spot) > 8f ? RunSpeed : m_WalkSpeed;
                m_Agent.SetDestination(spot);
                taken.Add(spot);
            }
            else
                taken.Add(here);
            return true;
        }

        public void TalkRelease()
        {
            if (!m_InTalk)
                return;
            m_InTalk = false;
            m_TalkWalking = false;
            if (!Walkable)
                return;
            m_Agent.isStopped = false;
            if (m_Mode == Mode.Idle)
                m_Agent.ResetPath();
        }

        void UpdateTalk(bool repath)
        {
            if (!m_TalkWalking)
            {
                m_Agent.isStopped = true;
                return;
            }
            if (Vector3.ProjectOnPlane(m_TalkSpot - transform.position, Vector3.up).magnitude <= 0.45f)
            {
                m_TalkWalking = false;
                m_Agent.isStopped = true;
            }
            else if (repath && !m_Agent.pathPending && !m_Agent.hasPath)
                m_Agent.SetDestination(m_TalkSpot);
        }

        /// <summary>The nearest free place in the ring he can walk to: on the mesh, reachable from the talk, not on the road or a point of interaction, out of the shot.</summary>
        bool TalkSpot(Vector3 hub, List<Vector3> taken, out Vector3 spot)
        {
            spot = default;
            float best = float.MaxValue;
            var points = KeepClear();
            var path = new NavMeshPath();
            for (float radius = k_TalkNear; radius <= k_TalkFar; radius += 1f)
                for (int i = 0; i < 16; i++)
                {
                    var wanted = hub + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * radius;
                    if (!NavMesh.SamplePosition(wanted, out var hit, 0.8f, m_Filter))
                        continue;
                    var at = hit.position;
                    if (OnCameraLine(at, hub) || Crowding(at, taken) || Vector3.ProjectOnPlane(ClearLine(hub, at) - at, Vector3.up).magnitude > 0.5f)
                        continue;
                    bool clear = true;
                    foreach (var point in points)
                        if (Vector3.ProjectOnPlane(at - point, Vector3.up).magnitude < PartyStroll.k_KeepClear)
                            clear = false;
                    if (!clear)
                        continue;
                    float cost = Vector3.ProjectOnPlane(at - transform.position, Vector3.up).magnitude;
                    foreach (var road in RoadPath.All)
                    {
                        road.Locate(at, out float across);
                        if (across <= road.HalfWidth)
                        {
                            cost += 4f;
                            break;
                        }
                    }
                    if (cost >= best || !NavMesh.CalculatePath(transform.position, at, m_Filter, path) || path.status != NavMeshPathStatus.PathComplete || PathLength(path) > k_TalkWalkLimit)
                        continue;
                    best = cost;
                    spot = at;
                }
            return best < float.MaxValue;
        }

        static float PathLength(NavMeshPath path)
        {
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
        }

        static bool Crowding(Vector3 at, List<Vector3> taken)
        {
            foreach (var other in taken)
                if (Vector3.ProjectOnPlane(at - other, Vector3.up).magnitude < k_TalkSpacing)
                    return true;
            return false;
        }

        /// <summary>Whether this spot is between the player's camera and the talk.</summary>
        bool OnCameraLine(Vector3 at, Vector3 hub)
        {
            if (m_Camera == null)
                m_Camera = Camera.main;
            if (m_Camera == null)
                return false;
            var a = hub;
            var line = Vector3.ProjectOnPlane(m_Camera.transform.position - hub, Vector3.up);
            var p = Vector3.ProjectOnPlane(at - a, Vector3.up);
            float along = line.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(p, line) / line.sqrMagnitude) : 0f;
            return along > 0f && (p - line * along).magnitude < k_TalkCameraClear;
        }

        // ---- On the road with her (N-14) ----

        /// <summary>She is on a road this near its edge (m).</summary>
        const float k_RoadMargin = 0.5f;
        /// <summary>On a road this long (s) and the party closes up; off it this long and they spread out again.</summary>
        const float k_RoadOnAfter = 0.4f, k_RoadOffAfter = 1f;
        /// <summary>She has stood this long (s): they are free to wander round her.</summary>
        const float k_RoadStandFor = 5f;
        /// <summary>He heads this many seconds of her walk past his place, so the agent never brakes for it.</summary>
        const float k_RoadLead = 0.8f;

        /// <summary>Whether he walks the road with her now; checks which road she is on, staying with the one she was on.</summary>
        bool WalkingTheRoad(float herSpeed)
        {
            RoadPath found = null;
            float best = float.MaxValue;
            foreach (var road in RoadPath.All)
            {
                road.Locate(m_Target.position, out float across);
                if (across > road.HalfWidth + k_RoadMargin)
                    continue;
                if (road == m_Road)
                    across -= 0.3f;
                if (across < best)
                {
                    best = across;
                    found = road;
                }
            }
            if (found != null)
            {
                m_OffRoadFor = 0f;
                m_OnRoadFor += m_RepathInterval;
                if (m_Road != null || m_OnRoadFor >= k_RoadOnAfter)
                    m_Road = found;
            }
            else
            {
                m_OnRoadFor = 0f;
                m_OffRoadFor += m_RepathInterval;
                if (m_OffRoadFor >= k_RoadOffAfter)
                    m_Road = null;
            }
            m_StoodFor = herSpeed > 0.4f ? 0f : m_StoodFor + m_RepathInterval;
            return m_Road != null && m_StoodFor < k_RoadStandFor;
        }

        /// <summary>The spot `across` metres off the road's middle, to its right, `along` metres along it; and which way the road runs there.</summary>
        Vector3 RoadSpot(float along, float across, out Vector3 forward)
        {
            forward = Vector3.ProjectOnPlane(m_Road.PointAt(along + 0.5f) - m_Road.PointAt(along - 0.5f), Vector3.up).normalized;
            return m_Road.PointAt(along) + Vector3.Cross(Vector3.up, forward) * across;
        }

        void UpdateRoadWalk(bool repath, float herSpeed)
        {
            if (repath)
            {
                var her = m_Target.position;
                float herAlong = m_Road.Locate(her, out _);
                float hisAlong = m_Road.Locate(transform.position, out _);
                var middle = RoadSpot(herAlong, 0f, out var forward);
                float herAcross = Vector3.Dot(Vector3.ProjectOnPlane(her - middle, Vector3.up), Vector3.Cross(Vector3.up, forward));
                int travel = Vector3.Dot(m_Heading, forward) >= 0f ? 1 : -1;
                m_Stroll.TickRoad(Time.time, herAlong, herAcross, travel, herSpeed, hisAlong, Vector3.ProjectOnPlane(transform.position - her, Vector3.up).magnitude, m_Road.HalfWidth);
                m_Stroll.SetGoal(RoadSpot(m_Stroll.RoadAlong, m_Stroll.RoadAcross, out _));
                WatchForLost();
                if (m_Stroll.Current != PartyStroll.Gait.Pause)
                {
                    m_Agent.isStopped = false;
                    m_Agent.stoppingDistance = 0.1f;
                    m_Agent.speed = m_Stroll.RoadSpeedNow(m_RunSpeed);
                    var ahead = PartyStroll.KeepOffPoints(RoadSpot(m_Stroll.RoadAlong + travel * herSpeed * k_RoadLead, m_Stroll.RoadAcross, out _), KeepClear());
                    if (NavMesh.SamplePosition(KeptOut(ahead), out var hit, 2f, m_Filter))
                        m_Agent.SetDestination(OffEdge(KeptOut(hit.position)));
                }
            }
            bool paused = m_Stroll.Current == PartyStroll.Gait.Pause;
            if (paused)
                StandAndLook();
            m_WasPaused = paused;
        }

        /// <summary>How far a straight walk on his mesh gets from `from` towards `to`; all the way if `from` is off the mesh.</summary>
        Vector3 ClearLine(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var start, 1.5f, m_Filter))
                return to;
            return NavMesh.Raycast(start.position, to, out var hit, m_Filter) ? hit.position : to;
        }

        /// <summary>Whether the player's camera has this spot in its frame (walls aside).</summary>
        bool InView(Vector3 point)
        {
            if (m_Camera == null)
                m_Camera = Camera.main;
            if (m_Camera == null)
                return true;
            if (m_ViewFrame != Time.frameCount)
            {
                m_ViewFrame = Time.frameCount;
                GeometryUtility.CalculateFrustumPlanes(m_Camera, m_View);
            }
            return GeometryUtility.TestPlanesAABB(m_View, new Bounds(point + Vector3.up * 0.8f, new Vector3(0.6f, 1.6f, 0.6f)));
        }

        /// <summary>Farther than this from her (m) he is lost, whatever the way back.</summary>
        const float k_LostDistance = 14f;
        /// <summary>A way back longer than this (m) counts as lost: he is on the far side of something.</summary>
        const float k_LostPath = 22f;
        /// <summary>Farther than this (m) with a way back half as long again, or none, he is lost too (the user: never far from her).</summary>
        const float k_FarBehind = 8f;
        /// <summary>How often the lost check runs (s).</summary>
        const float k_LostEvery = 0.25f;

        /// <summary>
        /// Out of her sight a while: a new spot. Too far, walled off or not moving at all: brought up beside her, in a
        /// place the camera can't see, and only while the camera can't see him leave (a stuck one goes anyway, late).
        /// </summary>
        void WatchForLost()
        {
            m_LostCheck += m_RepathInterval;
            if (m_LostCheck < k_LostEvery)
                return;
            float elapsed = m_LostCheck;
            m_LostCheck = 0f;
            var her = m_Target.position;
            float gap = Vector3.ProjectOnPlane(transform.position - her, Vector3.up).magnitude;

            bool blocked = Physics.Linecast(her + Vector3.up * 1.2f, transform.position + Vector3.up * 1.2f, out var seen, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && !seen.transform.IsChildOf(m_Target) && !seen.transform.IsChildOf(transform);
            m_UnseenFor = blocked ? m_UnseenFor + elapsed : 0f;
            if (m_UnseenFor > 2.5f)
            {
                m_UnseenFor = 0f;
                m_Stroll.PickSoon(Time.time);
            }

            bool going = m_Stroll.Current != PartyStroll.Gait.Pause;
            bool still = going && gap > 6f && (transform.position - m_LastSpot).sqrMagnitude < 0.04f;
            m_LastSpot = transform.position;
            m_StuckFor = still ? m_StuckFor + elapsed : 0f;

            bool longWay = !m_Agent.pathPending && m_Agent.hasPath
                && (m_Agent.pathStatus != NavMeshPathStatus.PathComplete || (m_Agent.remainingDistance > k_LostPath && !float.IsInfinity(m_Agent.remainingDistance)));
            bool roundabout = !m_Agent.pathPending && m_Agent.hasPath && gap > k_FarBehind
                && (m_Agent.pathStatus != NavMeshPathStatus.PathComplete || m_Agent.remainingDistance > gap * 1.5f);
            bool lost = gap > k_LostDistance || (longWay && gap > 6f) || roundabout || m_StuckFor > 2f;
            if (!lost || (InView(transform.position) && !blocked && m_StuckFor < 4f))
                return;
            if (BringUpUnseen(her))
                m_StuckFor = 0f;
        }

        /// <summary>He is put on a clear spot 4-7 m from her, outside the camera's frame. False if there is none just now.</summary>
        bool BringUpUnseen(Vector3 her)
        {
            float start = Random.value * 360f;
            for (float radius = 4f; radius <= 7f; radius += 1.5f)
                for (int i = 0; i < 12; i++)
                {
                    var offset = Quaternion.Euler(0f, start + i * 30f, 0f) * Vector3.forward * radius;
                    if (!NavMesh.SamplePosition(her + offset, out var hit, 1f, m_Filter) || InView(hit.position))
                        continue;
                    if (Vector3.ProjectOnPlane(ClearLine(her, hit.position) - hit.position, Vector3.up).sqrMagnitude > 0.1f)
                        continue;
                    m_Agent.Warp(hit.position);
                    return true;
                }
            return false;
        }

        // ---- She can't shove him (G-9) ----

        /// <summary>How long she may lean on him (s) before he lets her through: nobody is ever shut in by a companion.</summary>
        const float k_LeanLimit = 1.2f;

        /// <summary>His reach from his centre towards `direction`: his length along his body, his width across it.</summary>
        float Reach(Vector3 direction)
        {
            direction.y = 0f;
            float along = direction.sqrMagnitude > 1e-4f ? Vector3.Dot(direction.normalized, transform.forward) : 0f;
            return Mathf.Lerp(Mathf.Min(m_Agent.radius, m_Stroll.Body), m_Stroll.Body, along * along);
        }

        /// <summary>
        /// Her next step on the ground, stopped at any companion in her way and turned to slide round him: she leans,
        /// he steps aside (<see cref="GiveWay"/>), and she never moves him herself. Already overlapping (she was put
        /// there, or he lets her through) nothing is clipped, so she can always walk out.
        /// </summary>
        public static Vector3 ClipHerStep(Transform her, Vector3 step)
        {
            step.y = 0f;
            if (step.sqrMagnitude < 1e-8f)
                return step;
            foreach (var him in s_Party)
            {
                if (!him.m_Agent.isActiveAndEnabled || !him.m_Agent.isOnNavMesh || her.IsChildOf(him.transform) || him.transform.IsChildOf(her))
                    continue;
                var rel = her.position - him.transform.position;
                if (Mathf.Abs(rel.y) > 1.2f)
                    continue;
                rel.y = 0f;
                float need = PartyStroll.k_HerBody + him.Reach(rel);
                float now = rel.magnitude;
                if (him.m_LetHerThrough)
                {
                    if (now > need + 0.25f)
                        him.m_LetHerThrough = false;
                    continue;
                }
                if (now < need - 0.03f || now < 1e-3f || (rel + step).magnitude >= need)
                    continue;
                var outward = rel / now;
                float inward = -Vector3.Dot(step, outward);
                if (inward <= 0f)
                    continue;
                if (Time.time - him.m_PressedAt > 0.3f)
                    him.m_PressedFor = 0f;
                him.m_PressedFor += Time.deltaTime;
                him.m_PressedAt = Time.time;
                him.m_PressedStep = step;
                him.m_PressedFrom = her.position;
                if (him.m_PressedFor > k_LeanLimit)
                {
                    him.m_LetHerThrough = true;
                    continue;
                }
                step += outward * inward;
            }
            return step;
        }

        /// <summary>
        /// She is leaning on him: a few unhurried steps out of her way, to whichever side he is already on (ahead along
        /// her way if that side is walled). Standing about or strolling; a director's walk carries on. True while he is at it.
        /// </summary>
        bool GiveWay(bool repath)
        {
            if (m_Mode == Mode.MoveTo || m_Mode == Mode.Lead)
                return false;
            if (Time.time - m_PressedAt < 0.1f && Time.time >= m_GivingWayUntil)
            {
                var along = Vector3.ProjectOnPlane(m_PressedStep, Vector3.up).normalized;
                var side = Vector3.Cross(Vector3.up, along);
                var fromHer = transform.position - m_PressedFrom;
                if (Vector3.Dot(side, fromHer) < 0f)
                    side = -side;
                var spot = transform.position + side * 1.4f + along * 0.3f;
                if (!FreeToStep(spot))
                {
                    spot = transform.position - side * 1.4f + along * 0.3f;
                    if (!FreeToStep(spot))
                    {
                        spot = transform.position + along * 1.6f;
                        if (!FreeToStep(spot))
                            spot = transform.position;      // nowhere to go: she is let through (k_LeanLimit)
                    }
                }
                m_GivingWayUntil = Time.time + 0.9f;
                m_Agent.isStopped = false;
                m_Agent.stoppingDistance = 0.1f;
                m_Agent.speed = m_WalkSpeed;
                m_Agent.SetDestination(spot);
            }
            if (Time.time >= m_GivingWayUntil)
                return false;
            return true;
        }

        /// <summary>A clear walk from him, and no nearer to any door or interaction point once it is inside that one's room.</summary>
        bool FreeToStep(Vector3 spot)
        {
            if (Vector3.ProjectOnPlane(ClearLine(transform.position, spot) - spot, Vector3.up).magnitude > 0.6f)
                return false;
            foreach (var point in KeepClear())
            {
                float there = Vector3.ProjectOnPlane(spot - point, Vector3.up).magnitude;
                if (there < PartyStroll.k_KeepClear && there < Vector3.ProjectOnPlane(transform.position - point, Vector3.up).magnitude)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// A body wider than the mesh's margin (the Lion's) keeps that much farther from its edges: his path hugs them
        /// and the mesh only knows 0.36 m. Gently; if pushed back and forth in a narrow place he leaves off for a moment.
        /// </summary>
        void KeepOffEdges()
        {
            float extra = Mathf.Max(m_Agent.radius, m_Stroll.Body * 0.8f) - (m_Agent.agentTypeID == WalkerMesh.k_TypeId ? WalkerMesh.k_Radius : 0.2f);
            if (extra <= 0.01f || Time.time < m_EdgeRestUntil || !NavMesh.FindClosestEdge(transform.position, out var edge, m_Filter) || edge.distance >= extra)
                return;
            var away = Vector3.ProjectOnPlane(edge.normal, Vector3.up).normalized;
            if (Vector3.Dot(away, m_EdgePush) < -0.3f)
            {
                m_EdgeRestUntil = Time.time + 1f;
                m_EdgePush = Vector3.zero;
                return;
            }
            m_EdgePush = away;
            m_Agent.Move(away * Mathf.Min(extra - edge.distance, 0.8f * Time.deltaTime));
        }

        /// <summary>A spot as far from the mesh's edge as his body keeps (<see cref="KeepOffEdges"/>): a spot nearer than that has him pushed off it and walking back to it, over and over.</summary>
        Vector3 OffEdge(Vector3 spot)
        {
            float extra = Mathf.Max(m_Agent.radius, m_Stroll.Body * 0.8f) - (m_Agent.agentTypeID == WalkerMesh.k_TypeId ? WalkerMesh.k_Radius : 0.2f);
            if (extra <= 0.01f || !NavMesh.FindClosestEdge(spot, out var edge, m_Filter) || edge.distance >= extra)
                return spot;
            return spot + Vector3.ProjectOnPlane(edge.normal, Vector3.up).normalized * (extra - edge.distance + 0.05f);
        }

        // ---- Shaking on the spot (N-20) ----

        /// <summary>
        /// He has been shaking for a second: he stops dead, everything that was pushing him leaves off, and he is given
        /// somewhere else to be (or, on a director's walk that has all but got there, he has arrived). Shaking again soon
        /// after and the camera can't see him, he is brought up elsewhere; if it can, he stands a little longer.
        /// </summary>
        void ResolveShaking()
        {
            float now = Time.time;
            bool again = now - m_LastShaking < 5f;
            m_LastShaking = now;
            m_Shaking.Reset();
            m_CalmUntil = now + (again ? 2f : 1f);
            m_Agent.velocity = Vector3.zero;
            m_Agent.isStopped = true;
            bool unseen = !InView(transform.position);
#if UNITY_EDITOR
            Debug.Log($"[Companion] {name} shaking at {transform.position} in {m_Mode}, road {(m_RoadWalking ? "yes" : "no")}, {(again ? "again" : "first time")}");
#endif
            switch (m_Mode)
            {
                case Mode.Follow:
                    m_Stroll.PickSoon(now);
                    if (again && unseen && m_Target != null && !m_InTalk)
                        BringUpUnseen(m_Target.position);
                    break;
                case Mode.MoveTo:
                    float left = Vector3.ProjectOnPlane(m_Destination - transform.position, Vector3.up).magnitude;
                    if (left < 1.5f)
                    {
                        m_Destination = transform.position;
                        m_Agent.ResetPath();
                    }
                    else if (again && unseen && NavMesh.SamplePosition(m_Destination, out var hit, 2f, m_Filter))
                        m_Agent.Warp(hit.position);
                    break;
            }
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
            {
                m_Shaking.Reset();
                return;
            }
            KeepApart();
            if (Time.time >= m_CalmUntil && m_Shaking.Feed(Time.deltaTime, transform.position, transform.eulerAngles.y))
                ResolveShaking();
        }

        void KeepApart()
        {
            bool calm = Time.time < m_CalmUntil;
            KeepOffEveryone();
            if (m_Mode == Mode.Follow && !calm)
                KeepOffEdges();
            if (m_Target == null)
                return;
            // Riding (she sits on the Lion, or he is carried by her) or one above the other: not side by side.
            if (m_Target.IsChildOf(transform) || transform.IsChildOf(m_Target) || Mathf.Abs(m_Target.position.y - transform.position.y) > 1.2f)
                return;
            float need = PartyStroll.k_HerBody + Reach(transform.position - m_Target.position);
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
            if (short_ > 0.01f && !calm)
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
                    m_Agent.SetDestination(KeptOut(NavMesh.SamplePosition(spot, out var hit, 1.5f, m_Filter) ? hit.position : spot));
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
