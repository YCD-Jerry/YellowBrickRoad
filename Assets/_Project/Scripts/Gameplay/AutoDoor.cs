using System.Collections.Generic;
using UnityEngine;
using YBR.Audio;

namespace YBR.Gameplay
{
    /// <summary>
    /// A pair of leaves that open by themselves when anyone comes to the doorway, from either side, always the same way (the guest room's, the user, N-166), and shut
    /// when no one is near. Each leaf's collider moves with it, solid in every state. A leaf never swings through anyone: it waits, where it is, till they have stepped clear.
    /// </summary>
    public class AutoDoor : MonoBehaviour
    {
        [SerializeField] Transform[] m_Leaves;
        [Tooltip("Degrees about up that each leaf turns to open.")]
        [SerializeField] float[] m_Turns;
        [SerializeField] float m_LeafWidth = 1f;
        [Tooltip("Far enough that a walker reaches it open, and clear of its swing.")]
        [SerializeField] float m_OpensWithin = 2.6f;
        [SerializeField] float m_Seconds = 0.8f;

        const float k_BodyRadius = 0.42f;

        readonly List<Transform> m_People = new();
        float m_Open;
        bool m_Wanted;

        public void Configure(Transform[] leaves, float[] turns, float leafWidth)
        {
            m_Leaves = leaves;
            m_Turns = turns;
            m_LeafWidth = leafWidth;
        }

        void Start()
        {
            var her = GameObject.FindWithTag("Player");
            if (her != null)
                m_People.Add(her.transform);
            foreach (var walker in FindObjectsByType<CompanionFollower>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                m_People.Add(walker.transform);
        }

        void Update()
        {
            bool wanted = false;
            foreach (var one in m_People)
                if (one != null && one.gameObject.activeInHierarchy && Flat(one.position - transform.position).sqrMagnitude < m_OpensWithin * m_OpensWithin)
                    wanted = true;
            if (wanted != m_Wanted)
            {
                m_Wanted = wanted;
                AudioDirector.PlayAt(wanted ? AudioDirector.Prefer("SFX-130", "SFX-24") : AudioDirector.Prefer("SFX-131", "SFX-24"), transform.position, 0.3f);
            }
            float next = Mathf.MoveTowards(m_Open, wanted ? 1f : 0f, Time.deltaTime / m_Seconds);
            if (Mathf.Approximately(next, m_Open) || SomeoneIn(next))
                return;
            m_Open = next;
            Pose(m_Open);
        }

        void Pose(float open)
        {
            float k = Mathf.SmoothStep(0f, 1f, open);
            for (int i = 0; i < m_Leaves.Length; i++)
                m_Leaves[i].localRotation = Quaternion.Euler(0f, m_Turns[i] * k, 0f);
        }

        /// <summary>Would a leaf, at this much open, stand where someone is?</summary>
        bool SomeoneIn(float open)
        {
            float k = Mathf.SmoothStep(0f, 1f, open);
            for (int i = 0; i < m_Leaves.Length; i++)
            {
                var hinge = Flat(m_Leaves[i].position);
                // Shut, a leaf lies along its hinge's local z toward the doorway's middle.
                var along = m_Leaves[i].parent.rotation * Quaternion.Euler(0f, m_Turns[i] * k, 0f) * Flat(transform.position - m_Leaves[i].position).normalized;
                var tip = hinge + along * m_LeafWidth;
                foreach (var one in m_People)
                {
                    if (one == null || !one.gameObject.activeInHierarchy)
                        continue;
                    var p = Flat(one.position);
                    var seg = tip - hinge;
                    float t = Mathf.Clamp01(Vector3.Dot(p - hinge, seg) / seg.sqrMagnitude);
                    if ((hinge + seg * t - p).sqrMagnitude < k_BodyRadius * k_BodyRadius)
                        return true;
                }
            }
            return false;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
