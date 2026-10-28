using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The in-game menu (PRD 3, "菜单 Esc"): Resume, Settings, Back to the Map. Esc opens it during
    /// play; in a browser it also opens when the browser releases the captured mouse (it eats that
    /// Esc). While it is open the game is frozen and quiet. It stays shut during narration pages,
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

        void Awake()
        {
            GameInput.EnsureEnabled();
            SetVisible(m_Group, false);
            m_Resume.onClick.AddListener(Close);
            m_OpenSettings.onClick.AddListener(() => ShowPage(settings: true));
            m_ToMap.onClick.AddListener(BackToMap);
            m_Settings.Closed += () => ShowPage(settings: false);
            if (m_Cursor != null)
                m_Cursor.LockLost += OnLockLost;
        }

        void OnDestroy()
        {
            if (m_Cursor != null)
                m_Cursor.LockLost -= OnLockLost;
            if (m_Open)
                Unfreeze();
        }

        void OnLockLost()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                m_OpenNextFrame = true;
        }

        bool CanOpen => !m_Open && (m_Hud == null || !m_Hud.NarrationShowing);

        void Update()
        {
            if (m_Open)
            {
                if (GameInput.Pause.WasPressedThisFrame())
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
        }

        public void Open()
        {
            m_Open = true;
            GamePause.IsPaused = true;
            m_TimeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (m_Cursor != null)
                m_Cursor.Blocked = true;
            ShowPage(settings: false);
            SetVisible(m_Group, true);
        }

        public void Close()
        {
            if (!m_Open)
                return;
            SetVisible(m_Group, false);
            Unfreeze();
        }

        void Unfreeze()
        {
            m_Open = false;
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
