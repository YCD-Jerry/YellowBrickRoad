using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A figure carried by one arm (book VIII: the Stork "with her great claws grabbed the Scarecrow by the arm"):
    /// after the Animator, the right arm is drawn straight up to the grip, the left hangs, the legs trail and swing
    /// with how fast the carrier goes, and the whole figure hangs from that hand. Turned on it eases in; a
    /// fixed-time look calls Hold directly.
    /// </summary>
    public class HangFromGrip : MonoBehaviour
    {
        Transform m_Grip;
        Animator m_Animator;
        Vector3 m_LastGrip;
        Vector3 m_Swing;
        float m_Weight;

        public void Begin(Transform grip)
        {
            m_Grip = grip;
            m_Animator = GetComponentInChildren<Animator>();
            m_LastGrip = grip.position;
            m_Swing = Vector3.zero;
            m_Weight = 0f;
            enabled = true;
        }

        /// <summary>From one thing to another without easing back through his standing pose (the pole to her claws).</summary>
        public void Regrip(Transform grip)
        {
            m_Grip = grip;
            m_LastGrip = grip.position;
        }

        public void End()
        {
            m_Grip = null;
            enabled = false;
        }

        void LateUpdate()
        {
            if (m_Grip == null || Time.deltaTime <= 0f)
                return;
            m_Weight = Mathf.MoveTowards(m_Weight, 1f, Time.deltaTime / 0.35f);
            var velocity = (m_Grip.position - m_LastGrip) / Time.deltaTime;
            m_LastGrip = m_Grip.position;
            // He trails behind the way she goes, a damped pendulum.
            var drag = Vector3.ClampMagnitude(-velocity * 0.09f, 0.75f);
            m_Swing = Vector3.Lerp(m_Swing, drag, 1f - Mathf.Exp(-Time.deltaTime * 2.2f));
            Hold(m_Swing, Time.time, Mathf.SmoothStep(0f, 1f, m_Weight));
        }

        /// <summary>The pose: `swing` is how far the feet trail (m per metre of him), `time` the slow kick of the legs.</summary>
        public void Hold(Vector3 swing, float time, float weight = 1f)
        {
            if (m_Animator == null)
                m_Animator = GetComponentInChildren<Animator>();
            if (m_Animator == null || !m_Animator.isHuman || m_Grip == null)
                return;
            // The hanging line from the hand down, tilted by the swing.
            var down = (Vector3.down + swing).normalized;
            var flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            var turn = Quaternion.LookRotation(flat.sqrMagnitude > 0.1f ? flat.normalized : Vector3.forward, -down);
            transform.rotation = Quaternion.Slerp(transform.rotation, turn, weight);

            var right = transform.right;
            var forward = transform.forward;
            Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, -down, weight);
            Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, -down, weight);
            Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, down - right * 0.25f, weight);
            Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, down - right * 0.25f + forward * 0.2f, weight);
            // Loose legs (he is straw): a slow kick, opposite each other, and a bent knee.
            float kick = Mathf.Sin(time * 2.1f) * 0.24f;
            Aim(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, down + forward * (0.1f + kick) + right * 0.08f, weight);
            Aim(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, down - forward * (0.18f - kick * 0.4f), weight);
            Aim(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, down + forward * (0.1f - kick) - right * 0.08f, weight);
            Aim(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, down - forward * (0.18f + kick * 0.4f), weight);

            // Then the whole figure is moved so the hand is in her claws.
            var hand = m_Animator.GetBoneTransform(HumanBodyBones.RightHand);
            transform.position += (m_Grip.position - hand.position) * weight;
        }

        /// <summary>Hold, for a fixed-time look with nothing playing.</summary>
        public void HoldAt(Transform grip, Vector3 swing, float time)
        {
            m_Grip = grip;
            Hold(swing, time);
        }

        void Aim(HumanBodyBones bone, HumanBodyBones next, Vector3 direction, float weight)
        {
            var a = m_Animator.GetBoneTransform(bone);
            var b = m_Animator.GetBoneTransform(next);
            if (a == null || b == null)
                return;
            var turn = Quaternion.FromToRotation(b.position - a.position, direction);
            a.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * a.rotation;
        }
    }
}
