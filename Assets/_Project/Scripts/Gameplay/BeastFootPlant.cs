using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Puts a four-legged beast's paws on the ground, after the animation: each paw held where it landed for as long as the cycle has it on the ground, so it does not slide, and
    /// lifted or lowered to the surface under it (the bricks' tops in play), by a two-bone solve of the leg's upper bones; the foot keeps the turn the animation gave it, and the body sinks
    /// when a leg is too short for a dip in the ground. Stands
    /// aside while the story holds the pose (BeastGait.Held, BeastLeapPose).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class BeastFootPlant : MonoBehaviour
    {
        const int k_NotFigures = ~(1 << 2);     // as FootGrounder
        const float k_Probe = 1.2f, k_Reach = 2.6f;
        const float k_MostDown = 0.16f, k_DownSpeed = 0.6f;     // m, m/s: how far and how fast the body sinks so a paw reaches a dip

        [System.Serializable]
        public class Leg
        {
            public Transform Upper, Lower, Foot, Tip;
            [Tooltip("Where in the walk cycle (0-1) this paw lands.")]
            public float Lands;
            [Tooltip("Height of Tip above the figure's root with the paw on the ground.")]
            public float StandingHeight;
            public bool Fore;
        }

        [SerializeField] Animator m_Animator;
        [SerializeField] Leg[] m_Legs;
        [Tooltip("Share of the cycle a paw is on the ground.")]
        [SerializeField] float m_OnGround = 0.65f;
        [Tooltip("A held paw this far (m) from where the animation has it is dragged after it, rather than the leg tearing.")]
        [SerializeField] float m_Release = 0.3f;

        class Hold
        {
            public bool Holding;
            public Vector3 At;
        }

        static readonly int k_Walk = Animator.StringToHash("Walk");

        BeastGait m_Gait;
        BeastLeapPose m_Pose;
        Hold[] m_Holds;
        Vector3 m_ModelRest;
        float m_BodyDown;

        public void Configure(Animator animator, Leg[] legs, float onGround)
        {
            m_Animator = animator;
            m_Legs = legs;
            m_OnGround = onGround;
        }

        void LateUpdate() => Step(Time.deltaTime);

        /// <summary>One frame's planting, after the animation (public for fixed-time checks in the editor).</summary>
        public void Step(float deltaTime)
        {
            if (m_Animator == null || m_Legs == null)
                return;
            if (m_Holds == null)
            {
                TryGetComponent(out m_Gait);
                TryGetComponent(out m_Pose);
                m_Holds = new Hold[m_Legs.Length];
                for (int i = 0; i < m_Holds.Length; i++)
                    m_Holds[i] = new Hold();
                m_ModelRest = m_Animator.transform.localPosition;
            }
            bool story = (m_Gait != null && m_Gait.Held) || (m_Pose != null && (m_Pose.Crouch != 0f || m_Pose.ForeReach != 0f || m_Pose.HindReach != 0f || m_Pose.ChestDip != 0f));
            if (story || m_Animator.speed <= 0f)
            {
                foreach (var hold in m_Holds)
                    hold.Holding = false;
                m_BodyDown = Mathf.MoveTowards(m_BodyDown, 0f, k_DownSpeed * deltaTime);
                m_Animator.transform.localPosition = m_ModelRest + Vector3.down * m_BodyDown;
                return;
            }
            var state = m_Animator.GetCurrentAnimatorStateInfo(0);
            bool walking = state.shortNameHash == k_Walk;
            float phase = Mathf.Repeat(state.normalizedTime, 1f);
            float short_ = 0f;
            for (int i = 0; i < m_Legs.Length; i++)
                short_ = Mathf.Max(short_, Plant(m_Legs[i], m_Holds[i], walking, phase));
            m_BodyDown = Mathf.MoveTowards(m_BodyDown, Mathf.Min(k_MostDown, short_ > 0f ? m_BodyDown + short_ : 0f), k_DownSpeed * deltaTime);
            m_Animator.transform.localPosition = m_ModelRest + Vector3.down * m_BodyDown;
        }

        /// <summary>Returns how far (m) the leg falls short of a paw that should be on the ground.</summary>
        float Plant(Leg leg, Hold hold, bool walking, float phase)
        {
            float since = Mathf.Repeat(phase - leg.Lands, 1f);
            bool onGround = !walking || since < m_OnGround;
            var tip = leg.Tip.position;
            float rootY = transform.position.y;
            float ground = Physics.Raycast(new Vector3(tip.x, rootY + k_Probe, tip.z), Vector3.down, out var hit, k_Reach, k_NotFigures, QueryTriggerInteraction.Ignore) ? hit.point.y : rootY;
            // The animation's height over the ground it was made on, laid over this ground.
            var target = new Vector3(tip.x, ground + leg.StandingHeight + Mathf.Max(0f, tip.y - rootY - leg.StandingHeight), tip.z);
            if (onGround)
            {
                if (!hold.Holding)
                {
                    hold.Holding = true;
                    hold.At = target;
                }
                var away = new Vector3(target.x - hold.At.x, 0f, target.z - hold.At.z);
                if (away.magnitude > m_Release)
                    hold.At += away - away.normalized * m_Release;
                target = new Vector3(hold.At.x, target.y, hold.At.z);
            }
            else
            {
                // Off the ground: from where it was held across to where the animation has it, in the first half of the swing.
                float swing = Mathf.Clamp01((since - m_OnGround) / (1f - m_OnGround) * 2f);
                float blend = Mathf.SmoothStep(0f, 1f, swing);
                if (blend < 1f && hold.Holding)
                {
                    target.x = Mathf.Lerp(hold.At.x, target.x, blend);
                    target.z = Mathf.Lerp(hold.At.z, target.z, blend);
                }
                else
                    hold.Holding = false;
            }
            var move = target - tip;
            if (move.sqrMagnitude < 0.000001f)
                return 0f;
            var foot = leg.Foot.position + move;
            float short_ = onGround ? Vector3.Distance(leg.Upper.position, foot) - Vector3.Distance(leg.Upper.position, leg.Lower.position) - Vector3.Distance(leg.Lower.position, leg.Foot.position) : 0f;
            Solve(leg.Upper, leg.Lower, leg.Foot, foot, leg.Fore ? -transform.forward : transform.forward);
            return Mathf.Max(0f, short_);
        }

        /// <summary>Brings the end bone to the target by turning the two above it, bending toward the pole. The end bone keeps its turn in the world.</summary>
        public static void Solve(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole)
        {
            var endRotation = end.rotation;
            var from = upper.position;
            float upperLength = Vector3.Distance(from, lower.position), lowerLength = Vector3.Distance(lower.position, end.position);
            var to = target - from;
            float reach = Mathf.Clamp(to.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            var direction = to.normalized;
            float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2f * reach);
            float out_ = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            var joint = from + direction * along + Vector3.ProjectOnPlane(pole, direction).normalized * out_;
            upper.rotation = Quaternion.FromToRotation(lower.position - from, joint - from) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, from + direction * reach - lower.position) * lower.rotation;
            end.rotation = endRotation;
        }
    }
}
