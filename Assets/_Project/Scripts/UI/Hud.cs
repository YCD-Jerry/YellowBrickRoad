using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// Everything on screen during play: objective, tutorial hint, interact prompt, subtitles,
    /// full-screen narration pages and the black fade.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [Header("Objective")]
        [SerializeField] CanvasGroup m_ObjectiveGroup;
        [SerializeField] LocalizedTMP m_ObjectiveText;

        [Header("Tutorial")]
        [SerializeField] CanvasGroup m_TutorialGroup;
        [SerializeField] LocalizedTMP m_TutorialText;

        [Header("Prompt")]
        [SerializeField] PlayerInteractor m_Interactor;
        [SerializeField] CanvasGroup m_PromptGroup;
        [SerializeField] LocalizedTMP m_PromptText;
        [SerializeField] Image m_HoldFill;

        [Header("Subtitles")]
        [SerializeField] CanvasGroup m_SubtitleGroup;
        [SerializeField] LocalizedTMP m_SpeakerText;
        [SerializeField] LocalizedTMP m_LineText;

        [Header("Narration")]
        [SerializeField] CanvasGroup m_NarrationGroup;
        [SerializeField] LocalizedTMP m_NarrationTitle;
        [SerializeField] CanvasGroup m_NarrationBodyGroup;
        [SerializeField] LocalizedTMP m_NarrationBody;
        [SerializeField] CanvasGroup m_ContinueGroup;
        [SerializeField] LocalizedTMP m_ContinueText;
        [Tooltip("The ornament line under the page title (ART-061); hidden on pages without a title.")]
        [SerializeField] GameObject m_TitleOrnament;
        [Tooltip("Top-right Skip on narration pages: click it, or press Esc, to skip the rest of the page.")]
        [SerializeField] CanvasGroup m_SkipGroup;
        [SerializeField] LocalizedTMP m_SkipText;
        [Tooltip("Storybook illustration filling the whole page behind the text (SourceArt ART-050..055).")]
        [SerializeField] CanvasGroup m_IllustrationGroup;
        [SerializeField] RawImage m_IllustrationImage;
        [Tooltip("Old paper (ART-060), shown only behind text-only pages.")]
        [SerializeField] GameObject m_Paper;
        [Tooltip("Dark gradient rising from the bottom of illustrated pages so the text reads over the painting.")]
        [SerializeField] GameObject m_Scrim;
        [Tooltip("The ornament line (ART-061) above the page text when the page has no title.")]
        [SerializeField] GameObject m_BodyDivider;

        [Header("Title card")]
        [Tooltip("Full-screen chapter card (ART-062): the painting, the chapter's lettering and Skip, nothing else (the user, 2026-10-31).")]
        [SerializeField] CanvasGroup m_CardGroup;
        [SerializeField] LocalizedTMP m_CardTitle;
        [Tooltip("Codex's lettering for the chapter number and name; the title text shows when a picture is missing.")]
        [SerializeField] ChoiceLettering m_CardNumber;
        [SerializeField] ChoiceLettering m_CardName;
        [Tooltip("The card's painting; each chapter's own (UI_Card_ChN) when it has one, else the prologue's.")]
        [SerializeField] RawImage m_CardPainting;
        [Tooltip("UI_Card_Ch0..8 by chapter number; empty slots keep the painting already on the card.")]
        [SerializeField] Texture2D[] m_CardPaintings;

        [Header("Fade")]
        [SerializeField] CanvasGroup m_Fade;

        [Header("Markers")]
        [Tooltip("Glowing points over where the current step wants the player to go (seen through walls).")]
        [SerializeField] ObjectiveMarkers m_Markers;

        public ObjectiveMarkers Markers => m_Markers;

        [Header("Achievements")]
        [SerializeField] CanvasGroup m_AchievementGroup;
        [SerializeField] LocalizedTMP m_AchievementTitle;
        [SerializeField] LocalizedTMP m_AchievementName;

        /// <summary>A small toast in the top right: "Achievement unlocked" and its name, for a few seconds, after any before it.</summary>
        public IEnumerator ShowAchievement(LocalizedString name, float seconds = 4f)
        {
            if (m_AchievementGroup == null)
                yield break;
            var notice = Notify(Loc.Get(Loc.UI, "ach_unlocked"), name, seconds, null, "SFX-25", 0.7f);
            while (notice != null && !notice.Done)
                yield return null;
        }

        // ---- Notices ----
        // Every notice in the game goes through here (the user, 2026-11-02: R "had no reaction" because its notice was
        // under a page, a card or the black; 「通知应该点在最上层」). As toasts usually are: their own canvas on top of
        // everything, the loading screen too, taking no raycasts; one at a time from a queue on unscaled time, so
        // pause and skip leave them alone; a notice with a channel replaces that channel's last one instead of
        // queueing (press R twice, see the last state at once).

        const int k_NoticeSortingOrder = 32100;

        public class Notice
        {
            public LocalizedString Title, Name;
            public float Seconds;
            public string Channel, Sound;
            public float Volume;
            public bool Done;
        }

        readonly List<Notice> m_Notices = new();
        Notice m_NoticeNow;
        float m_NoticeHeld;
        Coroutine m_NoticeRun;

        /// <summary>Puts a notice in the corner, on top of everything. Returns it, so a caller can wait for Done.</summary>
        public Notice Notify(LocalizedString title, LocalizedString name, float seconds = 3f, string channel = null, string sound = "UI-01", float volume = 0.5f)
        {
            if (m_AchievementGroup == null)
                return null;
            var notice = new Notice { Title = title, Name = name, Seconds = seconds, Channel = channel, Sound = sound, Volume = volume };
            if (channel != null)
            {
                foreach (var waiting in m_Notices)
                    waiting.Done = waiting.Done || waiting.Channel == channel;
                m_Notices.RemoveAll(waiting => waiting.Channel == channel);
                if (m_NoticeNow != null && m_NoticeNow.Channel == channel)
                {
                    m_NoticeNow.Done = true;
                    m_NoticeNow = notice;
                    m_NoticeHeld = 0f;
                    ShowNoticeWords(notice);
                    return notice;
                }
            }
            m_Notices.Add(notice);
            m_NoticeRun ??= StartCoroutine(RunNotices());
            return notice;
        }

        void ShowNoticeWords(Notice notice)
        {
            m_AchievementTitle.Set(notice.Title);
            m_AchievementName.Set(notice.Name);
            Audio.AudioDirector.PlayFlat(notice.Sound, notice.Volume);
        }

        IEnumerator RunNotices()
        {
            while (m_Notices.Count > 0)
            {
                m_NoticeNow = m_Notices[0];
                m_Notices.RemoveAt(0);
                ShowNoticeWords(m_NoticeNow);
                for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
                {
                    m_AchievementGroup.alpha = Mathf.Max(m_AchievementGroup.alpha, t / 0.3f);
                    yield return null;
                }
                m_AchievementGroup.alpha = 1f;
                for (m_NoticeHeld = 0f; m_NoticeHeld < m_NoticeNow.Seconds; m_NoticeHeld += Time.unscaledDeltaTime)
                    yield return null;
                var leaving = m_NoticeNow;
                for (float t = 0f; t < 0.6f && m_NoticeNow == leaving; t += Time.unscaledDeltaTime)
                {
                    m_AchievementGroup.alpha = 1f - t / 0.6f;
                    yield return null;
                }
                if (m_NoticeNow != leaving)
                {
                    // Replaced on its way out: put the new one up for its full time.
                    m_Notices.Insert(0, m_NoticeNow);
                    continue;
                }
                m_AchievementGroup.alpha = 0f;
                leaving.Done = true;
                m_NoticeNow = null;
            }
            m_NoticeRun = null;
        }

        const float k_FadeSpeed = 4f;

        LocalizedString m_ManualPrompt;
        Coroutine m_Subtitle;
        bool m_ObjectiveVisible;
        bool m_TutorialVisible;
        // The folding hint (N-233): the tutorial line, folded away after a few seconds, brought back by HudHint.
        bool m_HintActive, m_HintHeld;
        float m_HintLeft, m_HintSeconds;
        bool m_SkipRequested;
        Coroutine m_Drift;

        public bool NarrationShowing { get; private set; }

        /// <summary>Time for what the story shows: it stands still while a menu is open over it, as the story does (N-30).</summary>
        static float StoryDelta => GamePause.IsPaused ? 0f : Time.unscaledDeltaTime;

        void Awake()
        {
            GameInput.EnsureEnabled();
            m_ObjectiveGroup.alpha = 0f;
            m_TutorialGroup.alpha = 0f;
            m_PromptGroup.alpha = 0f;
            m_SubtitleGroup.alpha = 0f;
            m_NarrationGroup.alpha = 0f;
            m_ContinueText.Set(Loc.Get(Loc.UI, "ui_continue"));
            if (m_IllustrationGroup != null)
                m_IllustrationGroup.alpha = 0f;
            if (m_CardGroup != null)
            {
                m_CardGroup.alpha = 0f;
                StripTitleCard();
            }
            if (m_SkipGroup != null)
            {
                // Words only, no plate behind them, like every other button (the user, 2026-11-01: 「这个跳过为什么有一个矩形框？」).
                if (m_SkipGroup.TryGetComponent<Image>(out var plate))
                    plate.enabled = false;
                m_SkipGroup.alpha = 0f;
                ((RectTransform)m_SkipGroup.transform).anchoredPosition = new Vector2(-48f, -48f);       // the one corner margin (N-189)
                m_SkipText.Set(Loc.Get(Loc.UI, "ui_skip"));
            }
            if (m_AchievementGroup != null)
            {
                m_AchievementGroup.alpha = 0f;
                LayOutNotice(m_AchievementTitle.Text, m_AchievementName.Text);
                var layer = m_AchievementGroup.gameObject.AddComponent<Canvas>();     // no raycaster: it can never catch a click
                layer.overrideSorting = true;
                layer.sortingOrder = k_NoticeSortingOrder;
            }
            LayOutCardForAllLanguages();
            FitStoryText(m_ObjectiveGroup, m_TutorialGroup, m_LineText.Text, m_NarrationBody.Text);
            LayOutSubtitle();
            StoryLayout.AddGlow(m_TutorialText.Text);       // N-233: readable on bright sky and sand
            m_TutorialText.Text.color = Color.white;       // N-233: full white, not 85%
            m_PromptHome = ((RectTransform)m_PromptGroup.transform).anchoredPosition;
            m_TutorialHome = ((RectTransform)m_TutorialGroup.transform).anchoredPosition;
            gameObject.AddComponent<ObjectiveGuide>().Bind(this);
            RoadGuide = gameObject.AddComponent<RoadGuide>();
            RoadGuide.Bind(this);
            gameObject.AddComponent<BagNotice>().Bind(this);
            gameObject.AddComponent<HudStatus>().Bind(this);
            gameObject.AddComponent<HudHint>().Bind(this);
        }

        // The subtitle after Genshin's (N-163, docs/reviews/genshin-dialogue-20261106.md): a name, a thin line, the words, all centred,
        // with a faint shade and no block. The words stay one size and it grows upward, so a long English line just takes another row.
        // N-204 (the user: fix it in one place, and only a very long line moves it up for a while, as Genshin does): the
        // words hang from one height, their first row about 16% up the screen, with room under it for two Chinese rows or
        // three English ones; only a longer line lifts the whole block, and the next line comes back down.
        const float k_LineWidth = 1240f, k_TextTop = 214f, k_LineToRule = 12f, k_RuleToName = 4f, k_NameHeight = 42f, k_ShadeAbove = 58f, k_ShadeBelow = 44f;
        const int k_ChineseRows = 2, k_EnglishRows = 3;
        const float k_RuleWidth = 1100f, k_ShadeWidth = 1800f, k_ShadeAlpha = 0.58f;
        const float k_OverSubtitle = 34f;     // while a line shows, the F prompt and the hint stand at least this far over its top
        float m_SubtitleTop, m_SubtitleSeen = float.NegativeInfinity, m_OverSubtitleLift;
        Vector2 m_PromptHome, m_TutorialHome;
        static readonly Color k_RuleColor = new(0.95f, 0.82f, 0.55f, 0.85f);
        static Texture2D s_RuleFade;
        RectTransform m_Rule;

        /// <summary>The name, the rule and the words placed from the foot of the screen. Here, not in the builder, so no chapter needs rebuilding for it.</summary>
        void LayOutSubtitle()
        {
            var band = m_SubtitleGroup.transform.Find("Band");
            if (band != null && band.TryGetComponent<UnityEngine.UI.Graphic>(out var shade))
                shade.color = new Color(shade.color.r, shade.color.g, shade.color.b, k_ShadeAlpha);

            foreach (var text in new[] { m_LineText.Text, m_SpeakerText.Text })
            {
                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
                // The shade is too faint to carry white words over a bright meadow alone. Same keywords as the emerald lettering's material, so the web build has this variant.
                var look = text.fontMaterial;
                look.EnableKeyword("OUTLINE_ON");
                look.EnableKeyword("UNDERLAY_ON");
                look.SetFloat("_OutlineWidth", 0f);
                look.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.8f));
                look.SetFloat("_UnderlayOffsetY", -0.5f);
                look.SetFloat("_UnderlayDilate", 0.3f);
                look.SetFloat("_UnderlaySoftness", 0.4f);
                TMPro.ShaderUtilities.UpdateShaderRatios(look);     // without it the shadow's reach stays as the font's material had it: none
            }
            m_SpeakerText.Text.fontSize = 30f;
            m_SpeakerText.Text.enableAutoSizing = false;
            m_SpeakerText.Text.rectTransform.sizeDelta = new Vector2(k_LineWidth, k_NameHeight);

            if (s_RuleFade == null)
            {
                s_RuleFade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { name = "SubtitleRule", wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 128; x++)
                    s_RuleFade.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Min(x, 127 - x) / 42f)));
                s_RuleFade.Apply();
            }
            m_Rule = new GameObject("Rule", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Rule.SetParent(m_SubtitleGroup.transform, false);
            m_Rule.anchorMin = m_Rule.anchorMax = m_Rule.pivot = new Vector2(0.5f, 0f);
            m_Rule.sizeDelta = new Vector2(k_RuleWidth, 2f);
            var rule = m_Rule.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            rule.texture = s_RuleFade;
            rule.color = k_RuleColor;
            rule.raycastTarget = false;
        }

        /// <summary>
        /// The words hang from k_TextTop, the rule and the name over them, so a short line and a two-row one stand in the
        /// same place; a line longer than the rows kept for it lifts everything by what it needs more. A line with nobody
        /// saying it has no name and no rule. Heights are the screen's; the shade's children stand on the shade's foot.
        /// </summary>
        void FitSubtitleBand(string text, bool named)
        {
            if (string.IsNullOrEmpty(text))
                text = " ";
            var line = m_LineText.Text;
            float need = line.GetPreferredValues(text, k_LineWidth, 0f).y;
            float row = line.GetPreferredValues("字", k_LineWidth, 0f).y;
            bool chinese = false;
            foreach (char c in text)
                chinese |= c >= '\u3000';     // CJK punctuation and characters start here
            float kept = row * (chinese ? k_ChineseRows : k_EnglishRows);
            float textTop = k_TextTop + Mathf.Max(0f, need - kept);
            float foot = textTop - need, bottom = Mathf.Max(0f, foot - k_ShadeBelow);
            line.rectTransform.sizeDelta = new Vector2(k_LineWidth, need);
            line.rectTransform.anchoredPosition = new Vector2(0f, foot - bottom);
            float top = textTop;
            m_Rule.gameObject.SetActive(named);
            if (named)
            {
                m_Rule.anchoredPosition = new Vector2(0f, top + k_LineToRule - bottom);
                top += k_LineToRule + m_Rule.sizeDelta.y + k_RuleToName;
                m_SpeakerText.Text.rectTransform.anchoredPosition = new Vector2(0f, top - bottom);
                top += k_NameHeight;
            }
            m_SubtitleTop = top;
            float height = top + k_ShadeAbove - bottom;
            var band = (RectTransform)m_SubtitleGroup.transform;
            band.sizeDelta = new Vector2(k_ShadeWidth, height);
            band.anchoredPosition = new Vector2(band.anchoredPosition.x, bottom + height / 2f);
        }

        /// <summary>The F prompt and the hint above it rise over a showing line (N-204: the line now stands where the prompt did), together, and come back as it fades.</summary>
        void KeepOverSubtitle()
        {
            var prompt = (RectTransform)m_PromptGroup.transform;
            float promptFoot = m_PromptHome.y - prompt.rect.height * prompt.pivot.y;
            if (SubtitleShowing)
                m_SubtitleSeen = Time.unscaledTime;
            // Held a moment after a line goes, so it does not dip in the short dark between two lines.
            float target = Time.unscaledTime - m_SubtitleSeen < 0.6f ? Mathf.Max(0f, m_SubtitleTop + k_OverSubtitle - promptFoot) : 0f;
            m_OverSubtitleLift = Mathf.MoveTowards(m_OverSubtitleLift, target, Time.unscaledDeltaTime * 900f);
            prompt.anchoredPosition = m_PromptHome + new Vector2(0f, m_OverSubtitleLift);
            ((RectTransform)m_TutorialGroup.transform).anchoredPosition = m_TutorialHome + new Vector2(0f, m_OverSubtitleLift);
        }

        /// <summary>
        /// Room for the longest lines of both languages (D:/GameDev/_eval/text_fit.cs measures them all): objectives
        /// and hints may take two lines; a subtitle or a page shrinks a little rather than leave its box (a three-line
        /// subtitle used to run off the bottom of the screen). Here as well as in the builder, for scenes built earlier.
        /// </summary>
        public static void FitStoryText(CanvasGroup objective, CanvasGroup tutorial, TMPro.TMP_Text line, TMPro.TMP_Text body)
        {
            var objectiveRect = (RectTransform)objective.transform;
            objectiveRect.sizeDelta = new Vector2(1240f, 96f);      // wide enough for the long English steps on one line
            var tutorialRect = (RectTransform)tutorial.transform;
            tutorialRect.sizeDelta = new Vector2(tutorialRect.sizeDelta.x, 84f);
            line.enableAutoSizing = false;
            line.fontSize = 32f;
            body.enableAutoSizing = true;
            body.fontSizeMin = 28f;
            body.fontSizeMax = 38f;
        }

        /// <summary>
        /// The corner notice in two fixed rows, so a long name can never climb into the title (the user, 2026-11-02):
        /// the name stays on one line and shrinks to fit. Here as well as in the builder, for scenes built earlier.
        /// </summary>
        public static void LayOutNotice(TMPro.TMP_Text title, TMPro.TMP_Text name)
        {
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = Vector2.one;
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(24f, -56f);
            titleRect.offsetMax = new Vector2(-24f, -18f);
            title.alignment = TMPro.TextAlignmentOptions.Center;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 18f;
            title.fontSizeMax = 26f;
            var nameRect = name.rectTransform;
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = Vector2.one;
            nameRect.offsetMin = new Vector2(24f, 14f);
            nameRect.offsetMax = new Vector2(-24f, -58f);
            name.alignment = TMPro.TextAlignmentOptions.Center;
            name.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 20f;
            name.fontSizeMax = 40f;
        }

        void OnEnable()
        {
            if (m_Interactor != null)
                m_Interactor.FocusChanged += OnFocusChanged;
        }

        void OnDisable()
        {
            if (m_Interactor != null)
                m_Interactor.FocusChanged -= OnFocusChanged;
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime * k_FadeSpeed;
            m_ObjectiveGroup.alpha = Mathf.MoveTowards(m_ObjectiveGroup.alpha, m_ObjectiveVisible ? 1f : 0f, step);
            if (m_HintActive)
            {
                // The seconds run only while it is in view and the game is not paused; the pointer on the mark holds it open.
                if (!m_HintHeld && !GamePause.IsPaused)
                    m_HintLeft = Mathf.Max(0f, m_HintLeft - Time.unscaledDeltaTime);
                m_TutorialVisible = m_HintHeld || m_HintLeft > 0f;
            }
            m_TutorialGroup.alpha = Mathf.MoveTowards(m_TutorialGroup.alpha, m_TutorialVisible ? 1f : 0f, step);

            var current = m_Interactor != null && m_Interactor.isActiveAndEnabled ? m_Interactor.Current : null;
            bool showPrompt = !NarrationShowing && (current != null || m_ManualPrompt != null);
            m_PromptGroup.alpha = Mathf.MoveTowards(m_PromptGroup.alpha, showPrompt ? 1f : 0f, step * 2f);
            KeepOverSubtitle();

            bool holding = current != null && current.Kind == InteractionKind.Hold;
            m_HoldFill.enabled = holding;
            m_HoldFill.fillAmount = holding ? m_Interactor.HoldProgress : 0f;

            if (!GamePause.IsPaused && GameInput.SkipMode.WasPressedThisFrame())
                ToggleSkipMode();
            if (!GamePause.IsPaused && GameInput.AutoPlay.WasPressedThisFrame())
                ToggleAutoPlay();
            UpdateSkipMode();
            UpdateSkip(step);
        }

        /// <summary>Skip brightens under the mouse; a click on it, or Esc, skips the narration page.</summary>
        void UpdateSkip(float step)
        {
            if (m_SkipGroup == null)
                return;
            var mouse = Mouse.current;
            bool hover = NarrationShowing && mouse != null &&
                         RectTransformUtility.RectangleContainsScreenPoint((RectTransform)m_SkipGroup.transform, mouse.position.ReadValue(), null);
            float target = NarrationShowing && !m_SkipRequested ? (hover ? 1f : 0.55f) : 0f;
            m_SkipGroup.alpha = Mathf.MoveTowards(m_SkipGroup.alpha, target, step);
            // Behind the map or settings (N-30), Esc and clicks are theirs.
            if (NarrationShowing && !GamePause.IsPaused && ((hover && mouse.leftButton.wasPressedThisFrame) || GameInput.Pause.WasPressedThisFrame()))
                m_SkipRequested = true;
            // E: during a scene (Dorothy held still, or a page or card up) skip the whole of it; while she walks
            // about, it skips just the conversation on screen. Space still goes line by line.
            if (!s_SceneSkip && !GamePause.IsPaused && (GameInput.Skip.WasPressedThisFrame() || DebugSkip.Pressed))
            {
                if (NarrationShowing || !PlayerFree)
                    BeginSceneSkip();
                else if (m_Talking)
                    m_TalkSkipped = true;
            }
            if (s_SceneSkip)
                UpdateSceneSkip();
            if (m_SkipCurtain != null)
            {
                bool black = s_SceneSkip || Time.unscaledTime < m_CurtainHoldUntil;
                float speed = s_SceneSkip ? 8f : GameSettings.StorySkip ? 1f / k_ModeCurtainFade : 2f;
                if (m_SoundReturning)
                {
                    AudioListener.volume = Mathf.MoveTowards(AudioListener.volume, GameSettings.Master, Time.unscaledDeltaTime * GameSettings.Master / k_ModeCurtainFade);
                    m_SoundReturning = AudioListener.volume < GameSettings.Master;
                }
                m_SkipCurtain.alpha = Mathf.MoveTowards(m_SkipCurtain.alpha, black ? 1f : 0f, Time.unscaledDeltaTime * speed);
            }
        }

        // ---- Skipping a whole scene (E) ----
        // The user, 2026-10-31: 「把 E 改成直接结束这一轮长长的对话或者剧情，直接进入角色活动的模式，和按空格区分开。」
        // The scene isn't cut short: behind a black curtain it runs on at k_SkipSpeed with every line, page,
        // card and fade passing at once, so all it sets (objective, who joins, props, where everyone stands)
        // lands exactly as if watched. It ends when Dorothy has been free to move for a moment.

        const float k_SkipSpeed = 12f;
        const float k_SkipFreeSeconds = 0.5f;     // game time she must stay free before the curtain lifts
        const float k_SkipLongest = 30f;          // real seconds: never left behind black

        static bool s_SceneSkip;
        CanvasGroup m_SkipCurtain;
        PlayerController m_PlayerControl;
        float m_SkipSince;
        float m_FreeFor;

        /// <summary>E is fast-forwarding through a scene.</summary>
        public static bool SceneSkipping => s_SceneSkip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_SceneSkip = false;

        /// <summary>Dorothy can't be moved just now (a scene): HudStatus's lock.</summary>
        public bool PlayerHeld => !PlayerFree;

        bool PlayerFree
        {
            get
            {
                // In the balloon (BalloonRideDirector) F is off and her walk is the basket's, yet the ride is the player's own: O is its skip.
                if (m_Interactor == null || ChapterFlow.Riding)
                    return true;
                if (m_PlayerControl == null)
                    m_PlayerControl = m_Interactor.GetComponent<PlayerController>();
                // F or the walk being theirs means the player is playing: Chapter 3's chopping (steering the Tin
                // Woodman) and Chapter 5's raft (reaching for the stork's tail) hold Dorothy's walk but leave F on.
                return m_Interactor.enabled || m_PlayerControl == null || m_PlayerControl.InputEnabled;
            }
        }

        void BeginSceneSkip()
        {
            if (s_SceneSkip)
                return;
            s_SceneSkip = true;
            m_SkipSince = Time.unscaledTime;
            m_FreeFor = 0f;
            m_SkipRequested = true;
            m_TalkSkipped = true;
            Curtain();
            if (GameSettings.StorySkip && m_SkipCurtain != null)
            {
                // Skip mode: the picture as it stands, at once, so nothing of the scene shows and nothing goes
                // black. Still covered from the scene before: that picture stays.
                if (m_SkipCurtain.alpha <= 0f)
                    FreezePicture();
                m_SkipCurtain.alpha = 1f;
            }
            else if (m_SkipPicture != null)
                m_SkipPicture.enabled = false;  // E: plain black
            // Coming out of a load: the loading screen stays up until this scene has passed, with no black between.
            if (GameSettings.StorySkip && LoadingScreen.Showing)
            {
                LoadingScreen.Begin(this);
                m_HoldsLoading = true;
            }
            m_SoundReturning = false;
            AudioListener.volume = 0f;
        }

        void UpdateSceneSkip()
        {
            if (GamePause.IsPaused)
                return;
            Time.timeScale = GameSettings.StorySkip ? k_ModeSpeed : k_SkipSpeed;
            m_TalkSkipped = true;
            if (NarrationShowing)
                m_SkipRequested = true;
            m_FreeFor = PlayerFree && !NarrationShowing && m_ModeFade <= 0f ? m_FreeFor + Time.deltaTime : 0f;
            if (m_FreeFor > k_SkipFreeSeconds)
                EndSceneSkip();
            else if (Time.unscaledTime - m_SkipSince > k_SkipLongest)
            {
                EndSceneSkip();
                m_ModeWaitFree = true;          // something is waiting on the player: show it, don't black it again
            }
        }

        void EndSceneSkip()
        {
            if (!s_SceneSkip)
                return;
            s_SceneSkip = false;
            if (!GamePause.IsPaused)
                Time.timeScale = 1f;
            if (m_HoldsLoading)
            {
                m_HoldsLoading = false;
                LoadingScreen.End(this);
            }
            if (GameSettings.StorySkip && this != null && isActiveAndEnabled)
            {
                m_CurtainHoldUntil = Time.unscaledTime + k_ModeCurtainHold;
                m_SoundReturning = true;
            }
            else
                AudioListener.volume = GameSettings.Master;
            if (m_TalkRuns == 0)
                m_TalkSkipped = false;
        }

        void OnDestroy()
        {
            EndSceneSkip();
            if (m_SoundReturning)
                AudioListener.volume = GameSettings.Master;
            if (m_SkipFrame != null)
            {
                m_SkipFrame.Release();
                Destroy(m_SkipFrame);
            }
        }

        /// <summary>The black over everything (fade and Skip too) while a scene is skipped; made once.</summary>
        void Curtain()
        {
            if (m_SkipCurtain != null || m_Fade == null)
                return;
            var host = new GameObject("SkipCurtain", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var rect = (RectTransform)host.transform;
            rect.SetParent(m_Fade.transform.parent, false);
            rect.SetAsLastSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = host.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            m_SkipCurtain = host.GetComponent<CanvasGroup>();
            m_SkipCurtain.alpha = 0f;
            m_SkipCurtain.blocksRaycasts = false;
            m_SkipCurtain.interactable = false;
            var picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
            var pictureRect = (RectTransform)picture.transform;
            pictureRect.SetParent(rect, false);
            pictureRect.anchorMin = Vector2.zero;
            pictureRect.anchorMax = Vector2.one;
            pictureRect.offsetMin = pictureRect.offsetMax = Vector2.zero;
            m_SkipPicture = picture.GetComponent<RawImage>();
            m_SkipPicture.raycastTarget = false;
            m_SkipPicture.enabled = false;
        }

        // ---- Story skip mode (I) ----
        // The user, 2026-10-31: 「凡是进入这种情况的，所有剧情一律不显示，只有交互。」 While it is on, every line,
        // page, card and held scene starts the E skip by itself, so only walking and F are left; it is saved
        // (GameSettings.StorySkip), so it lasts across scenes and loads.
        // The user, 2026-11-02: 总会闪黑一下，很烦. A scene can't finish in one frame (they are coroutines that walk
        // people about, and all they set must land as if watched), so it still runs on, as fast as time allows; but
        // what covers it is now the last frame of the game itself, frozen (FreezePicture), not black, and it
        // melts back into the live picture in k_ModeCurtainFade, so a moved camera dissolves and a pick-up barely
        // shows.
        // The user, 2026-11-02: 闪黑的情况应该是普遍的. So in this mode nothing on the HUD goes black at all: FadeTo and
        // SetFadeInstant keep the story's fade only as a number (m_ModeFade, which FadeAlpha answers with) and
        // m_Fade stays clear; a fade towards black starts the skip, so whatever moves behind it is under the
        // frozen picture, and the skip lasts until the fade is opened again. Out of a load the loading screen
        // itself is the cover, held until the first scene has passed; at a chapter's end it comes up over the picture.

        const float k_ModeSpeed = 20f;            // game time per frame tops out at Time.maximumDeltaTime (1/3 s) at 60 fps
        const float k_ModeCurtainHold = 0.08f;    // real seconds it stays after a skip ends: a scene that follows at once stays covered
        const float k_ModeCurtainFade = 0.2f;

        float m_ModeFade;
        bool m_HoldsLoading;
        RawImage m_SkipPicture;
        RenderTexture m_SkipFrame;
        bool m_SoundReturning;

        float m_CurtainHoldUntil;
        bool m_ModeWaitFree;

        /// <summary>Story skip mode is on: no scene is shown, they all pass behind black.</summary>
        public static bool SkipMode => GameSettings.StorySkip;

        void ToggleSkipMode()
        {
            GameSettings.StorySkip = !GameSettings.StorySkip;
            GameSettings.Save();
            if (!GameSettings.StorySkip && m_ModeFade > 0f)
            {
                m_Fade.alpha = m_ModeFade;      // back to the real fade, as the story left it
                m_ModeFade = 0f;
            }
            m_ModeWaitFree = false;
            Notify(Loc.Get(Loc.UI, "ui_skipmode"), Loc.Get(Loc.UI, GameSettings.StorySkip ? "ui_skipmode_on" : "ui_skipmode_off"), 2.5f, "skipmode");
        }

        // ---- Auto-play (R) ----
        // The user, 2026-11-01: 「按 r 可以进入自动播放剧情模式，再按一下暂停。」 While it is on, every line and page that
        // waits for Space moves on by itself after a pause long enough to read it (ReadSeconds); Space still hurries
        // it. It lasts until R is pressed again or the game is closed (not saved).

        static bool s_AutoPlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAutoPlay() => s_AutoPlay = false;

        /// <summary>The story is playing by itself (R).</summary>
        public static bool AutoPlaying => s_AutoPlay;

        public void ToggleAutoPlay()
        {
            s_AutoPlay = !s_AutoPlay;
            Notify(Loc.Get(Loc.UI, "ui_autoplay"), Loc.Get(Loc.UI, s_AutoPlay ? "ui_autoplay_on" : "ui_autoplay_off"), 2.5f, "autoplay");
        }

        /// <summary>
        /// A finished localized string's text, read at once: the package frees the handle soon after it completes, and
        /// reading .Result after a later yield threw and killed the story's coroutine (406d58a, 2026-11-02).
        /// </summary>
        static string TextOf(UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<string> op) =>
            op.IsValid() ? op.Result : null;

        /// <summary>How long auto-play leaves <paramref name="text"/> up: a moment plus its length, Chinese read by the character, English by the letter.</summary>
        static float ReadSeconds(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 3f;
            int wide = 0;
            foreach (char c in text)
                if (c >= 0x2E80)
                    wide++;
            float seconds = 1.2f + wide * 0.16f + (text.Length - wide) * 0.05f;
            return Mathf.Clamp(seconds, 2.2f, 9f);
        }

        void UpdateSkipMode()
        {
            if (!GameSettings.StorySkip || s_SceneSkip || GamePause.IsPaused)
                return;
            // A load in progress is no scene: its waits are real seconds, and the world mustn't race ahead of its tile.
            if (LoadingScreen.Held)
                return;
            bool free = PlayerFree && m_ModeFade <= 0f;
            if (free)
                m_ModeWaitFree = false;
            if (NarrationShowing || (!m_ModeWaitFree && !free))
                BeginSceneSkip();
        }

        /// <summary>
        /// Skip mode, the big map's tile still being made under the loading screen: a page or card waits here. Watched,
        /// they take far longer than that; skipped, an opening could finish before the streamer has placed the cast.
        /// </summary>
        bool StoryWaitsForLoad => GameSettings.StorySkip && LoadingScreen.Held && !m_HoldsLoading;

        /// <summary>Covers the screen with the game's own picture of this moment; only with no camera at all does it stay black.</summary>
        void FreezePicture()
        {
            var view = Camera.main;
            if (view == null || !view.isActiveAndEnabled)
                view = Camera.allCamerasCount > 0 ? Camera.allCameras[0] : null;
            bool show = view != null && Screen.width > 0 && Screen.height > 0;
            m_SkipPicture.enabled = show;
            if (!show)
                return;
            if (m_SkipFrame == null || m_SkipFrame.width != Screen.width || m_SkipFrame.height != Screen.height)
            {
                if (m_SkipFrame != null)
                {
                    m_SkipFrame.Release();
                    Destroy(m_SkipFrame);
                }
                m_SkipFrame = new RenderTexture(Screen.width, Screen.height, 24);
            }
            var target = view.targetTexture;
            view.targetTexture = m_SkipFrame;
            view.Render();
            view.targetTexture = target;
            m_SkipPicture.texture = m_SkipFrame;
        }

        // ---- Objective and tutorial ----

        public void SetObjective(LocalizedString text, Func<string, string> format = null)
        {
            // The hanging indent: a second line starts under the words, not under the mark.
            m_ObjectiveText.Set(text, value => "◆<indent=1.4em>" + LineBreaks.Keep(format != null ? format(value) : value) + "</indent>");
            m_ObjectiveVisible = true;
            ObjectiveStamp++;
            ObjectiveStep++;
        }

        public void RefreshObjective()
        {
            m_ObjectiveText.Reformat();
            ObjectiveStamp++;
        }

        public void ClearObjective()
        {
            m_ObjectiveVisible = false;
            ObjectiveStamp++;
            ObjectiveStep++;
        }

        // What ObjectiveGuide and BagNotice read.
        public bool ObjectiveShowing => m_ObjectiveVisible;
        /// <summary>Goes up whenever a step sets, counts or clears the objective: the story has moved.</summary>
        public int ObjectiveStamp { get; private set; }
        /// <summary>As the stamp, but a count going up within a line is not a new step (RoadGuide).</summary>
        public int ObjectiveStep { get; private set; }
        /// <summary>The guide on the road, for the line that asks her to walk it (N-279).</summary>
        public RoadGuide RoadGuide { get; private set; }
        public LocalizedTMP ObjectiveLabel => m_ObjectiveText;
        public TMPro.TMP_Text TutorialLabel => m_TutorialText.Text;
        public RectTransform ObjectiveRect => (RectTransform)m_ObjectiveGroup.transform;
        public RectTransform FadeRect => (RectTransform)m_Fade.transform;

        /// <summary>The fade has the screen, or most of it: nothing behind it can be seen.</summary>
        public bool ScreenBlack => m_Fade != null && m_Fade.alpha > 0.5f;
        public bool SubtitleShowing => m_SubtitleGroup.alpha > 0.01f;
        public bool PlayerHasControl => m_Interactor != null && m_Interactor.isActiveAndEnabled;
        public bool PlayerHasTarget => PlayerHasControl && m_Interactor.Current != null;
        public Transform PlayerTransform => m_Interactor != null ? m_Interactor.transform : null;

        public void ShowTutorial(LocalizedString text)
        {
            m_HintActive = false;
            m_TutorialText.Set(text, LineBreaks.Keep);
            m_TutorialVisible = true;
        }

        public void HideTutorial()
        {
            m_HintActive = false;
            m_TutorialVisible = false;
        }

        // ---- Folding hint (N-233) ----

        /// <summary>
        /// The middle line, for <paramref name="seconds"/> and then folded away: a small "i" stays at the left edge (HudHint), and the line
        /// is back while the pointer is on it (Alt held), for the same time after H or a touch on it. Text is a table entry as ever.
        /// A new call replaces the line and makes the mark brighten. End it with <see cref="HideHint"/>.
        /// </summary>
        public void ShowHint(LocalizedString text, float seconds = 5f)
        {
            m_TutorialText.Set(text, LineBreaks.Keep);
            m_HintSeconds = Mathf.Max(0.5f, seconds);
            m_HintLeft = m_HintSeconds;
            m_HintActive = true;
            m_TutorialVisible = true;
            HintStamp++;
        }

        /// <summary>The hint and its mark are gone.</summary>
        public void HideHint()
        {
            if (!m_HintActive)
                return;
            m_HintActive = false;
            m_HintHeld = false;
            m_TutorialVisible = false;
            HintStamp++;
        }

        public bool HintActive => m_HintActive;
        /// <summary>A hint is set and its line is folded away just now.</summary>
        public bool HintFolded => m_HintActive && !m_TutorialVisible;
        /// <summary>Counts each ShowHint, so the mark can tell a new hint from the same one.</summary>
        public int HintStamp { get; private set; }
        /// <summary>HudHint: the pointer is on the mark.</summary>
        public void HoldHint(bool held) => m_HintHeld = m_HintActive && held;
        /// <summary>H or a touch: the line again for the same seconds.</summary>
        public void PeekHint()
        {
            if (m_HintActive)
                m_HintLeft = m_HintSeconds;
        }

        // ---- Prompt ----

        /// <summary>Show a prompt that is not tied to an Interactable, e.g. "Throw" while holding the stick.</summary>
        public void SetManualPrompt(LocalizedString text)
        {
            m_ManualPrompt = text;
            if (m_Interactor == null || m_Interactor.Current == null)
                m_PromptText.Set(text, WithKeyIcons);
        }

        readonly System.Collections.Generic.HashSet<Interactable> m_PromptsSeen = new();

        void OnFocusChanged(Interactable target)
        {
            // A soft tick the first time each new prompt appears (AUD-001 UI-02), never on repeats.
            if (target != null && m_PromptsSeen.Add(target))
                Audio.AudioDirector.PlayFlat("UI-02", 0.6f);
            if (target != null && target.Kind == InteractionKind.Hold)
                m_PromptText.Set(target.Prompt, WithHoldKey);
            else if (target != null)
                m_PromptText.Set(target.Prompt, WithKeyIcons);
            else if (m_ManualPrompt != null)
                m_PromptText.Set(m_ManualPrompt, WithKeyIcons);
        }

        static readonly System.Text.RegularExpressions.Regex k_KeyF = new(@"(?<![A-Za-z])F(?![A-Za-z])");

        /// <summary>Draws the interact key as the little keycap (ART-063) instead of a bare letter F.</summary>
        static string WithKeyIcons(string value) => k_KeyF.Replace(LineBreaks.Keep(value), "<sprite name=\"KeyF\">");

        static readonly System.Text.RegularExpressions.Regex k_HoldKeyF = new(@"\s*(?<![A-Za-z])F(?![A-Za-z])\s*");

        /// <summary>The same for a Hold prompt: the keycap gets the ring's width each side, whatever spaces the sentence had.</summary>
        public static string WithHoldKey(string value) => k_HoldKeyF.Replace(LineBreaks.Keep(value),
            HoldRing.KeySpace + "<sprite name=\"KeyF\">" + HoldRing.KeySpace);

        // ---- Subtitles ----

        /// <summary>A line that does not stop play; it fades out on its own.</summary>
        public void Say(LocalizedString speaker, LocalizedString line, float seconds = 0f)
        {
            // Skip mode: no story lines; hints (where to go, a seam still shut) are play, not story.
            if (GameSettings.StorySkip && !IsHint(line))
                return;
            if (m_Subtitle != null)
                StopCoroutine(m_Subtitle);
            m_Subtitle = StartCoroutine(SubtitleRoutine(speaker, line, seconds));
        }

        static bool IsHint(LocalizedString line)
        {
            string key = line.TableEntryReference.Key;
            return key != null && (key.Contains("_hint") || key.Contains("seam_wait"));
        }

        IEnumerator SubtitleRoutine(LocalizedString speaker, LocalizedString line, float seconds)
        {
            var lineOp = line.GetLocalizedStringAsync();
            yield return lineOp;
            if (speaker != null)
                m_SpeakerText.Set(speaker);
            else
                m_SpeakerText.Clear();
            m_LineText.Set(line);
            FitSubtitleBand(TextOf(lineOp), speaker != null);

            if (seconds <= 0f)
                seconds = Mathf.Clamp(1.8f + (TextOf(lineOp)?.Length ?? 0) * 0.07f, 2.5f, 6.5f);

            float shownAt = Time.unscaledTime;
            yield return FadeGroup(m_SubtitleGroup, 1f, 0.25f);
            for (float t = 0f; t < seconds && !ClickedPast(shownAt); t += Time.deltaTime)
                yield return null;
            yield return FadeGroup(m_SubtitleGroup, 0f, 0.5f);
            m_Subtitle = null;
        }

        /// <summary>
        /// A line of a conversation: it stays up until the player presses Space or clicks (play goes on
        /// underneath), then fades. A null speaker shows it as narration over the scene.
        /// </summary>
        /// <summary>
        /// One subtitle line, held until Space or a click. With <paramref name="autoSeconds"/> above zero it is small talk
        /// (N-79): it moves on by itself after as long as it takes to read, however long that is, no key or setting having any
        /// say; a held line coming up cuts it short, and it never covers one.
        /// </summary>
        bool m_Talking;
        bool m_HeldLineUp;
        bool m_SmallTalkCut;
        int m_LineEpoch;
        bool m_TalkSkipped;
        int m_TalkRuns;

        /// <summary>The small-talk line just ended was cut short by another line: its run should stop too.</summary>
        public bool TakeSmallTalkCut()
        {
            bool cut = m_SmallTalkCut;
            m_SmallTalkCut = false;
            return cut;
        }

        /// <summary>E was pressed during this conversation: its remaining lines are skipped too.</summary>
        public bool TalkSkipped => m_TalkSkipped || GameSettings.StorySkip;

        /// <summary>A conversation line is up (held until it is read).</summary>
        public bool Talking => m_Talking;

        static Hud s_LastToTalk;
        string m_SpeakerKey;

        /// <summary>
        /// The table key of whoever's line is up, or null: no line, narration, or a line being skipped (N-92). Worked out from
        /// the line's own state each time, so a skip, a coroutine stopped midway or a scene change can't leave it stale.
        /// </summary>
        public static string SpeakerKey => s_LastToTalk != null && s_LastToTalk.m_Talking && !s_LastToTalk.TalkSkipped ? s_LastToTalk.m_SpeakerKey : null;

        /// <summary>A conversation begins (its lines share one E-skip) / ends.</summary>
        public void BeginTalkRun()
        {
            if (m_TalkRuns++ == 0)
                m_TalkSkipped = false;
        }

        public void EndTalkRun()
        {
            if (--m_TalkRuns <= 0)
            {
                m_TalkRuns = 0;
                m_TalkSkipped = false;
            }
        }

        public IEnumerator Talk(LocalizedString speaker, LocalizedString line, float autoSeconds = 0f)
        {
            if (m_TalkRuns == 0)
                m_TalkSkipped = false;      // a line said on its own: E skips just it
            // Skip mode: a line said while Dorothy is held means a scene, which then passes behind black;
            // one said while she walks is just not shown.
            if (GameSettings.StorySkip && !PlayerFree)
                BeginSceneSkip();
            if (m_TalkSkipped || s_SceneSkip || GameSettings.StorySkip)
                yield break;
            bool small = autoSeconds > 0f;
            if (small && m_HeldLineUp)
            {
                m_SmallTalkCut = true;
                yield break;
            }
            int mine = ++m_LineEpoch;
            m_Talking = true;
            m_SpeakerKey = speaker?.TableEntryReference.Key;
            s_LastToTalk = this;
            m_HeldLineUp = !small;
            try
            {
                yield return TalkLine(speaker, line, small, mine);
            }
            finally
            {
                if (mine == m_LineEpoch)
                {
                    m_Talking = false;
                    m_HeldLineUp = false;
                }
                else if (small)
                    m_SmallTalkCut = true;
            }
        }

        IEnumerator TalkLine(LocalizedString speaker, LocalizedString line, bool small, int mine)
        {
            if (m_Subtitle != null)
            {
                StopCoroutine(m_Subtitle);
                m_Subtitle = null;
            }
            var lineOp = line.GetLocalizedStringAsync();
            yield return lineOp;
            if (mine != m_LineEpoch)
                yield break;
            float readSeconds = ReadSeconds(TextOf(lineOp));
            if (speaker != null)
                m_SpeakerText.Set(speaker);
            else
                m_SpeakerText.Clear();
            m_LineText.Set(line);
            FitSubtitleBand(TextOf(lineOp), speaker != null);
            yield return FadeGroup(m_SubtitleGroup, 1f, 0.2f);
            // A moment before Space or a click counts (N-88: 0.3 s from when it appears, the fade above being most of it), so a quick double press doesn't skip a line unread (E skips at once).
            for (float t = 0f; t < k_ClickableAfter - 0.2f && !m_TalkSkipped; t += Time.deltaTime)
                yield return null;
            if (!m_TalkSkipped)
            {
                var wait = small ? WaitToRead(readSeconds, mine) : WaitForAdvance(readSeconds);
                while (!m_TalkSkipped && wait.MoveNext())
                    yield return wait.Current;
                if (!small && !m_TalkSkipped)
                    Audio.AudioDirector.PlayFlat("UI-01", 0.35f);
            }
            if (mine != m_LineEpoch)
                yield break;
            yield return FadeGroup(m_SubtitleGroup, 0f, 0.15f);
        }

        // ---- Narration ----

        /// <summary>Full-screen storybook page. Each paragraph waits for the player to press Space or click.</summary>
        public IEnumerator ShowNarration(LocalizedString title, params LocalizedString[] paragraphs) =>
            ShowNarration(title, paragraphs, null);

        /// <summary>
        /// Storybook pages with an illustration above the text (`images[i]` for paragraph i; null for none).
        /// A page whose picture changes crossfades it along with the text. A null paragraph is a page of picture only.
        /// </summary>
        public IEnumerator ShowNarration(LocalizedString title, LocalizedString[] paragraphs, Texture[] images)
        {
            if (BetweenChapters(paragraphs))
                yield break;
            while (StoryWaitsForLoad)
                yield return null;
            NarrationShowing = true;
            if (GameSettings.StorySkip)
                BeginSceneSkip();
            m_SkipRequested = s_SceneSkip;
            m_ContinueGroup.alpha = 0f;
            m_NarrationBodyGroup.alpha = 0f;
            bool illustrated = images != null && System.Array.Exists(images, i => i != null);
            SetPageLayout(illustrated);
            // A picture-only first page has no dark band to fade in and out.
            bool opensWordless = paragraphs.Length > 0 && paragraphs[0] == null;
            if (opensWordless && m_Scrim != null)
                m_Scrim.SetActive(false);

            // The words' shadow, once.
            if (!m_BodyShadowed)
            {
                StoryLayout.AddShadow(m_NarrationBody.Text);
                m_BodyShadowed = true;
            }

            if (title != null)
            {
                yield return title.GetLocalizedStringAsync();
                m_NarrationTitle.Set(title);
            }
            else
            {
                m_NarrationTitle.Clear();
            }
            if (m_TitleOrnament != null)
                m_TitleOrnament.SetActive(title != null);
            if (m_BodyDivider != null)
                m_BodyDivider.SetActive(title == null && !opensWordless);

            MarkShown();
            // A page with a picture comes up whole first: a click left over from the lines before took the witch's kiss away unseen (N-127, N-88).
            // A picture alone has no band to bring in, so it starts at once, and 0.3 s after it is whole a click may pass it.
            if (opensWordless)
                m_NarrationGroup.alpha = 1f;
            else
                yield return illustrated ? Skippable(FadeGroup(m_NarrationGroup, 1f, 0.8f)) : Cuttable(FadeGroup(m_NarrationGroup, 1f, 0.8f));

            for (int i = 0; i < paragraphs.Length; i++)
            {
                if (m_SkipRequested)
                    break;
                if (i > 0)
                    MarkShown();
                var image = images != null && i < images.Length ? images[i] : null;
                bool wordless = paragraphs[i] == null;
                string paragraphText = null;
                if (!wordless)
                {
                    var paragraphOp = paragraphs[i].GetLocalizedStringAsync();
                    yield return paragraphOp;
                    paragraphText = TextOf(paragraphOp);
                    m_NarrationBody.Set(paragraphs[i]);
                }
                else
                    m_NarrationBody.Clear();
                float readSeconds = ReadSeconds(paragraphText);
                // A page without a picture in a run with pictures is a plain page, set in the middle on paper.
                bool pictured = image != null;
                var pages = wordless ? new[] { string.Empty } : StoryLayout.LayOutPage(m_NarrationBody.Text, (RectTransform)m_NarrationBodyGroup.transform,
                    m_BodyDivider != null ? (RectTransform)m_BodyDivider.transform : null, m_Scrim != null ? (RectTransform)m_Scrim.transform : null, pictured, paragraphText);
                if (m_Scrim != null)
                    m_Scrim.SetActive(pictured && !wordless);
                if (m_BodyDivider != null)
                    m_BodyDivider.SetActive(title == null && !wordless);
                if (m_Paper != null && !pictured)
                    m_Paper.SetActive(true);
                if (illustrated && m_IllustrationImage.texture != image)
                {
                    m_IllustrationImage.texture = image;
                    m_IllustrationGroup.alpha = 0f;
                    if (m_Drift != null)
                        StopCoroutine(m_Drift);
                    m_Drift = StartCoroutine(Drift(m_IllustrationGroup.transform));
                }
                if (illustrated && image != null)
                {
                    yield return Skippable(FadeGroup(m_IllustrationGroup, 1f, wordless ? 0.4f : 0.9f));
                    MarkShown();
                }
                if (m_Paper != null && pictured)
                    m_Paper.SetActive(false);
                yield return Cuttable(FadeGroup(m_NarrationBodyGroup, 1f, 0.8f));
                yield return Cuttable(Wait(0.6f));
                yield return Cuttable(FadeGroup(m_ContinueGroup, 0.6f, 0.4f));
                // A long text turns its pages; the last waits below like any other.
                for (int page = 1; page < pages.Length && !m_SkipRequested; page++)
                {
                    yield return Cuttable(WaitForAdvance(readSeconds / pages.Length));
                    if (m_SkipRequested)
                        break;
                    Audio.AudioDirector.PlayFlat("UI-01", 0.7f);
                    yield return Skippable(FadeGroup(m_NarrationBodyGroup, 0f, 0.25f));
                    m_NarrationBody.Text.text = pages[page];
                    MarkShown();
                    yield return Cuttable(FadeGroup(m_NarrationBodyGroup, 1f, 0.35f));
                }
                yield return Cuttable(WaitForAdvance(readSeconds / pages.Length));
                if (!m_SkipRequested)
                    Audio.AudioDirector.PlayFlat("UI-01", 0.7f);
                m_ContinueGroup.alpha = 0f;
                if (LiftLastPageOnto != null && i == paragraphs.Length - 1)
                {
                    BeginLift();
                    for (float t = 0f; t < k_LiftSeconds; t += StoryDelta)
                    {
                        PoseLift(t);
                        yield return null;
                    }
                    PoseLift(k_LiftSeconds);
                    break;
                }
                // The picture stays up when the next page shows the same one.
                var next = images != null && i + 1 < images.Length ? images[i + 1] : null;
                if (illustrated && next != image)
                    StartCoroutine(FadeGroup(m_IllustrationGroup, 0f, 0.4f));
                yield return Skippable(FadeGroup(m_NarrationBodyGroup, 0f, 0.4f));
            }

            if (paragraphs.Length == 0)
            {
                yield return Skippable(FadeGroup(m_ContinueGroup, 0.6f, 0.4f));
                yield return Skippable(WaitForAdvance());
                m_ContinueGroup.alpha = 0f;
            }

            // A skipped page leaves quickly.
            m_ContinueGroup.alpha = 0f;
            if (LiftLastPageOnto != null)
            {
                // Skipped before the last page was reached: straight to what lies under, still no dark.
                if (!m_Lifting)
                    BeginLift();
                EndLift();
            }
            else
                yield return FadeGroup(m_NarrationGroup, 0f, m_SkipRequested || m_PageCut ? 0.35f : 0.8f);
            m_NarrationBodyGroup.alpha = 0f;
            if (m_IllustrationGroup != null)
            {
                m_IllustrationGroup.alpha = 0f;
                m_IllustrationImage.texture = null;
            }
            NarrationShowing = false;
        }

        /// <summary>
        /// For the next ShowNarration only (N-261, the end of the game: 「点一下，然后就直接开始往上移，不要再切一下黑屏」): when its last page is clicked past, this is told how far the
        /// slow push-in has gone and puts the same picture under the page, framed the same; the page's own picture and dark ground go at once, and only the words and their
        /// band fade, over a picture already moving. Every other page in the game leaves as it always did.
        /// </summary>
        public System.Action<float> LiftLastPageOnto { get; set; }

        public const float k_LiftSeconds = 0.4f;
        bool m_Lifting;
        float m_LiftWords = 1f, m_LiftBand = 1f;

        public void BeginLift()
        {
            m_Lifting = true;
            LiftLastPageOnto?.Invoke(m_IllustrationGroup != null ? m_IllustrationGroup.transform.localScale.x : 1f);
            EndSceneSkip();     // E or the skip mode stop here: what comes next is not a scene to pass, and its curtain melts into it
            if (m_Drift != null)
                StopCoroutine(m_Drift);
            if (m_IllustrationGroup != null)
                m_IllustrationGroup.alpha = 0f;
            if (m_Paper != null)
                m_Paper.SetActive(false);
            if (m_NarrationGroup.TryGetComponent<Graphic>(out var ground))
                ground.enabled = false;
            m_LiftWords = m_NarrationBodyGroup.alpha;
            if (m_Scrim != null && m_Scrim.TryGetComponent<Graphic>(out var band))
                m_LiftBand = band.color.a;
        }

        /// <summary>The words and the dark band under them, <paramref name="t"/> seconds into going.</summary>
        public void PoseLift(float t)
        {
            float left = 1f - Mathf.SmoothStep(0f, 1f, t / k_LiftSeconds);
            m_NarrationBodyGroup.alpha = m_LiftWords * left;
            if (m_Scrim != null && m_Scrim.TryGetComponent<Graphic>(out var band))
            {
                var c = band.color;
                c.a = m_LiftBand * left;
                band.color = c;
            }
        }

        /// <summary>The page gone, its parts put back as they were for whatever page comes after.</summary>
        public void EndLift()
        {
            m_NarrationGroup.alpha = 0f;
            if (m_NarrationGroup.TryGetComponent<Graphic>(out var ground))
                ground.enabled = true;
            if (m_Scrim != null && m_Scrim.TryGetComponent<Graphic>(out var band))
            {
                var c = band.color;
                c.a = m_LiftBand;
                band.color = c;
            }
            m_Lifting = false;
            LiftLastPageOnto = null;
        }

        /// <summary>A slow push-in on the painting while its page is up, so it never sits dead still.</summary>
        static IEnumerator Drift(Transform picture)
        {
            for (float t = 0f; t < 16f; t += StoryDelta)
            {
                picture.localScale = Vector3.one * Mathf.Lerp(1f, 1.06f, Mathf.SmoothStep(0f, 1f, t / 16f));
                yield return null;
            }
        }

        /// <summary>Illustrated pages: the painting fills the screen with the title at the top and the
        /// divider and text over a dark scrim at the bottom. Text-only pages sit centred on old paper.</summary>
        void SetPageLayout(bool illustrated)
        {
            if (m_IllustrationGroup == null)
                return;
            var title = (RectTransform)m_NarrationTitle.transform;
            if (m_Paper != null)
                m_Paper.SetActive(!illustrated);
            if (m_Scrim != null)
                m_Scrim.SetActive(illustrated);
            if (illustrated)
            {
                title.anchorMin = new Vector2(0.1f, 0.85f);
                title.anchorMax = new Vector2(0.9f, 0.96f);
            }
            else
            {
                title.anchorMin = new Vector2(0.1f, 0.62f);
                title.anchorMax = new Vector2(0.9f, 0.8f);
            }
            m_IllustrationGroup.alpha = 0f;
            m_IllustrationImage.texture = null;
        }

        /// <summary>
        /// The chapter's title card: a full-screen painting with the chapter name, held until the player
        /// presses Space or clicks (or a few seconds pass). Skip works here too.
        /// </summary>
        public IEnumerator ShowTitleCard(LocalizedString title, float holdSeconds = 4f) => ShowTitleCard(title, -1, holdSeconds);

        /// <summary>
        /// The title card for <paramref name="chapter"/>, written in Codex's lettering: the chapter number above
        /// its name, or the chapter's own title painting (ch_title_N) when there is one.
        /// </summary>
        public IEnumerator ShowTitleCard(LocalizedString title, int chapter, float holdSeconds = 4f)
        {
            if (m_CardGroup == null)
                yield break;
            // N-91: into a chapter there is no card now, only its title over the live picture. The prologue keeps its own.
            if (k_TitlesOnlyBetweenChapters && chapter > 0)
            {
                StartCoroutine(ShowTitleBanner(title, chapter));
                yield break;
            }
            while (StoryWaitsForLoad)
                yield return null;
            NarrationShowing = true;
            if (GameSettings.StorySkip)
                BeginSceneSkip();
            m_SkipRequested = s_SceneSkip;
            yield return title.GetLocalizedStringAsync();
            m_CardTitle.Set(title);
            ApplyCardStyle(chapter);
            if (chapter >= 0 && m_CardNumber != null && m_CardName != null)
            {
                m_CardNumber.Show("ch_number_" + chapter);
                string nameKey = m_CardName.Has("ch_title_" + chapter) ? "ch_title_" + chapter : "ch_name_" + chapter;
                m_CardName.Show(nameKey);
            }
            if (chapter >= 0 && m_CardPainting != null && m_CardPaintings != null && chapter < m_CardPaintings.Length && m_CardPaintings[chapter] != null)
                m_CardPainting.texture = m_CardPaintings[chapter];
            MarkShown();
            yield return Cuttable(FadeGroup(m_CardGroup, 1f, 1.2f));
            yield return Cuttable(WaitForAdvanceOr(holdSeconds + k_TitleExtraSeconds));
            yield return FadeGroup(m_CardGroup, 0f, m_SkipRequested || m_PageCut ? 0.35f : 1f);
            NarrationShowing = false;
        }

        /// <summary>Every title stays this much longer than its caller asks (N-174, the user: 「所有标题展示的时间都在延长一秒」); the card and the banner both add it.</summary>
        const float k_TitleExtraSeconds = 1f;

        /// <summary>
        /// The card is the painting, the chapter's lettering and Skip only (the user, 2026-10-31): no "Chapter N of 8"
        /// at the top, no ornament under the name, no line of white text under it. Scenes built before then still
        /// carry those pieces; they are switched off here (the banner copies the card's title, so it loses them too).
        /// </summary>
        void StripTitleCard()
        {
            foreach (var piece in m_CardGroup.GetComponentsInChildren<Transform>(true))
                if (piece.name is "Progress" or "Blurb" || (piece.name == "Ornament" && m_CardTitle != null && piece.parent == m_CardTitle.transform))
                    piece.gameObject.SetActive(false);
        }

        bool m_BodyShadowed;
        RectTransform m_CardScrim;

        void ApplyCardStyle(int chapter)
        {
            var style = StoryLayout.CardStyleFor(chapter);
            if (m_CardPainting != null)
                m_CardPainting.color = new Color(style.PaintingLight, style.PaintingLight, style.PaintingLight, m_CardPainting.color.a);
            if (m_CardScrim != null)
                StoryLayout.LayOutCard((RectTransform)m_CardTitle.transform, (RectTransform)m_CardNumber.transform, (RectTransform)m_CardName.transform,
                    m_CardNumber, m_CardName, m_CardScrim, style);
        }

        /// <summary>The card's lettering big, over its own gradient (StoryLayout); each card's own style is set as it shows.</summary>
        void LayOutCardForAllLanguages()
        {
            if (m_CardGroup == null || m_CardNumber == null || m_CardName == null || m_CardPainting == null)
                return;
            var scrim = new GameObject("CardScrim", typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)scrim.transform;
            rect.SetParent(m_CardGroup.transform, false);
            rect.SetSiblingIndex(m_CardPainting.transform.GetSiblingIndex() + 1);
            scrim.GetComponent<RawImage>().raycastTarget = false;
            m_CardScrim = rect;
            ApplyCardStyle(-1);
        }

        CanvasGroup m_Banner;
        LocalizedTMP m_BannerTitle;
        ChoiceLettering[] m_BannerLettering;

        /// <summary>
        /// On the big map, walking into a chapter across a seam (docs/BIGMAP_DESIGN.md 3.2): the title card's
        /// number and name, without its painting or black, at the top of the live picture. It fades in, holds
        /// `holdSeconds` and fades out; nothing waits on it, nothing is blocked, the camera stays hers.
        /// </summary>
        public IEnumerator ShowTitleBanner(LocalizedString title, int chapter, float holdSeconds = 2.8f)
        {
            if (m_CardTitle == null || m_CardGroup == null || GameSettings.StorySkip)
                yield break;
            if (m_Banner == null)
            {
                // A copy of the card's lettering, made once, on the HUD's canvas over everything but the fade.
                var host = new GameObject("TitleBanner", typeof(RectTransform), typeof(CanvasGroup));
                var rect = (RectTransform)host.transform;
                rect.SetParent(m_CardGroup.transform.parent, false);
                rect.SetSiblingIndex(m_CardGroup.transform.GetSiblingIndex());
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                ApplyCardStyle(-1);     // the copy's lettering is centred, whichever card showed last
                var copy = Instantiate(m_CardTitle.gameObject, rect, false);
                var copyRect = (RectTransform)copy.transform;
                copyRect.anchorMin = new Vector2(0.1f, 0.56f);      // a little above the middle (N-125)
                copyRect.anchorMax = new Vector2(0.9f, 0.72f);
                copyRect.offsetMin = copyRect.offsetMax = Vector2.zero;
                copyRect.localScale = Vector3.one * 0.72f;
                m_Banner = host.GetComponent<CanvasGroup>();
                m_Banner.blocksRaycasts = false;
                m_Banner.interactable = false;
                m_BannerTitle = copy.GetComponent<LocalizedTMP>();
                m_BannerLettering = copy.GetComponentsInChildren<ChoiceLettering>(true);
                var bannerStyle = StoryLayout.CardStyleFor(-1);
                foreach (var lettering in m_BannerLettering)
                    lettering.SetGlow(bannerStyle.Glow, 12f);
            }
            m_Banner.alpha = 0f;
            yield return title.GetLocalizedStringAsync();
            m_BannerTitle.Set(title);
            if (chapter >= 0 && m_BannerLettering.Length >= 2)
            {
                m_BannerLettering[0].Show("ch_number_" + chapter);
                var chapterName = m_BannerLettering[1];
                chapterName.Show(chapterName.Has("ch_title_" + chapter) ? "ch_title_" + chapter : "ch_name_" + chapter);
            }
            // It flashes up (N-91), and a click clears it like any other line.
            float shownAt = Time.unscaledTime;
            yield return FadeGroup(m_Banner, 1f, 0.45f);
            for (float t = 0f; t < holdSeconds + k_TitleExtraSeconds && !s_SceneSkip && !ClickedPast(shownAt); t += StoryDelta)
                yield return null;
            yield return FadeGroup(m_Banner, 0f, 1.1f);
        }

        /// <summary>
        /// Until Space or a click, or `seconds` of unpaused time. While the game is paused the clock stops and
        /// Space belongs to the pause menu (Chapter 5 found lines moving on behind it).
        /// </summary>
        static IEnumerator WaitForAdvanceOr(float seconds)
        {
            yield return null;
            for (float t = 0f; t < seconds && !s_SceneSkip; )
            {
                if (!GamePause.IsPaused)
                {
                    if (GameInput.Advance.WasPressedThisFrame())
                        yield break;
                    t += Time.unscaledDeltaTime;
                }
                yield return null;
            }
        }

        /// <summary>A small-talk line's time. Only the Esc menu stops its clock, as it stops the whole game.</summary>
        IEnumerator WaitToRead(float seconds, int mine)
        {
            yield return null;
            for (float t = 0f; t < seconds && !s_SceneSkip && mine == m_LineEpoch; )
            {
                if (!GamePause.IsPaused)
                {
                    if (GameInput.Advance.WasPressedThisFrame())
                        yield break;
                    t += Time.unscaledDeltaTime;
                }
                yield return null;
            }
        }

        // ---- One click, 0.3 s on (N-88, the user: 「等0.3秒，玩家就可以通过点击一次屏幕来跳过剧情。所有类型的剧情都算」) ----
        // Whatever is coming up, or still fading in, goes straight to its end; E still passes the whole scene.

        const float k_ClickableAfter = 0.3f;
        float m_ShownAt;
        bool m_PageCut;

        static bool ClickedPast(float shownAt) => !GamePause.IsPaused && Time.unscaledTime - shownAt >= k_ClickableAfter && GameInput.Advance.WasPressedThisFrame();

        void MarkShown()
        {
            m_ShownAt = Time.unscaledTime;
            m_PageCut = false;
        }

        /// <summary>Runs `routine` until it ends, the player skips the narration, or a click since MarkShown cuts this page short.</summary>
        IEnumerator Cuttable(IEnumerator routine)
        {
            while (!m_SkipRequested && !m_PageCut)
            {
                if (ClickedPast(m_ShownAt))
                {
                    m_PageCut = true;
                    yield break;
                }
                if (!routine.MoveNext())
                    yield break;
                yield return routine.Current;
            }
        }

        // ---- Chapters run on (N-91, the user: 「不再切入剧情了，直接在大地图正上方突然闪现一个标题」) ----
        // Off, every page and card between chapters comes back; the commander's default, for the user to judge: the pages at the
        // start and end of each chapter go, the prologue's opening and the game's last pages stay.

        static readonly bool k_TitlesOnlyBetweenChapters = true;

        static bool BetweenChapters(LocalizedString[] paragraphs)
        {
            if (!k_TitlesOnlyBetweenChapters || paragraphs == null || paragraphs.Length == 0 || paragraphs[0] == null)
                return false;
            string key = paragraphs[0].TableEntryReference.Key;
            return key != null && System.Text.RegularExpressions.Regex.IsMatch(key, @"^ch(?:[1-6]_intro|[0-5]_end)_\d+$");
        }

        /// <summary>Runs `routine` until it ends or the player skips the narration.</summary>
        IEnumerator Skippable(IEnumerator routine)
        {
            while (!m_SkipRequested && routine.MoveNext())
                yield return routine.Current;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !s_SceneSkip; t += StoryDelta)
                yield return null;
        }

        public void SetContinueText(LocalizedString text) => m_ContinueText.Set(text);

        /// <summary>Until Space or a click; with auto-play on (R), also once <paramref name="autoSeconds"/> of unpaused time have passed.</summary>
        public static IEnumerator WaitForAdvance(float autoSeconds = 3f)
        {
            // Skip the frame that may still carry the press which opened this page; while paused, Space is the menu's.
            yield return null;
            float shown = 0f;
            while (!s_SceneSkip && (GamePause.IsPaused || !GameInput.Advance.WasPressedThisFrame()))
            {
                if (!GamePause.IsPaused)
                    shown += Time.unscaledDeltaTime;
                if (s_AutoPlay && shown >= autoSeconds)
                    yield break;
                yield return null;
            }
        }

        // ---- Fade ----

        public void SetFadeInstant(float alpha)
        {
            if (!GameSettings.StorySkip)
            {
                m_Fade.alpha = alpha;
                return;
            }
            // Skip mode: never black (see Story skip mode above). During a load the loading screen covers it, and
            // UpdateSkipMode starts the skip when the load lets go.
            m_Fade.alpha = 0f;
            m_ModeFade = alpha;
            if (alpha > 0f && !LoadingScreen.Showing)
                BeginSceneSkip();
        }

        /// <summary>How black the screen is now (0 clear, 1 black).</summary>
        public float FadeAlpha => GameSettings.StorySkip ? m_ModeFade : m_Fade != null ? m_Fade.alpha : 0f;

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            if (!GameSettings.StorySkip)
                return FadeGroup(m_Fade, alpha, seconds);
            SetFadeInstant(alpha);
            return NoWait();
        }

        static IEnumerator NoWait()
        {
            yield break;
        }

        // Skip mode switched on with a real fade under way or held: it ends up as the number too, before this frame draws.
        CanvasGroup m_Whole;

        void LateUpdate()
        {
            if (GameSettings.StorySkip && m_Fade != null && m_Fade.alpha > 0f)
            {
                m_ModeFade = m_Fade.alpha;
                m_Fade.alpha = 0f;
            }
            // The map or achievements page is up over the game (N-181): the objective, the key hints and the rest stay out of its way.
            bool covered = ChapterFlow.MapOverlayOpen;
            if (covered == m_Covered)
                return;
            m_Covered = covered;
            if (m_Whole == null)
            {
                var canvas = GetComponentInParent<Canvas>(true);
                var holder = canvas != null ? canvas.rootCanvas.gameObject : gameObject;
                if (!holder.TryGetComponent(out m_Whole))
                    m_Whole = holder.AddComponent<CanvasGroup>();
            }
            m_Whole.alpha = covered ? 0f : 1f;
        }

        bool m_Covered;

        static IEnumerator FadeGroup(CanvasGroup group, float target, float seconds)
        {
            // While a scene is skipped every fade is instant (the curtain hides it all).
            float start = group.alpha;
            for (float t = 0f; t < seconds && !s_SceneSkip; t += StoryDelta)
            {
                group.alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
