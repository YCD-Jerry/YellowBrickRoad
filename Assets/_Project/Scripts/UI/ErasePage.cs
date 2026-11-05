using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The settings' second page for erasing all progress (N-121): says what goes and what stays, Back is the one chosen, and the word that erases
    /// lies across the book from the word that brought her here and wakes after a moment, so a double click can't reach it. Made at run time from the
    /// scene's settings book, like the keyboard page, so no scene needs rebuilding. ChapterFlow.EraseProgress does the erasing.
    /// </summary>
    public class ErasePage : MonoBehaviour
    {
        const float k_ConfirmWakes = 1f;
        static readonly Color k_Ink = new(0.22f, 0.12f, 0.065f);

        CanvasGroup m_Group;
        RectTransform m_Card;
        TMP_FontAsset m_Font;
        Button m_Back;
        Button m_Confirm;
        CanvasGroup m_ConfirmInk;
        float m_OpenedAt;
        bool m_Open;

        public bool Open => m_Open;

        /// <summary>Builds the page beside the settings card.</summary>
        public static ErasePage Create(SettingsPanel settings, System.Action close)
        {
            var root = new GameObject("ErasePage", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(settings.transform.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var page = root.AddComponent<ErasePage>();
            page.Build(settings, close);
            return page;
        }

        void Build(SettingsPanel settings, System.Action close)
        {
            m_Group = gameObject.AddComponent<CanvasGroup>();
            m_Card = new GameObject("EraseCard", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Card.SetParent(transform, false);
            m_Card.anchorMin = m_Card.anchorMax = m_Card.pivot = new Vector2(0.5f, 0.5f);
            m_Card.sizeDelta = BookSettingsLayout.DesignSize;
            m_Card.gameObject.AddComponent<BookSettingsLayout>();

            var from = settings.transform;
            var book = from.Find("Book");
            if (book != null)
                Instantiate(book.gameObject, m_Card).name = "Book";
            var title = from.Find("Title");
            m_Font = title != null && title.TryGetComponent<TMP_Text>(out var ink) ? ink.font : from.GetComponentInChildren<TMP_Text>(true).font;

            Label("Title", m_Card, new Vector2(450f, 145f), new Vector2(520f, 180f), 90f, TextAlignmentOptions.Midline).Set(Loc.Get(Loc.UI, "set_erase"));
            Rule(new Vector2(450f, 225f), new Vector2(510f, 1.5f));
            Rule(new Vector2(1220f, 225f), new Vector2(510f, 1.5f));
            Label("Sure", m_Card, new Vector2(1220f, 145f), new Vector2(540f, 150f), 58f, TextAlignmentOptions.Midline).Set(Loc.Get(Loc.UI, "set_erase_sure"));
            Body("Gone", new Vector2(450f, 460f), "set_erase_gone");
            Body("Kept", new Vector2(1220f, 460f), "set_erase_kept");

            m_Confirm = TextButton("Confirm", new Vector2(1220f, 810f), new Vector2(420f, 80f), "set_erase_confirm");
            m_ConfirmInk = m_Confirm.gameObject.AddComponent<CanvasGroup>();
            m_Confirm.onClick.AddListener(ChapterFlow.EraseProgress);
            var back = from.Find("Back");
            if (back != null)
            {
                var copy = Instantiate(back.gameObject, m_Card);
                copy.name = "Back";
                m_Back = copy.GetComponent<Button>();
                m_Back.onClick.AddListener(() => close());
            }
            SetVisible(false);
        }

        void Body(string name, Vector2 point, string key)
        {
            var body = Label(name, m_Card, point, new Vector2(500f, 380f), 40f, TextAlignmentOptions.TopLeft);
            body.Text.textWrappingMode = TextWrappingModes.Normal;
            body.Set(Loc.Get(Loc.UI, key));
        }

        Button TextButton(string name, Vector2 point, Vector2 size, string key)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(m_Card, false);
            Place(rect, point, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.clear;         // only the hit area: the ink itself answers (BookInkFeedback)
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            rect.gameObject.AddComponent<BookInkFeedback>();
            var label = Label("Label", rect, Vector2.zero, Vector2.zero, 43f, TextAlignmentOptions.Center);
            var labelRect = label.Text.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            label.Set(Loc.Get(Loc.UI, key));
            return button;
        }

        static void Place(RectTransform rect, Vector2 point, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(point.x, -point.y);
            rect.sizeDelta = size;
        }

        LocalizedTMP Label(string name, Transform parent, Vector2 point, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, point, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = m_Font;
            text.fontSize = fontSize;
            text.color = k_Ink;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return rect.gameObject.AddComponent<LocalizedTMP>();
        }

        void Rule(Vector2 point, Vector2 size)
        {
            var rect = new GameObject("Rule", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(m_Card, false);
            Place(rect, point, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = k_Ink;
            image.raycastTarget = false;
        }

        public void Show()
        {
            m_Open = true;
            m_OpenedAt = Time.unscaledTime;
            Wake();
            SetVisible(true);
            if (m_Back != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(m_Back.gameObject);
        }

        public void Hide()
        {
            m_Open = false;
            SetVisible(false);
        }

        void Update()
        {
            if (m_Open)
                Wake();
        }

        void Wake()
        {
            bool awake = Time.unscaledTime >= m_OpenedAt + k_ConfirmWakes;
            m_Confirm.interactable = awake;
            m_ConfirmInk.alpha = awake ? 1f : 0.35f;
        }

        void SetVisible(bool visible)
        {
            m_Group.alpha = visible ? 1f : 0f;
            m_Group.blocksRaycasts = m_Group.interactable = visible;
        }
    }
}
