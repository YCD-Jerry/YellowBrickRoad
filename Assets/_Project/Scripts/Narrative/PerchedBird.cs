using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// A songbird alive on its limb (the user, 2026-11-02: "the three little birds could move a bit too"). The model has no
    /// bones, so the whole bird moves about its claws, the way small birds do: quick turns of the body, a peck now and then,
    /// a little hop that lands back on the same spot, a breath all the time. The claws stay where they are between hops.
    /// Every pose is a pure function of the time (PoseAt), from the bird's own seed.
    /// </summary>
    public class PerchedBird : MonoBehaviour
    {
        const float k_Beat = 2.3f;              // seconds between moves
        const float k_TurnSeconds = 0.14f;
        const float k_MaxTurn = 34f;
        const float k_PeckDegrees = 24f;
        const float k_HopHeight = 0.13f;
        const float k_HopSeconds = 0.3f;

        [SerializeField] int m_Seed;
        [Tooltip("Where the claws are, in the parent's space: what it all turns about.")]
        [SerializeField] Vector3 m_Claws;

        Vector3 m_Position, m_Scale;
        Quaternion m_Rotation;
        bool m_Ready;

        public void Configure(int seed, Vector3 claws)
        {
            m_Seed = seed;
            m_Claws = claws;
        }

        void Awake()
        {
            Ready();
            HoldTreeStill();
        }

        /// <summary>The tree it stands on stays out of the wind (YBR/OzFoliage), or the claws would part from the branch.</summary>
        void HoldTreeStill()
        {
            var tree = transform.parent != null ? transform.parent.GetComponent<Renderer>() : null;
            if (tree == null)
                return;
            var block = new MaterialPropertyBlock();
            tree.GetPropertyBlock(block);
            block.SetFloat("_YBR_WindStill", 1f);
            tree.SetPropertyBlock(block);
        }

        void Ready()
        {
            if (m_Ready)
                return;
            m_Ready = true;
            m_Position = transform.localPosition;
            m_Rotation = transform.localRotation;
            m_Scale = transform.localScale;
        }

        void Update() => PoseAt(Time.time);

        static float Hash(int a, int b)
        {
            int h = a * 73856093 ^ b * 19349663;
            h = (h ^ (h >> 13)) * 83492791;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        float YawOf(int beat) => (Hash(m_Seed, beat) - 0.5f) * 2f * k_MaxTurn;

        public void PoseAt(float time)
        {
            Ready();
            float t = time + m_Seed * 0.83f;
            int beat = Mathf.FloorToInt(t / k_Beat);
            float into = t - beat * k_Beat;

            float turn = 1f - Mathf.Clamp01(into / k_TurnSeconds);
            float yaw = Mathf.Lerp(YawOf(beat), YawOf(beat - 1), turn * turn * turn);

            float peck = 0f;
            if (Hash(m_Seed + 11, beat) < 0.35f)
            {
                // Two quick dips, in the second half of the beat.
                float u = (into - k_Beat * 0.45f) / 0.5f;
                if (u > 0f && u < 1f)
                    peck = Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Sin(u * Mathf.PI * 2f) * k_PeckDegrees;
            }

            float hop = 0f;
            if (Hash(m_Seed + 29, beat) < 0.16f)
            {
                float u = (into - k_Beat * 0.2f) / k_HopSeconds;
                if (u > 0f && u < 1f)
                    hop = 4f * u * (1f - u) * k_HopHeight;
            }

            float breath = Mathf.Sin((t + m_Seed) * Mathf.PI * 2f * 0.55f);

            // About the claws, upright in the world: the tree's own root is turned.
            var parent = transform.parent;
            var claws = parent.TransformPoint(m_Claws);
            var rest = parent.rotation * m_Rotation;
            var turned = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(peck, rest * Vector3.right);
            transform.rotation = turned * rest;
            transform.position = claws + turned * (parent.TransformPoint(m_Position) - claws) + Vector3.up * hop;
            transform.localScale = new Vector3(m_Scale.x * (1f - breath * 0.008f), m_Scale.y * (1f + breath * 0.012f), m_Scale.z * (1f - breath * 0.008f));
        }
    }
}
