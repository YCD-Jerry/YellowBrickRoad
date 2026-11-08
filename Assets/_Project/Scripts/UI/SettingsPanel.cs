using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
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
        [Header("Ink book")]
        [SerializeField] TMPro.TMP_Text m_AudioHeading;
        [SerializeField] TMPro.TMP_Text m_InvertMark;
        [Header("Codex's lettering for the values")]
        [SerializeField] ChoiceLettering m_LanguageLettering;
        [SerializeField] ChoiceLettering m_InvertLettering;
        [SerializeField] ChoiceLettering m_QualityLettering;

        /// <summary>The player pressed Back.</summary>
        public event Action Closed;

        bool m_Syncing;
        KeysPage m_Keys;
        ErasePage m_Erase;
        CanvasGroup m_CardGroup;

        /// <summary>The keyboard page or the erase page is up: Esc goes back to this page, and nothing else answers while the keyboard page waits for a key.</summary>
        public bool KeysOpen => m_Keys != null && m_Keys.Open || m_Erase != null && m_Erase.Open;

        public void CloseKeys()
        {
            m_Keys.Hide();
            m_Erase.Hide();
            m_CardGroup.alpha = 1f;
            m_CardGroup.blocksRaycasts = m_CardGroup.interactable = true;
        }

        void OpenKeys()
        {
            m_CardGroup.alpha = 0f;
            m_CardGroup.blocksRaycasts = m_CardGroup.interactable = false;
            m_Keys.Show();
        }

        void OpenErase()
        {
            m_CardGroup.alpha = 0f;
            m_CardGroup.blocksRaycasts = m_CardGroup.interactable = false;
            m_Erase.Show();
        }

        /// <summary>The keyboard page and its button, made at run time from Back, as the bag is: no scene needs rebuilding (N-31).</summary>
        void BuildKeys()
        {
            m_CardGroup = gameObject.AddComponent<CanvasGroup>();
            m_Keys = KeysPage.Create(this, CloseKeys);
            var copy = Instantiate(m_Back.gameObject, transform);
            copy.name = "Keyboard";
            var rect = (RectTransform)copy.transform;
            rect.anchoredPosition = new Vector2(1060f, rect.anchoredPosition.y);
            var arrow = copy.transform.Find("Arrow");
            if (arrow != null && arrow.TryGetComponent<TMPro.TMP_Text>(out var mark))
                mark.text = "→";
            var label = copy.transform.Find("Label");
            if (label != null && label.TryGetComponent<StaticLabel>(out var words))
                words.Configure(Loc.UI, "key_title");
            copy.GetComponent<Button>().onClick.AddListener(OpenKeys);

            // Erase Data, the page's last word: it only opens a second page that asks (N-121).
            m_Erase = ErasePage.Create(this, CloseKeys);
            var erase = Instantiate(m_Back.gameObject, transform);
            erase.name = "Erase";
            var eraseRect = (RectTransform)erase.transform;
            eraseRect.anchoredPosition = new Vector2(1400f, eraseRect.anchoredPosition.y);
            var eraseArrow = erase.transform.Find("Arrow");
            if (eraseArrow != null)
                eraseArrow.gameObject.SetActive(false);
            var eraseLabel = erase.transform.Find("Label");
            if (eraseLabel != null && eraseLabel.TryGetComponent<StaticLabel>(out var eraseWords))
                eraseWords.Configure(Loc.UI, "set_erase");
            erase.GetComponent<Button>().onClick.AddListener(OpenErase);

            // Credits (N-270): the ending's screen and the sources of the sounds and the music; any key comes back here.
            var credits = Instantiate(m_Back.gameObject, transform);
            credits.name = "Credits";
            var creditsRect = (RectTransform)credits.transform;
            creditsRect.anchoredPosition = new Vector2(680f, creditsRect.anchoredPosition.y);
            var creditsArrow = credits.transform.Find("Arrow");
            if (creditsArrow != null)
                creditsArrow.gameObject.SetActive(false);
            var creditsLabel = credits.transform.Find("Label");
            if (creditsLabel != null && creditsLabel.TryGetComponent<StaticLabel>(out var creditsWords))
                creditsWords.Configure(Loc.UI, "set_credits");
            var creditsFont = creditsLabel != null && creditsLabel.TryGetComponent<TMPro.TMP_Text>(out var creditsText) ? creditsText.font : null;
            credits.GetComponent<Button>().onClick.AddListener(() => CreditsViewer.Open(creditsFont));
        }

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
            BuildKeys();
        }

        void OnEnable()
        {
            GameSettings.Changed += Sync;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Sync();
        }

        void OnDisable()
        {
            GameSettings.Changed -= Sync;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            GameSettings.Save();      // a drag that ended off the slider is saved here
            if (KeysOpen)
                CloseKeys();
        }

        void OnLocaleChanged(Locale _) => Sync();

        /// <summary>Re-reads every value, e.g. when the page is shown.</summary>
        public void Refresh() => Sync();

        void Hook(Slider slider, Action<float> set)
        {
            // Dragging applies at once (the volume is heard as it moves) but only saves on release:
            // on the web every save is an IndexedDB write.
            slider.onValueChanged.AddListener(value =>
            {
                if (m_Syncing)
                    return;
                set(value);
                GameSettings.Apply();
            });
            var release = slider.gameObject.AddComponent<EventTrigger>();
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => GameSettings.Save());
            release.triggers.Add(up);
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
            bool english = GameSettings.CurrentLanguage() == "en";
            if (m_AudioHeading != null)
                m_AudioHeading.text = english ? "Audio" : "声音";
            if (m_InvertMark != null)
                m_InvertMark.text = GameSettings.InvertY ? "×" : "";
            m_LanguageValue.Text.text = english ? "English" : "中文";
            string invert = GameSettings.InvertY ? "set_on" : "set_off";
            string quality = GameSettings.Quality == 0 ? "set_quality_smooth" : "set_quality_fine";
            m_InvertValue.Set(Loc.Get(Loc.UI, invert));
            m_QualityValue.Set(Loc.Get(Loc.UI, quality));
            if (m_LanguageLettering != null)
                m_LanguageLettering.Show("lang", english ? "en" : "zh");      // each language named in itself
            if (m_InvertLettering != null)
                m_InvertLettering.Show(invert, english ? "en" : "zh");
            if (m_QualityLettering != null)
                m_QualityLettering.Show(quality, english ? "en" : "zh");
            m_Syncing = false;
        }
    }
}
