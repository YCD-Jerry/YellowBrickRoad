using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// Lets a story director keep posing a rigged Humanoid with the plain pivots it posed the box
    /// stand-in with (Chapter 3's Tin Woodman: Head, ShoulderL/R, HipL/R; the user, 2026-10-28, the
    /// Tripo model in). The pivots stay, invisible; each frame after the Animator has written its pose,
    /// this turns the matching bones toward what the pivots say: the head's turn, each upper arm swung up
    /// in front (0 hanging, an axe overhead at 165 degrees, a chop's follow-through at 60), each thigh's
    /// stride. A pivot at rest leaves the animation alone. While <see cref="Frozen"/> (rusted stiff:
    /// until his NavMesh agent is switched on, when his legs are oiled) the Animator holds still.
    /// Bone turns rather than muscles: on this rig the arm muscles swing the arm across the body.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class PivotPose : MonoBehaviour
    {
        [SerializeField] Transform m_Head;
        [SerializeField] Transform m_ShoulderL;
        [SerializeField] Transform m_ShoulderR;
        [SerializeField] Transform m_HipL;
        [SerializeField] Transform m_HipR;
        [Tooltip("Frozen while this agent is off (rusted); empty: never frozen.")]
        [SerializeField] NavMeshAgent m_FreezeUntil;
        [Tooltip("Arms point exactly where the shoulder pivots' -y points (the Scarecrow's arms along his crossbar), instead of the Tin Woodman's swing up in front.")]
        [SerializeField] bool m_DirectArms;
        [Tooltip("Arms and legs are posed only while frozen; once he walks the animation has them (the head still turns).")]
        [SerializeField] bool m_LimbsOnlyWhileFrozen;

        Animator m_Animator;
        Transform m_HeadBone, m_ArmL, m_ForeL, m_ArmR, m_ForeR, m_ThighL, m_ShinL, m_ThighR, m_ShinR;

        public bool Frozen => m_FreezeUntil != null && !m_FreezeUntil.enabled;

        public void Configure(Transform head, Transform shoulderL, Transform shoulderR, Transform hipL, Transform hipR, NavMeshAgent freezeUntil,
            bool directArms = false, bool limbsOnlyWhileFrozen = false)
        {
            m_DirectArms = directArms;
            m_LimbsOnlyWhileFrozen = limbsOnlyWhileFrozen;
            m_Head = head;
            m_ShoulderL = shoulderL;
            m_ShoulderR = shoulderR;
            m_HipL = hipL;
            m_HipR = hipR;
            m_FreezeUntil = freezeUntil;
        }

        void Awake()
        {
            m_Animator = GetComponent<Animator>();
            if (!m_Animator.isHuman)
            {
                enabled = false;
                return;
            }
            Transform B(HumanBodyBones bone) => m_Animator.GetBoneTransform(bone);
            m_HeadBone = B(HumanBodyBones.Head);
            m_ArmL = B(HumanBodyBones.LeftUpperArm);
            m_ForeL = B(HumanBodyBones.LeftLowerArm);
            m_ArmR = B(HumanBodyBones.RightUpperArm);
            m_ForeR = B(HumanBodyBones.RightLowerArm);
            m_ThighL = B(HumanBodyBones.LeftUpperLeg);
            m_ShinL = B(HumanBodyBones.LeftLowerLeg);
            m_ThighR = B(HumanBodyBones.RightUpperLeg);
            m_ShinR = B(HumanBodyBones.RightLowerLeg);
        }

        void LateUpdate()
        {
            m_Animator.speed = Frozen ? 0f : 1f;
            var body = transform.parent != null ? transform.parent : transform;

            if (m_Head != null && m_HeadBone != null)
            {
                var look = m_Head.localRotation * Vector3.forward;
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) > 0.5f)
                    m_HeadBone.rotation = Quaternion.AngleAxis(Mathf.Clamp(yaw, -70f, 70f), body.up) * m_HeadBone.rotation;
            }
            if (m_LimbsOnlyWhileFrozen && !Frozen)
                return;
            if (m_DirectArms)
            {
                DirectArm(m_ShoulderL, m_ArmL, m_ForeL, body);
                DirectArm(m_ShoulderR, m_ArmR, m_ForeR, body);
            }
            else
            {
                Arm(m_ShoulderL, m_ArmL, m_ForeL, -1f, body);
                Arm(m_ShoulderR, m_ArmR, m_ForeR, 1f, body);
            }
            Leg(m_HipL, m_ThighL, m_ShinL, body);
            Leg(m_HipR, m_ThighR, m_ShinR, body);
        }

        /// <summary>Turns `bone` so the line from it to `next` points along `direction` (world).</summary>
        static void Aim(Transform bone, Transform next, Vector3 direction, float weight)
        {
            var now = next.position - bone.position;
            if (now.sqrMagnitude < 1e-6f)
                return;
            var turn = Quaternion.FromToRotation(now, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
        }

        /// <summary>The shoulder pivot's lift (its -y: 0 hanging, 165 overhead) as the upper arm swung up in front.</summary>
        static void Arm(Transform shoulder, Transform arm, Transform fore, float side, Transform body)
        {
            if (shoulder == null || arm == null || fore == null)
                return;
            var hang = shoulder.localRotation * Vector3.down;
            float lift = Vector3.Angle(Vector3.down, hang);
            if (lift < 4f)
                return;
            float a = lift * Mathf.Deg2Rad;
            // Up in front of him, and a little in toward the middle as it rises (both hands on one haft).
            var local = new Vector3(-side * 0.18f * Mathf.Sin(a * 0.5f), -Mathf.Cos(a), Mathf.Sin(a));
            Aim(arm, fore, body.TransformDirection(local.normalized), Mathf.Clamp01((lift - 4f) / 20f));
        }

        /// <summary>The upper arm laid along the shoulder pivot's -y, whatever way that points.</summary>
        static void DirectArm(Transform shoulder, Transform arm, Transform fore, Transform body)
        {
            if (shoulder == null || arm == null || fore == null)
                return;
            var along = shoulder.localRotation * Vector3.down;
            if (Vector3.Angle(Vector3.down, along) < 4f)
                return;
            Aim(arm, fore, body.TransformDirection(along), 1f);
            // The forearm straight on from it.
            var hand = fore.childCount > 0 ? fore.GetChild(0) : null;
            if (hand != null)
                Aim(fore, hand, body.TransformDirection(along), 1f);
        }

        /// <summary>The hip pivot's swing (its -y tipped forward or back) as the thigh's stride.</summary>
        static void Leg(Transform hip, Transform thigh, Transform shin, Transform body)
        {
            if (hip == null || thigh == null || shin == null)
                return;
            var leg = hip.localRotation * Vector3.down;
            float swing = Mathf.Atan2(leg.z, -leg.y);      // forward positive
            if (Mathf.Abs(swing) < 0.01f)
                return;
            var now = body.InverseTransformDirection(shin.position - thigh.position).normalized;
            var want = new Vector3(now.x, -Mathf.Cos(swing), Mathf.Sin(swing));
            Aim(thigh, shin, body.TransformDirection(want.normalized), 1f);
        }
    }
}
