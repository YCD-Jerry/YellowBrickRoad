using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The game's front screens (PRD 4.8): the title page, the journey map where every chapter is a
    /// stop along the yellow brick road (reached ones in colour, later ones misty), and settings.
    /// Picking an open stop and pressing Set Out loads its scene. Esc steps back a screen.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] CanvasGroup m_Title;
        [SerializeField] CanvasGroup m_Map;
        [SerializeField] CanvasGroup m_Settings;
        [SerializeField] CanvasGroup m_Achievements;
        [SerializeField] CanvasGroup m_Fade;

        [Header("Title")]
        [SerializeField] Button m_Start;
        [Tooltip("The title lettering is a button too: clicking it starts the journey.")]
        [SerializeField] Button m_LogoButton;
        [SerializeField] Button m_LogoButtonEn;
        [Tooltip("The title column (logo, subtitle, buttons), nudged left for the wider English title.")]
        [SerializeField] RectTransform m_TitleColumn;
        [SerializeField] float m_EnglishShift = -30f;
        [Tooltip("Codex's emerald 绿野仙踪 lettering (ART-091), shown in Chinese.")]
        [SerializeField] GameObject m_LogoZh;
        [Tooltip("The English lettering, \"The Wizard / of Oz\" (ART-097 + ART-098).")]
        [SerializeField] GameObject m_LogoEn;
        [SerializeField] Button m_TitleSettings;
        [SerializeField] Button m_TitleAchievements;
        [SerializeField] Button m_Language;
        [SerializeField] LocalizedTMP m_LanguageLabel;
        [Tooltip("Codex's lettering for the switch: LT_lang_en (shown in Chinese) and LT_lang_zh (shown in English).")]
        [SerializeField] RawImage m_LanguageImage;
        [SerializeField] Texture2D m_LanguageEnglishPicture;
        [SerializeField] Texture2D m_LanguageChinesePicture;
        [SerializeField] float m_LanguageHeight = 78f;

        [Header("Map")]
        [SerializeField] ChapterNode[] m_Nodes;
        [Tooltip("Scene name per chapter; empty while the chapter isn't built yet.")]
        [SerializeField] string[] m_Scenes;
        [SerializeField] CanvasGroup m_Info;
        [SerializeField] LocalizedTMP m_ChapterNumber;
        [SerializeField] LocalizedTMP m_ChapterName;
        [SerializeField] LocalizedTMP m_ChapterLine;
        [SerializeField] Button m_Go;
        [SerializeField] LocalizedTMP m_GoLabel;
        [Tooltip("Codex's lettering over the number, name and Set Out labels; each falls back to its text.")]
        [SerializeField] ChoiceLettering m_ChapterNumberLettering;
        [SerializeField] ChoiceLettering m_ChapterNameLettering;
        [SerializeField] ChoiceLettering m_GoLettering;
        [SerializeField] Button m_MapBack;
        [SerializeField] Button m_MapSettings;

        [Header("Settings")]
        [SerializeField] SettingsPanel m_SettingsPanel;

        [Header("Achievements")]
        [SerializeField] Button m_AchievementsBack;
        [SerializeField] LocalizedTMP m_AchievementCount;
        [Tooltip("One per row, in Achievements.All's order: the saved id, its name, its line, its done / not-yet state, and the row to dim.")]
        [SerializeField] string[] m_AchievementIds;
        [SerializeField] LocalizedTMP[] m_AchievementNames;
        [SerializeField] LocalizedTMP[] m_AchievementLines;
        [SerializeField] LocalizedTMP[] m_AchievementStates;
        [SerializeField] CanvasGroup[] m_AchievementRows;
        [Tooltip("One per stone of Emeralds.Hidden, in its order: the slot, and the word under its name that says whether it was found.")]
        [SerializeField] CanvasGroup[] m_EmeraldSlots;
        [SerializeField] LocalizedTMP[] m_EmeraldStates;

        [Header("Sound")]
        [SerializeField] AudioSource m_Music;
        [SerializeField] AudioSource m_Click;
        [SerializeField] float m_MusicVolume = 0.5f;

        CanvasGroup m_Current;
        CanvasGroup m_BeforeSettings;
        int m_Selected = -1;
        bool m_Leaving;
        float m_MusicFade;
        Coroutine m_Switch;
        Coroutine m_InfoPop;

        /// <summary>Opened over a frozen chapter by M (<see cref="ChapterFlow.OpenMapOverlay"/>): the map only.</summary>
        bool m_Overlay;

        void Awake()
        {
            GameInput.EnsureEnabled();
            m_Overlay = ChapterFlow.MapOverlayOpen && gameObject.scene != SceneManager.GetActiveScene();
            if (m_Overlay)
            {
                // The chapter underneath keeps its own event system, listener and frozen clock.
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    foreach (var events in root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true))
                        events.gameObject.SetActive(false);
                    foreach (var listener in root.GetComponentsInChildren<AudioListener>(true))
                        listener.enabled = false;
                    // Drawn over the chapter's HUD and pause menu (the game's own camera stays the one that renders).
                    foreach (var view in root.GetComponentsInChildren<Camera>(true))
                        view.enabled = false;
                    foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                        if (canvas.isRootCanvas)
                            canvas.sortingOrder = 200;
                }
            }
            else
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                GamePause.IsPaused = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            foreach (var group in new[] { m_Title, m_Map, m_Settings, m_Achievements })
                if (group != null)
                    Hide(group);
            m_Fade.alpha = 1f;

            m_Start.onClick.AddListener(StartJourney);
            foreach (var logo in new[] { m_LogoButton, m_LogoButtonEn })
                if (logo != null)
                    logo.onClick.AddListener(StartJourney);
            m_TitleSettings.onClick.AddListener(OpenSettings);
            if (m_TitleAchievements != null)
                m_TitleAchievements.onClick.AddListener(OpenAchievements);
            if (m_AchievementsBack != null)
                m_AchievementsBack.onClick.AddListener(() =>
                {
                    if (m_Overlay)
                        ChapterFlow.CloseMapOverlay();
                    else
                        Go(m_Title);
                });
            m_MapSettings.onClick.AddListener(OpenSettings);
            m_MapBack.onClick.AddListener(() =>
            {
                if (m_Overlay)
                    ChapterFlow.CloseMapOverlay();
                else
                    Go(m_Title);
            });
            m_Language.onClick.AddListener(CycleLanguage);
            m_Go.onClick.AddListener(SetOut);
            m_SettingsPanel.Closed += () => Go(m_BeforeSettings != null ? m_BeforeSettings : m_Title);
            GameSettings.Changed += RefreshLanguageLabel;
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            for (int i = 0; i < m_Nodes.Length; i++)
                m_Nodes[i].Setup(i, IsOpen(i), Select);
        }

        /// <summary>
        /// Start Journey: the journey map, except the first time the game is ever played, when it goes straight into the
        /// prologue (N-3, the user, 2026-11-03: 「直接点击开始旅程后，就立即进入序章了，不会再进入一个大地图界面，仅限首次游玩」).
        /// </summary>
        void StartJourney()
        {
            if (ChapterFlow.HasPlayed || !IsOpen(0))
            {
                Go(m_Map);
                return;
            }
            if (m_Leaving)
                return;
            PlayClick();
            StartCoroutine(Leave(m_Scenes[0]));
        }

        void OnDestroy()
        {
            GameSettings.Changed -= RefreshLanguageLabel;
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        // The package may pick the language after Start (first visit, browser language).
        void OnLocaleChanged(UnityEngine.Localization.Locale _) => RefreshLanguageLabel();

        /// <summary>Set once the title page has been shown this session: coming back from a chapter (the pause
        /// menu's Map, or a chapter's end) opens straight on the journey map.</summary>
        static bool s_TitleSeen;

        // Play mode starts without a domain reload (Enter Play Mode Options), so statics must be reset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_TitleSeen = false;

        /// <summary>The next time the menu opens it opens on the title page (N-121: progress erased, the game starts again).</summary>
        public static void ShowTitleNext() => s_TitleSeen = false;

        IEnumerator Start()
        {
            RefreshLanguageLabel();
            if (m_Overlay)
            {
                Select(Mathf.Clamp(ChapterFlow.OverlayChapter, 0, m_Nodes.Length - 1));
                // The pause menu's Achievements opens that page over the game; M and its Map, the map.
                if (ChapterFlow.OverlayAchievements && m_Achievements != null)
                {
                    RefreshAchievements();
                    Show(m_Achievements);
                }
                else
                    Show(m_Map);
                yield return Fade(m_Fade, 0f, 0.3f);
                yield break;
            }
            // Open on the newest chapter the player can play.
            int newest = 0;
            for (int i = 0; i < m_Nodes.Length; i++)
                if (IsOpen(i))
                    newest = i;
            Select(newest);
            // The pause menu's Map opens the map itself, not the title (the user, 2026-10-28).
            Show(ChapterFlow.TakeOpenMap() || s_TitleSeen ? m_Map : m_Title);
            s_TitleSeen = true;
            if (m_Music != null && m_Music.clip != null)
            {
                m_Music.volume = 0f;
                m_Music.Play();
            }
            yield return Fade(m_Fade, 0f, 1.2f);
        }

        bool IsOpen(int chapter) =>
            (GameSettings.AllChaptersOpen || chapter <= GameSettings.UnlockedChapter) && chapter < m_Scenes.Length && !string.IsNullOrEmpty(m_Scenes[chapter]);

        void Update()
        {
            // Music follows the player's volume and fades out when leaving.
            if (m_Music != null)
            {
                m_MusicFade = Mathf.MoveTowards(m_MusicFade, m_Leaving ? 0f : 1f, Time.unscaledDeltaTime * (m_Leaving ? 0.8f : 0.3f));
                m_Music.volume = m_MusicVolume * GameSettings.Music * m_MusicFade;
            }
            if (m_SettingsPanel.KeysOpen)
            {
                if (GameInput.Pause.WasPressedThisFrame())
                    m_SettingsPanel.CloseKeys();
                return;
            }
            if (m_Overlay && !m_Leaving && (m_Current == m_Map || m_Current == m_Achievements) && (GameInput.Pause.WasPressedThisFrame() || GameInput.Map.WasPressedThisFrame()))
            {
                ChapterFlow.CloseMapOverlay();
                return;
            }
            // U goes to the settings from any page here too, and back (N-30).
            if (!m_Leaving && m_Current != null && GameInput.Settings.WasPressedThisFrame())
            {
                if (m_Current == m_Settings)
                    Go(m_BeforeSettings != null ? m_BeforeSettings : m_Title);
                else
                    OpenSettings();
                return;
            }
            if (m_Leaving || !GameInput.Pause.WasPressedThisFrame())
                return;
            if (m_Current == m_Settings)
                Go(m_BeforeSettings != null ? m_BeforeSettings : m_Title);
            else if (m_Current == m_Map || m_Current == m_Achievements)
                Go(m_Title);
        }

        // ---- Screens ----

        /// <summary>The achievements page, with every row freshly read from what is saved.</summary>
        void OpenAchievements()
        {
            if (m_Achievements == null)
                return;
            RefreshAchievements();
            Go(m_Achievements);
        }

        void RefreshAchievements()
        {
            int done = 0;
            int count = Mathf.Min(m_AchievementIds.Length, m_AchievementNames.Length, Mathf.Min(m_AchievementStates.Length, m_AchievementRows.Length));
            for (int i = 0; i < count; i++)
            {
                bool has = GameSettings.HasAchievement(m_AchievementIds[i]);
                if (has)
                    done++;
                ShowAchievementRow(i, has || GameSettings.DeveloperMode);
                ShowClaim(i, has);
                m_AchievementRows[i].alpha = has ? 1f : 0.62f;
            }
            int total = done, all = count;
            int emeralds = Emeralds.Count;
            if (m_AchievementCount != null)
                m_AchievementCount.Set(Loc.Get(Loc.UI, "ach_count_emeralds"), s => string.Format(s, total, all, emeralds));
            ShowEmeraldSlots();
            // Laid out for 16:9 at 1920 x 1080: a narrower window shows the whole page smaller rather than cutting it.
            var screen = (RectTransform)m_Achievements.transform;
            var page = screen.Find("Page");
            if (page != null)
                page.localScale = Vector3.one * Mathf.Min(1f, screen.rect.width / 1840f, screen.rect.height / 1060f);
        }

        /// <summary>Each hidden stone by its place in the count, and whether she has it (N-158, the user: 「标你捡到过第几颗翡翠」).</summary>
        void ShowEmeraldSlots()
        {
            if (m_EmeraldSlots == null)
                return;
            for (int i = 0; i < m_EmeraldSlots.Length && i < Emeralds.Hidden.Length; i++)
            {
                bool found = Emeralds.IsFound(Emeralds.Hidden[i]);
                var slot = m_EmeraldSlots[i];
                slot.alpha = found ? 1f : 0.62f;
                m_EmeraldStates[i].Set(Loc.Get(Loc.UI, found ? "emerald_state_found" : "ach_locked"));
                var stone = slot.transform.Find("Emerald");
                if (stone == null)
                    stone = Stone(slot.transform, new Vector2(22f, 0f));
                // A found stone shines; the one still out there is only its outline's ghost.
                if (!stone.TryGetComponent<CanvasGroup>(out var look))
                    look = stone.gameObject.AddComponent<CanvasGroup>();
                look.alpha = found ? 1f : 0.2f;
            }
        }

        /// <summary>The still stone beside a claimed achievement or in an emerald's slot.</summary>
        static RectTransform Stone(Transform parent, Vector2 at)
        {
            var rect = new GameObject("Emerald", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(52f, 46f);
            rect.anchoredPosition = at;
            var crystal = rect.gameObject.AddComponent<LoadingCrystal>();
            crystal.Still = true;
            crystal.Unit = 15f;
            crystal.raycastTarget = false;
            return rect;
        }

        /// <summary>
        /// The row's right-hand word (N-89): not yet; Claim, which gives her an emerald; or Claimed, with the stone beside it. The word
        /// is the button, as every button here is words only; made here, so the menu needn't be rebuilt.
        /// </summary>
        void ShowClaim(int row, bool has)
        {
            string id = m_AchievementIds[row];
            bool claimed = Emeralds.IsClaimed(id);
            var state = m_AchievementStates[row];
            state.Set(Loc.Get(Loc.UI, !has ? "ach_locked" : claimed ? "ach_claimed" : "ach_claim"));
            state.Text.raycastTarget = has && !claimed;
            if (!state.TryGetComponent<Button>(out var button))
            {
                button = state.gameObject.AddComponent<Button>();
                button.targetGraphic = state.Text;
                button.transition = Selectable.Transition.None;
                state.gameObject.AddComponent<HoverGrow>();
                button.onClick.AddListener(() =>
                {
                    if (!Emeralds.Claim(id))
                        return;
                    YBR.Audio.AudioDirector.PlayFlat("UI-02", 0.7f);
                    RefreshAchievements();
                });
            }
            button.interactable = has && !claimed;
            if (claimed && state.transform.Find("Emerald") == null)
                Stone(state.transform, new Vector2(-24f, 0f));
        }

        /// <summary>
        /// A player sees only which chapter an achievement belongs to until it is earned: no name, no line (G-1). The row's
        /// fixed label steps aside first, or its Start could put the name back after this.
        /// </summary>
        void ShowAchievementRow(int row, bool reveal)
        {
            var entry = System.Array.Find(Achievements.All, e => e.Id == m_AchievementIds[row]);
            string name = reveal ? "ach_" + m_AchievementIds[row] : entry.Chapter >= 0 ? "ch_number_" + entry.Chapter : "ach_hidden_line";
            SetRowText(m_AchievementNames[row], name);
            if (row < m_AchievementLines.Length)
                SetRowText(m_AchievementLines[row], reveal ? "ach_" + m_AchievementIds[row] + "_line" : "ach_hidden_line");
        }

        static void SetRowText(LocalizedTMP text, string key)
        {
            if (text.TryGetComponent<StaticLabel>(out var label))
                label.enabled = false;
            text.Set(Loc.Get(Loc.UI, key));
        }

        void OpenSettings()
        {
            m_SettingsPanel.Refresh();
            m_BeforeSettings = m_Current;
            Go(m_Settings);
        }

        void Go(CanvasGroup screen)
        {
            if (m_Leaving || screen == m_Current)
                return;
            PlayClick();
            if (m_Switch != null)
                StopCoroutine(m_Switch);
            m_Switch = StartCoroutine(SwitchTo(screen));
        }

        IEnumerator SwitchTo(CanvasGroup screen)
        {
            var from = m_Current;
            m_Current = screen;
            foreach (var other in new[] { m_Title, m_Map, m_Settings, m_Achievements })
                if (other != null && other != from && other != screen)
                    Hide(other);
            if (from != null)
            {
                from.blocksRaycasts = from.interactable = false;
                yield return Fade(from, 0f, 0.3f);
            }
            Show(screen, 0f);
            yield return Fade(screen, 1f, 0.45f);
        }

        void Show(CanvasGroup screen, float alpha = 1f)
        {
            m_Current = screen;
            screen.alpha = alpha;
            screen.blocksRaycasts = screen.interactable = true;
            screen.gameObject.SetActive(true);
        }

        static void Hide(CanvasGroup screen)
        {
            screen.alpha = 0f;
            screen.blocksRaycasts = screen.interactable = false;
        }

        static IEnumerator Fade(CanvasGroup group, float target, float seconds)
        {
            float start = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            group.alpha = target;
        }

        // ---- Map ----

        void Select(int chapter)
        {
            if (chapter != m_Selected && m_Selected >= 0)
                PlayClick();
            m_Selected = chapter;
            for (int i = 0; i < m_Nodes.Length; i++)
                m_Nodes[i].SetSelected(i == chapter);
            m_ChapterNumber.Set(Loc.Get(Loc.UI, "ch_number_" + chapter));
            m_ChapterName.Set(Loc.Get(Loc.UI, "ch_name_" + chapter));
            m_ChapterLine.Set(Loc.Get(Loc.UI, "ch_line_" + chapter));
            bool open = IsOpen(chapter);
            bool built = chapter < m_Scenes.Length && !string.IsNullOrEmpty(m_Scenes[chapter]);
            m_Go.interactable = open;
            string goKey = open ? "menu_go" : built ? "menu_locked" : "menu_coming";
            m_GoLabel.Set(Loc.Get(Loc.UI, goKey));
            if (m_ChapterNumberLettering != null)
                m_ChapterNumberLettering.Show("ch_number_" + chapter);
            if (m_ChapterNameLettering != null)
                m_ChapterNameLettering.Show(m_ChapterNameLettering.Has("ch_title_" + chapter) ? "ch_title_" + chapter : "ch_name_" + chapter);
            if (m_GoLettering != null)
                m_GoLettering.Show(goKey);
            if (m_InfoPop != null)
                StopCoroutine(m_InfoPop);
            m_InfoPop = StartCoroutine(Pop(m_Info));
        }

        static IEnumerator Pop(CanvasGroup group)
        {
            group.alpha = 0f;
            yield return Fade(group, 1f, 0.35f);
        }

        void SetOut()
        {
            if (m_Leaving || !IsOpen(m_Selected))
                return;
            PlayClick();
            StartCoroutine(Leave(m_Scenes[m_Selected]));
        }

        IEnumerator Leave(string scene)
        {
            m_Leaving = true;
            m_Fade.blocksRaycasts = true;
            yield return Fade(m_Fade, 1f, 1f);
            // "World#N": the big map, opened at chapter N (docs/BIGMAP_DESIGN.md 3.4); else a chapter's own scene.
            ChapterFlow.Load(scene);
        }

        // ---- Language ----

        void CycleLanguage()
        {
            PlayClick();
            int index = System.Array.IndexOf(GameSettings.Languages, GameSettings.CurrentLanguage());
            GameSettings.Language = GameSettings.Languages[(index + 1) % GameSettings.Languages.Length];
            GameSettings.Apply();
            GameSettings.Save();
        }

        void RefreshLanguageLabel()
        {
            m_LanguageLabel.Clear();
            // Shows the other language, so it reads as "switch to ...".
            bool english = GameSettings.CurrentLanguage() == "en";
            m_LanguageLabel.Text.text = english ? "中文" : "English";
            var picture = english ? m_LanguageChinesePicture : m_LanguageEnglishPicture;
            if (m_LanguageImage != null)
            {
                m_LanguageImage.gameObject.SetActive(picture != null);
                m_LanguageLabel.Text.enabled = picture == null;
                if (picture != null)
                {
                    m_LanguageImage.texture = picture;
                    m_LanguageImage.rectTransform.sizeDelta = new Vector2(m_LanguageHeight * picture.width / picture.height, m_LanguageHeight);
                }
            }
            if (m_LogoZh != null)
                m_LogoZh.SetActive(!english);
            if (m_LogoEn != null)
                m_LogoEn.SetActive(english);
            if (m_TitleColumn != null)
                m_TitleColumn.anchoredPosition = new Vector2(english ? m_EnglishShift : 0f, 0f);
        }

        void PlayClick()
        {
            if (m_Click != null && m_Click.clip != null)
                m_Click.PlayOneShot(m_Click.clip, 0.6f * GameSettings.Sfx);
        }
    }
}
