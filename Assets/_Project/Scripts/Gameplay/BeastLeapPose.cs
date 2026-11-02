using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A four-legged Tripo beast's leap, laid on its bones after the animation (it has only a walk cycle): the story sets how far it has
    /// crouched and how its fore and hind legs reach, each swung about the beast's own side axis, knee or elbow bending against it.
    /// A leg is the four-bone chain Tripo's rig names n_Left_Limb_0..; 0 the fore legs, 1 the hind.
    /// </summary>
    public class BeastLeapPose : MonoBehaviour
    {
        [SerializeField] Transform[] m_ForeUpper, m_ForeLower, m_HindUpper, m_HindLower;
        [SerializeField] Transform m_Head;

        /// <summary>0 standing, 1 full crouch: the body sinks (the story lowers it) and the legs fold under it.</summary>
        public float Crouch { get; set; }
        /// <summary>Degrees the fore legs swing forward.</summary>
        public float ForeReach { get; set; }
        /// <summary>Degrees the hind legs swing forward (negative: thrust out behind).</summary>
        public float HindReach { get; set; }

        /// <summary>Degrees the head nods down from where the body has taken it (rearing, it stays on its prey).</summary>
        public float HeadNod { get; set; }

        public void ConfigureHead(Transform head) => m_Head = head;

        public void Configure(Transform[] foreUpper, Transform[] foreLower, Transform[] hindUpper, Transform[] hindLower)
        {
            m_ForeUpper = foreUpper;
            m_ForeLower = foreLower;
            m_HindUpper = hindUpper;
            m_HindLower = hindLower;
        }

        void LateUpdate()
        {
            if (Crouch == 0f && ForeReach == 0f && HindReach == 0f && HeadNod == 0f)
                return;
            var side = transform.right;
            // Unity's left-handed turn about +x swings a hanging leg backward, so forward is the negative angle.
            Swing(m_ForeUpper, side, -ForeReach + Crouch * 22f);
            Swing(m_ForeLower, side, -Crouch * 44f + Mathf.Max(0f, ForeReach) * 0.25f);
            Swing(m_HindUpper, side, -HindReach - Crouch * 38f);
            Swing(m_HindLower, side, Crouch * 70f + Mathf.Max(0f, HindReach) * 0.8f);
            if (m_Head != null)
                m_Head.rotation = Quaternion.AngleAxis(HeadNod, side) * m_Head.rotation;
        }

        static void Swing(Transform[] bones, Vector3 axis, float degrees)
        {
            if (bones == null)
                return;
            foreach (var bone in bones)
                if (bone != null)
                    bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
