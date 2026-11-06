using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// A four-legged Tripo beast (the Cowardly Lion, the Kalidahs; Chapter 4) with only a walk cycle so
    /// far (the Lion has an Idle too, WalkOrStand): the cycle's playback rate follows how fast the figure really moves (its agent when it walks
    /// itself, else how fast a script carries the root), held on its first frame when it stands and at
    /// most <see cref="m_MaxRate"/> times when it runs; stopping, it finishes the step, to a phase of the cycle
    /// where all four legs stand under it, so it never stands caught mid-stride. Until Idle and Run clips come this is the whole
    /// gait. The story turns an empty head pivot; after the animation that turn is laid onto the head bone.
    /// </summary>
    public class BeastGait : MonoBehaviour
    {
        [SerializeField] Animator m_Animator;
        [Tooltip("Travel speed (m/s) the walk cycle matches at 1x.")]
        [SerializeField] float m_WalkSpeed = 2f;
        [Tooltip("Fastest playback rate (running).")]
        [SerializeField] float m_MaxRate = 2.4f;
        [Tooltip("Below this (m/s) the beast stands: the cycle holds still.")]
        [SerializeField] float m_StandBelow = 0.15f;
        [SerializeField] float m_Damping = 0.15f;
        [Tooltip("The empty pivot the story turns (its rest is identity); null for none.")]
        [SerializeField] Transform m_HeadPivot;
        [SerializeField] Transform m_HeadBone;
        [Tooltip("Where in the cycle (0-1) its legs stand most nearly under it.")]
        [SerializeField] float[] m_StandPhases;

        static readonly int k_Walk = Animator.StringToHash("Walk"), k_Idle = Animator.StringToHash("Idle"), k_Run = Animator.StringToHash("Run"), k_Stalk = Animator.StringToHash("Stalk");

        [Tooltip("With a Run clip: travel speed (m/s) it matches at 1x.")]
        [SerializeField] float m_RunSpeed;
        [Tooltip("From this speed (m/s) it runs, and walks again a little below it.")]
        [SerializeField] float m_RunFrom;
        [Tooltip("With a Stalk clip: travel speed (m/s) it matches at 1x.")]
        [SerializeField] float m_StalkSpeed;

        NavMeshAgent m_Agent;
        int m_State;
        float m_Settled;
        Vector3 m_LastPosition;
        Transform m_LastCarrier;
        float m_Rate;
        Quaternion m_AnimatedHead, m_TurnedHead;
        bool m_Turned, m_Squared;

        public void Configure(Animator animator, float walkSpeed, Transform headPivot, Transform headBone)
        {
            m_Animator = animator;
            m_WalkSpeed = walkSpeed;
            m_HeadPivot = headPivot;
            m_HeadBone = headBone;
        }

        public void ConfigureStand(params float[] phases) => m_StandPhases = phases;

        public void ConfigureRun(float runSpeed, float runFrom)
        {
            m_RunSpeed = runSpeed;
            m_RunFrom = runFrom;
        }

        public void ConfigureStalk(float stalkSpeed) => m_StalkSpeed = stalkSpeed;

        /// <summary>Low on its belly (the Stalk clip) at whatever pace it goes, never quite still.</summary>
        public bool Stalking { get; set; }

        /// <summary>Held on its standing frame whatever the root does (a leap: BeastLeapPose has the legs).</summary>
        public bool Held { get; set; }

        /// <summary>What it stands on while that moves (a raft): its legs answer to how it moves on it, not to the ride (N-172).</summary>
        public Transform Carrier { get; set; }

        void Awake()
        {
            TryGetComponent(out m_Agent);
            m_LastPosition = transform.position;
        }

        void Update()
        {
            if (m_Animator == null)
                return;
            var here = Carrier != null ? Carrier.InverseTransformPoint(transform.position) : transform.position;
            float speed;
            if (m_Agent != null && m_Agent.enabled && m_Agent.isOnNavMesh)
                speed = m_Agent.velocity.magnitude;
            else
                speed = Time.deltaTime > 0f && Carrier == m_LastCarrier ? Vector3.Distance(here, m_LastPosition) / Time.deltaTime : 0f;
            m_LastPosition = here;
            m_LastCarrier = Carrier;
            if (m_Animator.runtimeAnimatorController != null && m_Animator.HasState(0, k_Idle))
            {
                WalkOrStand(speed);
                return;
            }
            float target = Held || speed < m_StandBelow ? 0f : Mathf.Clamp(speed / m_WalkSpeed, 0.5f, m_MaxRate);
            m_Rate = Held ? 0f : Mathf.MoveTowards(m_Rate, target, Time.deltaTime / Mathf.Max(0.01f, m_Damping));
            if (target > 0f)
                m_Squared = false;
            else if (!Held && !m_Squared && m_StandPhases != null && m_StandPhases.Length > 0 && m_Animator.runtimeAnimatorController != null)
            {
                // Stopped: a last slow step, up to the next phase where it stands square.
                float phase = Mathf.Repeat(m_Animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                foreach (float stand in m_StandPhases)
                    m_Squared |= Mathf.Abs(Mathf.DeltaAngle(phase * 360f, stand * 360f)) < 8f;
                if (!m_Squared)
                {
                    m_Rate = 0.9f;
                    m_Animator.speed = m_Rate;
                    return;
                }
                m_Rate = 0f;
            }
            m_Animator.speed = m_Rate;
        }

        /// <summary>With an Idle clip: walks, runs or stalks at the rate its speed asks, stands in Idle, and held, comes to Idle before it freezes, so it is never held mid-stride.</summary>
        void WalkOrStand(float speed)
        {
            int state = k_Idle;
            float rate = 1f;
            if (!Held && Stalking && m_StalkSpeed > 0f)
            {
                state = k_Stalk;
                rate = Mathf.Clamp(speed / m_StalkSpeed, 0.35f, 2.2f);
            }
            else if (!Held && speed >= m_StandBelow)
            {
                // A little either side of the change, so it does not flicker between them.
                bool run = m_RunSpeed > 0f && speed >= (m_State == k_Run ? m_RunFrom * 0.85f : m_RunFrom);
                state = run ? k_Run : k_Walk;
                rate = Mathf.Clamp(speed / (run ? m_RunSpeed : m_WalkSpeed), run ? 0.4f : 0.5f, m_MaxRate);
            }
            if (state != m_State)
            {
                // Walking into a run and back it keeps its place in the stride.
                bool stride = (state == k_Run && m_State == k_Walk) || (state == k_Walk && m_State == k_Run);
                float place = stride ? Mathf.Repeat(m_Animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f) : 0f;
                m_State = state;
                m_Settled = Time.time + 0.3f;
                m_Animator.speed = 1f;
                m_Animator.CrossFadeInFixedTime(state, state == k_Idle ? 0.3f : 0.15f, 0, 0f, place);
            }
            if (state == k_Idle)
            {
                m_Rate = 1f;
                m_Animator.speed = Held && Time.time >= m_Settled ? 0f : 1f;
            }
            else
            {
                m_Rate = Mathf.MoveTowards(m_Rate, rate, Time.deltaTime / Mathf.Max(0.01f, m_Damping));
                m_Animator.speed = m_Rate;
            }
        }

        void LateUpdate()
        {
            if (m_HeadPivot == null || m_HeadBone == null)
                return;
            // Standing, the cycle is held (speed 0) and the Animator stops writing the pose, so the bone
            // still holds last frame's turned rotation: start from the pose it last animated, never from
            // that, or the turn piles up every frame (the user, 2026-10-28: his head spun and his front
            // reared up when he bent it at Toto).
            var local = m_HeadBone.localRotation;
            if (m_Turned && local == m_TurnedHead)
                local = m_AnimatedHead;
            else
                m_AnimatedHead = local;
            // The pivot's turn, taken in its parent's frame, applied about the bone's own position.
            var parent = m_HeadPivot.parent != null ? m_HeadPivot.parent.rotation : Quaternion.identity;
            var turn = parent * m_HeadPivot.localRotation * Quaternion.Inverse(parent);
            var boneParent = m_HeadBone.parent != null ? m_HeadBone.parent.rotation : Quaternion.identity;
            m_HeadBone.rotation = turn * (boneParent * local);
            m_TurnedHead = m_HeadBone.localRotation;
            m_Turned = true;
        }
    }
}
