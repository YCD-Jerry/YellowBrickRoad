using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Lifts one arm over whatever the Animator played, so the hand goes to a point (two-bone, after animation). Added
    /// by a story beat for as long as it needs: Dorothy raising the oil-can to the Tin Woodman's joints. It can carry what
    /// is in that hand too, placed after the arm has moved, its own way up however the wrist turns.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public class ArmReach : MonoBehaviour
    {
        Transform m_Upper, m_Lower, m_Hand;
        Vector3 m_Target;
        float m_Weight, m_WeightTarget, m_Speed = 2.5f;
        Transform m_Held, m_Palm;
        float m_HeldBelow;
        Quaternion m_HeldTurn;
        float m_HeldTurnSpeed = 360f;

        public static ArmReach On(Animator animator, bool right)
        {
            var reach = animator.GetComponent<ArmReach>();
            if (reach == null)
                reach = animator.gameObject.AddComponent<ArmReach>();
            reach.m_Upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            reach.m_Lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            reach.m_Hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            return reach;
        }

        /// <summary>Raises the hand toward `target`, over `seconds`.</summary>
        public void Raise(Vector3 target, float seconds)
        {
            m_Target = target;
            m_WeightTarget = 1f;
            m_Speed = 1f / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>Lets the arm go back to what the Animator plays.</summary>
        public void Lower(float seconds)
        {
            m_WeightTarget = 0f;
            m_Speed = 1f / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>Carries `thing` at `palm` (a point on the hand), `below` metres of its own up-axis under the fist.</summary>
        public void Hold(Transform thing, Transform palm, float below)
        {
            m_Held = thing;
            m_Palm = palm;
            m_HeldBelow = below;
            m_HeldTurn = thing.rotation;
        }

        /// <summary>Turns what it carries to `rotation` (world) at `degreesPerSecond`.</summary>
        public void Turn(Quaternion rotation, float degreesPerSecond)
        {
            m_HeldTurn = rotation;
            m_HeldTurnSpeed = degreesPerSecond;
        }

        /// <summary>Stops carrying.</summary>
        public void LetGo() => m_Held = null;

        void LateUpdate()
        {
            Bend();
            if (m_Held == null || m_Palm == null)
                return;
            var turn = Quaternion.RotateTowards(m_Held.rotation, m_HeldTurn, m_HeldTurnSpeed * Time.deltaTime);
            m_Held.SetPositionAndRotation(m_Palm.position - turn * Vector3.up * m_HeldBelow, turn);
        }

        void Bend()
        {
            m_Weight = Mathf.MoveTowards(m_Weight, m_WeightTarget, m_Speed * Time.deltaTime);
            if (m_Weight <= 0f || m_Upper == null || m_Lower == null || m_Hand == null)
                return;
            float weight = Mathf.SmoothStep(0f, 1f, m_Weight);
            Vector3 a = m_Upper.position, b = m_Lower.position, c = m_Hand.position;
            float upper = Vector3.Distance(a, b), lower = Vector3.Distance(b, c);
            var toTarget = m_Target - a;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.98f);
            var direction = toTarget.normalized;
            // The elbow stays on the side it bends to, and down rather than up.
            var pole = Vector3.ProjectOnPlane(b - (a + c) * 0.5f, direction);
            if (pole.sqrMagnitude < 0.0001f)
                pole = Vector3.ProjectOnPlane(Vector3.down, direction);
            pole.Normalize();
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            var elbow = a + direction * along + pole * height;
            var hand = a + direction * distance;

            var upperTurn = Quaternion.FromToRotation(b - a, elbow - a);
            m_Upper.rotation = Quaternion.Slerp(Quaternion.identity, upperTurn, weight) * m_Upper.rotation;
            var lowerTurn = Quaternion.FromToRotation(m_Hand.position - m_Lower.position, hand - m_Lower.position);
            m_Lower.rotation = Quaternion.Slerp(Quaternion.identity, lowerTurn, weight) * m_Lower.rotation;
        }
    }
}
