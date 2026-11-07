using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Core;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// N-208: the small "press O to skip" in the bottom-right corner, 48 in from the edges (N-189). Only where Chapter 7 can hold a player up (the maze, the
    /// jobs, a place she can't find) and only after a while there or after failing once: <see cref="Arm"/> starts the wait, <see cref="ShowNow"/> skips it,
    /// <see cref="Disarm"/> takes it away. Made at run time on its own canvas over the HUD and the job panel.
    /// </summary>
    public class Ch7SkipHint : MonoBehaviour
    {
        const float k_Fade = 0.6f;

        CanvasGroup m_Group;
        RectTransform m_Words;
        TextMeshProUGUI m_Text;
        float m_ShowAt = float.PositiveInfinity;

        public static Ch7SkipHint Create(TMP_FontAsset font, int sortingOrder, LocalizedString words)
        {
            var go = new GameObject("Ch7SkipHint");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var hint = go.AddComponent<Ch7SkipHint>();
            hint.m_Group = go.AddComponent<CanvasGroup>();
            hint.m_Group.alpha = 0f;
            hint.m_Group.blocksRaycasts = hint.m_Group.interactable = false;

            var rect = new GameObject("Words", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(go.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(600f, 40f);
            rect.anchoredPosition = new Vector2(-48f, 48f);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 26f;
            text.color = new Color(1f, 0.96f, 0.88f, 0.85f);
            text.alignment = TextAlignmentOptions.BottomRight;
            text.raycastTarget = false;
            StoryLayout.AddShadow(text);
            rect.gameObject.AddComponent<LocalizedTMP>().Set(words);
            hint.m_Words = rect;
            hint.m_Text = text;
            return hint;
        }

        /// <summary>Shown after this many more seconds, unless disarmed first.</summary>
        public void Arm(float seconds) => m_ShowAt = Mathf.Min(m_ShowAt, Time.unscaledTime + seconds);

        public void ShowNow() => m_ShowAt = Time.unscaledTime;

        public void Disarm() => m_ShowAt = float.PositiveInfinity;

        /// <summary>
        /// N-229: in the bottom-left corner instead (48 in, on the same baseline), while a job screen is open: its "Leave" has the bottom-right corner.
        /// </summary>
        public void Corner(bool left)
        {
            var corner = new Vector2(left ? 0f : 1f, 0f);
            m_Words.anchorMin = m_Words.anchorMax = m_Words.pivot = corner;
            m_Words.anchoredPosition = new Vector2(left ? 48f : -48f, 48f);
            m_Text.alignment = left ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.BottomRight;
        }

        void Update()
        {
            float want = Time.unscaledTime >= m_ShowAt ? 1f : 0f;
            m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, want, Time.unscaledDeltaTime / k_Fade);
        }
    }
}
