using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// A figure looking at whoever it is talking to (N-61; the user, 2026-11-04: 「他们就必须面对面聊天」): the body turns
    /// to them when it stands free, and after the Animator has posed it the head and neck turn on top of that pose, so an idle
    /// or a hung head stays. Added at run time by the directors' TalkStage; nothing to place in a scene. The body
    /// is left alone while the figure walks, rides, hangs, or has its agent off (on a pole, rusted, on the raft): the head
    /// still turns. Something with no Animator (a voice, a pair of eyes) is only ever looked at.
    /// </summary>
    [DefaultExecutionOrder(2100)]
    public class TalkFacing : MonoBehaviour
    {
        const float k_TurnSpeed = 170f;         // degrees a second at full turn; it eases into the last of it
        const float k_SettledAt = 3f;           // degrees: a turn stops here
        const float k_MovingAbove = 0.25f;      // m/s: walking, so its walk owns its heading
        const float k_FadeSeconds = 0.35f;
        public const float k_YawLimit = 65f, k_PitchLimit = 25f;
        const float k_TooFarRound = 130f;       // behind it, so the head stays forward until the body has turned
        const float k_NeckShare = 0.3f;
        const float k_AttendLimit = 75f;        // degrees the neck takes back from a swing that carries the whole body round

        Transform m_LookAt;
        Vector3 m_Eye;
        bool m_Attending, m_HasFace;
        Vector3 m_AttendTo, m_Face;
        float m_AttendWeight;
        bool m_TurnBody, m_Turning;
        float m_TurnFrom;
        Transform m_Head, m_Neck;
        bool m_Found, m_Figure;
        float m_Weight, m_Speed;
        Vector3 m_LastAt;
        NavMeshAgent m_Agent;
        LadderCling m_Ladder;
        HangFromGrip m_Hang;

        public Transform Head { get { Find(); return m_Head; } }

        /// <summary>It has an Animator or walks: something that can turn. False: only a place to look at.</summary>
        public bool IsFigure { get { Find(); return m_Figure; } }

        /// <summary>Where someone looking at it looks.</summary>
        public Vector3 EyePoint { get { Find(); return m_Head != null ? m_Head.position : transform.position; } }

        public static TalkFacing Of(Transform who)
        {
            if (who == null)
                return null;
            return who.TryGetComponent<TalkFacing>(out var facing) ? facing : who.gameObject.AddComponent<TalkFacing>();
        }

        /// <summary>Looks at <paramref name="at"/>; with <paramref name="turnBody"/> the body comes round too when it is more than <paramref name="turnFrom"/> degrees off.</summary>
        public void Look(Transform at, bool turnBody, float turnFrom = 12f)
        {
            m_LookAt = at;
            m_TurnBody = turnBody;
            m_TurnFrom = turnFrom;
        }

        public void Stop()
        {
            m_LookAt = null;
            m_TurnBody = false;
            m_Turning = false;
        }

        /// <summary>
        /// The exception to looking at whoever talks (N-132, the user, 2026-11-05: the Tin Woodman chopping a tree looked at the others): whoever is doing
        /// something looks at what they are doing until <see cref="EndAttend"/>. Talk goes on setting its Look underneath and takes over after. Unlike
        /// a talk's turn, measured from the body, this is measured from where the animated head really points: the chop swings his body and head 80
        /// degrees round, and he keeps his eyes on the wood.
        /// </summary>
        public void Attend(Vector3 point)
        {
            m_Attending = true;
            m_HasFace = false;
            m_AttendTo = point;
        }

        public void EndAttend() => m_Attending = false;

        void Find()
        {
            if (m_Found)
                return;
            m_Found = true;
            var animator = GetComponentInChildren<Animator>(true);
            m_Agent = GetComponent<NavMeshAgent>();
            m_Ladder = GetComponent<LadderCling>();
            m_Hang = GetComponent<HangFromGrip>();
            m_Figure = animator != null || m_Agent != null;
            if (animator != null && animator.isHuman)
            {
                m_Head = animator.GetBoneTransform(HumanBodyBones.Head);
                m_Neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            }
            if (m_Head == null && animator != null)
                m_Head = FindHead(animator.transform);
            if (m_Head != null && m_Neck == null && m_Head.parent != null && m_Head.parent.name.ToLowerInvariant().Contains("neck"))
                m_Neck = m_Head.parent;
            m_LastAt = transform.position;
        }

        /// <summary>A generic rig's head: the shallowest bone named so that isn't an end joint.</summary>
        public static Transform FindHead(Transform root)
        {
            Transform best = null;
            int bestDepth = int.MaxValue;
            foreach (var bone in root.GetComponentsInChildren<Transform>(true))
            {
                var name = bone.name.ToLowerInvariant();
                if (!name.Contains("head") || name.Contains("end") || name.Contains("top") || bone.GetComponent<Renderer>() != null)
                    continue;
                int depth = 0;
                for (var p = bone; p != root && p != null; p = p.parent)
                    depth++;
                if (depth < bestDepth)
                {
                    bestDepth = depth;
                    best = bone;
                }
            }
            return best;
        }

        bool BodyIsFree
        {
            get
            {
                if (m_Speed > k_MovingAbove)
                    return false;
                if (m_Agent != null && !m_Agent.isActiveAndEnabled)
                    return false;
                if ((m_Ladder != null && m_Ladder.isActiveAndEnabled) || (m_Hang != null && m_Hang.isActiveAndEnabled))
                    return false;
                // Carried: on the Lion's back, in someone's arms.
                return transform.parent == null || (transform.parent.GetComponentInParent<Animator>() == null && transform.parent.GetComponentInParent<NavMeshAgent>() == null);
            }
        }

        void Update()
        {
            Find();
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            var moved = transform.position - m_LastAt;
            moved.y = 0f;
            m_LastAt = transform.position;
            m_Speed = Mathf.Lerp(m_Speed, moved.magnitude / dt, Mathf.Clamp01(dt * 8f));

            if (!m_Figure || !m_TurnBody || m_LookAt == null || m_Attending || !BodyIsFree)
            {
                m_Turning = false;
                return;
            }
            var flat = Vector3.ProjectOnPlane(m_LookAt.position - transform.position, Vector3.up);
            if (flat.sqrMagnitude < 0.01f)
                return;
            var to = Quaternion.LookRotation(flat);
            float off = Quaternion.Angle(transform.rotation, to);
            if (off > m_TurnFrom)
                m_Turning = true;
            else if (off < k_SettledAt)
                m_Turning = false;
            if (m_Turning)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, to, k_TurnSpeed * Mathf.Clamp01(off / 45f + 0.2f) * dt);
        }

        void LateUpdate()
        {
            if (!m_Figure || m_Head == null)
                return;
            // The head as the Animator has just posed it, before any turn on top: which of its axes is his face, at the start of the action.
            if (m_Attending && !m_HasFace)
            {
                m_Face = m_Head.InverseTransformDirection(transform.forward);
                m_HasFace = true;
            }
            Talk();
            m_AttendWeight = Mathf.MoveTowards(m_AttendWeight, m_Attending ? 1f : 0f, Time.deltaTime / k_FadeSeconds);
            if (m_AttendWeight <= 0f || !m_HasFace)
                return;
            var turn = Quaternion.FromToRotation(m_Head.TransformDirection(m_Face), m_AttendTo - m_Head.position);
            turn = Quaternion.RotateTowards(Quaternion.identity, turn, k_AttendLimit);
            float weight = Mathf.SmoothStep(0f, 1f, m_AttendWeight);
            if (m_Neck != null)
                m_Neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, k_NeckShare * weight) * m_Neck.rotation;
            m_Head.rotation = Quaternion.Slerp(Quaternion.identity, turn, (m_Neck != null ? 1f - k_NeckShare : 1f) * weight) * m_Head.rotation;
        }

        void Talk()
        {
            if (m_LookAt != null)
                m_Eye = m_LookAt.TryGetComponent<TalkFacing>(out var other) ? other.EyePoint : m_LookAt.position;
            bool can = !m_Attending && m_LookAt != null && m_LookAt.gameObject.activeInHierarchy && Solve(m_Eye - m_Head.position, transform, out _);
            m_Weight = Mathf.MoveTowards(m_Weight, can ? 1f : 0f, Time.deltaTime / k_FadeSeconds);
            if (m_Weight <= 0f)
                return;
            Solve(m_Eye - m_Head.position, transform, out var delta);
            float w = Mathf.SmoothStep(0f, 1f, m_Weight);
            if (m_Neck != null)
            {
                m_Neck.rotation = Quaternion.Slerp(Quaternion.identity, delta, k_NeckShare * w) * m_Neck.rotation;
                m_Head.rotation = Quaternion.Slerp(Quaternion.identity, delta, (1f - k_NeckShare) * w) * m_Head.rotation;
            }
            else
                m_Head.rotation = Quaternion.Slerp(Quaternion.identity, delta, w) * m_Head.rotation;
        }

        /// <summary>
        /// The turn to lay over the animated head, measured from the body's own forward so the pose under it stays; held to what
        /// a neck can do. False when the target is too far round behind (the head then rests).
        /// </summary>
        public static bool Solve(Vector3 toTarget, Transform body, out Quaternion delta)
        {
            delta = Quaternion.identity;
            if (toTarget.sqrMagnitude < 0.0001f)
                return false;
            var local = body.InverseTransformDirection(toTarget.normalized);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > k_TooFarRound)
                return false;
            var aimed = Quaternion.Euler(-Mathf.Clamp(pitch, -k_PitchLimit, k_PitchLimit), Mathf.Clamp(yaw, -k_YawLimit, k_YawLimit), 0f) * Vector3.forward;
            delta = Quaternion.FromToRotation(body.forward, body.TransformDirection(aimed));
            return true;
        }
    }
}
