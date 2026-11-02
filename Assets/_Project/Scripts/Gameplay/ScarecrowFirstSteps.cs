using System;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Chapter 2's moment to remember (docs/QUALITY_BAR.md, section 5): the Scarecrow comes off his pole and walks for the
    /// first time in his life. He slips off and folds up in a soft heap, a puppet with its strings cut; lifts his head and
    /// looks round; gets up on legs that won't hold still; stumbles; and by the end of a few metres is walking. Plays over
    /// the Idle and Walk clips: after the Animator has posed him his hips sink and sway, his feet stay where the clip put them
    /// (two-bone IK), and his spine, head and arms are turned. Step advances by a fixed amount of time, so edit-mode samples
    /// (docs/reviews/audit-ch2-20261103/) run the same numbers.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ScarecrowFirstSteps : MonoBehaviour
    {
        const float k_Fall = 0.95f;             // off the pole until his boots touch
        const float k_SlumpEnd = 3.1f;          // he stays down this long, looking round from about 2 s
        const float k_UpEnd = 4.3f;             // and is on his feet by now
        const float k_Slump = 0.5f;             // how far his hips sink (m)
        const float k_StumbleAt = 0.42f;        // share of the walk
        const float k_StumbleSeconds = 0.75f;
        const float k_SureAt = 0.62f;           // the share of the walk where he has got the hang of it
        const float k_SlowSpeed = 0.5f, k_SureSpeed = 1.25f;    // m/s

        [SerializeField] Animator m_Animator;
        [SerializeField] PivotPose m_PivotPose;
        [SerializeField] HumanoidAnimator m_Driver;
        [SerializeField] ParticleSystem m_Straw;

        /// <summary>His boots touch the ground.</summary>
        public event Action Landed;
        /// <summary>He has got the hang of it.</summary>
        public event Action SureStep;

        /// <summary>Seconds since he came off the pole.</summary>
        public float T { get; private set; }
        public bool Done { get; private set; }

        FaceExpression m_Face;
        Transform m_Hips, m_Spine, m_Chest, m_Neck, m_Head;
        Transform m_ThighL, m_ShinL, m_FootL, m_ThighR, m_ShinR, m_FootR;
        Transform m_ArmL, m_ForeL, m_HandL, m_ArmR, m_ForeR, m_HandR;
        Vector3 m_From;
        Quaternion m_FromTurn;
        Vector3[] m_Path;
        float[] m_Along;
        float m_Length, m_Walked, m_StumbledAt = -1f, m_NextPuff;
        bool m_Running, m_Landed, m_Sure, m_Walking, m_Arrived;
        float m_ArrivedAt;
        float m_Drop, m_Lean, m_Roll, m_Side, m_HeadDown, m_HeadTurn, m_Crossbar, m_ArmsOut;

        public void Configure(Animator animator, PivotPose pivotPose, HumanoidAnimator driver, ParticleSystem straw)
        {
            m_Animator = animator;
            m_PivotPose = pivotPose;
            m_Driver = driver;
            m_Straw = straw;
        }

        /// <summary>Off the pole, down to `path[0]`, then along `path` (world points, on the ground).</summary>
        public void Begin(Vector3[] path, FaceExpression face)
        {
            Bones();
            m_Face = face;
            m_From = transform.position;
            m_FromTurn = transform.rotation;
            m_Path = path;
            m_Along = new float[path.Length];
            for (int i = 1; i < path.Length; i++)
                m_Along[i] = m_Along[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            m_Length = Mathf.Max(0.01f, m_Along[^1]);
            T = 0f;
            m_Running = true;
            Done = false;
            // The clips go on again (the pivots held him still on his pole), standing until he walks.
            if (m_PivotPose != null)
                m_PivotPose.enabled = false;
            if (m_Driver != null)
                m_Driver.enabled = false;
            m_Animator.speed = 1f;
            m_Animator.SetFloat("Speed", 0f);
            Puff(transform.position + Vector3.up * 1.1f, 18);
        }

        /// <summary>The scene was skipped: he stands where the walk ends.</summary>
        public void Finish()
        {
            if (!m_Running)
                return;
            transform.position = m_Path[^1];
            if (!m_Landed)
                Landed?.Invoke();
            if (!m_Sure)
                SureStep?.Invoke();
            m_Landed = m_Sure = true;
            End();
        }

        void End()
        {
            m_Running = false;
            Done = true;
            m_Drop = m_Lean = m_Roll = m_Side = m_HeadDown = m_HeadTurn = m_Crossbar = m_ArmsOut = 0f;
            if (m_Driver != null)
                m_Driver.enabled = true;
            if (m_PivotPose != null)
                m_PivotPose.enabled = true;
        }

        void Bones()
        {
            Transform B(HumanBodyBones bone) => m_Animator.GetBoneTransform(bone);
            m_Hips = B(HumanBodyBones.Hips);
            m_Spine = B(HumanBodyBones.Spine);
            m_Chest = B(HumanBodyBones.Chest);
            m_Neck = B(HumanBodyBones.Neck);
            m_Head = B(HumanBodyBones.Head);
            m_ThighL = B(HumanBodyBones.LeftUpperLeg);
            m_ShinL = B(HumanBodyBones.LeftLowerLeg);
            m_FootL = B(HumanBodyBones.LeftFoot);
            m_ThighR = B(HumanBodyBones.RightUpperLeg);
            m_ShinR = B(HumanBodyBones.RightLowerLeg);
            m_FootR = B(HumanBodyBones.RightFoot);
            m_ArmL = B(HumanBodyBones.LeftUpperArm);
            m_ForeL = B(HumanBodyBones.LeftLowerArm);
            m_HandL = B(HumanBodyBones.LeftHand);
            m_ArmR = B(HumanBodyBones.RightUpperArm);
            m_ForeR = B(HumanBodyBones.RightLowerArm);
            m_HandR = B(HumanBodyBones.RightHand);
        }

        void Update()
        {
            if (m_Running)
                Step(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (m_Running)
                ApplyPose();
        }

        static float S(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        void SetFace(FaceExpression.Face face)
        {
            if (m_Face != null)
                m_Face.Set(face);
        }

        void Puff(Vector3 at, int count)
        {
            if (m_Straw == null)
                return;
            m_Straw.transform.position = at;
            m_Straw.Emit(count);
        }

        /// <summary>Moves him on by `dt` seconds and works out this moment's pose.</summary>
        public void Step(float dt)
        {
            T += dt;
            MoveRoot(dt);

            // Arms along the crossbar until he has left it, then they drop, late, like sleeves full of straw.
            m_Crossbar = 1f - S(0.3f, 1.25f, T);

            float sinceLanding = T - k_Fall;
            float rising = S(k_SlumpEnd, k_UpEnd, T);
            float slump = sinceLanding <= 0f ? 0f : (S(0f, 0.2f, sinceLanding) - 0.14f * S(0.2f, 0.8f, sinceLanding)) * (1f - rising);
            float tremble = Mathf.Sin(Mathf.PI * rising) * Mathf.Sin(T * 21f);
            m_Drop = k_Slump * slump + 0.018f * tremble;
            m_Lean = 40f * slump;
            m_ArmsOut = Mathf.Sin(Mathf.PI * 0.5f * rising);
            m_HeadDown = 26f * S(0f, 0.25f, sinceLanding) * (1f - S(1.0f, 1.7f, sinceLanding));
            // He lifts his head, looks one way, then the other.
            m_HeadTurn = 30f * S(2.15f, 2.6f, T) * (1f - S(2.75f, 3.2f, T)) - 26f * S(3.05f, 3.45f, T) * (1f - S(3.6f, 4.1f, T));
            m_Roll = 0f;
            m_Side = 0f;

            if (m_Walking)
            {
                float done = m_Walked / m_Length;
                float unsure = 1f - S(0f, k_SureAt + 0.1f, done);
                float swing = Mathf.Sin(T * 2f * Mathf.PI * 0.95f);
                m_Roll = 7f * unsure * swing;
                m_Side = 0.035f * unsure * swing;
                m_Drop += 0.05f * unsure;
                m_Lean += 10f * unsure;
                m_ArmsOut = Mathf.Max(m_ArmsOut * (m_StumbledAt < 0f ? 1f : 0f), unsure);
                m_HeadDown = Mathf.Max(m_HeadDown, 16f * unsure);
                if (m_StumbledAt >= 0f)
                {
                    float bump = Mathf.Sin(Mathf.PI * Mathf.Clamp01((T - m_StumbledAt) / k_StumbleSeconds));
                    m_Lean += 20f * bump;
                    m_Drop += 0.14f * bump;
                    m_ArmsOut = Mathf.Max(m_ArmsOut, bump);
                }
            }

            // His painted face goes with it: worried in the heap, puzzled at the world, thinking about his feet.
            if (T >= k_Fall && T - dt < k_Fall)
                SetFace(FaceExpression.Face.Worried);
            if (T >= 2.3f && T - dt < 2.3f)
                SetFace(FaceExpression.Face.Puzzled);
            if (T >= k_SlumpEnd && T - dt < k_SlumpEnd)
                SetFace(FaceExpression.Face.Thinking);

            if (!m_Landed && T >= k_Fall)
            {
                m_Landed = true;
                Puff(transform.position + Vector3.up * 0.25f, 46);
                Landed?.Invoke();
            }
        }

        void MoveRoot(float dt)
        {
            var first = m_Path[0];
            var firstLook = m_Path.Length > 1 ? m_Path[1] - first : transform.forward;
            firstLook.y = 0f;
            if (T < k_Fall)
            {
                float u = T / k_Fall;
                var p = Vector3.Lerp(m_From, first, S(0f, 1f, u));
                p.y = Mathf.Lerp(m_From.y, first.y, u * u) + 0.12f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 3f)) * (1f - u);
                transform.SetPositionAndRotation(p, Quaternion.Slerp(m_FromTurn, Quaternion.LookRotation(firstLook), S(0f, 0.8f, u)));
                return;
            }
            if (T < k_UpEnd)
            {
                transform.SetPositionAndRotation(first, Quaternion.LookRotation(firstLook));
                return;
            }
            if (!m_Walking)
            {
                m_Walking = true;
                if (m_Driver != null)
                    m_Driver.enabled = true;
            }
            float done = m_Walked / m_Length;
            float speed = Mathf.Lerp(k_SlowSpeed, k_SureSpeed, S(0.1f, k_SureAt, done));
            if (m_StumbledAt >= 0f)
                speed *= 1f - 0.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((T - m_StumbledAt) / k_StumbleSeconds));
            speed *= Mathf.Clamp01((m_Length - m_Walked) / 0.5f + 0.15f);
            m_Walked = Mathf.Min(m_Length, m_Walked + speed * dt);
            done = m_Walked / m_Length;

            if (m_StumbledAt < 0f && done >= k_StumbleAt)
            {
                m_StumbledAt = T;
                SetFace(FaceExpression.Face.Surprised);
                Puff(transform.position + Vector3.up * 0.2f, 14);
            }
            if (!m_Sure && done >= k_SureAt)
            {
                m_Sure = true;
                SetFace(FaceExpression.Face.Happy);
                SureStep?.Invoke();
            }
            if (T >= m_NextPuff && done < k_SureAt)
            {
                m_NextPuff = T + 0.5f;
                Puff(transform.position + Vector3.up * 0.15f, 3);
            }

            int i = 1;
            while (i < m_Path.Length - 1 && m_Along[i] < m_Walked)
                i++;
            float k = Mathf.InverseLerp(m_Along[i - 1], m_Along[i], m_Walked);
            var at = Vector3.Lerp(m_Path[i - 1], m_Path[i], k);
            var look = m_Path[i] - m_Path[i - 1];
            look.y = 0f;
            transform.SetPositionAndRotation(at, Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 200f * dt));

            if (m_Walked >= m_Length)
            {
                if (!m_Arrived)
                {
                    m_Arrived = true;
                    m_ArrivedAt = T;
                }
                if (T - m_ArrivedAt > 0.25f)
                    End();
            }
        }

        /// <summary>This moment's pose over what the Animator has just written.</summary>
        public void ApplyPose()
        {
            var right = transform.right;
            var forward = transform.forward;
            var up = transform.up;

            var footL = m_FootL.position;
            var footR = m_FootR.position;
            var footTurnL = m_FootL.rotation;
            var footTurnR = m_FootR.rotation;
            bool planted = T >= k_Fall;

            m_Hips.position += right * m_Side - up * m_Drop;
            m_Hips.rotation = Quaternion.AngleAxis(m_Roll, forward) * m_Hips.rotation;
            if (planted)
            {
                Leg(m_ThighL, m_ShinL, m_FootL, footL, footTurnL, forward);
                Leg(m_ThighR, m_ShinR, m_FootR, footR, footTurnR, forward);
            }

            Turn(m_Spine, 0.5f);
            Turn(m_Chest, 0.35f);
            Turn(m_Neck, 0.15f);
            void Turn(Transform bone, float share)
            {
                if (bone != null)
                    bone.rotation = Quaternion.AngleAxis(m_Lean * share, right) * Quaternion.AngleAxis(-m_Roll * share, forward) * bone.rotation;
            }
            if (m_Head != null)
                m_Head.rotation = Quaternion.AngleAxis(m_HeadTurn, up) * Quaternion.AngleAxis(m_HeadDown, right) * m_Head.rotation;

            Arm(m_ArmL, m_ForeL, m_HandL, -1f);
            Arm(m_ArmR, m_ForeR, m_HandR, 1f);
            void Arm(Transform arm, Transform fore, Transform hand, float side)
            {
                if (arm == null || fore == null)
                    return;
                if (m_ArmsOut > 0.001f)
                    Aim(arm, fore, (right * side * 0.72f - up * 0.65f + forward * 0.12f).normalized, 0.8f * m_ArmsOut);
                if (m_Crossbar > 0.001f)
                {
                    var along = (right * side - up * 0.1f).normalized;
                    Aim(arm, fore, along, m_Crossbar);
                    if (hand != null)
                        Aim(fore, hand, along, m_Crossbar);
                }
            }
        }

        static void Aim(Transform bone, Transform next, Vector3 direction, float weight)
        {
            var now = next.position - bone.position;
            if (now.sqrMagnitude < 1e-6f)
                return;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, direction), weight) * bone.rotation;
        }

        /// <summary>Thigh and shin turned so the foot is back where it was, the knee towards `pole`.</summary>
        static void Leg(Transform thigh, Transform shin, Transform foot, Vector3 target, Quaternion footTurn, Vector3 pole)
        {
            float upper = Vector3.Distance(thigh.position, shin.position);
            float lower = Vector3.Distance(shin.position, foot.position);
            var toTarget = target - thigh.position;
            float reach = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.01f, upper + lower - 0.001f);
            var along = toTarget.normalized;
            float x = (upper * upper - lower * lower + reach * reach) / (2f * reach);
            float h = Mathf.Sqrt(Mathf.Max(0f, upper * upper - x * x));
            var bend = Vector3.ProjectOnPlane(pole, along).normalized;
            var knee = thigh.position + along * x + bend * h;
            thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, knee - thigh.position) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, target - shin.position) * shin.rotation;
            foot.rotation = footTurn;
        }
    }
}
