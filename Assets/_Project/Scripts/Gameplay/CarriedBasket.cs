using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A basket carried by its handle in one hand. The arm swings as the walk or run has it (only eased a little
    /// out from the side), and the basket hangs from the hand like a pendulum, lagging and swinging with it (the
    /// user, 2026-10-28: "when she runs the basket should swing with her hand, not stay still"). It is kept out of
    /// the carrier's skirt (it used to go through it when she ran) by pushing only the basket: where it would come
    /// inside the skirt's width at its height it swings out from the handle, and only past its furthest tip is it
    /// held off a little further. Placed every frame after the animation, and after HandSkirtGuard (order 90) has
    /// turned the arm out at the shoulder, or the basket would be left behind where the hand was; its origin is its
    /// base, under the handle.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CarriedBasket : MonoBehaviour
    {
        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Body;
        [Tooltip("From the top of the handle, where the hand holds it, down to the basket's base (m).")]
        [SerializeField] float m_Drop = 0.25f;
        [Tooltip("How far above its base the basket is widest (m).")]
        [SerializeField] float m_Belly = 0.08f;
        [Tooltip("Half the basket's width (m).")]
        [SerializeField] float m_HalfWidth = 0.13f;
        [Tooltip("How far the skirt reaches out to the side at each height above the feet, walking or running (m; " +
                 "measured on Dorothy in her Oz clothes, docs/reviews/ch1-basket-20261028).")]
        [SerializeField] AnimationCurve m_Skirt = new(
            new Keyframe(0.25f, 0.30f), new Keyframe(0.35f, 0.28f), new Keyframe(0.45f, 0.25f),
            new Keyframe(0.55f, 0.23f), new Keyframe(0.65f, 0.22f), new Keyframe(0.75f, 0.17f), new Keyframe(0.9f, 0.16f));
        [Tooltip("The carrying arm is eased this far out from the side, on top of its own swing (deg).")]
        [SerializeField] float m_ArmOut = 16f;
        [Tooltip("How much of its swing the pendulum keeps from one frame to the next (0: none, 1: never settles).")]
        [SerializeField] float m_Inertia = 0.85f;
        [Tooltip("It swings at most this far from hanging straight down, before it is kept out of the skirt (deg).")]
        [SerializeField] float m_MaxSwing = 35f;
        [Tooltip("The basket swings out from the handle this far at most (deg).")]
        [SerializeField] float m_MaxTilt = 50f;

        float m_FeetBelow, m_Wider;
        Transform m_UpperArm;
        Vector3 m_Base, m_LastBase;
        bool m_Started;

        /// <summary>Takes the basket in `hand` (the hand bone, or a grip on it), alongside `body` (the carrier's root). A positive `drop` replaces m_Drop, for something with no long handle (Dorothy's silver shoes); `feetBelow` is for a story figure, whose root is at its middle; `wider` is how much wider than m_Skirt the carrier's clothes are (m).</summary>
        public void Hold(Transform hand, Transform body, float drop = 0f, float feetBelow = 0f, float wider = 0f)
        {
            if (drop > 0f)
                m_Drop = drop;
            m_FeetBelow = feetBelow;
            m_Wider = wider;
            m_Hand = hand;
            m_Body = body;
            m_UpperArm = null;
            var animator = hand.GetComponentInParent<Animator>();
            if (animator != null && animator.isHuman)
            {
                var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                m_UpperArm = right != null && hand.IsChildOf(right) ? right : left != null && hand.IsChildOf(left) ? left : null;
            }
            transform.SetParent(body, true);
            m_Started = false;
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

            // The arm keeps its swing, a little further out from the side.
            if (m_UpperArm != null)
            {
                // Turning about the forward axis takes a hanging arm towards the body's right.
                float outwards = Vector3.Dot(side, Vector3.Cross(up, forward)) > 0f ? m_ArmOut : -m_ArmOut;
                m_UpperArm.rotation = Quaternion.AngleAxis(outwards, forward) * m_UpperArm.rotation;
            }

            var grip = m_Hand.position;
            if (!m_Started)
            {
                m_Base = m_LastBase = grip - up * m_Drop;
                m_Started = true;
            }

            // The pendulum (Verlet): carry on as it was going, fall, and hang the handle's length below the hand.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var velocity = (m_Base - m_LastBase) * m_Inertia;
            m_LastBase = m_Base;
            m_Base += velocity + Physics.gravity * dt * dt;
            var swing = (m_Base - grip).normalized;
            if (Vector3.Angle(swing, Vector3.down) > m_MaxSwing)
                swing = Vector3.RotateTowards(Vector3.down, swing, m_MaxSwing * Mathf.Deg2Rad, 0f);
            m_Base = grip + swing * m_Drop;

            // Out of the skirt: at the heights its widest point and its base hang, it must be this far out.
            float feet = m_Body.position.y - m_FeetBelow;
            float clear = Mathf.Max(m_Skirt.Evaluate(m_Base.y + m_Belly - feet), m_Skirt.Evaluate(m_Base.y - feet)) + m_Wider + m_HalfWidth + 0.01f;
            float sideways = Vector3.Dot(m_Base - m_Body.position, side);
            if (sideways < clear)
            {
                // Swing out from the handle, as far as the tip allows; hold it off a little further past that.
                var hang = (m_Base - grip) / m_Drop;
                float handOut = Vector3.Dot(grip - m_Body.position, side);
                float sinTilt = Mathf.Clamp((clear - handOut) / m_Drop, 0f, Mathf.Sin(m_MaxTilt * Mathf.Deg2Rad));
                var flatHang = hang - side * Vector3.Dot(hang, side);
                flatHang.y = Mathf.Min(flatHang.y, 0f);
                var outwards = (flatHang.normalized * Mathf.Sqrt(1f - sinTilt * sinTilt) + side * sinTilt).normalized;
                m_Base = grip + outwards * m_Drop;
                float still = clear - Vector3.Dot(m_Base - m_Body.position, side);
                if (still > 0f)
                    m_Base += side * still;
                m_LastBase = Vector3.Lerp(m_LastBase, m_Base, 0.5f);     // a knock off the skirt takes some swing out
            }

            var basketUp = (grip - m_Base).normalized;
            var facing = Vector3.ProjectOnPlane(side, basketUp);
            transform.SetPositionAndRotation(m_Base,
                Quaternion.LookRotation(facing.sqrMagnitude > 0.0001f ? facing : forward, basketUp));
        }
    }
}
