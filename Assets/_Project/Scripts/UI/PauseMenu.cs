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
    /// narration page is up. B opens the bag the same way (BagPage; not a menu row: the user asked for only four, 2026-11-01).
    /// While it is open the game is frozen and quiet. It stays shut during narration pages,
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
        [SerializeField] Button m_ToAchievements;
        [SerializeField] Hud m_Hud;
        [SerializeField] CursorController m_Cursor;
        [SerializeField] string m_MapScene = "MainMenu";

        bool m_Open;
        float m_TimeScaleBefore = 1f;
        bool m_OpenNextFrame;
        bool m_MapOpen;
        bool m_SettingsByKey;
        BagPage m_Bag;
        bool m_BagOpen;
        int m_QuietFrame = -1;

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
            AddAchievements();
            m_Bag = BagPage.Create(m_Settings, m_SettingsGroup.transform.parent, Close);
        }

        /// <summary>
        /// Resume, Settings, Map and Achievements, nothing else (the user, 2026-11-01: 「这个界面就留着继续，设置，地图和
        /// 成就吧」; the key guide copied from the title showed its lettering, a second 暂停, and is gone). Achievements is
        /// built with the menu, with its lettering (ART-217); a scene not rebuilt since makes it here from Map, in text. The four are spread evenly.
        /// </summary>
        void AddAchievements()
        {
            if (m_ToMap == null)
                return;
            var button = m_ToAchievements != null ? m_ToAchievements.gameObject : AchievementsFromMap();
            if (button == null)
                return;
            button.GetComponent<Button>().onClick.AddListener(OpenAchievements);
            float[] heights = { 40f, -80f, -190f, -300f };
            var buttons = new[] { m_Resume.transform, m_OpenSettings.transform, m_ToMap.transform, button.transform };
            for (int i = 0; i < buttons.Length; i++)
                ((RectTransform)buttons[i]).anchoredPosition = new Vector2(0f, heights[i]);
        }

        GameObject AchievementsFromMap()
        {
            if (m_ToMap.transform.parent.Find("Achievements") != null)
                return null;
            var button = Instantiate(m_ToMap.gameObject, m_ToMap.transform.parent);
            button.name = "Achievements";
            var label = button.GetComponentInChildren<StaticLabel>(true);
            if (label != null)
            {
                label.Configure(Loc.UI, "pause_achievements");
                // The copy of Map's picture goes, the text shows.
                if (label.TryGetComponent<LetteringLabel>(out var lettering))
                    Destroy(lettering);
                var picture = label.transform.Find("Lettering");
                if (picture != null)
                    Destroy(picture.gameObject);
                if (label.TryGetComponent<TMP_Text>(out var text))
                    text.enabled = true;
            }
            return button;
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
                if (m_BagOpen)
                {
                    if (GameInput.Pause.WasPressedThisFrame() || GameInput.BagKey.WasPressedThisFrame())
                        Close();
                }
                else if (m_SettingsByKey && (GameInput.Pause.WasPressedThisFrame() || GameInput.Settings.WasPressedThisFrame()))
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
            else if (GameInput.BagKey.WasPressedThisFrame() && CanUseKeys)
                OpenBag();
        }

        void OpenBag()
        {
            Open();
            SetVisible(m_Main, false);
            SetVisible(m_SettingsGroup, false);
            m_Bag.Show();
            m_BagOpen = true;
        }

        void OpenMap()
        {
            m_MapOpen = true;
            Freeze();
            ChapterFlow.OpenMapOverlay();
        }

        /// <summary>The achievements page of the main menu, opened over the frozen game like the map (Esc or Back closes it).</summary>
        void OpenAchievements()
        {
            SetVisible(m_Group, false);
            m_Open = false;
            m_MapOpen = true;
            ChapterFlow.OpenMapOverlay(achievements: true);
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
            m_BagOpen = false;
            m_Bag.Hide();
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
