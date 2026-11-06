using UnityEngine;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// The Tripo Witch's arms over her clips, for what WitchBoss does with her: the umbrella stays in her right fist wherever the arm goes, and the arm goes up with the umbrella as she winds it back and
    /// strikes; both arms rise before her for the spell (the bar's warning). WitchBoss turns the umbrella about its fist; this only moves the fist to the hand and the arm under it.
    /// A pure function of what the boss is doing and how far into it, so fixed-time samples show the game. Each turn starts from the pose the clip gave this frame.
    /// </summary>
    public class Ch7WitchBody : MonoBehaviour
    {
        const float k_SwingLift = 150f, k_SpellLift = 75f, k_SpellBend = 40f;

        [SerializeField] WitchBoss m_Boss;
        [SerializeField] Transform m_Fist, m_RightUpper, m_RightLower, m_RightHand, m_LeftUpper, m_LeftLower;
        [SerializeField] float m_RestPitch = 60f, m_WindPitch = -110f;

        public void Configure(WitchBoss boss, Animator rig, Transform fist)
        {
            m_Boss = boss;
            m_Fist = fist;
            m_RightUpper = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            m_RightLower = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            m_RightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            m_LeftUpper = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            m_LeftLower = rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        }

        void LateUpdate() => Pose();

        /// <summary>Lays the arms over the clip's pose and puts the fist in the hand. Public for fixed-time samples.</summary>
        public void Pose()
        {
            var side = transform.right;
            // How far the umbrella is raised: 0 at her side, 1 wound back over her head; the strike brings it down past her side.
            float pitch = Mathf.DeltaAngle(0f, m_Fist.localEulerAngles.x);
            float lift = Mathf.Clamp01(Mathf.InverseLerp(m_RestPitch, m_WindPitch, pitch));
            float spell = m_Boss != null && m_Boss.Current == WitchBoss.Move.Bar ? Mathf.Clamp01(m_Boss.Since / 0.4f) : 0f;
            // Unity's turn about +x swings a hanging arm back, so up in front is the negative angle.
            Turn(m_RightUpper, side, -Mathf.Max(lift * k_SwingLift, spell * k_SpellLift));
            Turn(m_RightLower, side, -spell * k_SpellBend);
            Turn(m_LeftUpper, side, -spell * k_SpellLift);
            Turn(m_LeftLower, side, -spell * k_SpellBend);
            m_Fist.position = m_RightHand.position;
        }

        static void Turn(Transform bone, Vector3 axis, float degrees)
        {
            if (bone != null && degrees != 0f)
                bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
