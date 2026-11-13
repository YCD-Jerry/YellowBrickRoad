using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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

        // Set only in the generated split Web build. Standalone keeps its map in the scene.
        [SerializeField] Transform m_MapParent;
        [SerializeField] int m_MapSibling;
        AsyncOperationHandle<GameObject> m_MapAsset;
        bool m_MapLoading;
        bool m_SecondaryLoading;
        AsyncOperationHandle<GameObject> m_SettingsAsset;
        AsyncOperationHandle<GameObject> m_AchievementsAsset;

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
        CanvasGroup m_BeforeMap;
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
            BindAchievements();
            m_Language.onClick.AddListener(CycleLanguage);
            BindSettings();
            GameSettings.Changed += RefreshLanguageLabel;
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            if (m_Map != null)
                BindMap();
        }

        void BindAchievements()
        {
            if (m_AchievementsBack != null)
                m_AchievementsBack.onClick.AddListener(() =>
                {
                    if (m_Overlay)
                        ChapterFlow.CloseMapOverlay();
                    else
                        Go(m_Title);
                });
        }

        void BindSettings()
        {
            if (m_SettingsPanel != null)
                m_SettingsPanel.Closed += () => Go(m_BeforeSettings != null ? m_BeforeSettings : m_Title);
        }

        IEnumerator PrepareSecondaryPage(bool achievements)
        {
            if ((achievements ? m_Achievements : m_Settings) != null || m_MapParent == null || m_SecondaryLoading)
                yield break;

            m_SecondaryLoading = true;
            LoadingScreen.Begin(this);
            string address = achievements ? MenuAchievementsPage.Address : MenuSettingsPage.Address;
            var handle = Addressables.LoadAssetAsync<GameObject>(address);
            if (achievements)
                m_AchievementsAsset = handle;
            else
                m_SettingsAsset = handle;
            while (!handle.IsDone)
                yield return null;
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                var page = Instantiate(handle.Result, m_MapParent, false);
                page.transform.SetSiblingIndex(m_Fade.transform.GetSiblingIndex());
                var group = page.GetComponent<CanvasGroup>();
                Hide(group);
                if (achievements)
                {
                    m_Achievements = group;
                    var bindings = page.GetComponent<MenuAchievementsPage>();
                    m_AchievementsBack = bindings.m_AchievementsBack;
                    m_AchievementCount = bindings.m_AchievementCount;
                    m_AchievementIds = bindings.m_AchievementIds;
                    m_AchievementNames = bindings.m_AchievementNames;
                    m_AchievementLines = bindings.m_AchievementLines;
                    m_AchievementStates = bindings.m_AchievementStates;
                    m_AchievementRows = bindings.m_AchievementRows;
                    m_EmeraldSlots = bindings.m_EmeraldSlots;
                    m_EmeraldStates = bindings.m_EmeraldStates;
                    BindAchievements();
                }
                else
                {
                    m_Settings = group;
                    m_SettingsPanel = page.GetComponent<MenuSettingsPage>().m_SettingsPanel;
                    BindSettings();
                }
            }
            else
            {
                Debug.LogWarning($"[YBR] {address} could not load: {handle.OperationException}");
                Addressables.Release(handle);
            }
            LoadingScreen.End(this);
            m_SecondaryLoading = false;
        }

        void BindMap()
        {
            m_MapSettings.onClick.AddListener(OpenSettings);
            m_MapBack.onClick.AddListener(() =>
            {
                if (m_Overlay)
                    ChapterFlow.CloseMapOverlay();
                else
                    Go(m_Title);
            });
            m_Go.onClick.AddListener(SetOut);
            for (int i = 0; i < m_Nodes.Length; i++)
                m_Nodes[i].Setup(i, IsOpen(i), Select);
        }

        IEnumerator PrepareMap()
        {
            if (m_MapLoading || m_SecondaryLoading)
                yield break;
            if (m_Map == null)
            {
                m_MapLoading = true;
                LoadingScreen.Begin(this);
                m_MapAsset = Addressables.LoadAssetAsync<GameObject>(ChapterMapPage.Address);
                while (!m_MapAsset.IsDone)
                    yield return null;
                if (m_MapAsset.Status == AsyncOperationStatus.Succeeded)
                {
                    var page = Instantiate(m_MapAsset.Result, m_MapParent, false).GetComponent<ChapterMapPage>();
                    page.transform.SetSiblingIndex(m_MapSibling);
                    m_Map = page.GetComponent<CanvasGroup>();
                    m_Nodes = page.m_Nodes;
                    m_Info = page.m_Info;
                    m_ChapterNumber = page.m_ChapterNumber;
                    m_ChapterName = page.m_ChapterName;
                    m_ChapterLine = page.m_ChapterLine;
                    m_Go = page.m_Go;
                    m_GoLabel = page.m_GoLabel;
                    m_ChapterNumberLettering = page.m_ChapterNumberLettering;
                    m_ChapterNameLettering = page.m_ChapterNameLettering;
                    m_GoLettering = page.m_GoLettering;
                    m_MapBack = page.m_MapBack;
                    m_MapSettings = page.m_MapSettings;
                    Hide(m_Map);
                    BindMap();
                }
                else
                {
                    Debug.LogWarning($"[YBR] Chapter map could not load: {m_MapAsset.OperationException}");
                    Addressables.Release(m_MapAsset);
                    m_MapAsset = default;
                }
                LoadingScreen.End(this);
                m_MapLoading = false;
            }
            if (m_Map == null || m_Selected >= 0)
                yield break;

            int newest = 0;
            for (int i = 0; i < m_Nodes.Length; i++)
                if (IsOpen(i))
                    newest = i;
            Select(m_Overlay ? Mathf.Clamp(ChapterFlow.OverlayChapter, 0, m_Nodes.Length - 1) : newest);
        }

        IEnumerator OpenMap()
        {
            yield return PrepareMap();
            if (m_Map != null)
                Go(m_Map);
        }

        /// <summary>
        /// Start Journey: the journey map, except the first time the game is ever played, when it goes straight into the
        /// prologue (N-3, the user, 2026-11-03: 「直接点击开始旅程后，就立即进入序章了，不会再进入一个大地图界面，仅限首次游玩」).
        /// </summary>
        void StartJourney()
        {
            if (m_Leaving || m_MapLoading || m_SecondaryLoading)
                return;
            if (ChapterFlow.HasPlayed || !IsOpen(0))
            {
                StartCoroutine(OpenMap());
                return;
            }
            if (WebPrologueIntro.TryShow())
            {
                m_Leaving = true;
                StartCoroutine(WebPrologueIntro.PlayAndLoad());
                return;
            }
            StartCoroutine(Leave(m_Scenes[0]));
        }

        void OnDestroy()
        {
            LoadingScreen.End(this);
            if (m_MapAsset.IsValid())
                Addressables.Release(m_MapAsset);
            if (m_SettingsAsset.IsValid())
                Addressables.Release(m_SettingsAsset);
            if (m_AchievementsAsset.IsValid())
                Addressables.Release(m_AchievementsAsset);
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
                // The pause menu's Achievements opens that page over the game; M and its Map, the map.
                if (ChapterFlow.OverlayAchievements)
                    yield return PrepareSecondaryPage(true);
                if (ChapterFlow.OverlayAchievements && m_Achievements != null)
                {
                    RefreshAchievements();
                    Show(m_Achievements);
                }
                else
                {
                    yield return PrepareMap();
                    if (m_Map == null)
                    {
                        ChapterFlow.CloseMapOverlay();
                        yield break;
                    }
                    Show(m_Map);
                }
                yield return Fade(m_Fade, 0f, 0.3f);
                yield break;
            }
            // Returning from a chapter opens the map; the balloon returns to achievements.
            bool fromRide = ChapterFlow.TakeOpenAchievements();
            if (fromRide)
                yield return PrepareSecondaryPage(true);
            var screen = m_Title;
            if (fromRide && m_Achievements != null)
            {
                RefreshAchievements();
                screen = m_Achievements;
            }
            else if (ChapterFlow.TakeOpenMap() || s_TitleSeen)
            {
                yield return PrepareMap();
                if (m_Map != null)
                    screen = m_Map;
            }
            Show(screen);
            s_TitleSeen = true;
            if (m_Music != null && m_Music.clip != null)
            {
                m_Music.volume = 0f;
                m_Music.Play();
            }
            yield return Fade(m_Fade, 0f, 1.2f);
        }

        bool IsOpen(int chapter) =>
            ChapterFlow.Has(chapter) && (TouchPreview.Enabled || GameSettings.AllChaptersOpen || chapter <= GameSettings.UnlockedChapter)
            && chapter < m_Scenes.Length && !string.IsNullOrEmpty(m_Scenes[chapter]);

        void Update()
        {
            // Music follows the player's volume and fades out when leaving.
            if (m_Music != null)
            {
                m_MusicFade = Mathf.MoveTowards(m_MusicFade, m_Leaving ? 0f : 1f, Time.unscaledDeltaTime * (m_Leaving ? 0.8f : 0.3f));
                m_Music.volume = m_MusicVolume * GameSettings.Music * m_MusicFade;
            }
            if (m_MapLoading || m_SecondaryLoading)
                return;
            if (CreditsViewer.Active && !GameInput.Map.WasPressedThisFrame())
                return;
            if (!m_Leaving && m_Current != null && GameInput.Map.WasPressedThisFrame())
            {
                CreditsViewer.CloseNow();
                if (m_SettingsPanel != null && m_SettingsPanel.KeysOpen)
                    m_SettingsPanel.CloseKeys();
                if (m_Current == m_Map)
                {
                    if (m_Overlay)
                        ChapterFlow.CloseMapOverlay();
                    else
                        Go(m_BeforeMap != null ? m_BeforeMap : m_Title);
                }
                else
                {
                    m_BeforeMap = m_Current;
                    StartCoroutine(OpenMap());
                }
                return;
            }
            if (m_SettingsPanel != null && m_SettingsPanel.KeysOpen)
            {
                if (GameInput.Pause.WasPressedThisFrame())
                    m_SettingsPanel.CloseKeys();
                return;
            }
            if (m_Overlay && !m_Leaving && (m_Current == m_Map || m_Current == m_Achievements) && GameInput.Pause.WasPressedThisFrame())
            {
                ChapterFlow.CloseMapOverlay();
                return;
            }
            // N opens the achievements page from any page here, and closes it (N-272).
            if (!m_Leaving && m_Current != null && GameInput.AchievementsKey.WasPressedThisFrame())
            {
                if (m_Current != m_Achievements)
                    OpenAchievements();
                else if (m_Overlay)
                    ChapterFlow.CloseMapOverlay();
                else
                    Go(m_Title);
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
            if (!m_Leaving && !m_MapLoading && !m_SecondaryLoading)
                StartCoroutine(ShowAchievements());
        }

        IEnumerator ShowAchievements()
        {
            yield return PrepareSecondaryPage(true);
            if (m_Achievements == null)
                yield break;
            RefreshAchievements();
            Go(m_Achievements);
        }

        void RefreshAchievements()
        {
            int done = 0, all = 0;
            int count = Mathf.Min(m_AchievementIds.Length, m_AchievementNames.Length, Mathf.Min(m_AchievementStates.Length, m_AchievementRows.Length));
            for (int i = 0; i < count; i++)
            {
                bool valid = System.Array.Exists(Achievements.All, entry => entry.Id == m_AchievementIds[i]);
                m_AchievementRows[i].gameObject.SetActive(valid);
                if (!valid)
                    continue;
                all++;
                bool has = GameSettings.HasAchievement(m_AchievementIds[i]);
                if (has)
                    done++;
                ShowAchievementRow(i, has || GameSettings.DeveloperMode);
                StyleAchievementLine(i);
                ShowEmeraldOnRow(i, has);
                m_AchievementRows[i].alpha = has ? 1f : 0.38f;     // not earned: the whole row greyed
            }
            EnsureCloseMark();
            int total = done;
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

        /// <summary>
        /// One row of stones under the achievements, no words (N-181): the ones hidden in the world in their order (emerald_order_N), only those; what she has shines, the rest are dim. Built here, so no chapter needs rebuilding for it.
        /// </summary>
        void ShowEmeraldSlots()
        {
            if (m_EmeraldSlots != null)
                foreach (var old in m_EmeraldSlots)
                    if (old != null)
                        old.gameObject.SetActive(false);
            var page = ((RectTransform)m_Achievements.transform).Find("Page");
            if (page == null)
                return;
            int hidden = Emeralds.Hidden.Length, total = hidden;     // only the stones hidden in the world; an achievement's stone shows on its own row
            var row = page.Find("EmeraldRow") as RectTransform;
            if (row != null && row.childCount != total)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
                row = null;
            }
            if (row == null)
            {
                row = new GameObject("EmeraldRow", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(page, false);
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
                row.sizeDelta = new Vector2(1700f, 70f);
                for (int i = 0; i < total; i++)
                {
                    var stone = Stone(row, Vector2.zero);
                    stone.anchorMin = stone.anchorMax = new Vector2(0.5f, 0.5f);
                    stone.name = "Stone " + i;
                    stone.gameObject.AddComponent<CanvasGroup>();
                    // A hit area a little larger than the stone, for the hint over it (N-218).
                    var hit = new GameObject("Hit", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                    hit.SetParent(stone, false);
                    hit.anchorMin = hit.anchorMax = hit.pivot = new Vector2(0.5f, 0.5f);
                    hit.sizeDelta = new Vector2(76f, 66f);
                    hit.GetComponent<Image>().color = Color.clear;
                }
            }
            // Its line and pitch are MenuLayout.json's (N-215), read each time the page is shown.
            var grid = MenuLayoutData.Load()?.grid ?? new MenuAchievementsGrid();
            row.anchoredPosition = new Vector2(0f, -grid.stonesY);
            for (int i = 0; i < total && i < row.childCount; i++)
                ((RectTransform)row.GetChild(i)).anchoredPosition = new Vector2((i - (total - 1) / 2f) * grid.stonesStep, 0f);
            var tip = ((RectTransform)m_Achievements.transform).Find("EmeraldTip")?.GetComponent<EmeraldTipPanel>();
            if (tip == null && m_AchievementCount != null)
                tip = EmeraldTipPanel.Create((RectTransform)m_Achievements.transform, m_AchievementCount.Text.font);
            for (int i = 0; i < total && i < row.childCount; i++)
            {
                var hover = row.GetChild(i).GetComponent<EmeraldStoneHover>() ?? row.GetChild(i).gameObject.AddComponent<EmeraldStoneHover>();
                hover.Setup(tip, i);
                bool has = Emeralds.IsFound(Emeralds.Hidden[i]);
                row.GetChild(i).GetComponent<CanvasGroup>().alpha = has ? 1f : 0.2f;
            }
            ShowBalloon(page, grid);
        }

        // ---- The balloon (docs/design/balloon_ride.md): every emerald, then a ride over the big map ----

        /// <summary>Set once the button has turned from "？？？" into its words, so that is seen only the first time (erased with the progress).</summary>
        public const string BalloonShownKey = "ybr.balloon.shown";

        /// <summary>Under the stones, centred on them, this far below their line (px).</summary>
        const float k_BalloonBelowStones = 62f;
        const float k_BalloonReveal = 0.6f;

        CanvasGroup m_BalloonLocked, m_BalloonOpen;
        LocalizedTMP m_BalloonLeft;
        Coroutine m_BalloonRevealing;

        /// <summary>
        /// The balloon's word under the stones (the user, 2026-11-11): until every emerald is had, big question marks and how many are still to
        /// find, not a button; then the words, which take her up (「揭开成字」: the marks give way to them, the first time with a slow cross-fade).
        /// Words only, swelling a little under the pointer (HoverGrow), as every button here. On the page over a chapter (N) too (the user,
        /// 2026-11-11: 「这个三个问号和那个气球按钮至少得同时存在一个，否则玩家连提示都没有」): the ride then leaves the chapter, as a stop
        /// picked on the map does. Made here, so the menu needn't be rebuilt.
        /// In developer mode the marks stay until a double click on them gives every emerald (every achievement earned, every stone
        /// found), so the reveal can be seen as a player sees it (the user, 2026-11-11).
        /// </summary>
        void ShowBalloon(Transform page, MenuAchievementsGrid grid)
        {
            var holder = page.Find("Balloon") as RectTransform;
            if (holder == null)
                holder = MakeBalloon(page);
            if (holder == null)
                return;
            holder.gameObject.SetActive(true);
            holder.anchoredPosition = new Vector2(0f, -(grid.stonesY + k_BalloonBelowStones));
            int left = Emeralds.StillToFind;
            m_BalloonLeft.Set(Loc.Get(Loc.UI, "balloon_left"), s => string.Format(s, left));
            bool open = left == 0;
            if (m_BalloonRevealing != null)
                StopCoroutine(m_BalloonRevealing);
            m_BalloonRevealing = null;
            bool firstTime = open && left == 0 && PlayerPrefs.GetInt(BalloonShownKey, 0) == 0;
            m_BalloonOpen.interactable = m_BalloonOpen.blocksRaycasts = open;
            // The developer's double click on the marks (only then do they take the pointer).
            m_BalloonLocked.blocksRaycasts = !open && GameSettings.DeveloperMode;
            if (firstTime)
            {
                m_BalloonLocked.alpha = 1f;
                m_BalloonOpen.alpha = 0f;
                m_BalloonRevealing = StartCoroutine(RevealBalloon());
                return;
            }
            m_BalloonLocked.alpha = open ? 0f : 1f;
            m_BalloonOpen.alpha = open ? 1f : 0f;
        }

        IEnumerator RevealBalloon()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            for (float t = 0f; t < k_BalloonReveal; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / k_BalloonReveal);
                m_BalloonLocked.alpha = 1f - k;
                m_BalloonOpen.alpha = k;
                yield return null;
            }
            m_BalloonLocked.alpha = 0f;
            m_BalloonOpen.alpha = 1f;
            PlayerPrefs.SetInt(BalloonShownKey, 1);
            PlayerPrefs.Save();
            m_BalloonRevealing = null;
        }

        RectTransform MakeBalloon(Transform page)
        {
            if (m_AchievementCount == null)
                return null;
            var font = m_AchievementCount.Text.font;
            var gold = m_AchievementCount.Text.color;
            var warm = new Color(0.97f, 0.93f, 0.85f);
            var holder = new GameObject("Balloon", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(page, false);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(900f, 64f);

            // Not yet: "？？？" and, beside it, how many are left, centred together on the stones' middle.
            var locked = new GameObject("Locked", typeof(RectTransform), typeof(CanvasGroup), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            locked.SetParent(holder, false);
            Stretch(locked);
            var layout = locked.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 24f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            m_BalloonLocked = locked.GetComponent<CanvasGroup>();
            m_BalloonLocked.blocksRaycasts = m_BalloonLocked.interactable = false;
            var marks = Word(locked, "Marks", font, 46f, new Color(warm.r, warm.g, warm.b, 0.62f));
            marks.Set(Loc.Get(Loc.UI, "balloon_secret"));
            marks.Text.raycastTarget = true;
            var trigger = marks.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (GameSettings.DeveloperMode && data is PointerEventData pointer && pointer.clickCount >= 2)
                    GiveEveryEmerald();
            });
            trigger.triggers.Add(click);
            m_BalloonLeft = Word(locked, "Left", font, 26f, new Color(gold.r, gold.g, gold.b, 0.8f));

            // Every one: the words, a button.
            var open = new GameObject("Ride", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            open.SetParent(holder, false);
            open.anchorMin = open.anchorMax = open.pivot = new Vector2(0.5f, 0.5f);
            open.sizeDelta = new Vector2(420f, 64f);
            m_BalloonOpen = open.GetComponent<CanvasGroup>();
            var words = Word(open, "Text", font, 42f, warm);
            Stretch((RectTransform)words.transform);
            words.Text.alignment = TextAlignmentOptions.Center;
            words.Text.raycastTarget = true;
            words.Set(Loc.Get(Loc.UI, "balloon_ride"));
            var button = open.gameObject.AddComponent<Button>();
            button.targetGraphic = words.Text;
            button.transition = Selectable.Transition.None;
            open.gameObject.AddComponent<HoverGrow>();
            button.onClick.AddListener(() =>
            {
                if (m_Leaving || m_BalloonOpen.alpha < 0.5f)
                    return;
                StartCoroutine(LeaveForRide());
            });
            return holder;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static LocalizedTMP Word(Transform parent, string name, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Midline;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return go.AddComponent<LocalizedTMP>();
        }

        /// <summary>Developer mode only: every achievement earned and its emerald given, every hidden stone found; the page shown again.</summary>
        void GiveEveryEmerald()
        {
            foreach (var entry in Achievements.All)
            {
                GameSettings.UnlockAchievement(entry.Id);
                Emeralds.Claim(entry.Id);
            }
            foreach (var id in Emeralds.Hidden)
                Emeralds.Find(id);
            RefreshAchievements();
        }

        IEnumerator LeaveForRide()
        {
            m_Leaving = true;
            m_Fade.blocksRaycasts = true;
            yield return Fade(m_Fade, 1f, 1f);
            ChapterFlow.OpenRide();
        }

        /// <summary>The ✕ in the top-right corner (N-181): where the Back lettering was. It uses the page's own font, and × if that has no ✕.</summary>
        void EnsureCloseMark()
        {
            if (m_AchievementsBack != null)
                m_AchievementsBack.gameObject.SetActive(false);
            var screenRect = (RectTransform)m_Achievements.transform;
            var closeGrid = MenuLayoutData.Load()?.grid ?? new MenuAchievementsGrid();
            if (screenRect.Find("Close") is RectTransform placed)
            {
                placed.anchoredPosition = new Vector2(-closeGrid.closeFromRight, -closeGrid.closeFromTop);
                return;
            }
            if (m_AchievementCount == null)
                return;
            var font = m_AchievementCount.Text.font;
            var go = new GameObject("Close", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(screenRect, false);      // the screen's corner, not the page's: 48 in from the edges like every other corner mark (N-189)
            rect.SetAsLastSibling();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(56f, 56f);
            rect.anchoredPosition = new Vector2(-closeGrid.closeFromRight, -closeGrid.closeFromTop);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = font != null && font.HasCharacter('✕') ? "✕" : "×";
            text.fontSize = 44f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.97f, 0.93f, 0.85f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = text;
            button.transition = Selectable.Transition.None;
            go.AddComponent<HoverGrow>();
            button.onClick.AddListener(() =>
            {
                if (m_Overlay)
                    ChapterFlow.CloseMapOverlay();
                else
                    Go(m_Title);
            });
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
        void ShowEmeraldOnRow(int row, bool has)
        {
            // No words on the right any more (N-181): a bright stone for one earned, nothing for one not (the row is grey).
            var state = m_AchievementStates[row];
            state.gameObject.SetActive(false);
            var holder = m_AchievementRows[row].transform;
            var stone = holder.Find("Emerald") as RectTransform;
            if (stone == null)
            {
                stone = Stone(holder, Vector2.zero);
                stone.anchorMin = stone.anchorMax = new Vector2(1f, 0.5f);
                stone.anchoredPosition = new Vector2(-50f, 0f);
            }
            stone.gameObject.SetActive(has);
        }

        /// <summary>
        /// A player sees only which chapter an achievement belongs to until it is earned: no name, no line (G-1). The row's
        /// fixed label steps aside first, or its Start could put the name back after this.
        /// </summary>
        /// <summary>
        /// The line under a name stays on one line (N-218): a long English line gets smaller rather than a second line that runs into the
        /// next row. Done here, so no scene needs rebuilding for it.
        /// </summary>
        void StyleAchievementLine(int row)
        {
            if (row >= m_AchievementLines.Length || m_AchievementLines[row] == null)
                return;
            var label = m_AchievementLines[row];
            if (label.transform.parent is RectTransform box && box.name == "Line")
            {
                box.anchoredPosition = new Vector2(370f, -62f);
                box.sizeDelta = new Vector2(740f, 36f);
            }
            var text = label.Text;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = 22f;
            text.fontSizeMin = 17f;
            text.fontSize = 22f;
        }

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
            if (!m_Leaving && !m_MapLoading && !m_SecondaryLoading)
                StartCoroutine(ShowSettings());
        }

        IEnumerator ShowSettings()
        {
            yield return PrepareSecondaryPage(false);
            if (m_SettingsPanel == null)
                yield break;
            m_SettingsPanel.Refresh();
            m_BeforeSettings = m_Current;
            Go(m_Settings);
        }

        void Go(CanvasGroup screen)
        {
            if (m_Leaving || m_MapLoading || m_SecondaryLoading || screen == null || screen == m_Current)
                return;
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
            if (screen == m_Map)
            {
                var layout = screen.GetComponentInChildren<MapLayoutApplier>(true);
                if (layout != null)
                    layout.Apply();     // N-206: the layout file is read again each time the map opens, so an edit shows without a rebuild
            }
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
            StyleGoLabel(open || !built);
            if (m_InfoPop != null)
                StopCoroutine(m_InfoPop);
            m_InfoPop = StartCoroutine(Pop(m_Info));
        }

        // The hint on a locked chapter ("Finish the road before this one", N-278) is ordinary words: white, the UI font, centred; the emerald
        // lettering stays for the button that goes. What the label was built with is kept, so it comes back.
        TMPro.TMP_FontAsset m_GoFont;
        Material m_GoMaterial;
        bool m_GoGradient;
        TMPro.VertexGradient m_GoColours;
        Color m_GoColor;
        float m_GoSpacing, m_GoSize;
        bool m_GoSaved;

        void StyleGoLabel(bool emerald)
        {
            var text = m_GoLabel.Text;
            if (!m_GoSaved)
            {
                m_GoSaved = true;
                m_GoFont = text.font;
                m_GoMaterial = text.fontSharedMaterial;
                m_GoGradient = text.enableVertexGradient;
                m_GoColours = text.colorGradient;
                m_GoColor = text.color;
                m_GoSpacing = text.characterSpacing;
                m_GoSize = text.fontSize;
            }
            if (emerald)
            {
                text.font = m_GoFont;
                text.fontSharedMaterial = m_GoMaterial;
                text.enableVertexGradient = m_GoGradient;
                text.colorGradient = m_GoColours;
                text.color = m_GoColor;
                text.characterSpacing = m_GoSpacing;
                text.enableAutoSizing = false;
                text.fontSize = m_GoSize;
                return;
            }
            var body = m_ChapterLine.Text;
            text.font = body.font;
            text.fontSharedMaterial = body.fontSharedMaterial;
            text.enableVertexGradient = false;
            text.color = Color.white;
            text.characterSpacing = 0f;
            text.fontSize = m_GoSize * 0.75f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = m_GoSize * 0.75f;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            StoryLayout.AddGlow(text);     // the game's usual white-on-dark outline, so it reads on the parchment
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

    }
}
