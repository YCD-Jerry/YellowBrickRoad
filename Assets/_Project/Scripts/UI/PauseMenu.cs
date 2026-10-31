using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The in-game menu (PRD 3, "菜单 Esc"): Resume, Settings, Back to the Map. Esc opens it during
    /// play; in a browser it also opens when the browser releases the captured mouse (it eats that
    /// Esc). M opens the journey map over the frozen game and P the settings page straight away (the user,
    /// 2026-10-30); the same key or Esc closes them. Neither answers while the screen is black, loading or a
    /// narration page is up. While it is open the game is frozen and quiet. It stays shut during narration pages,
    /// where Esc skips the page instead.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] CanvasGroup m_Group;
        [SerializeField] CanvasGroup m_Main;
        [SerializeField] CanvasGroup m_SettingsGroup;
        [SerializeField] SettingsPanel m_Settings;
        [SerializeField] Button m_Resume;
        [SerializeField] Button m_OpenSettings;
        [SerializeField] Button m_ToMap;
        [SerializeField] Hud m_Hud;
        [SerializeField] CursorController m_Cursor;
        [SerializeField] string m_MapScene = "MainMenu";

        bool m_Open;
        float m_TimeScaleBefore = 1f;
        bool m_OpenNextFrame;
        bool m_MapOpen;
        bool m_SettingsByKey;
        int m_QuietFrame = -1;
        LocalizedTMP m_SkipModeLabel;

        void Awake()
        {
            GameInput.EnsureEnabled();
            SetVisible(m_Group, false);
            m_Resume.onClick.AddListener(Close);
            m_OpenSettings.onClick.AddListener(() => ShowPage(settings: true));
            m_ToMap.onClick.AddListener(BackToMap);
            m_Settings.Closed += () =>
            {
                if (m_SettingsByKey)
                    Close();
                else
                    ShowPage(settings: false);
            };
            if (m_Cursor != null)
                m_Cursor.LockLost += OnLockLost;
            ChapterFlow.MapOverlayClosed += OnMapClosed;
            AddKeyGuide();
        }

        /// <summary>
        /// The keys, under the buttons (the user, 2026-10-30: M and P with the rest). Made here from the title's
        /// label so every chapter's menu has it without rebuilding its scene.
        /// </summary>
        void AddKeyGuide()
        {
            if (m_ToMap == null || m_ToMap.transform.parent.Find("Keys") != null)
                return;
            var title = m_Main.GetComponentInChildren<StaticLabel>(true);
            if (title == null)
                return;
            var keys = Instantiate(title.gameObject, m_ToMap.transform.parent);
            keys.name = "Keys";
            keys.GetComponent<StaticLabel>().Configure(Loc.UI, "pause_keys");
            var rect = (RectTransform)keys.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 80f);
            rect.anchoredPosition = new Vector2(0f, -330f);
            if (keys.TryGetComponent<TMP_Text>(out var text))
            {
                text.fontSize = 26f;
                text.enableAutoSizing = false;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color(1f, 0.95f, 0.85f, 0.8f);
            }

            // Whether story skip mode (I) is on, under the keys; set each time the menu opens.
            var mode = Instantiate(keys, m_ToMap.transform.parent);
            mode.name = "SkipMode";
            mode.GetComponent<StaticLabel>().Configure(Loc.UI, null);
            ((RectTransform)mode.transform).anchoredPosition = new Vector2(0f, -395f);
            m_SkipModeLabel = mode.GetComponent<LocalizedTMP>();
        }

        void OnDestroy()
        {
            if (m_Cursor != null)
                m_Cursor.LockLost -= OnLockLost;
            ChapterFlow.MapOverlayClosed -= OnMapClosed;
            if (m_Open || m_MapOpen)
                Unfreeze();
        }

        void OnLockLost()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                m_OpenNextFrame = true;
        }

        bool CanOpen => !m_Open && !m_MapOpen && (m_Hud == null || !m_Hud.NarrationShowing);

        /// <summary>M and P wait while the screen is black, loading, or a narration page is up.</summary>
        bool CanUseKeys => CanOpen && !LoadingScreen.Showing && (m_Hud == null || m_Hud.FadeAlpha < 0.5f);

        void Update()
        {
            // The press that closed the map overlay or the menu is not a new request.
            if (m_MapOpen || Time.frameCount == m_QuietFrame)
                return;
            if (m_Open)
            {
                if (m_SettingsByKey && (GameInput.Pause.WasPressedThisFrame() || GameInput.Settings.WasPressedThisFrame()))
                    Close();
                else if (GameInput.Pause.WasPressedThisFrame())
                {
                    if (m_SettingsGroup.alpha > 0f)
                        ShowPage(settings: false);
                    else
                        Close();
                }
                return;
            }

            bool request = GameInput.Pause.WasPressedThisFrame() || m_OpenNextFrame;
            m_OpenNextFrame = false;
            if (request && CanOpen)
                Open();
            else if (GameInput.Settings.WasPressedThisFrame() && CanUseKeys)
            {
                Open();
                ShowPage(settings: true);
                m_SettingsByKey = true;
            }
            else if (GameInput.Map.WasPressedThisFrame() && CanUseKeys)
                OpenMap();
        }

        void OpenMap()
        {
            m_MapOpen = true;
            Freeze();
            ChapterFlow.OpenMapOverlay();
        }

        void OnMapClosed()
        {
            if (!m_MapOpen)
                return;
            m_MapOpen = false;
            m_QuietFrame = Time.frameCount;
            Unfreeze();
        }

        public void Open()
        {
            m_Open = true;
            m_SettingsByKey = false;
            Freeze();
            ShowPage(settings: false);
            if (m_SkipModeLabel != null)
                m_SkipModeLabel.Set(Loc.Get(Loc.UI, GameSettings.StorySkip ? "pause_skipmode_on" : "pause_skipmode_off"));
            SetVisible(m_Group, true);
        }

        void Freeze()
        {
            GamePause.IsPaused = true;
            m_TimeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (m_Cursor != null)
                m_Cursor.Blocked = true;
        }

        public void Close()
        {
            if (!m_Open)
                return;
            SetVisible(m_Group, false);
            m_SettingsByKey = false;
            m_QuietFrame = Time.frameCount;
            Unfreeze();
        }

        void Unfreeze()
        {
            m_Open = false;
            m_MapOpen = false;
            GamePause.IsPaused = false;
            if (m_Cursor != null)
                m_Cursor.Blocked = false;
            Time.timeScale = m_TimeScaleBefore;
            AudioListener.pause = false;
        }

        void BackToMap()
        {
            Unfreeze();
            Time.timeScale = 1f;
            // Straight onto the journey map, where a stop opens its chapter (the user, 2026-10-28).
            if (m_MapScene == ChapterFlow.MenuScene)
                ChapterFlow.OpenMap();
            else
                SceneManager.LoadScene(m_MapScene);
        }

        void ShowPage(bool settings)
        {
            SetVisible(m_Main, !settings);
            SetVisible(m_SettingsGroup, settings);
            m_Settings.gameObject.SetActive(settings);
        }

        static void SetVisible(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = group.interactable = visible;
        }
    }
}
