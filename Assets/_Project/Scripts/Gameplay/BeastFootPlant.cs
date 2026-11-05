using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Puts a four-legged beast's paws on the ground, after the animation: each paw held where it landed for as long as the cycle has it on the ground, so it does not slide, and
    /// lifted or lowered to the surface under it (the bricks' tops in play), by a two-bone solve of the leg's upper bones; the foot keeps the turn the animation gave it, and the body sinks
    /// when a leg is too short for a dip in the ground, rides on the surface under the paws and tips with its slope. What the body goes by is what each paw last landed on, read once per
    /// step and eased, never what is under a paw this frame: that jumps at every kerb and joint, and it shook him twice a stride (N-97). Stands aside while the story holds the pose (BeastGait.Held, BeastLeapPose).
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
        const float k_Ease = 0.5f, k_PitchEase = 0.9f;      // s: the body's time constants, longer than a footfall and a stride, so the steps of the ground reach it as a slope
        const float k_SinkEase = 0.12f;         // s
        const float k_ShortForgets = 0.015f;    // m/s: how fast the deepest a leg has needed lately is forgotten, slower than a stride, so sinking does not pulse with the stride
        const float k_SwingSpeed = 1.2f;        // m/s: how fast the height a paw swings over follows the surface under it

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
            public bool Holding, Known;
            public Vector3 At;
            public float Ground, Over;      // the surface it last landed on; the surface under it as it swings, eased
        }

        BeastGait m_Gait;
        BeastLeapPose m_Pose;
        Hold[] m_Holds;
        bool m_RestKnown;
        Vector3 m_ModelRest;
        float m_BodyDown, m_BodyUp, m_BodyPitch, m_PeakShort;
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
                m_PeakShort = 0f;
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
            float short_ = float.MinValue, surface = 0f, fore = 0f, hind = 0f, length = 0f;
            float rootY = transform.position.y;
            for (int i = 0; i < m_Legs.Length; i++)
            {
                short_ = Mathf.Max(short_, Plant(m_Legs[i], m_Holds[i], timing, timing != null ? Mathf.Repeat(phase - timing.Lands[i], 1f) : 0f, deltaTime));
                float ground = m_Holds[i].Ground;
                surface += ground - rootY;
                if (m_Legs[i].Fore)
                    fore += ground;
                else
                    hind += ground;
                length += Vector3.Dot(m_Legs[i].Upper.position - transform.position, transform.forward) * (m_Legs[i].Fore ? 1f : -1f);
            }
            float ease = deltaTime > 0f ? 1f - Mathf.Exp(-deltaTime / k_Ease) : 0f;
            // The deepest it has needed to sink lately. short_ is measured from where the body is now and is below zero when every leg has room, so this has a level to settle at and does not hunt round it.
            m_PeakShort = Mathf.Clamp(Mathf.Max(m_PeakShort - k_ShortForgets * deltaTime, m_BodyDown + short_), 0f, k_MostDown);
            // Down quickly, so a paw is not left in the air, for it stays down; up slowly.
            m_BodyDown = Mathf.Lerp(m_BodyDown, m_PeakShort, m_PeakShort > m_BodyDown && deltaTime > 0f ? 1f - Mathf.Exp(-deltaTime / k_SinkEase) : ease);
            m_BodyUp = Mathf.Lerp(m_BodyUp, Mathf.Clamp(surface / m_Legs.Length, -k_MostUp, k_MostUp), ease);
            float body = Mathf.Max(0.3f, length * 2f / m_Legs.Length);
            float slope = -Mathf.Atan2((fore - hind) * 2f / m_Legs.Length, body) * Mathf.Rad2Deg;
            m_BodyPitch = Mathf.Lerp(m_BodyPitch, Mathf.Clamp(slope, -k_MostPitch, k_MostPitch), deltaTime > 0f ? 1f - Mathf.Exp(-deltaTime / k_PitchEase) : 0f);
        }

        /// <summary>Moves the body before the paws are read, so they are reached from where it now is. In the world's metres, whatever the figure's scale.</summary>
        void PlaceBody()
        {
            var model = m_Animator.transform;
            var rest = model.parent != null ? model.parent.TransformPoint(m_ModelRest) : m_ModelRest;
            model.position = rest + Vector3.up * (m_BodyUp - m_BodyDown);
            model.localRotation = Quaternion.AngleAxis(m_BodyPitch, Vector3.right) * m_ModelTurn;
        }

        /// <summary>Returns how far (m) the leg falls short of a paw that should be on the ground: below zero when it has room to spare; the lowest there is for a paw in the air.</summary>
        float Plant(Leg leg, Hold hold, Timing timing, float since, float deltaTime)
        {
            bool onGround = timing == null || since < timing.OnGround;
            var tip = leg.Tip.position;
            float rootY = transform.position.y;
            // The animation's height over the ground it was made on, laid over this ground.
            float lift = Mathf.Max(0f, tip.y - rootY - m_BodyUp + m_BodyDown - leg.StandingHeight);
            Vector3 target;
            if (!hold.Known)
            {
                hold.Known = true;
                hold.Ground = hold.Over = SurfaceUnder(tip, rootY);
            }
            if (onGround)
            {
                if (!hold.Holding)
                {
                    hold.Holding = true;
                    hold.Ground = hold.Over = SurfaceUnder(tip, rootY);
                    hold.At = new Vector3(tip.x, hold.Ground + leg.StandingHeight + lift, tip.z);
                }
                // Where it landed, whatever joint in the bricks the animation's paw is over now.
                target = new Vector3(tip.x, Mathf.Min(hold.Ground + leg.StandingHeight + lift, hold.At.y), tip.z);
                var away = new Vector3(target.x - hold.At.x, 0f, target.z - hold.At.z);
                if (away.magnitude > m_Release)
                {
                    hold.At += away - away.normalized * m_Release;
                    hold.Ground = hold.Over = Mathf.MoveTowards(hold.Ground, SurfaceUnder(hold.At, rootY), k_SwingSpeed * deltaTime);
                    hold.At.y = target.y = hold.Ground + leg.StandingHeight;
                }
                target = new Vector3(hold.At.x, target.y, hold.At.z);
            }
            else
            {
                hold.Over = Mathf.MoveTowards(hold.Over, SurfaceUnder(tip, rootY), k_SwingSpeed * deltaTime);
                target = new Vector3(tip.x, hold.Over + leg.StandingHeight + lift, tip.z);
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
            var foot = leg.Foot.position + move;
            float short_ = onGround ? Vector3.Distance(leg.Upper.position, foot) - Vector3.Distance(leg.Upper.position, leg.Lower.position) - Vector3.Distance(leg.Lower.position, leg.Foot.position) : float.MinValue;
            if (move.sqrMagnitude >= 0.000001f)
                Solve(leg.Upper, leg.Lower, leg.Foot, foot, leg.Fore ? -transform.forward : transform.forward);
            return short_;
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
