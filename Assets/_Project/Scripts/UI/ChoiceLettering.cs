using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// Codex's lettering for a settings value that changes as the player clicks it (开/关, 流畅/精致,
    /// the language name). The panel says which key to show; a word without a picture keeps its text.
    /// </summary>
    public class ChoiceLettering : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Text;
        [SerializeField] RawImage m_Image;
        [SerializeField] float m_Height = 70f;
        [SerializeField] string[] m_Keys;
        [SerializeField] Texture2D[] m_Chinese;
        [SerializeField] Texture2D[] m_English;

        /// <summary>Shows <paramref name="key"/> in <paramref name="language"/> ("zh"/"en"), or in the current language.</summary>
        public void Show(string key, string language = null)
        {
            if (language == null)
            {
                var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
                language = locale != null && locale.Identifier.Code.StartsWith("en") ? "en" : "zh";
            }
            int index = System.Array.IndexOf(m_Keys, key);
            var picture = index < 0 ? null : language == "en" ? m_English[index] : m_Chinese[index];
            m_Text.enabled = picture == null;
            m_Image.gameObject.SetActive(picture != null);
            if (picture == null)
                return;
            m_Image.texture = picture;
            m_Image.rectTransform.sizeDelta = new Vector2(m_Height * picture.width / picture.height, m_Height);
        }
    }
}
