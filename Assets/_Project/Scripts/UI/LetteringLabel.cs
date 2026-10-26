using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// Shows Codex's painted lettering (SourceArt ART-098, "LT_&lt;key&gt;_zh/en.png") in place of a label's
    /// text, in the current language. A language without its picture falls back to the text, so a word
    /// still reads while its lettering is being painted.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LetteringLabel : MonoBehaviour
    {
        [SerializeField] Texture2D m_Chinese;
        [SerializeField] Texture2D m_English;
        [SerializeField] RawImage m_Image;
        [Tooltip("Height of the picture on screen (the pictures carry about 6% clear margin).")]
        [SerializeField] float m_Height = 64f;
        [Tooltip("Size in English relative to Chinese (long English lines can run smaller).")]
        [SerializeField] float m_EnglishScale = 1f;

        TMP_Text m_Text;
        float m_FontSize;

        public void Configure(Texture2D chinese, Texture2D english, RawImage image, float height)
        {
            m_Chinese = chinese;
            m_English = english;
            m_Image = image;
            m_Height = height;
        }

        void OnEnable()
        {
            m_Text = GetComponent<TMP_Text>();
            if (m_FontSize <= 0f)
                m_FontSize = m_Text.fontSize;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        void OnLocaleChanged(Locale _) => Refresh();

        void Refresh()
        {
            var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
            bool english = locale != null && locale.Identifier.Code.StartsWith("en");
            var picture = english ? m_English : m_Chinese;
            float scale = english ? m_EnglishScale : 1f;
            m_Text.fontSize = m_FontSize * scale;
            m_Text.enabled = picture == null;
            m_Image.gameObject.SetActive(picture != null);
            if (picture == null)
                return;
            m_Image.texture = picture;
            m_Image.rectTransform.sizeDelta = new Vector2(m_Height * scale * picture.width / picture.height, m_Height * scale);
        }
    }
}
