using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Toto hanging on to the cellar ladder: his forepaws go to one rung, whatever his clip is doing with the rest of him
    /// (his hind legs go on scrabbling). A two-bone reach in LateUpdate, after the Animator. Off until the story asks.
    /// </summary>
    public class LadderCling : MonoBehaviour
    {
        [SerializeField] Transform m_UpperL, m_ForeL, m_PawL, m_UpperR, m_ForeR, m_PawR;
        [Tooltip("How far apart his paws sit on the rung, each side of the middle (m).")]
        [SerializeField] float m_PawSpread = 0.075f;

        Vector3 m_Rung, m_Across, m_Back;
        float m_Weight, m_Target, m_Rate;

        public void Configure(Transform upperL, Transform foreL, Transform pawL, Transform upperR, Transform foreR, Transform pawR)
        {
            m_UpperL = upperL;
            m_ForeL = foreL;
            m_PawL = pawL;
            m_UpperR = upperR;
            m_ForeR = foreR;
            m_PawR = pawR;
        }

        /// <summary>Paws to this rung: `across` along it, `back` the way his elbows bend. Over `seconds`.</summary>
        public void Grip(Vector3 rung, Vector3 across, Vector3 back, float seconds)
        {
            m_Rung = rung;
            m_Across = across.normalized;
            m_Back = back.normalized;
            m_Target = 1f;
            m_Rate = seconds > 0f ? 1f / seconds : float.MaxValue;
            if (seconds <= 0f)
                m_Weight = 1f;
        }

        public void Release(float seconds)
        {
            m_Target = 0f;
            m_Rate = seconds > 0f ? 1f / seconds : float.MaxValue;
        }

        void LateUpdate()
        {
            m_Weight = Mathf.MoveTowards(m_Weight, m_Target, m_Rate * Time.deltaTime);
            if (m_Weight > 0f)
                Apply();
        }

        /// <summary>Public so edit-mode samples can run it after they pose the clip.</summary>
        public void Apply()
        {
            Reach(m_UpperL, m_ForeL, m_PawL, m_Rung - m_Across * m_PawSpread);
            Reach(m_UpperR, m_ForeR, m_PawR, m_Rung + m_Across * m_PawSpread);
        }

        void Reach(Transform upper, Transform fore, Transform paw, Vector3 target)
        {
            var goal = Vector3.Lerp(paw.position, target, m_Weight);
            float a = Vector3.Distance(upper.position, fore.position), b = Vector3.Distance(fore.position, paw.position);
            var line = goal - upper.position;
            float c = Mathf.Clamp(line.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            var along = line.normalized;
            var bend = Vector3.ProjectOnPlane(m_Back, along).normalized;
            float x = (a * a - b * b + c * c) / (2f * c);
            var elbow = upper.position + along * x + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            upper.rotation = Quaternion.FromToRotation(fore.position - upper.position, elbow - upper.position) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(paw.position - fore.position, upper.position + along * c - fore.position) * fore.rotation;
        }
    }
}
