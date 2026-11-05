using UnityEngine;
using UnityEngine.SceneManagement;

namespace YBR.Gameplay
{
    /// <summary>
    /// The Winged Monkeys' wings (the commander, 2026-11-06): Tripo rigged only the body, so figure_wings.py gave the model three
    /// bones a side under Spine2 (WingL1..3, WingR1..3: root to the top of the arc, out to the wrist, down the primaries).
    /// Not Humanoid bones: the avatar and the clips are untouched. Every frame, after the Animator, each bone is turned from
    /// its rest by angles that are a pure function of the time and the mode, so fixed-time samples show exactly what plays:
    /// <list type="bullet">
    /// <item>Flap: the beat, at Ch7Flyer's rate, the top of the stroke where its body starts to rise; the hand tucks on the way up.</item>
    /// <item>Glide: spread and flat, a slow small give at the tips.</item>
    /// <item>Fold: on the ground, close to the back, breathing.</item>
    /// </list>
    /// Auto (the default) chooses by itself: on the ground it folds; in the air it flaps when slow or climbing and glides when it
    /// is going fast or coming down, easing between them. Each turn is "from one way toward another" in the figure's space at
    /// rest (the trailing edge from down toward back, ...), the same as figure_wings.py's look-dev in Blender.
    /// It installs itself on every figure whose skeleton has the wing bones, so no builder needs to add it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class WingBeat : MonoBehaviour
    {
        public enum Mode { Auto, Flap, Glide, Fold }

        public const float Beat = 8.5f;               // radians a second: Ch7Flyer's beat
        const float k_Ease = 0.35f;                   // s, between modes
        const float k_AirFrom = 0.25f;                // m over the ground under it
        const float k_GlideSpeed = 7f;                // m/s: from here on it only glides, unless climbing

        [Tooltip("Auto chooses from how it moves; the others hold that mode.")]
        public Mode Hold = Mode.Auto;
        [Tooltip("Added to the time, to put a flock out of step; Ch7Flyer's own seed keeps the body with its wings.")]
        public float TimeOffset;

        static readonly string[] k_Names = { "WingL1", "WingL2", "WingL3", "WingR1", "WingR2", "WingR3" };

        struct Bone
        {
            public Transform T;
            public Quaternion RestLocal;    // its rotation relative to its parent at rest
            public Quaternion Rest;         // its rotation in the figure's space at rest
        }

        Bone[] m_Bones;
        Vector3 m_Last;
        float m_Flap, m_Glide, m_Fold = 1f;
        bool m_Ready;

        public struct Angles
        {
            public float Pitch, Rise, Open2, Open3;

            public static Angles Lerp(Angles a, Angles b, float t) => new Angles
            {
                Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), Rise = Mathf.Lerp(a.Rise, b.Rise, t),
                Open2 = Mathf.Lerp(a.Open2, b.Open2, t), Open3 = Mathf.Lerp(a.Open3, b.Open3, t),
            };
        }

        /// <summary>The three modes' angles at a time (degrees). Public for fixed-time samples.</summary>
        public static Angles Flap(float t)
        {
            float a = t * Beat + Mathf.PI / 2f;
            float up = Mathf.Max(0f, -Mathf.Sin(a));
            return new Angles { Pitch = 72f + 8f * Mathf.Sin(a), Rise = 12f + 40f * Mathf.Cos(a), Open2 = 36f - 22f * up, Open3 = 58f - 44f * up };
        }

        public static Angles Glide(float t) => new Angles { Pitch = 76f, Rise = 6f + 1.5f * Mathf.Sin(t * 1.3f), Open2 = 34f, Open3 = 56f + 2.5f * Mathf.Sin(t * 1.9f + 0.7f) };

