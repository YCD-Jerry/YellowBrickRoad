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
        [Tooltip("Part of each picture that holds the letters (worked out when the scene is built); empty = all of it. With it, the height is the letters' own.")]
        [SerializeField] Rect m_ChineseInk;
        [SerializeField] Rect m_EnglishInk;
        [Tooltip("Widest the letters may get; wider ones shrink as a whole. 0 = no limit.")]
        [SerializeField] float m_MaxWidth;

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

        /// <summary>Crops each picture to its letters, so every label's letters stand <see cref="m_Height"/> tall.</summary>
        public void ConfigureInk(Rect chinese, Rect english, float maxWidth)
        {
            m_ChineseInk = chinese;
            m_EnglishInk = english;
            m_MaxWidth = maxWidth;
        }

        /// <summary>The picture's height on screen, for a page that sets its words out at run time; English may stand a little smaller.</summary>
        public void SetHeight(float height, float englishScale = 1f)
        {
            m_Height = height;
            m_EnglishScale = englishScale;
            Refresh();
        }

        void Refresh()
        {
            var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
            Show(locale != null && locale.Identifier.Code.StartsWith("en"));
        }

        /// <summary>The picture in English or Chinese (or the text, without one).</summary>
        public void Show(bool english)
        {
            if (m_Text == null)
                m_Text = GetComponent<TMP_Text>();
            if (m_FontSize <= 0f)
                m_FontSize = m_Text.fontSize;
            var picture = english ? m_English : m_Chinese;
            float scale = english ? m_EnglishScale : 1f;
            m_Text.fontSize = m_FontSize * scale;
            m_Text.enabled = picture == null;
            m_Image.gameObject.SetActive(picture != null);
            if (picture == null)
                return;
            m_Image.texture = picture;
            var ink = english ? m_EnglishInk : m_ChineseInk;
            if (ink.width <= 0f || ink.height <= 0f)
                ink = new Rect(0f, 0f, 1f, 1f);
            m_Image.uvRect = ink;
            var size = new Vector2(m_Height * scale * picture.width * ink.width / (picture.height * ink.height), m_Height * scale);
            if (m_MaxWidth > 0f && size.x > m_MaxWidth)
                size *= m_MaxWidth / size.x;
            m_Image.rectTransform.sizeDelta = size;
        }
    }
}
