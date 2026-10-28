using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Keeps a humanoid's feet on the real ground. The clips are made on flat ground and the figure's root
    /// rides a CharacterController, a NavMesh or a script, none of which follow every bump: on a slope the
    /// uphill foot went into the hill, and the whole figure sank where the NavMesh or the controller's skin
    /// sat off the surface. Each frame, in the Animator's IK pass, each foot looks straight down for the
    /// ground under it (terrain, the brick road, floors; figures and triggers are skipped), keeps its
    /// animated height above that ground and tilts to the slope; the hips drop by whichever foot's ground
    /// is lower, so both can reach. Needs "IK Pass" on the controller's base layer (CharacterArt and
    /// StoryFigureAnimation set it). Added by HumanoidAnimator, so every walking figure has it. Only the
    /// foot position is driven; the rotation goal twisted the feet (see Place).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FootGrounder : MonoBehaviour
    {
        const int k_NotFigures = ~(1 << 2);          // Ignore Raycast: figures, props carried, invisible walls
        const float k_Probe = 0.6f;                  // looks for ground from this far above the root's plane...
        const float k_Reach = 0.55f;                 // ...down to this far below it
        const float k_MaxRaise = 0.25f;              // the hips never rise more than this

        Animator m_Animator;
        float m_Hips;

        void Awake() => m_Animator = GetComponent<Animator>();

        void OnDisable() => m_Hips = 0f;

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || m_Animator == null || !m_Animator.isHuman)
                return;
            float plane = transform.position.y;
            bool left = Probe(AvatarIKGoal.LeftFoot, plane, out var leftPos, out var leftRot, out float leftGround);
            bool right = Probe(AvatarIKGoal.RightFoot, plane, out var rightPos, out var rightRot, out float rightGround);

            // The hips go down to the lower foot's ground (or up a little if both stand higher).
            float target = left || right ? Mathf.Min(left ? leftGround : float.MaxValue, right ? rightGround : float.MaxValue) : 0f;
            target = Mathf.Clamp(target, -k_Reach, k_MaxRaise);
            m_Hips = Mathf.Lerp(m_Hips, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
            m_Animator.bodyPosition += Vector3.up * m_Hips;

            Place(AvatarIKGoal.LeftFoot, left, leftPos, leftRot);
            Place(AvatarIKGoal.RightFoot, right, rightPos, rightRot);
        }

        /// <summary>The animated foot moved onto the ground under it: how high the ground is there, relative to the root's plane.</summary>
        bool Probe(AvatarIKGoal goal, float plane, out Vector3 position, out Quaternion rotation, out float ground)
        {
            position = m_Animator.GetIKPosition(goal);
            rotation = m_Animator.GetIKRotation(goal);
            ground = 0f;
            var from = new Vector3(position.x, plane + k_Probe, position.z);
            if (!Physics.Raycast(from, Vector3.down, out var hit, k_Probe + k_Reach, k_NotFigures, QueryTriggerInteraction.Ignore))
                return false;
            ground = hit.point.y - plane;
            position.y += ground;                         // keep the clip's own lift (heel, swing) above that ground
            if (Vector3.Angle(hit.normal, Vector3.up) < 40f)
                rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * rotation;
            return true;
        }

        void Place(AvatarIKGoal goal, bool grounded, Vector3 position, Quaternion rotation)
        {
            float weight = grounded ? 1f : 0f;
            m_Animator.SetIKPositionWeight(goal, weight);
            // Position only. With the rotation goal on (0.7) the user saw every walking figure's feet twist
            // inward, toes down and shins buckled (2026-10-28 playtest), so the clip keeps its own foot
            // rotation; the slope tilt in Probe() stays computed for when this is revisited.
            m_Animator.SetIKRotationWeight(goal, 0f);
            if (!grounded)
                return;
            m_Animator.SetIKPosition(goal, position);
        }
    }
}
