using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YBR.Gameplay
{
    /// <summary>
    /// A scene's post volume, for what the story does to its saturation. Kansas is golden by default (the user,
    /// 2026-11-02); k_GrayKansas brings back the old look: saturation pulled down to make Kansas gray, color leaking
    /// through for a moment, and all of it restored for the Oz reveal.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class ColorGrade : MonoBehaviour
    {
        /// <summary>Optional art-review bypass of every saturation change.</summary>
        public const bool k_ShowTrueColors = false;

        /// <summary>The switch: true for the gray Kansas of 2026-10-27, and rebuild the prologue, Chapter 1 and the World.
        /// False for the golden one: both are kept, to use as needed (the user, 2026-11-02).</summary>
        const bool k_GrayKansas = false;

        /// <summary>How gray Kansas is when it is gray: half the color (the user's choice, 2026-10-27), never fully gray.</summary>
        const float k_GraySaturation = -50f;

        public static bool GrayKansas => k_GrayKansas;

        /// <summary>Kansas's saturation under the switch.</summary>
        public static float KansasSaturation => GrayKansas ? k_GraySaturation : 0f;

        [Tooltip("Ignore every saturation change and keep the real colors (art review).")]
        [SerializeField] bool m_TrueColors;

        ColorAdjustments m_Adjustments;
        Coroutine m_Running;

        public float BaseSaturation => KansasSaturation;

        void Awake()
        {
            // .profile clones the shared asset so play mode never edits it on disk.
            GetComponent<Volume>().profile.TryGet(out m_Adjustments);
            SetSaturation(BaseSaturation);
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
            yield return Tween(BaseSaturation, fall);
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
