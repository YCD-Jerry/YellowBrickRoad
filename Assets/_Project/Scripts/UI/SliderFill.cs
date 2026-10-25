using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// Reveals the emerald rail (ART-099) from the left up to the slider's value, over the dark trough
    /// (ART-101 v3). The rail has round caps, so the value maps onto the stretch between them, where
    /// the knob travels.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class SliderFill : MonoBehaviour
    {
        [SerializeField] Slider m_Slider;
        [Tooltip("Fill amount at the slider's minimum and maximum (the centres of the two end caps).")]
        [SerializeField] float m_Start;
        [SerializeField] float m_End = 1f;

        Image m_Image;

        public void Configure(Slider slider, float start, float end)
        {
            m_Slider = slider;
            m_Start = start;
            m_End = end;
        }

        void OnEnable()
        {
            m_Image = GetComponent<Image>();
            m_Slider.onValueChanged.AddListener(OnValue);
            OnValue(m_Slider.value);
        }

        void OnDisable() => m_Slider.onValueChanged.RemoveListener(OnValue);

        // SetValueWithoutNotify (settings sync) skips the event, so follow the value every frame too.
        void LateUpdate() => OnValue(m_Slider.value);

        void OnValue(float _) => m_Image.fillAmount = Mathf.Lerp(m_Start, m_End, m_Slider.normalizedValue);
    }
}
