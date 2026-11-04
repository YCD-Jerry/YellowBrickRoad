using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Puts a four-legged beast's paws on the ground, after the animation: each paw held where it landed for as long as the cycle has it on the ground, so it does not slide, and
    /// lifted or lowered to the surface under it (the bricks' tops in play), by a two-bone solve of the leg's upper bones; the foot keeps the turn the animation gave it, and the body sinks
    /// when a leg is too short for a dip in the ground, rides on the surface under the paws and tips with its slope. Stands
    /// aside while the story holds the pose (BeastGait.Held, BeastLeapPose).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class BeastFootPlant : MonoBehaviour
    {
        const int k_NotFigures = ~(1 << 2);     // as FootGrounder
        const float k_Probe = 1.2f, k_Reach = 2.6f;
        static readonly float[] k_ProbeX = { 0f, 0.08f, -0.08f, 0f, 0f }, k_ProbeZ = { 0f, 0f, 0f, 0.08f, -0.08f };
        const float k_MostUp = 0.15f, k_UpSpeed = 0.5f;     // the body rides on the surface under the paws (the bricks stand 6 cm over the ground a walker's root may be on)
        const float k_MostPitch = 16f, k_PitchSpeed = 45f;  // degrees, degrees/s: nose up a slope, down it, or the lower legs cannot reach
        const float k_MostDown = 0.16f, k_DownSpeed = 0.6f;     // m, m/s: how far and how fast the body sinks so a paw reaches a dip

        [System.Serializable]
        public class Leg
        {
            public Transform Upper, Lower, Foot, Tip;
            [Tooltip("Height of Tip above the figure's root with the paw on the ground.")]
            public float StandingHeight;
            public bool Fore;
        }

        /// <summary>A moving state's footfalls: in any other state all four paws are on the ground.</summary>
        [System.Serializable]
        public class Timing
        {
            public string State;
            [Tooltip("Share of the cycle a paw is on the ground.")]
            public float OnGround;
            [Tooltip("Where in the cycle (0-1) each leg's paw lands, in the order of the legs.")]
            public float[] Lands;
        }

        [SerializeField] Animator m_Animator;
        [SerializeField] Leg[] m_Legs;
        [SerializeField] Timing[] m_Timings;
        [Tooltip("A held paw this far (m) from where the animation has it is dragged after it, rather than the leg tearing.")]
        [SerializeField] float m_Release = 0.3f;

        class Hold
        {
            public bool Holding, Landed;
            public Vector3 At;
        }

        BeastGait m_Gait;
        BeastLeapPose m_Pose;
        Hold[] m_Holds;
        bool m_RestKnown;
        Vector3 m_ModelRest;
        float m_BodyDown, m_BodyUp, m_SurfaceSum, m_ForeSurface, m_HindSurface, m_BodyPitch;
        Quaternion m_ModelTurn;

        public void Configure(Animator animator, Leg[] legs, Timing[] timings)
        {
            m_Animator = animator;
            m_Legs = legs;
            m_Timings = timings;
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
                if (!m_RestKnown)
                {
                    m_ModelRest = m_Animator.transform.localPosition;
                    m_ModelTurn = m_Animator.transform.localRotation;
                }
                m_RestKnown = true;
            }
            bool story = (m_Gait != null && m_Gait.Held) || (m_Pose != null && (m_Pose.Crouch != 0f || m_Pose.ForeReach != 0f || m_Pose.HindReach != 0f || m_Pose.ChestDip != 0f));
            if (story || m_Animator.speed <= 0f)
            {
                foreach (var hold in m_Holds)
                    hold.Holding = false;
                m_BodyDown = Mathf.MoveTowards(m_BodyDown, 0f, k_DownSpeed * deltaTime);
                m_BodyUp = Mathf.MoveTowards(m_BodyUp, 0f, k_UpSpeed * deltaTime);
                m_BodyPitch = Mathf.MoveTowards(m_BodyPitch, 0f, k_PitchSpeed * deltaTime);
                PlaceBody();
                return;
            }
            var state = m_Animator.GetCurrentAnimatorStateInfo(0);
            Timing timing = null;
            foreach (var each in m_Timings)
                if (state.shortNameHash == Animator.StringToHash(each.State))
                    timing = each;
            float phase = Mathf.Repeat(state.normalizedTime, 1f);
            PlaceBody();
            m_SurfaceSum = m_ForeSurface = m_HindSurface = 0f;
            float short_ = 0f;
            for (int i = 0; i < m_Legs.Length; i++)
                short_ = Mathf.Max(short_, Plant(m_Legs[i], m_Holds[i], timing, timing != null ? Mathf.Repeat(phase - timing.Lands[i], 1f) : 0f));
            m_BodyDown = Mathf.MoveTowards(m_BodyDown, Mathf.Min(k_MostDown, short_ > 0f ? m_BodyDown + short_ : 0f), k_DownSpeed * deltaTime);
            m_BodyUp = Mathf.MoveTowards(m_BodyUp, Mathf.Clamp(m_SurfaceSum / m_Legs.Length, -k_MostUp, k_MostUp), k_UpSpeed * deltaTime);
            float body = 0f;
            foreach (var leg in m_Legs)
                body += Vector3.Dot(leg.Foot.position - transform.position, transform.forward) * (leg.Fore ? 1f : -1f);
            body = Mathf.Max(0.3f, body * 2f / m_Legs.Length);
            float slope = -Mathf.Atan2((m_ForeSurface - m_HindSurface) * 2f / m_Legs.Length, body) * Mathf.Rad2Deg;
            m_BodyPitch = Mathf.MoveTowards(m_BodyPitch, Mathf.Clamp(slope, -k_MostPitch, k_MostPitch), k_PitchSpeed * deltaTime);
        }

        /// <summary>Moves the body before the paws are read, so they are reached from where it now is. In the world's metres, whatever the figure's scale.</summary>
        void PlaceBody()
        {
            var model = m_Animator.transform;
            var rest = model.parent != null ? model.parent.TransformPoint(m_ModelRest) : m_ModelRest;
            model.position = rest + Vector3.up * (m_BodyUp - m_BodyDown);
            model.localRotation = Quaternion.AngleAxis(m_BodyPitch, Vector3.right) * m_ModelTurn;
        }

        /// <summary>Returns how far (m) the leg falls short of a paw that should be on the ground.</summary>
        float Plant(Leg leg, Hold hold, Timing timing, float since)
        {
            bool onGround = timing == null || since < timing.OnGround;
            var tip = leg.Tip.position;
            float rootY = transform.position.y;
            float ground = SurfaceUnder(tip, rootY);
            m_SurfaceSum += ground - rootY;
            if (leg.Fore)
                m_ForeSurface += ground;
            else
                m_HindSurface += ground;
            // The animation's height over the ground it was made on, laid over this ground.
            var target = new Vector3(tip.x, ground + leg.StandingHeight + Mathf.Max(0f, tip.y - rootY - m_BodyUp + m_BodyDown - leg.StandingHeight), tip.z);
            if (onGround)
            {
                if (!hold.Holding)
                {
                    hold.Holding = true;
                    hold.At = target;
                    hold.Landed = true;
                }
                else if (hold.Landed)
                    target.y = Mathf.Min(target.y, hold.At.y);     // where it landed, whatever joint in the bricks the animation's paw is over now
                var away = new Vector3(target.x - hold.At.x, 0f, target.z - hold.At.z);
                if (away.magnitude > m_Release)
                    hold.At += away - away.normalized * m_Release;
                if (away.magnitude > m_Release)
                {
                    target.y = leg.StandingHeight + SurfaceUnder(hold.At, rootY);
                    hold.At.y = target.y;
                }
                target = new Vector3(hold.At.x, target.y, hold.At.z);
            }
            else
            {
                // Off the ground: from where it was held across to where the animation has it, in the first half of the swing.
                float swing = Mathf.Clamp01((since - timing.OnGround) / (1f - timing.OnGround) * 2f);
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

        /// <summary>The top of the surface under a paw: the highest of five probes across it, so a joint between bricks is not taken for the ground.</summary>
        float SurfaceUnder(Vector3 at, float rootY)
        {
            float top = float.MinValue;
            for (int i = 0; i < 5; i++)
            {
                var from = new Vector3(at.x + k_ProbeX[i], rootY + k_Probe, at.z + k_ProbeZ[i]);
                if (Physics.Raycast(from, Vector3.down, out var hit, k_Reach, k_NotFigures, QueryTriggerInteraction.Ignore))
                    top = Mathf.Max(top, hit.point.y);
            }
            return top > float.MinValue ? top : rootY;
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
