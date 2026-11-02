using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// A four-legged Tripo beast (the Cowardly Lion, the Kalidahs; Chapter 4) with only a walk cycle so
    /// far: the cycle's playback rate follows how fast the figure really moves (its agent when it walks
    /// itself, else how fast a script carries the root), held on its first frame when it stands and at
    /// most <see cref="m_MaxRate"/> times when it runs. Until Idle and Run clips come this is the whole
    /// gait. The story turns an empty head pivot; after the animation that turn is laid onto the head bone.
    /// </summary>
    public class BeastGait : MonoBehaviour
    {
        [SerializeField] Animator m_Animator;
        [Tooltip("Travel speed (m/s) the walk cycle matches at 1x.")]
        [SerializeField] float m_WalkSpeed = 2f;
        [Tooltip("Fastest playback rate (running).")]
        [SerializeField] float m_MaxRate = 1.6f;
        [Tooltip("Below this (m/s) the beast stands: the cycle holds still.")]
        [SerializeField] float m_StandBelow = 0.15f;
        [SerializeField] float m_Damping = 0.15f;
        [Tooltip("The empty pivot the story turns (its rest is identity); null for none.")]
        [SerializeField] Transform m_HeadPivot;
        [SerializeField] Transform m_HeadBone;

        NavMeshAgent m_Agent;
        Vector3 m_LastPosition;
        float m_Rate;
        Quaternion m_AnimatedHead, m_TurnedHead;
        bool m_Turned;

        public void Configure(Animator animator, float walkSpeed, Transform headPivot, Transform headBone)
        {
            m_Animator = animator;
            m_WalkSpeed = walkSpeed;
            m_HeadPivot = headPivot;
            m_HeadBone = headBone;
        }

        /// <summary>Held on its standing frame whatever the root does (a leap: BeastLeapPose has the legs).</summary>
        public bool Held { get; set; }

        void Awake()
        {
            TryGetComponent(out m_Agent);
            m_LastPosition = transform.position;
        }

        void Update()
        {
            if (m_Animator == null)
                return;
            float speed;
            if (m_Agent != null && m_Agent.enabled && m_Agent.isOnNavMesh)
                speed = m_Agent.velocity.magnitude;
            else
                speed = Time.deltaTime > 0f ? Vector3.Distance(transform.position, m_LastPosition) / Time.deltaTime : 0f;
            m_LastPosition = transform.position;
            float target = Held || speed < m_StandBelow ? 0f : Mathf.Clamp(speed / m_WalkSpeed, 0.5f, m_MaxRate);
            m_Rate = Held ? 0f : Mathf.MoveTowards(m_Rate, target, Time.deltaTime / Mathf.Max(0.01f, m_Damping));
            m_Animator.speed = m_Rate;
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
