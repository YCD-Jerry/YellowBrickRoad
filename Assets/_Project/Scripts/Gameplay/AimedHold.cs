using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Holds something long in a hand without letting the wrist swing it about: each frame, after the
    /// animation, it keeps a fixed direction against the body (ahead of the hand, turned out from her side
    /// and a little down) while following where the hand is. The prologue's stick, centred on this
    /// transform, so the fist is near one end: it no longer sweeps through her apron or into the ground as
    /// the walk turns her wrist. Turned off for the throw, when the stick should follow her hand.
    /// Runs after HandSkirtGuard (90) has turned her arm out of the skirt, so it reads the hand where it ends up.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class AimedHold : MonoBehaviour
    {
        [SerializeField] Transform m_Hand;
        [SerializeField] Transform m_Body;
        [Tooltip("The held thing's rotation against the body.")]
        [SerializeField] Quaternion m_Aim = Quaternion.identity;
        [Tooltip("From the fist to where the held thing is centred, along the aim's x (m).")]
        [SerializeField] float m_Reach = 0.27f;

        // Where it sits in the fist (as built). Turned off for the throw, it goes back there: left where the
        // carry last put it, against the body, the turned wrist swung it through her hand (the user, 2026-10-31).
        Vector3 m_RestPosition;
        Quaternion m_RestRotation;

        void Awake()
        {
            m_RestPosition = transform.localPosition;
            m_RestRotation = transform.localRotation;
        }

        void OnDisable() => transform.SetLocalPositionAndRotation(m_RestPosition, m_RestRotation);

        public void Configure(Transform hand, Transform body, Quaternion aim, float reach)
        {
            m_Hand = hand;
            m_Body = body;
            m_Aim = aim;
            m_Reach = reach;
        }

        void LateUpdate()
        {
            if (m_Hand == null || m_Body == null)
                return;
            var rotation = m_Body.rotation * m_Aim;
            transform.SetPositionAndRotation(m_Hand.position + rotation * Vector3.right * m_Reach, rotation);
        }
    }
}
