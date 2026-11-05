using UnityEngine;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// What Ch7Wolves wants of the Tripo wolf's body, laid on after its clips: BeastGait walks and runs it by how fast it goes, BeastLeapPose crouches and stretches it; the tail, the neck and the gleam
    /// of its eyes are here. Set writes numbers only, so the fight still ticks in the editor with no Animator running. Each turn starts from the pose the clip last gave, as in BeastLeapPose.
    /// </summary>
    public class Ch7WolfBody : MonoBehaviour
    {
        const float k_ForeReach = 55f, k_HindReach = 45f, k_EyeSize = 0.024f;

        class Turned
        {
            public Quaternion Animated, Written;
            public bool Touched;
        }

        [SerializeField] BeastGait m_Gait;
        [SerializeField] BeastLeapPose m_Leap;
        [SerializeField] Transform m_Tail, m_Neck;
        [SerializeField] Transform[] m_Eyes, m_Paws;
        [SerializeField] Quaternion[] m_PawsFlat;

        readonly Turned m_TailTurn = new(), m_NeckTurn = new();
        float m_TailPitch, m_TailYaw, m_NeckYaw, m_Crouch;

        public void Configure(BeastGait gait, BeastLeapPose leap, Transform tail, Transform neck, Transform[] eyes, Transform[] paws, Quaternion[] pawsFlat)
        {
            m_Gait = gait;
            m_Leap = leap;
            m_Tail = tail;
            m_Neck = neck;
            m_Eyes = eyes;
            m_Paws = paws;
            m_PawsFlat = pawsFlat;
        }

        /// <summary>crouch 0..1, the tell; reaching 1, legs out in the air; tuck, tail and head down, running away; tailPitch degrees up and out behind (it hangs at rest; negative tucks it); looking degrees across, for the neck and half for the tail.</summary>
        public void Set(float crouch, float reaching, bool tuck, bool held, float tailPitch, float looking)
        {
            m_Gait.Held = held;
            m_Crouch = crouch;
            m_Leap.Crouch = crouch;
            m_Leap.ForeReach = reaching * k_ForeReach;
            m_Leap.HindReach = -reaching * k_HindReach;
            m_Leap.HeadNod = tuck ? 22f : crouch * 20f;
            m_TailPitch = tailPitch;
            m_NeckYaw = looking;
            m_TailYaw = looking * 0.5f;
            // Its eyes catch the sun as it crouches: the moment to swing. Not there otherwise: its own painted eyes do.
            foreach (var eye in m_Eyes)
            {
                eye.gameObject.SetActive(crouch > 0f);
                eye.localScale = Vector3.one * (k_EyeSize * (0.6f + crouch * 0.8f));
            }
        }

        void LateUpdate()
        {
            // BeastLeapPose has folded the legs by now (it is added first): the paws stay flat on the ground under them.
            if (m_Crouch > 0f)
                for (int i = 0; i < m_Paws.Length; i++)
                    m_Paws[i].rotation = Quaternion.Slerp(m_Paws[i].rotation, transform.rotation * m_PawsFlat[i], Mathf.Clamp01(m_Crouch * 3f));
            Turn(m_Tail, m_TailTurn, Quaternion.AngleAxis(m_TailPitch, transform.right) * Quaternion.AngleAxis(m_TailYaw, transform.up));
            Turn(m_Neck, m_NeckTurn, Quaternion.AngleAxis(m_NeckYaw, transform.up));
        }

        static void Turn(Transform bone, Turned turned, Quaternion turn)
        {
            var local = bone.localRotation;
            if (turned.Touched && local == turned.Written)
                local = turned.Animated;
            else
                turned.Animated = local;
            bone.rotation = turn * (bone.parent.rotation * local);
            turned.Written = bone.localRotation;
            turned.Touched = true;
        }
    }
}
