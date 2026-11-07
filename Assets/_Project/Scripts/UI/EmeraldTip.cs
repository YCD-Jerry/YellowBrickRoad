using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The hint over a stone in the achievements page's row of emeralds hidden in the world (N-218): found, "Chapter Three · the chopping
    /// stump by the cottage"; not yet, "Not yet found in Chapter Three" with no word of where. Both are table entries (emerald_found_N,
    /// emerald_unfound_N, N the stone's place in the count), so both languages are there. It stands over the stone, centred on it, 14 px
    /// clear, and never nearer than 48 px to the screen's edge, as every mark on a corner does (N-189).
    /// </summary>
    public class EmeraldTipPanel : MonoBehaviour
    {
        const float k_Gap = 14f, k_EdgeMargin = 48f, k_PadX = 32f, k_PadY = 18f;

        RectTransform m_Rect;
        TextMeshProUGUI m_Text;
        LocalizedTMP m_Localized;
        RectTransform m_Stone;
        RectTransform m_Screen;

        /// <summary>Makes the panel on <paramref name="screen"/> (the page's full-screen rect), in <paramref name="font"/>.</summary>
        public static EmeraldTipPanel Create(RectTransform screen, TMP_FontAsset font)
        {
            var go = new GameObject("EmeraldTip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(screen, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            var back = go.GetComponent<Image>();
            back.color = new Color(0.07f, 0.06f, 0.05f, 0.94f);
            back.raycastTarget = false;
            go.AddComponent<Outline>().effectColor = new Color(0.88f, 0.72f, 0.45f, 0.55f);
            go.GetComponent<CanvasGroup>().blocksRaycasts = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LocalizedTMP));
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(k_PadX, k_PadY);
            textRect.offsetMax = new Vector2(-k_PadX, -k_PadY);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 30f;
            text.color = new Color(0.97f, 0.93f, 0.85f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            var panel = go.AddComponent<EmeraldTipPanel>();
            panel.m_Rect = rect;
            panel.m_Text = text;
            panel.m_Localized = textGo.GetComponent<LocalizedTMP>();
            panel.m_Screen = screen;
            go.SetActive(false);
            return panel;
        }

        /// <summary>Opens it over <paramref name="stone"/> for the emerald at <paramref name="index"/> of <see cref="Emeralds.Hidden"/>.</summary>
        public void Show(int index, RectTransform stone)
        {
            string key = (Emeralds.IsFound(Emeralds.Hidden[index]) ? "emerald_found_" : "emerald_unfound_") + (index + 1);
            m_Stone = stone;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            m_Localized.Set(Loc.Get(Loc.UI, key));
            Place();
        }

        public void Hide()
        {
            m_Stone = null;
            gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (m_Stone != null)
                Place();
        }

        void Place()
        {
            m_Text.ForceMeshUpdate();
            float width = m_Text.preferredWidth + k_PadX * 2f, height = m_Text.preferredHeight + k_PadY * 2f;
            m_Rect.sizeDelta = new Vector2(width, height);
            // Over the stone, in the screen rect's own space.
            var corners = new Vector3[4];
            m_Stone.GetWorldCorners(corners);
            var top = m_Screen.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
            float x = top.x, y = top.y + k_Gap;
            var room = m_Screen.rect;
            float halfRoom = room.width / 2f - k_EdgeMargin - width / 2f;
            x = Mathf.Clamp(x, -Mathf.Max(0f, halfRoom), Mathf.Max(0f, halfRoom));
            y = Mathf.Min(y, room.height / 2f - k_EdgeMargin - height);
            m_Rect.anchoredPosition = new Vector2(x, y);
        }
    }

    /// <summary>On a stone of the row: tells the page's <see cref="EmeraldTipPanel"/> when the pointer is over it.</summary>
    public class EmeraldStoneHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        EmeraldTipPanel m_Panel;
        int m_Index;

        public void Setup(EmeraldTipPanel panel, int index)
        {
            m_Panel = panel;
            m_Index = index;
        }

        public void OnPointerEnter(PointerEventData _)
        {
            if (m_Panel != null)
                m_Panel.Show(m_Index, (RectTransform)transform);
        }

        public void OnPointerExit(PointerEventData _)
        {
            if (m_Panel != null)
                m_Panel.Hide();
        }

        void OnDisable()
        {
            if (m_Panel != null)
                m_Panel.Hide();
        }
    }
}
