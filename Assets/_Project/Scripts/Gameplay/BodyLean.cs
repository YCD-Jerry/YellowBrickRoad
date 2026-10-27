using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A bow or a stretch for a Humanoid figure that bends at the waist instead of tipping the whole
    /// figure over like a plank (the user, 2026-10-28: the Scarecrow's and the Tin Woodman's bows looked
    /// "extremely odd"). After the Animator has posed him, the spine, chest and head bones are turned
    /// forward by <see cref="Forward"/> degrees about the figure's own sideways axis, shared between them,
    /// so his feet stay planted and only his upper body folds. A director animates Forward over a moment.
    /// </summary>
    public class BodyLean : MonoBehaviour
    {
        [SerializeField] Animator m_Animator;
        [Tooltip("The figure's root: the lean turns about its right-hand axis.")]
        [SerializeField] Transform m_Root;
        [Tooltip("How the lean is shared between spine, chest and head (adds up to about 1).")]
        [SerializeField] Vector3 m_Shares = new(0.45f, 0.35f, 0.2f);

        /// <summary>Degrees of lean at the waist right now: positive bows forward, negative leans back.</summary>
        public float Forward { get; set; }

        Transform m_Spine, m_Chest, m_Head;

        public void Configure(Animator animator, Transform root)
        {
            m_Animator = animator;
            m_Root = root;
        }

        void Start()
        {
            if (m_Animator == null || m_Animator.avatar == null || !m_Animator.avatar.isHuman)
                return;
            m_Spine = m_Animator.GetBoneTransform(HumanBodyBones.Spine);
            m_Chest = m_Animator.GetBoneTransform(HumanBodyBones.Chest) ?? m_Animator.GetBoneTransform(HumanBodyBones.UpperChest);
            m_Head = m_Animator.GetBoneTransform(HumanBodyBones.Neck) ?? m_Animator.GetBoneTransform(HumanBodyBones.Head);
        }

        void LateUpdate()
        {
            if (Mathf.Abs(Forward) < 0.01f)
                return;
            var axis = (m_Root != null ? m_Root : transform).right;
            Turn(m_Spine, m_Shares.x);
            Turn(m_Chest, m_Shares.y);
            Turn(m_Head, m_Shares.z);
            void Turn(Transform bone, float share)
            {
                if (bone != null)
                    bone.rotation = Quaternion.AngleAxis(Forward * share, axis) * bone.rotation;
            }
        }
    }
}
