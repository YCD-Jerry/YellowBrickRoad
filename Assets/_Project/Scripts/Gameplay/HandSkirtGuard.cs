using UnityEngine;
using UnityEngine.SceneManagement;

namespace YBR.Gameplay
{
    /// <summary>
    /// Keeps Dorothy's hands and forearms outside her skirt and apron (2026-10-30, user: "her hands still go into the
    /// skirt"). The skirt's outer shape is read once from her rest-pose mesh: for every 2 cm of height and 15 degrees
    /// round the hips' axis, the widest skirt or apron vertex. Every frame, after the Animator (and the foot IK), each
    /// arm's forearm, wrist, palm and fingertip points are compared with that shape plus how far SkirtSpring has swung
    /// the cloth out there, plus a margin; where a point is inside, the whole arm turns outward at the shoulder just far
    /// enough (the elbow goes out with it, anything held in the hand follows), easing in and out over about 0.1 s.
    /// Arms that are clear of the cloth are left exactly as the clip has them. Installs itself on every figure whose
    /// skeleton has the skirt bones, as SkirtSpring does.
    /// Order 90 matters: whatever places things at her hand reads the hand after this turn, so it runs later
    /// (Chapter 1's CarriedBasket at 100, the prologue's AimedHold at 110). Keep this below 100.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public class HandSkirtGuard : MonoBehaviour
    {
        const int k_Sectors = 24;          // 15 degrees each
        const float k_Bin = 0.02f;         // m of height per profile row
        [SerializeField] float m_Margin = 0.03f;
        [SerializeField] float m_EaseTime = 0.1f;

        static readonly (HumanBodyBones a, HumanBodyBones b, float t, float radius)[] k_Points =
        {
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.5f, 0.04f),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 1f, 0.035f),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 1.35f, 0.035f),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 1.7f, 0.025f),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.5f, 0.04f),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f, 0.035f),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1.35f, 0.035f),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1.7f, 0.025f),
        };

        Animator m_Animator;
        SkirtSpring m_Spring;
        Transform m_Hips;
        Vector3 m_Up, m_Fwd, m_Right;      // the hips' rest axes, in the hips' space
        float m_Bottom;                    // profile's lowest height, hips space
        float[,] m_Radius;                 // [height row, sector] widest cloth radius, hips space
        readonly float[] m_Weight = new float[2];
        bool m_Ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnLoad()
        {
            InstallAll();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => InstallAll();

        public static void InstallAll()
        {
            foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (animator.GetComponent<HandSkirtGuard>() == null && SkirtSpring.HasSkirt(animator.transform))
                    animator.gameObject.AddComponent<HandSkirtGuard>();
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

        /// <summary>Reads the skirt's shape from the rest pose: call while the figure stands in its bind pose (Awake does).</summary>
        public void Init()
        {
            if (m_Ready)
                return;
            m_Animator = GetComponent<Animator>();
            m_Spring = GetComponent<SkirtSpring>();
            m_Hips = m_Animator != null && m_Animator.isHuman ? m_Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (m_Hips == null || skin == null || skin.sharedMesh == null)
                return;
            var inv = Quaternion.Inverse(m_Hips.rotation);
            m_Up = inv * Vector3.up;
            m_Fwd = Vector3.ProjectOnPlane(inv * transform.forward, m_Up).normalized;
            m_Right = Vector3.Cross(m_Up, m_Fwd);

            var cloth = new bool[skin.bones.Length];
            for (int i = 0; i < skin.bones.Length; i++)
                cloth[i] = skin.bones[i] != null && skin.bones[i].name.StartsWith("Skirt_");
            var baked = new Mesh();
            skin.BakeMesh(baked);
            var verts = baked.vertices;
            var weights = skin.sharedMesh.boneWeights;
            float lo = float.MaxValue, hi = float.MinValue;
            var local = new Vector3[verts.Length];
            var use = new bool[verts.Length];
            for (int v = 0; v < verts.Length; v++)
            {
                var w = weights[v];
                float c = (cloth[w.boneIndex0] ? w.weight0 : 0f) + (cloth[w.boneIndex1] ? w.weight1 : 0f) +
                          (cloth[w.boneIndex2] ? w.weight2 : 0f) + (cloth[w.boneIndex3] ? w.weight3 : 0f);
                if (c < 0.25f)
                    continue;
                var world = skin.transform.position + skin.transform.rotation * verts[v];
                local[v] = inv * (world - m_Hips.position);
                use[v] = true;
                float h = Vector3.Dot(local[v], m_Up);
                lo = Mathf.Min(lo, h);
                hi = Mathf.Max(hi, h);
            }
            if (Application.isPlaying)
                Destroy(baked);
            else
                DestroyImmediate(baked);
            if (lo >= hi)
                return;
            m_Bottom = lo;
            int rows = Mathf.CeilToInt((hi - lo) / k_Bin) + 1;
            m_Radius = new float[rows, k_Sectors];
            for (int v = 0; v < verts.Length; v++)
            {
                if (!use[v])
                    continue;
                float h = Vector3.Dot(local[v], m_Up);
                var flat = local[v] - m_Up * h;
                int row = Mathf.Clamp((int)((h - lo) / k_Bin), 0, rows - 1);
                int s = Sector(flat);
                m_Radius[row, s] = Mathf.Max(m_Radius[row, s], flat.magnitude);
            }
            // Fill sectors the mesh left empty from their neighbours, so no gap lets a hand through.
            for (int r = 0; r < rows; r++)
                for (int pass = 0; pass < 2; pass++)
                    for (int s = 0; s < k_Sectors; s++)
                        if (m_Radius[r, s] <= 0f)
                            m_Radius[r, s] = Mathf.Max(m_Radius[r, (s + 1) % k_Sectors], m_Radius[r, (s + k_Sectors - 1) % k_Sectors]);
            m_Ready = true;
        }

        int Sector(Vector3 flatLocal)
        {
            float a = Mathf.Atan2(Vector3.Dot(flatLocal, m_Right), Vector3.Dot(flatLocal, m_Fwd)) * Mathf.Rad2Deg;
            return ((int)Mathf.Floor((a + 360f) / (360f / k_Sectors))) % k_Sectors;
        }

        /// <summary>The cloth's outer radius (hips space) at height h and the sector of `flatLocal`, or 0 outside it.</summary>
        float ClothRadius(float h, Vector3 flatLocal)
        {
            int row = Mathf.FloorToInt((h - m_Bottom) / k_Bin);
            if (row < 0 || row >= m_Radius.GetLength(0))
                return 0f;
            int s = Sector(flatLocal);
            // The widest of this row and the ones next to it, and of the sectors either side: the profile is coarse.
            float r = 0f;
            for (int dr = -1; dr <= 1; dr++)
            {
                int rr = Mathf.Clamp(row + dr, 0, m_Radius.GetLength(0) - 1);
                for (int ds = -1; ds <= 1; ds++)
                    r = Mathf.Max(r, m_Radius[rr, (s + ds + k_Sectors) % k_Sectors]);
            }
            return r;
        }

        void LateUpdate() => Step(Time.deltaTime, false);

        /// <summary>Applies the correction at full weight at once (fixed-time checks).</summary>
        public void Settle() => Step(0f, true);

        void Step(float dt, bool settle)
        {
            // A script reload in play mode keeps m_Ready but drops the profile: read it again instead of throwing every frame.
            if (m_Ready && m_Radius == null)
            {
                m_Ready = false;
                Init();
            }
            if (!m_Ready || m_Animator == null || !m_Animator.isActiveAndEnabled)
                return;
            for (int arm = 0; arm < 2; arm++)
            {
                var shoulder = m_Animator.GetBoneTransform(arm == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                if (shoulder == null)
                    continue;
                // Up to three rounds: turning the arm for its worst point can leave another point still inside.
                var total = Quaternion.identity;
                bool inside = false;
                for (int round = 0; round < 3; round++)
                {
                    if (!Worst(arm, out var point, out var target))
                        break;
                    inside = true;
                    var turn = Quaternion.FromToRotation(point - shoulder.position, target - shoulder.position);
                    shoulder.rotation = turn * shoulder.rotation;
                    total = turn * total;
                }
                // Ease: undo part of the turn while the weight is still coming in.
                float goal = inside ? 1f : 0f;
                m_Weight[arm] = settle ? goal : Mathf.MoveTowards(m_Weight[arm], goal, dt / Mathf.Max(0.01f, m_EaseTime));
                if (inside && m_Weight[arm] < 1f)
                    shoulder.rotation = Quaternion.Slerp(Quaternion.Inverse(total), Quaternion.identity, m_Weight[arm]) * shoulder.rotation;
            }
        }

        /// <summary>The arm's point deepest inside the cloth and where it has to go (straight out from the hips' axis).</summary>
        bool Worst(int arm, out Vector3 point, out Vector3 target)
        {
            point = target = default;
            float worst = 0f;
            var hipsRot = m_Hips.rotation;
            var inv = Quaternion.Inverse(hipsRot);
            float waistDepthRef = m_Spring != null ? m_Spring.WaistY : float.NaN;
            for (int i = arm * 4; i < arm * 4 + 4; i++)
            {
                var (a, b, t, radius) = k_Points[i];
                var ta = m_Animator.GetBoneTransform(a);
                var tb = m_Animator.GetBoneTransform(b);
                if (ta == null || tb == null)
                    continue;
                var p = Vector3.LerpUnclamped(ta.position, tb.position, t);
                var local = inv * (p - m_Hips.position);
                float h = Vector3.Dot(local, m_Up);
                var flat = local - m_Up * h;
                float r = flat.magnitude;
                if (r < 0.01f)
                    continue;
                float cloth = ClothRadius(h, flat);
                if (cloth <= 0f)
                    continue;
                var dirWorld = hipsRot * (flat / r);
                if (m_Spring != null && !float.IsNaN(waistDepthRef))
                    cloth += m_Spring.ExtraRadius(dirWorld, waistDepthRef - p.y);
                float need = cloth + m_Margin + radius - r;
                if (need > worst)
                {
                    worst = need;
                    point = p;
                    target = p + dirWorld * need;
                }
            }
            return worst > 0f;
        }
    }
}
