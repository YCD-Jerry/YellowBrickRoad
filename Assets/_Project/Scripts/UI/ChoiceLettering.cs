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
            var picture = Picture(key, language ?? CurrentLanguage());
            m_Text.enabled = picture == null;
            m_Image.gameObject.SetActive(picture != null);
            if (picture == null)
                return;
            m_Image.texture = picture;
            float width = m_Height * picture.width / picture.height;
            float fit = m_MaxWidth > 0f && width > m_MaxWidth ? m_MaxWidth / width : 1f;
            m_Image.rectTransform.sizeDelta = new Vector2(width, m_Height) * fit;
        }

        /// <summary>True when <paramref name="key"/> has a picture in the current language.</summary>
        public bool Has(string key) => Picture(key, CurrentLanguage()) != null;

        Texture2D Picture(string key, string language)
        {
            int index = System.Array.IndexOf(m_Keys, key);
            return index < 0 ? null : language == "en" ? m_English[index] : m_Chinese[index];
        }

        static string CurrentLanguage()
        {
            var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
            return locale != null && locale.Identifier.Code.StartsWith("en") ? "en" : "zh";
        }
    }
}
