using System;
using UnityEngine;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The settings page (PRD 4.8), shared by the main menu and the in-game menu: language, master,
    /// music and sound volume, mouse sensitivity, invert look, graphics. Every change applies at once
    /// and is saved.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider m_Master;
        [SerializeField] Slider m_Music;
        [SerializeField] Slider m_Sfx;
        [SerializeField] Slider m_LookSpeed;
        [SerializeField] Button m_Language;
        [SerializeField] LocalizedTMP m_LanguageValue;
        [SerializeField] Button m_Invert;
        [SerializeField] LocalizedTMP m_InvertValue;
        [SerializeField] Button m_Quality;
        [SerializeField] LocalizedTMP m_QualityValue;
        [SerializeField] Button m_Back;

        /// <summary>The player pressed Back.</summary>
        public event Action Closed;

        bool m_Syncing;

        void Awake()
        {
            Hook(m_Master, v => GameSettings.Master = v);
            Hook(m_Music, v => GameSettings.Music = v);
            Hook(m_Sfx, v => GameSettings.Sfx = v);
            Hook(m_LookSpeed, v => GameSettings.LookSpeed = v);
            m_Language.onClick.AddListener(() =>
            {
                int index = Array.IndexOf(GameSettings.Languages, GameSettings.CurrentLanguage());
                GameSettings.Language = GameSettings.Languages[(index + 1) % GameSettings.Languages.Length];
                Commit();
            });
            m_Invert.onClick.AddListener(() =>
            {
                GameSettings.InvertY = !GameSettings.InvertY;
                Commit();
            });
            m_Quality.onClick.AddListener(() =>
            {
                GameSettings.Quality = GameSettings.Quality == 0 ? 1 : 0;
                Commit();
            });
            m_Back.onClick.AddListener(() => Closed?.Invoke());
        }

        void OnEnable() => Sync();

        void Hook(Slider slider, Action<float> set)
        {
            slider.onValueChanged.AddListener(value =>
            {
                if (m_Syncing)
                    return;
                set(value);
                Commit();
            });
        }

        void Commit()
        {
            GameSettings.Apply();
            GameSettings.Save();
            Sync();
        }

        void Sync()
        {
            m_Syncing = true;
            m_Master.SetValueWithoutNotify(GameSettings.Master);
            m_Music.SetValueWithoutNotify(GameSettings.Music);
            m_Sfx.SetValueWithoutNotify(GameSettings.Sfx);
            m_LookSpeed.SetValueWithoutNotify(GameSettings.LookSpeed);
            // Each language is named in itself, so it can always be found.
            m_LanguageValue.Clear();
            m_LanguageValue.Text.text = GameSettings.CurrentLanguage() == "en" ? "English" : "中文";
            m_InvertValue.Set(Loc.Get(Loc.UI, GameSettings.InvertY ? "set_on" : "set_off"));
            m_QualityValue.Set(Loc.Get(Loc.UI, GameSettings.Quality == 0 ? "set_quality_smooth" : "set_quality_fine"));
            m_Syncing = false;
        }
    }
}
