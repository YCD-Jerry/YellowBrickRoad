using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Small steps under a long gown. The Witch's robe has no skirt bones (SkirtSpring), so at a full walking stride her
    /// legs came out through it (audit, 2026-11-03). After the Animator has posed her, while she walks, each leg bone is
    /// brought most of the way back to where it was as she last stood: the upper body keeps the walk, the legs stay inside
    /// the cloth. Standing, nothing changes. Only for figures whose whole lower body is a long skirt.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public class ShortSteps : MonoBehaviour
    {
        [Tooltip("How much of the clip's leg swing is kept.")]
        [SerializeField, Range(0f, 1f)] float m_Swing = 0.28f;

        public float Swing { set => m_Swing = value; }

        static readonly HumanBodyBones[] k_Legs =
        {
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
        };
        static readonly int k_Speed = Animator.StringToHash("Speed");

        Animator m_Animator;
        Transform[] m_Bones;
        Quaternion[] m_Standing;
        bool m_HasStood;

        void Start()
        {
            m_Animator = GetComponentInChildren<Animator>();
            if (m_Animator == null || m_Animator.avatar == null || !m_Animator.avatar.isHuman)
            {
                enabled = false;
                return;
            }
            m_Bones = new Transform[k_Legs.Length];
            m_Standing = new Quaternion[k_Legs.Length];
            for (int i = 0; i < k_Legs.Length; i++)
                m_Bones[i] = m_Animator.GetBoneTransform(k_Legs[i]);
        }

        void LateUpdate()
        {
            if (m_Animator.GetFloat(k_Speed) < 0.05f)
            {
                for (int i = 0; i < m_Bones.Length; i++)
                    if (m_Bones[i] != null)
                        m_Standing[i] = m_Bones[i].localRotation;
                m_HasStood = true;
                return;
            }
            if (!m_HasStood)
                return;
            for (int i = 0; i < m_Bones.Length; i++)
                if (m_Bones[i] != null)
                    m_Bones[i].localRotation = Quaternion.Slerp(m_Standing[i], m_Bones[i].localRotation, m_Swing);
        }
    }
}