        public static Angles Fold(float t) => new Angles { Pitch = 8f, Rise = -6f + 1.5f * Mathf.Sin(t * 0.8f), Open2 = -6f, Open3 = -10f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnLoad()
        {
            InstallAll();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => InstallAll();

        /// <summary>Adds the component to every Animator (active or not) whose skeleton has the wing bones.</summary>
        public static void InstallAll()
        {
            foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (animator.GetComponent<WingBeat>() == null && FindDeep(animator.transform, k_Names[0]) != null)
                    animator.gameObject.AddComponent<WingBeat>();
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

        void OnEnable()
        {
            m_Last = transform.position;
            Prepare();
        }

        /// <summary>Finds the bones and their rest from the skin's bind poses (the Animator may already have moved the body).</summary>
        public bool Prepare()
        {
            if (m_Ready)
                return true;
            var skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || skin.sharedMesh == null)
                return false;
            var bones = skin.bones;
            var binds = skin.sharedMesh.bindposes;
            var toFigure = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            m_Bones = new Bone[k_Names.Length];
            for (int i = 0; i < k_Names.Length; i++)
            {
                int at = System.Array.FindIndex(bones, b => b != null && b.name == k_Names[i]);
                if (at < 0)
                    return false;
                var rest = (toFigure * binds[at].inverse).rotation;
                m_Bones[i] = new Bone { T = bones[at], RestLocal = bones[at].localRotation, Rest = rest };
            }
            m_Ready = true;
            return true;
        }

        void LateUpdate()
        {
            if (!m_Ready)
                return;
            float dt = Time.deltaTime;
            var moved = dt > 0f ? (transform.position - m_Last) / dt : Vector3.zero;
            m_Last = transform.position;
            float flap = 0f, glide = 0f, fold = 0f;
            switch (Hold)
            {
                case Mode.Flap: flap = 1f; break;
                case Mode.Glide: glide = 1f; break;
                case Mode.Fold: fold = 1f; break;
                default:
                    bool air = !Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 0.3f + k_AirFrom, ~(1 << 2), QueryTriggerInteraction.Ignore);
                    if (!air)
                        fold = 1f;
                    else
                    {
                        float speed = new Vector2(moved.x, moved.z).magnitude;
                        flap = Mathf.Clamp01(1.3f - speed / k_GlideSpeed + moved.y * 1.5f);
                        glide = 1f - flap;
                    }
                    break;
            }
            float ease = dt > 0f ? 1f - Mathf.Exp(-dt / k_Ease) : 1f;
            m_Flap = Mathf.Lerp(m_Flap, flap, ease);
            m_Glide = Mathf.Lerp(m_Glide, glide, ease);
            m_Fold = Mathf.Lerp(m_Fold, fold, ease);
            Apply(Blend(Time.time + TimeOffset, m_Flap, m_Glide, m_Fold));
        }

        /// <summary>The angles for these weights of the three modes at a time.</summary>
        public static Angles Blend(float t, float flap, float glide, float fold)
        {
            float total = Mathf.Max(flap + glide + fold, 1e-4f);
            var a = Angles.Lerp(Fold(t), Glide(t), glide / total);
            return Angles.Lerp(a, Flap(t), flap / total);
        }

        /// <summary>Poses the wings. Public for fixed-time samples in the editor (call Prepare first).</summary>
        public void Apply(Angles angles)
        {
            for (int side = 0; side < 2; side++)
            {
                // The figure's left is -x in Unity (it faces +z).
                var outward = side == 0 ? Vector3.left : Vector3.right;
                var first = Towards(outward, Vector3.up, angles.Rise) * Towards(Vector3.down, Vector3.back, angles.Pitch);
                Turn(m_Bones[side * 3], first);
                Turn(m_Bones[side * 3 + 1], Towards(Vector3.down, outward, angles.Open2));
                Turn(m_Bones[side * 3 + 2], Towards(Vector3.down, outward, angles.Open3));
            }
        }

        static void Turn(Bone bone, Quaternion turn) => bone.T.localRotation = bone.RestLocal * (Quaternion.Inverse(bone.Rest) * turn * bone.Rest);

        static Quaternion Towards(Vector3 a, Vector3 b, float degrees) => Quaternion.AngleAxis(degrees, Vector3.Cross(a, b));
    }
}
