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
                if (animator.GetComponent<SkirtSpring>() == null && FindDeep(animator.transform, k_Names[0]) != null)
                    animator.gameObject.AddComponent<SkirtSpring>();
        }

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
        public float WaistY => m_Ready && m_Bones.Length > 0 ? m_Bones[0].T.position.y : float.NaN;

        void LateUpdate() => Step(Time.deltaTime, false);

        /// <summary>Puts every skirt bone straight where the legs push it, without the spring (fixed-time checks).</summary>
        public void Settle() => Step(0f, true);

        void Step(float dt, bool settle)
        {
            if (!m_Ready || m_Animator == null || !m_Animator.isActiveAndEnabled)
                return;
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
                    b.Angle = Mathf.Max(b.Angle + b.Speed * dt, Mathf.Min(target, b.RestAngle) - 6f);
                }

                var dir =Quaternion.AngleAxis(b.Angle - b.RestAngle, axis) * restDir;
                b.T.rotation = Quaternion.FromToRotation(restDir, dir) * b.T.rotation;
            }
        }
    }
}
