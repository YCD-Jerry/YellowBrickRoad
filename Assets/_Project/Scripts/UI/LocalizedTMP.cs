using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace YBR.UI
{
    /// <summary>
    /// Binds a TMP text to a LocalizedString set from code, and re-renders when the language changes.
    /// An optional formatter adds runtime values such as "(1/2)". The player's keys go in first (KeyBindings).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedTMP : MonoBehaviour
    {
        TMP_Text m_Text;
        LocalizedString m_String;
        Func<string, string> m_Format;
        string m_LastValue = string.Empty;

        public TMP_Text Text => m_Text != null ? m_Text : m_Text = GetComponent<TMP_Text>();

        public void Set(LocalizedString value, Func<string, string> format = null)
        {
            Unbind();
            m_String = value;
            m_Format = format;
            if (value == null || value.IsEmpty)
            {
                Text.text = string.Empty;
                return;
            }
            m_String.StringChanged += OnStringChanged;
            YBR.Core.KeyBindings.Changed += Reformat;
        }

        public void Clear() => Set(null);

        /// <summary>Re-run the formatter, e.g. after a progress count changed.</summary>
        public void Reformat() => OnStringChanged(m_LastValue);

        void OnDestroy() => Unbind();

        void Unbind()
        {
            if (m_String != null)
            {
                m_String.StringChanged -= OnStringChanged;
                YBR.Core.KeyBindings.Changed -= Reformat;
            }
            m_String = null;
        }

        void OnStringChanged(string value)
        {
            // Unity skips OnDestroy on an object that was never active, so a label set while hidden and then
            // destroyed stays subscribed. Throwing here would also stop every label after it in the event.
            if (this == null)
            {
                Unbind();
                return;
            }
            m_LastValue = value ?? string.Empty;
            string text = YBR.Core.KeyBindings.Apply(m_LastValue);
            Text.text = m_Format != null ? m_Format(text) : text;
        }
    }
}
