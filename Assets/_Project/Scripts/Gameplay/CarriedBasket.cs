using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A basket carried by its handle in one hand, kept clear of the carrier's skirt (the user, 2026-10-28: it
    /// went through Dorothy's skirt whenever she ran). Every frame, after the animation, the carrying arm is set in
    /// a steady carrying pose (out from the side, the elbow a little bent, no swing), as a child holds a basket,
    /// and the basket hangs from the hand; where the skirt is wider than the arm holds it off, the basket tips out
    /// from the handle, up to a limit. The basket's origin is its base, under the handle.
    /// </summary>
    public class CarriedBasket : MonoBehaviour
    {
        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Body;
        [Tooltip("From the top of the handle, where the hand holds it, down to the basket's base (m).")]
        [SerializeField] float m_Drop = 0.25f;
        [Tooltip("How far above its base the basket is widest (m).")]
        [SerializeField] float m_Belly = 0.08f;
        [Tooltip("Half the basket's width (m).")]
        [SerializeField] float m_HalfWidth = 0.14f;
        [Tooltip("How far the skirt reaches out to the side at each height above the feet, walking or running (m; " +
                 "measured on Dorothy in her Oz clothes, docs/reviews/ch1-basket-20261028).")]
        [SerializeField] AnimationCurve m_Skirt = new(
            new Keyframe(0.25f, 0.32f), new Keyframe(0.35f, 0.30f), new Keyframe(0.45f, 0.26f),
            new Keyframe(0.55f, 0.24f), new Keyframe(0.65f, 0.24f), new Keyframe(0.75f, 0.18f), new Keyframe(0.9f, 0.18f));
        [Tooltip("The carrying arm hangs this far out from the side (deg).")]
        [SerializeField] float m_ArmOut = 30f;
        [Tooltip("The forearm is bent this far forward from the upper arm (deg).")]
        [SerializeField] float m_ElbowBend = 20f;
        [Tooltip("The basket tips out from the handle this far at most (deg).")]
        [SerializeField] float m_MaxTilt = 30f;

        Transform m_UpperArm, m_Elbow, m_Wrist;
        Vector3 m_Hang = Vector3.down;

        /// <summary>Takes the basket in `hand` (the hand bone, or a grip on it), alongside `body` (the carrier's root).</summary>
        public void Hold(Transform hand, Transform body)
        {
            m_Hand = hand;
            m_Body = body;
            m_Hang = Vector3.down;
            m_UpperArm = m_Elbow = m_Wrist = null;
            var animator = hand.GetComponentInParent<Animator>();
            if (animator != null && animator.isHuman)
            {
                var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                bool isRight = right != null && hand.IsChildOf(right);
                if (isRight || (left != null && hand.IsChildOf(left)))
                {
                    m_UpperArm = isRight ? right : left;
                    m_Elbow = animator.GetBoneTransform(isRight ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                    m_Wrist = animator.GetBoneTransform(isRight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                }
            }
            transform.SetParent(body, true);
            enabled = true;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (m_Hand == null || m_Body == null)
                return;
            var up = Vector3.up;
            var forward = Vector3.ProjectOnPlane(m_Body.forward, up).normalized;
            var side = Vector3.Cross(up, forward);      // the body's right
            if (Vector3.Dot(m_Hand.position - m_Body.position, side) < 0f)
                side = -side;

            if (m_UpperArm != null && m_Elbow != null && m_Wrist != null)
            {
                // The steady carrying pose: the upper arm down and out to the side, the forearm a little forward.
                var upperArm = (Vector3.down * Mathf.Cos(m_ArmOut * Mathf.Deg2Rad) + side * Mathf.Sin(m_ArmOut * Mathf.Deg2Rad)).normalized;
                m_UpperArm.rotation = Quaternion.FromToRotation(m_Elbow.position - m_UpperArm.position, upperArm) * m_UpperArm.rotation;
                var forearm = (upperArm * Mathf.Cos(m_ElbowBend * Mathf.Deg2Rad) + forward * Mathf.Sin(m_ElbowBend * Mathf.Deg2Rad)).normalized;
                m_Elbow.rotation = Quaternion.FromToRotation(m_Wrist.position - m_Elbow.position, forearm) * m_Elbow.rotation;
            }

            // Tip out from the handle as far as the skirt at the basket's height asks, up to the limit.
            var grip = m_Hand.position;
            float handOut = Vector3.Dot(grip - m_Body.position, side);
            float reach = m_Drop - m_Belly;
            float feet = m_Body.position.y;
            float skirt = Mathf.Max(m_Skirt.Evaluate(grip.y - m_Drop + m_Belly - feet), m_Skirt.Evaluate(grip.y - m_Drop - feet));
            float sinTilt = Mathf.Clamp((skirt + m_HalfWidth + 0.02f - handOut) / reach, 0f, Mathf.Sin(m_MaxTilt * Mathf.Deg2Rad));
            var target = Vector3.down * Mathf.Sqrt(1f - sinTilt * sinTilt) + side * sinTilt;
            m_Hang = Vector3.Slerp(m_Hang, target, 1f - Mathf.Exp(-14f * Time.deltaTime)).normalized;
            // Easing must never let it swing back into the skirt.
            if (Vector3.Dot(m_Hang, side) < sinTilt)
                m_Hang = target;

            var basketUp = -m_Hang;
            var facing = Vector3.ProjectOnPlane(side, basketUp);
            transform.SetPositionAndRotation(grip + m_Hang * m_Drop,
                Quaternion.LookRotation(facing.sqrMagnitude > 0.0001f ? facing : forward, basketUp));
        }
    }
}
