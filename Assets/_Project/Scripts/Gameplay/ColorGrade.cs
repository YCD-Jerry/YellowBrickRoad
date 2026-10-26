using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YBR.Gameplay
{
    /// <summary>
    /// Assets keep their real colors; this pulls saturation down to make Kansas gray,
    /// lets color leak through for a moment, and restores it all for the Oz reveal.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class ColorGrade : MonoBehaviour
    {
        /// <summary>Art review switch for the prologue: true shows Kansas in its real colors the whole time
        /// (the user's choice for now). Builders copy it into <see cref="m_TrueColors"/> per scene, so
        /// Chapter 1 still turns from gray to colour when the door opens.</summary>
        public const bool k_ShowTrueColors = true;

        /// <summary>How gray Kansas is: half the color (the user's choice, 2026-10-27), never fully gray.</summary>
        public const float k_KansasSaturation = -50f;

        [SerializeField] float m_BaseSaturation = k_KansasSaturation;
        [Tooltip("Ignore every saturation change and keep the real colors (art review).")]
        [SerializeField] bool m_TrueColors;

        ColorAdjustments m_Adjustments;
        Coroutine m_Running;

        public float BaseSaturation => m_BaseSaturation;

        void Awake()
        {
            // .profile clones the shared asset so play mode never edits it on disk.
            GetComponent<Volume>().profile.TryGet(out m_Adjustments);
            SetSaturation(m_BaseSaturation);
        }

        public void SetSaturation(float value)
        {
            if (m_Adjustments != null)
                m_Adjustments.saturation.value = m_TrueColors ? 0f : value;
        }

        /// <summary>Color rises to <paramref name="peak"/>, holds, then fades back to gray.</summary>
        public void Pulse(float peak, float rise = 0.35f, float hold = 0.6f, float fall = 2.2f)
        {
            if (m_Running != null)
                StopCoroutine(m_Running);
            m_Running = StartCoroutine(PulseRoutine(peak, rise, hold, fall));
        }

        public Coroutine FadeTo(float saturation, float seconds)
        {
            if (m_Running != null)
                StopCoroutine(m_Running);
            m_Running = StartCoroutine(Tween(saturation, seconds));
            return m_Running;
        }

        IEnumerator PulseRoutine(float peak, float rise, float hold, float fall)
        {
            yield return Tween(peak, rise);
            yield return new WaitForSeconds(hold);
            yield return Tween(m_BaseSaturation, fall);
            m_Running = null;
        }

        IEnumerator Tween(float to, float seconds)
        {
            if (m_Adjustments == null)
                yield break;
            float from = m_Adjustments.saturation.value;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetSaturation(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetSaturation(to);
        }
    }
}
