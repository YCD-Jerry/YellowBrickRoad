using UnityEngine;
using UnityEngine.SceneManagement;

namespace YBR.Gameplay
{
    /// <summary>
    /// Keeps Dorothy's skirt outside her legs (2026-10-28: the user saw her shins come through it when she ran).
    /// Her model carries four skirt bones under the Hips (Skirt_Front/Back/Left/Right, figure_build.add_skirt_bones),
    /// from the waist to the hem; the skirt is weighted to them. Every frame, after the Animator and the foot IK,
    /// each bone swings out from the body just far enough that the hem in its direction passes outside the thigh,
    /// knee, shin and shoe points in that direction (plus a margin), at once when a leg pushes it, and springs back
    /// with a little overshoot when the leg goes away. Not Humanoid bones: the avatar and the clips are untouched.
    /// It installs itself on every figure whose skeleton has the skirt bones, so no builder needs to add it.
    /// Dorothy (2026-11-05, N-85: kneeling, her legs came through a skirt like a steel plate) has chains instead, 16 around
    /// her of 4 bones each (Skirt_C00_0.., figure_build.add_skirt_chains). A cone from the waist can't pass over a raised
    /// knee; each chain is laid like a string down its own vertical plane: it leaves each joint at its rest angle or, if
    /// a leg is in the way, along the tangent over the leg, and once past the leg it falls back and hangs from there.
    /// Time jumps (2026-11-05, N-147: after pressing E to skip her skirt stood out flat for five seconds): skipping runs game
    /// time at 12 to 20 times, up to 1/3 s a frame, and at that step the spring doesn't settle, it grows, each frame more than
    /// the last, and it took seconds to die down afterwards. A frame longer than k_LongestStep, or one in which she jumped
    /// further than k_Teleport, puts the cloth straight at rest for this pose, and no value leaves its range.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class SkirtSpring : MonoBehaviour
    {
        static readonly string[] k_Names = { "Skirt_Front", "Skirt_Back", "Skirt_Left", "Skirt_Right" };

        [SerializeField] float m_HemHeight = 0.32f;       // the hem's height above the feet at rest, m, when no mesh can be measured
        [SerializeField] float m_Margin = 0.035f;         // clearance kept between the cloth and the leg's surface, m
        [SerializeField] float m_Stiffness = 140f;        // spring back towards the rest angle
        [SerializeField] float m_Damping = 14f;           // a little under critical: one small bounce
        [SerializeField] float m_MaxAngle = 80f;          // never further out than this from straight down, degrees (100 was tried
                                                          // for the crouch: the skirt stood out like a wing and the knee still showed)

        struct Bone
        {
            public Transform T;
            public Quaternion RestLocal;   // rotation relative to the Hips at rest
            public Vector3 RestDir;        // waist-to-hem direction in the Hips' space
            public Vector3 Out;            // outward horizontal direction in the Hips' space
            public float Length, RestAngle, Angle, Speed;
        }

        Animator m_Animator;
        Transform m_Hips;
        Vector3 m_Down;                    // straight down in the Hips' space at rest
        Bone[] m_Bones;
        bool m_Ready;

        const int k_ChainCount = 16, k_ChainSegments = 4;
        const float k_ChainMargin = 0.02f;       // clearance between the cloth and the leg's surface, m
        const float k_ChainMaxAngle = 95f * Mathf.Deg2Rad;   // a chain never lifts further than just past level
        const float k_ChainGround = 0.02f;       // the hem stays this far above the figure's feet
        const float k_ChainFloorAngle = 72f * Mathf.Deg2Rad; // on the ground it slides out this far and then folds under
        const float k_ChainCover = 0.5f;         // how far beyond a leg a chain still feels it, as a share of the gap to the next chain
        const float k_ChainNeighbour = 0.2f;     // how much a chain lifts with the higher of its neighbours
        const float k_SwayPerSpeed = 0.1f;       // radians at the hem per m/s of the hips: the cloth trails when she moves
        const float k_SwayMax = 0.35f;
        const float k_SlimLegs = 0.65f;          // N-143: the leg radii below are Dorothy's; the maid's legs are this much thinner, and the full size blew her skirt out at the hips
        const float k_MaidSwing = 0.6f;          // and in a dress to her shoes she takes shorter steps
        const float k_GlindaLegs = 0.55f;        // N-221: Glinda's close gown sits 7-9 cm from her thigh bones; Dorothy's 12 cm pushed its front out 13 cm when she stood
        const float k_LongestStep = 1f / 15f;    // s: the spring is stable up to here (below 15 fps, or skipping, the cloth just goes where it belongs)
        const float k_Teleport = 0.5f;           // m the hips move in one frame: she was put somewhere, she didn't walk there

        struct Chain
        {
            public Transform[] T;
            public Vector3 Head;                 // the first joint, in the Hips' space
            public Vector3 Out;                  // outward horizontal direction, in the Hips' space
            public Vector3[] RestDir;            // each bone's direction, in the Hips' space
            public Quaternion[] RestRot;         // each bone's rotation relative to the Hips
            public float[] Length, RestAngle, Angle, Speed;
            public float Reach;                  // the first joint's distance out from the hips' axis
            public float Sway, SwaySpeed;
        }

        Chain[] m_Chains;
        float[,] m_ChainTarget;
        Vector3[] m_Leg;                         // this frame's points along the legs
        float[] m_LegRadius;
        float m_LegScale = 1f;
        // N-192: how far the legs already ask the chains out in the bind pose. The skirt was made to hang right there, so that much is not a
        // push (it used to be: a long skirt came up to the knee as she stood still); only what the legs ask beyond it is.
        float[,] m_Excess;
        bool m_Calibrating;
        Vector3 m_LastHips;
        Vector3 m_HipsVelocity;
        bool m_HaveLastHips;

        // (from, to, past the end by this share of the bone, radius at each end, spheres); the toes run on past their bone.
        static readonly (HumanBodyBones a, HumanBodyBones b, float over, float r0, float r1, int n)[] k_LegBones =
        {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0f, 0.1f, 0.095f, 9),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0f, 0.075f, 0.055f, 9),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 0.8f, 0.08f, 0.06f, 5),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0f, 0.1f, 0.095f, 9),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0f, 0.075f, 0.055f, 9),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 0.8f, 0.08f, 0.06f, 5),
        };

        static readonly (HumanBodyBones a, HumanBodyBones b, float t, float radius)[] k_LegPoints =
        {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.5f, 0.085f),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 1f, 0.07f),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.33f, 0.065f),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.66f, 0.055f),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 1f, 0.05f),
            // The shoe (2026-10-28: the user saw it kick through the skirt): the ball of the foot and the toe tip,
            // past the ToeBase bone by about the toes' length.
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 0.5f, 0.05f),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 1f, 0.045f),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 1.6f, 0.035f),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 0.5f, 0.05f),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 1f, 0.045f),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 1.6f, 0.035f),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.5f, 0.085f),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 1f, 0.07f),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.33f, 0.065f),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.66f, 0.055f),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f, 0.05f),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnLoad()
        {
            InstallAll();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => InstallAll();

        /// <summary>Adds the component to every Animator (active or not) whose skeleton has the skirt bones.</summary>
        public static void InstallAll()
        {
            foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (animator.GetComponent<SkirtSpring>() == null && HasSkirt(animator.transform))
                    animator.gameObject.AddComponent<SkirtSpring>();
        }

        /// <summary>The skirt bones of either kind (HandSkirtGuard installs itself on the same figures).</summary>
        public static bool HasSkirt(Transform root) => FindDeep(root, k_Names[0]) != null || FindDeep(root, ChainBone(0, 0)) != null;

        static string ChainBone(int chain, int segment) => $"Skirt_C{chain:00}_{segment}";

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name)
                return t;
            foreach (Transform child in t)
            {
                var found = FindDeep(child, name);
                if (found != null)
                    return found;
            }
            return null;
        }

        void Awake() => Init();

        /// <summary>Reads the rest pose: call while the figure still stands in its bind pose (Awake does).</summary>
        public void Init()
        {
            if (m_Ready)
                return;
            m_Animator = GetComponent<Animator>();
            m_Hips = m_Animator != null && m_Animator.isHuman ? m_Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (m_Hips == null)
                return;
            var inv = Quaternion.Inverse(m_Hips.rotation);
            m_Down = inv * Vector3.down;
            var root = transform;
            if (FindDeep(root, ChainBone(0, 0)) != null)
            {
                if (m_Animator.avatar != null && m_Animator.avatar.name.StartsWith("SK_Maid"))
                {
                    m_LegScale = k_SlimLegs;
                    if (Application.isPlaying && GetComponent<ShortSteps>() == null)
                        gameObject.AddComponent<ShortSteps>().Swing = k_MaidSwing;
                }
                else if (m_Animator.avatar != null && m_Animator.avatar.name.StartsWith("SK_Glinda"))
                    m_LegScale = k_GlindaLegs;
                InitChains();
                return;
            }
            var outs = new[] { root.forward, -root.forward, -root.right, root.right };
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            Vector3[] rest = null;
            if (skin != null && skin.sharedMesh != null)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked);
                rest = baked.vertices;
                for (int v = 0; v < rest.Length; v++)
                    rest[v] = skin.transform.position + skin.transform.rotation * rest[v];
                if (Application.isPlaying)
                    Destroy(baked);
                else
                    DestroyImmediate(baked);    // the editor checks call Init outside play mode
            }
            m_Bones = new Bone[k_Names.Length];
            int n = 0;
            for (int i = 0; i < k_Names.Length; i++)
            {
                var t = FindDeep(root, k_Names[i]);
                if (t == null)
                    continue;
                // The hem point straight out from this bone's head, at the hem's height, on the skirt's surface:
                // the bone ends there in figure_build, so its length and rest angle follow from the head alone.
                var head = t.position;
                MeasureHem(skin, rest, t, m_Hips.position, outs[i], i, out float hemY, out float radius);
                float depth = head.y - hemY;
                var tail = new Vector3(m_Hips.position.x, hemY, m_Hips.position.z) + outs[i] * radius;
                var dir = (tail - head).normalized;
                float angle = Vector3.Angle(Vector3.down, dir);
                m_Bones[n++] = new Bone
                {
                    T = t,
                    RestLocal = inv * t.rotation,
                    RestDir = inv * dir,
                    Out = inv * outs[i],
                    Length = Mathf.Sqrt(depth * depth + radius * radius),
                    RestAngle = angle,
                    Angle = angle,
                };
            }
            System.Array.Resize(ref m_Bones, n);
            m_Ready = n > 0;
        }

        /// <summary>Reads the chains from the bind pose: their local transforms are not animated, so they are at rest now.</summary>
        void InitChains()
        {
            int total = 0;
            foreach (var (_, _, _, _, _, n) in k_LegBones)
                total += n;
            m_Leg = new Vector3[total + 2];      // and the two heels
            m_LegRadius = new float[total + 2];
            m_ChainTarget = new float[k_ChainCount, k_ChainSegments];
            m_Chains = new Chain[k_ChainCount];
            float scale = m_Hips.lossyScale.y;
            for (int i = 0; i < k_ChainCount; i++)
            {
                var c = new Chain
                {
                    T = new Transform[k_ChainSegments],
                    RestDir = new Vector3[k_ChainSegments],
                    RestRot = new Quaternion[k_ChainSegments],
                    Length = new float[k_ChainSegments],
                    RestAngle = new float[k_ChainSegments],
                    Angle = new float[k_ChainSegments],
                    Speed = new float[k_ChainSegments],
                };
                var pose = Matrix4x4.identity;
                var points = new Vector3[k_ChainSegments + 1];
                for (int j = 0; j < k_ChainSegments; j++)
                {
                    c.T[j] = FindDeep(m_Hips, ChainBone(i, j));
                    if (c.T[j] == null)
                    {
                        Debug.LogWarning($"[YBR] {name}: no skirt bone {ChainBone(i, j)}");
                        m_Chains = null;
                        return;
                    }
                    pose *= Matrix4x4.TRS(c.T[j].localPosition, c.T[j].localRotation, Vector3.one);
                    points[j] = pose.GetColumn(3);
                    c.RestRot[j] = pose.rotation;
                }
                // Nothing marks the last bone's end: it goes on as the bone before it did.
                points[k_ChainSegments] = points[k_ChainSegments - 1] + (points[k_ChainSegments - 1] - points[k_ChainSegments - 2]);
                c.Head = points[0];
                c.Out = Vector3.ProjectOnPlane(points[k_ChainSegments], m_Down).normalized;
                c.Reach = Vector3.ProjectOnPlane(points[0], m_Down).magnitude * scale;
                for (int j = 0; j < k_ChainSegments; j++)
                {
                    var d = points[j + 1] - points[j];
                    c.Length[j] = d.magnitude * scale;
                    c.RestDir[j] = d.normalized;
                    c.RestAngle[j] = c.Angle[j] = Mathf.Atan2(Vector3.Dot(d, c.Out), Vector3.Dot(d, m_Down));
                }
                m_Chains[i] = c;
            }
            m_Bones = new Bone[0];
            m_Ready = true;
            // Measured now, while she stands in her bind pose: what the legs ask of each chain here is the baseline (m_Excess).
            m_Excess = null;
            m_Calibrating = true;
            StepChains(0f, true);
            m_Calibrating = false;
            m_HaveLastHips = false;
        }

        /// <summary>
        /// The hem in this bone's direction, from the rest-pose mesh: the lowest vertices the bone carries most of,
        /// their height and their distance out from the hips' axis. Each Dorothy's dress has its own length and
        /// flare (the Kansas one is shorter and narrower); without a mesh, the Oz dress's measurements.
        /// </summary>
        void MeasureHem(SkinnedMeshRenderer skin, Vector3[] rest, Transform bone, Vector3 axis, Vector3 outDir, int i,
            out float hemY, out float radius)
        {
            hemY = transform.position.y + m_HemHeight;
            radius = i switch { 0 => 0.18f, 1 => 0.22f, 2 => 0.23f, _ => 0.24f };
            int index = rest != null ? System.Array.IndexOf(skin.bones, bone) : -1;
            if (index < 0)
                return;
            var weights = skin.sharedMesh.boneWeights;
            float low = float.MaxValue;
            for (int v = 0; v < rest.Length; v++)
                if (Weight(weights[v], index) > 0.5f)
                    low = Mathf.Min(low, rest[v].y);
            if (low == float.MaxValue)
                return;
            float sum = 0f;
            int count = 0;
            for (int v = 0; v < rest.Length; v++)
            {
                if (rest[v].y > low + 0.03f || Weight(weights[v], index) <= 0.5f)
                    continue;
                var flat = rest[v] - axis;
                flat.y = 0f;
                float along = Vector3.Dot(flat, outDir);
                if (along > 0.85f * flat.magnitude)
                {
                    sum += along;
                    count++;
                }
            }
            hemY = low;
            if (count > 0)
                radius = sum / count;
        }

        static float Weight(BoneWeight w, int index) =>
            (w.boneIndex0 == index ? w.weight0 : 0f) + (w.boneIndex1 == index ? w.weight1 : 0f) +
            (w.boneIndex2 == index ? w.weight2 : 0f) + (w.boneIndex3 == index ? w.weight3 : 0f);

        /// <summary>
        /// How much further out than at rest the cloth stands now, in the horizontal direction `dir` and `depth` m below
        /// the skirt bones' heads (HandSkirtGuard adds this to the rest-pose skirt profile). Bones within 90 degrees of
        /// `dir` share it by cos^2, as the cloth between two bones is weighted.
        /// </summary>
        public float ExtraRadius(Vector3 dir, float depth)
        {
            if (!m_Ready || depth <= 0f)
                return 0f;
            if (m_Chains != null)
                return ChainExtraRadius(dir, depth);
            var hipsRot = m_Hips.rotation;
            var down = hipsRot * m_Down;
            dir = Vector3.ProjectOnPlane(dir, down).normalized;
            float sum = 0f, weight = 0f;
            foreach (var b in m_Bones)
            {
                float c = Vector3.Dot(Vector3.ProjectOnPlane(hipsRot * b.Out, down).normalized, dir);
                if (c <= 0f)
                    continue;
                float w = c * c;
                sum += w * depth * (Mathf.Tan(b.Angle * Mathf.Deg2Rad) - Mathf.Tan(b.RestAngle * Mathf.Deg2Rad));
                weight += w;
            }
            return weight > 0f ? Mathf.Max(0f, sum / weight) : 0f;
        }

        /// <summary>World height of the skirt bones' heads (the waist the cloth hangs from), or NaN.</summary>
        public float WaistY => !m_Ready ? float.NaN : m_Chains != null ? m_Chains[0].T[0].position.y : m_Bones.Length > 0 ? m_Bones[0].T.position.y : float.NaN;

        float ChainExtraRadius(Vector3 dir, float depth)
        {
            var hipsRot = m_Hips.rotation;
            var down = hipsRot * m_Down;
            dir = Vector3.ProjectOnPlane(dir, down).normalized;
            float best = -2f, extra = 0f;
            foreach (var c in m_Chains)
            {
                float along = Vector3.Dot(Vector3.ProjectOnPlane(hipsRot * c.Out, down).normalized, dir);
                if (along <= best)
                    continue;
                best = along;
                extra = 0f;
                float left = depth;
                for (int j = 0; j < k_ChainSegments && left > 0f; j++)
                {
                    float part = Mathf.Min(1f, left / Mathf.Max(1e-4f, c.Length[j] * Mathf.Cos(c.RestAngle[j])));
                    extra += part * c.Length[j] * (Mathf.Sin(c.Angle[j]) - Mathf.Sin(c.RestAngle[j]));
                    left -= c.Length[j] * Mathf.Cos(c.RestAngle[j]);
                }
            }
            return Mathf.Max(0f, extra);
        }

        void LateUpdate() => Step(Time.deltaTime, false);

        /// <summary>Puts every skirt bone straight where the legs push it, without the spring (fixed-time checks).</summary>
        public void Settle() => Step(0f, true);

        void Step(float dt, bool settle)
        {
            // A script reload in play mode keeps m_Ready but drops the arrays: read the rest pose again instead of throwing every frame.
            if (m_Ready && m_Chains == null && m_Bones == null)
            {
                m_Ready = false;
                Init();
            }
            if (!m_Ready || m_Animator == null || !m_Animator.isActiveAndEnabled)
                return;
            if (dt > k_LongestStep)
                settle = true;
            if (m_Chains != null)
            {
                StepChains(dt, settle);
                return;
            }
            var hipsRot = m_Hips.rotation;
            var down = hipsRot * m_Down;
            for (int i = 0; i < m_Bones.Length; i++)
            {
                ref var b = ref m_Bones[i];
                b.T.rotation = hipsRot * b.RestLocal;
                var head = b.T.position;
                var restDir = hipsRot * b.RestDir;
                var outDir = Vector3.ProjectOnPlane(hipsRot * b.Out, down).normalized;
                var axis = Vector3.Cross(down, outDir);

                // How far out the bone has to swing so the cloth clears every leg point in its quarter.
                float target = b.RestAngle;
                foreach (var (a, c, t, radius) in k_LegPoints)
                {
                    var ta = m_Animator.GetBoneTransform(a);
                    var tc = m_Animator.GetBoneTransform(c);
                    if (ta == null || tc == null)
                        continue;
                    var v = Vector3.LerpUnclamped(ta.position, tc.position, t) - head;
                    float d = Vector3.Dot(v, down);
                    if (d < 0.05f || d > b.Length * 1.05f)
                        continue;                       // above the waist or below the hem
                    // The cloth between two bones is weighted to both (cos^2), so a leg between them has to be cleared
                    // by each of them in full: every bone within 67.5 degrees of the leg point takes its whole
                    // distance from the axis, not just the part along the bone's own direction.
                    var flat = v - down * d;
                    float r = flat.magnitude;
                    if (r > 0.02f && Vector3.Dot(flat, outDir) < 0.38f * r)
                        continue;                       // another bone's business
                    float need = Mathf.Atan2(r + radius + m_Margin, d) * Mathf.Rad2Deg;
                    target = Mathf.Max(target, need);
                }
                target = Mathf.Min(target, m_MaxAngle);

                if (settle || target >= b.Angle)
                {
                    b.Angle = target;                   // pushed out at once: the cloth never lags into a leg
                    b.Speed = 0f;
                }
                else
                {
                    b.Speed += (m_Stiffness * (target - b.Angle) - m_Damping * b.Speed) * dt;
                    float angle = b.Angle + b.Speed * dt, least = Mathf.Min(target, b.RestAngle) - 6f;
                    if (angle < least || angle > m_MaxAngle)
                        b.Speed = 0f;
                    b.Angle = Mathf.Clamp(angle, least, m_MaxAngle);
                }

                var dir =Quaternion.AngleAxis(b.Angle - b.RestAngle, axis) * restDir;
                b.T.rotation = Quaternion.FromToRotation(restDir, dir) * b.T.rotation;
            }
        }

        void GatherLeg()
        {
            int n = 0;
            foreach (var (a, b, over, r0, r1, count) in k_LegBones)
            {
                var ta = m_Animator.GetBoneTransform(a);
                var tb = m_Animator.GetBoneTransform(b);
                if (ta == null || tb == null)
                {
                    for (int i = 0; i < count; i++)
                        m_LegRadius[n++] = -1f;
                    continue;
                }
                var from = ta.position;
                var span = (tb.position - from) * (1f + over);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (count - 1f);
                    m_Leg[n] = from + span * t;
                    m_LegRadius[n++] = Mathf.Lerp(r0, r1, t) * m_LegScale + k_ChainMargin;
                }
            }
            // The heels, which stand out behind the ankles' bones.
            for (int side = 0; side < 2; side++)
            {
                var foot = m_Animator.GetBoneTransform(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var toes = m_Animator.GetBoneTransform(side == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                if (foot == null || toes == null)
                {
                    m_LegRadius[n++] = -1f;
                    continue;
                }
                m_Leg[n] = foot.position + (foot.position - toes.position).normalized * 0.06f;
                m_LegRadius[n++] = 0.08f * m_LegScale + k_ChainMargin;
            }
        }

        void StepChains(float dt, bool settle)
        {
            GatherLeg();
            var hipsRot = m_Hips.rotation;
            var down = Vector3.down;

            if (m_HaveLastHips && (m_Hips.position - m_LastHips).sqrMagnitude > k_Teleport * k_Teleport)
                settle = true;
            if (settle || dt <= 0f || !m_HaveLastHips)
                m_HipsVelocity = Vector3.zero;
            else
                m_HipsVelocity = Vector3.Lerp(m_HipsVelocity, (m_Hips.position - m_LastHips) / dt, Mathf.Clamp01(dt * 12f));
            m_LastHips = m_Hips.position;
            m_HaveLastHips = true;

            // Each chain on its own: what the legs ask of it.
            for (int i = 0; i < k_ChainCount; i++)
            {
                ref var c = ref m_Chains[i];
                var o = Vector3.ProjectOnPlane(hipsRot * c.Out, down).normalized;
                var side = Vector3.Cross(down, o);
                var root = m_Hips.TransformPoint(c.Head);

                // She moves one way, the hem trails the other.
                float swayTarget = Mathf.Clamp(-Vector3.Dot(m_HipsVelocity, o) * k_SwayPerSpeed, -k_SwayMax, k_SwayMax);
                if (settle)
                {
                    c.Sway = swayTarget;
                    c.SwaySpeed = 0f;
                }
                else
                {
                    c.SwaySpeed += (m_Stiffness * 0.5f * (swayTarget - c.Sway) - m_Damping * 0.6f * c.SwaySpeed) * dt;
                    c.Sway += c.SwaySpeed * dt;
                    if (Mathf.Abs(c.Sway) > k_SwayMax)
                    {
                        c.Sway = Mathf.Clamp(c.Sway, -k_SwayMax, k_SwayMax);
                        c.SwaySpeed = 0f;
                    }
                }

                float px = 0f, pd = 0f;
                float left = 0f;
                for (int j = 0; j < k_ChainSegments; j++)
                    left += c.Length[j];
                for (int j = 0; j < k_ChainSegments; j++)
                {
                    float a = c.RestAngle[j] + c.Sway * (j + 1f) / k_ChainSegments;
                    float len = c.Length[j];
                    for (int k = 0; k < m_Leg.Length; k++)
                    {
                        float r = m_LegRadius[k];
                        if (r <= 0f)
                            continue;
                        var v = m_Leg[k] - root;
                        float d = Vector3.Dot(v, down);
                        float x = Vector3.Dot(v, o);
                        float lat = Mathf.Abs(Vector3.Dot(v, side));
                        float cover = r + (Mathf.Max(x, 0f) + c.Reach) * Mathf.Tan(Mathf.PI / k_ChainCount) * k_ChainCover;
                        if (lat >= cover)
                            continue;
                        float rr = r * Mathf.Sqrt(1f - lat * lat / (cover * cover));
                        float cx = x - px, cd = d - pd;
                        float dist = Mathf.Sqrt(cx * cx + cd * cd);
                        if (dist < 1e-5f || x + rr < px - 0.02f || cd < -rr || dist - rr > left)
                            continue;                       // behind this joint, or further than the rest of the chain can reach
                        float tangent = Mathf.Atan2(cx, cd) + (dist > rr ? Mathf.Asin(rr / dist) : Mathf.PI * 0.5f);
                        float needed = tangent - (m_Excess != null ? m_Excess[i, j] : 0f);
                        if (needed > a)
                            a = needed;
                    }
                    a = Mathf.Min(a, k_ChainMaxAngle);
                    m_ChainTarget[i, j] = a;
                    px += Mathf.Sin(a) * len;
                    pd += Mathf.Cos(a) * len;
                    left -= len;
                }
            }

            if (m_Calibrating)
            {
                m_Excess = new float[k_ChainCount, k_ChainSegments];
                for (int i = 0; i < k_ChainCount; i++)
                    for (int j = 0; j < k_ChainSegments; j++)
                        m_Excess[i, j] = Mathf.Max(0f, m_ChainTarget[i, j] - m_Chains[i].RestAngle[j]);
                return;
            }

            // Neighbours lift a little with each other, so no chain stands alone; then the spring: out at once, back with a bounce.
            for (int i = 0; i < k_ChainCount; i++)
            {
                ref var c = ref m_Chains[i];
                for (int j = 0; j < k_ChainSegments; j++)
                {
                    float near = Mathf.Max(m_ChainTarget[(i + k_ChainCount - 1) % k_ChainCount, j], m_ChainTarget[(i + 1) % k_ChainCount, j]);
                    float target = Mathf.Max(m_ChainTarget[i, j], Mathf.Lerp(m_ChainTarget[i, j], near, k_ChainNeighbour));
                    if (settle || target >= c.Angle[j])
                    {
                        c.Angle[j] = target;
                        c.Speed[j] = 0f;
                    }
                    else
                    {
                        c.Speed[j] += (m_Stiffness * (target - c.Angle[j]) - m_Damping * c.Speed[j]) * dt;
                        float angle = c.Angle[j] + c.Speed[j] * dt;
                        if (angle < target - 0.1f || angle > k_ChainMaxAngle)
                            c.Speed[j] = 0f;
                        c.Angle[j] = Mathf.Clamp(angle, target - 0.1f, k_ChainMaxAngle);
                    }
                }
            }

            // Pose the bones, top down.
            float floor = transform.position.y + k_ChainGround;
            for (int i = 0; i < k_ChainCount; i++)
            {
                ref var c = ref m_Chains[i];
                var o = Vector3.ProjectOnPlane(hipsRot * c.Out, down).normalized;
                var at = m_Hips.TransformPoint(c.Head);
                for (int j = 0; j < k_ChainSegments; j++)
                {
                    float a = c.Angle[j], len = c.Length[j];
                    float height = at.y - floor;
                    if (height < len * Mathf.Cos(a) && height > 0f)
                        a = Mathf.Max(a, Mathf.Min(Mathf.Acos(height / len), k_ChainFloorAngle));
                    var dir = o * Mathf.Sin(a) + down * Mathf.Cos(a);
                    var rest = hipsRot * c.RestDir[j];
                    c.T[j].SetPositionAndRotation(at, Quaternion.FromToRotation(rest, dir) * hipsRot * c.RestRot[j]);
                    at += dir * len;
                }
            }
        }
    }
}
