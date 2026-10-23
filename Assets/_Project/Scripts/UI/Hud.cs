using System;
using System.Collections;
using UnityEngine;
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

        [Header("Fade")]
        [SerializeField] CanvasGroup m_Fade;

        const float k_FadeSpeed = 4f;

        LocalizedString m_ManualPrompt;
        Coroutine m_Subtitle;
        bool m_ObjectiveVisible;
        bool m_TutorialVisible;

        public bool NarrationShowing { get; private set; }

        void Awake()
        {
            GameInput.EnsureEnabled();
            m_ObjectiveGroup.alpha = 0f;
            m_TutorialGroup.alpha = 0f;
            m_PromptGroup.alpha = 0f;
            m_SubtitleGroup.alpha = 0f;
            m_NarrationGroup.alpha = 0f;
            m_ContinueText.Set(Loc.Get(Loc.UI, "ui_continue"));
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
            m_TutorialGroup.alpha = Mathf.MoveTowards(m_TutorialGroup.alpha, m_TutorialVisible ? 1f : 0f, step);

            var current = m_Interactor != null && m_Interactor.isActiveAndEnabled ? m_Interactor.Current : null;
            bool showPrompt = !NarrationShowing && (current != null || m_ManualPrompt != null);
            m_PromptGroup.alpha = Mathf.MoveTowards(m_PromptGroup.alpha, showPrompt ? 1f : 0f, step * 2f);

            bool holding = current != null && current.Kind == InteractionKind.Hold;
            m_HoldFill.enabled = holding;
            m_HoldFill.fillAmount = holding ? m_Interactor.HoldProgress : 0f;
        }

        // ---- Objective and tutorial ----

        public void SetObjective(LocalizedString text, Func<string, string> format = null)
        {
            m_ObjectiveText.Set(text, value => "◆  " + (format != null ? format(value) : value));
            m_ObjectiveVisible = true;
        }

        public void RefreshObjective() => m_ObjectiveText.Reformat();

        public void ClearObjective() => m_ObjectiveVisible = false;

        public void ShowTutorial(LocalizedString text)
        {
            m_TutorialText.Set(text);
            m_TutorialVisible = true;
        }

        public void HideTutorial() => m_TutorialVisible = false;

        // ---- Prompt ----

        /// <summary>Show a prompt that is not tied to an Interactable, e.g. "Throw" while holding the stick.</summary>
        public void SetManualPrompt(LocalizedString text)
        {
            m_ManualPrompt = text;
            if (m_Interactor == null || m_Interactor.Current == null)
                m_PromptText.Set(text);
        }

        void OnFocusChanged(Interactable target)
        {
            if (target != null)
                m_PromptText.Set(target.Prompt);
            else if (m_ManualPrompt != null)
                m_PromptText.Set(m_ManualPrompt);
        }

        // ---- Subtitles ----

        /// <summary>A line that does not stop play; it fades out on its own.</summary>
        public void Say(LocalizedString speaker, LocalizedString line, float seconds = 0f)
        {
            if (m_Subtitle != null)
                StopCoroutine(m_Subtitle);
            m_Subtitle = StartCoroutine(SubtitleRoutine(speaker, line, seconds));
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

            if (seconds <= 0f)
                seconds = Mathf.Clamp(1.8f + (lineOp.Result?.Length ?? 0) * 0.07f, 2.5f, 6.5f);

            yield return FadeGroup(m_SubtitleGroup, 1f, 0.25f);
            yield return new WaitForSeconds(seconds);
            yield return FadeGroup(m_SubtitleGroup, 0f, 0.5f);
            m_Subtitle = null;
        }

        // ---- Narration ----

        /// <summary>Full-screen storybook page. Each paragraph waits for the player to press Space or click.</summary>
        public IEnumerator ShowNarration(LocalizedString title, params LocalizedString[] paragraphs)
        {
            NarrationShowing = true;
            m_ContinueGroup.alpha = 0f;
            m_NarrationBodyGroup.alpha = 0f;

            if (title != null)
            {
                yield return title.GetLocalizedStringAsync();
                m_NarrationTitle.Set(title);
            }
            else
            {
                m_NarrationTitle.Clear();
            }

            yield return FadeGroup(m_NarrationGroup, 1f, 0.8f);

            foreach (var paragraph in paragraphs)
            {
                yield return paragraph.GetLocalizedStringAsync();
                m_NarrationBody.Set(paragraph);
                yield return FadeGroup(m_NarrationBodyGroup, 1f, 0.8f);
                yield return new WaitForSeconds(0.6f);
                yield return FadeGroup(m_ContinueGroup, 0.6f, 0.4f);
                yield return WaitForAdvance();
                m_ContinueGroup.alpha = 0f;
                yield return FadeGroup(m_NarrationBodyGroup, 0f, 0.4f);
            }

            if (paragraphs.Length == 0)
            {
                yield return FadeGroup(m_ContinueGroup, 0.6f, 0.4f);
                yield return WaitForAdvance();
                m_ContinueGroup.alpha = 0f;
            }

            yield return FadeGroup(m_NarrationGroup, 0f, 0.8f);
            NarrationShowing = false;
        }

        public void SetContinueText(LocalizedString text) => m_ContinueText.Set(text);

        public static IEnumerator WaitForAdvance()
        {
            // Skip the frame that may still carry the press which opened this page.
            yield return null;
            while (!GameInput.Advance.WasPressedThisFrame())
                yield return null;
        }

        // ---- Fade ----

        public void SetFadeInstant(float alpha) => m_Fade.alpha = alpha;

        public IEnumerator FadeTo(float alpha, float seconds) => FadeGroup(m_Fade, alpha, seconds);

        static IEnumerator FadeGroup(CanvasGroup group, float target, float seconds)
        {
            float start = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
