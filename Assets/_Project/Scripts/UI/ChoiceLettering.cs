using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// Codex's lettering for a word that changes at runtime (开/关, 流畅/精致, the language name, the chapter
    /// picked on the map). The owner says which key to show; a word without a picture keeps its text.
    /// Shown without an explicit language, it follows language switches by itself.
    /// </summary>
    public class ChoiceLettering : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Text;
        [SerializeField] RawImage m_Image;
        [SerializeField] float m_Height = 70f;
        [Tooltip("Widest the picture may get; longer words shrink to fit. 0 = no limit.")]
        [SerializeField] float m_MaxWidth;
        [SerializeField] string[] m_Keys;
        [SerializeField] Texture2D[] m_Chinese;
        [SerializeField] Texture2D[] m_English;
        [Tooltip("Part of each picture that holds the letters (worked out when the scene is built); empty = all of it.")]
        [SerializeField] Rect[] m_ChineseInk;
        [SerializeField] Rect[] m_EnglishInk;

        string m_FollowKey;

        void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        void OnLocaleChanged(Locale _)
        {
            if (m_FollowKey != null)
                Show(m_FollowKey);
        }

        /// <summary>Shows <paramref name="key"/> in <paramref name="language"/> ("zh"/"en"), or in the current language.</summary>
        public void Show(string key, string language = null)
        {
            m_FollowKey = language == null ? key : null;
            language ??= CurrentLanguage();
            var picture = Picture(key, language);
            m_Text.enabled = picture == null;
            m_Image.gameObject.SetActive(picture != null);
            if (picture == null)
                return;
            m_Image.texture = picture;
            var ink = Ink(key, language);
            m_Image.uvRect = ink;
            float width = m_Height * picture.width * ink.width / (picture.height * ink.height);
            float fit = m_MaxWidth > 0f && width > m_MaxWidth ? m_MaxWidth / width : 1f;
            m_Image.rectTransform.sizeDelta = new Vector2(width, m_Height) * fit;
        }

        /// <summary>A new size for what it shows next.</summary>
        public void SetSize(float height, float maxWidth)
        {
            m_Height = height;
            m_MaxWidth = maxWidth;
        }

        /// <summary>True when <paramref name="key"/> has a picture in the current language.</summary>
        public bool Has(string key) => Picture(key, CurrentLanguage()) != null;

        Texture2D Picture(string key, string language)
        {
            int index = System.Array.IndexOf(m_Keys, key);
            return index < 0 ? null : language == "en" ? m_English[index] : m_Chinese[index];
        }

        Rect Ink(string key, string language)
        {
            int index = System.Array.IndexOf(m_Keys, key);
            var inks = language == "en" ? m_EnglishInk : m_ChineseInk;
            var ink = inks != null && index >= 0 && index < inks.Length ? inks[index] : default;
            return ink.width > 0f && ink.height > 0f ? ink : new Rect(0f, 0f, 1f, 1f);
        }

        static string CurrentLanguage()
        {
            var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
            return locale != null && locale.Identifier.Code.StartsWith("en") ? "en" : "zh";
        }
    }
}
