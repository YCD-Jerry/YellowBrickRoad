using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Core;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// A choice of two (N-196: give the Witch the silver shoes, or not), low on the screen over the live picture: the question, then two words side by side.
    /// A click, or left and right and F. Words only, no plates; the one chosen is brighter and a little larger, and swells under the pointer (as the menus).
    /// MOTION: in over 0.3 s (alpha and a 12 px rise, ease-out cubic), out over 0.2 s once chosen.
    /// </summary>
    public class Ch7Choice : MonoBehaviour
    {
        void OnEnable() => UiBusy.Enter(this);
        void OnDisable() => UiBusy.Leave(this);

        const float k_In = 0.3f, k_Out = 0.2f;
        static readonly Color k_Ink = new(1f, 0.96f, 0.86f), k_Dim = new(1f, 0.96f, 0.86f, 0.55f);

        Canvas m_Canvas;
        CanvasGroup m_Group;
        RectTransform m_Holder;
        TMP_FontAsset m_Font;
        LocalizedTMP m_Question;
        LocalizedTMP[] m_Options;
        int m_Picked, m_Chosen;

        public static Ch7Choice Create(TMP_FontAsset font, int sortingOrder)
        {
            var go = new GameObject("Choice");
            var choice = go.AddComponent<Ch7Choice>();
            choice.m_Font = font;
            choice.m_Canvas = go.AddComponent<Canvas>();
            choice.m_Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            choice.m_Canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            choice.m_Group = go.AddComponent<CanvasGroup>();
            choice.Build();
            go.SetActive(false);
            return choice;
        }

        void Build()
        {
            var shade = Rect("Shade", transform, new Vector2(0f, -380f), new Vector2(1920f, 320f));
            var image = shade.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.35f);
            image.raycastTarget = false;
            m_Holder = Rect("Holder", transform, new Vector2(0f, -360f), new Vector2(1400f, 240f));
            m_Question = Words("Question", m_Holder, new Vector2(0f, 50f), new Vector2(1400f, 70f), 40f);
            m_Options = new LocalizedTMP[2];
            for (int i = 0; i < 2; i++)
            {
                int which = i;
                var option = Words(i == 0 ? "First" : "Second", m_Holder, new Vector2(i == 0 ? -220f : 220f, -40f), new Vector2(400f, 70f), 44f);
                option.Text.raycastTarget = true;
                option.Text.fontStyle = FontStyles.Bold;
                var button = option.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => m_Chosen = which);
                option.gameObject.AddComponent<SwellsUnderPointer>();
                m_Options[i] = option;
            }
        }

        RectTransform Rect(string name, Transform parent, Vector2 at, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        LocalizedTMP Words(string name, Transform parent, Vector2 at, Vector2 size, float fontSize)
        {
            var rect = Rect(name, parent, at, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = m_Font;
            text.fontSize = fontSize;
            text.color = k_Ink;
            text.alignment = TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            return rect.gameObject.AddComponent<LocalizedTMP>();
        }

        /// <summary>Asks, and waits for the answer: 0 for the first, 1 for the second. The mouse is free while it waits.</summary>
        public IEnumerator Ask(LocalizedString question, LocalizedString first, LocalizedString second, CursorController cursor, System.Action<int> answered)
        {
            gameObject.SetActive(true);
            m_Question.Set(question);
            m_Options[0].Set(first);
            m_Options[1].Set(second);
            m_Picked = 0;
            m_Chosen = -1;
            bool wasBlocked = cursor != null && cursor.Blocked;
            if (cursor != null)
                cursor.Blocked = true;
            for (float t = 0f; m_Chosen < 0; t += Time.unscaledDeltaTime)
            {
                if (cursor != null && !cursor.Blocked && !GamePause.IsPaused)
                    cursor.Blocked = true;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / k_In), 3f);
                m_Group.alpha = k;
                m_Holder.anchoredPosition = new Vector2(0f, -372f + 12f * k);
                var keys = Keyboard.current;
                if (!GamePause.IsPaused && keys != null)
                {
                    if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame)
                        m_Picked = 0;
                    if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)
                        m_Picked = 1;
                }
                if (!GamePause.IsPaused && t > k_In && GameInput.Interact.WasPressedThisFrame())
                    m_Chosen = m_Picked;
                for (int i = 0; i < 2; i++)
                {
                    m_Options[i].Text.color = i == m_Picked ? k_Ink : k_Dim;
                    m_Options[i].Text.fontSize = i == m_Picked ? 48f : 44f;
                }
                yield return null;
            }
            for (float t = 0f; t < k_Out; t += Time.unscaledDeltaTime)
            {
                m_Group.alpha = 1f - t / k_Out;
                yield return null;
            }
            if (cursor != null)
                cursor.Blocked = wasBlocked;
            gameObject.SetActive(false);
            answered?.Invoke(m_Chosen);
        }
    }
}
