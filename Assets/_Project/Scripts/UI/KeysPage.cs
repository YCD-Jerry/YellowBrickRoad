using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The keyboard page of the settings (N-31): every action and its key, on the settings' open book in its ink type. Click a row,
    /// press the new key; Esc cancels. A key another row holds swaps with it; one that can't be taken says so. Made at run time
    /// from the scene's settings book, like the bag, so no scene needs rebuilding. KeyBindings holds the keys and their saving.
    /// </summary>
    public class KeysPage : MonoBehaviour
    {
        const float k_FirstRow = 262f, k_RowPitch = 56f;
        const int k_RowsAPage = 9;
        static readonly Color k_Ink = new(0.22f, 0.12f, 0.065f);

        class RowView
        {
            public KeyBindings.Row Row;
            public TMP_Text Key;
        }

        readonly List<RowView> m_Rows = new();
        CanvasGroup m_Group;
        RectTransform m_Card;
        TMP_FontAsset m_Font;
        LocalizedTMP m_Message;
        Button m_Back;
        InputActionRebindingExtensions.RebindingOperation m_Operation;
        int m_Waiting = -1;
        bool m_Open;

        public bool Open => m_Open;

        /// <summary>A key is being waited for: every other key is off until it comes (or Esc).</summary>
        public bool Waiting => m_Operation != null;

        /// <summary>Builds the page beside the settings card.</summary>
        public static KeysPage Create(SettingsPanel settings, System.Action close)
        {
            var root = new GameObject("KeysPage", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(settings.transform.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var page = root.AddComponent<KeysPage>();
            page.Build(settings, close);
            return page;
        }

        void Build(SettingsPanel settings, System.Action close)
        {
            m_Group = gameObject.AddComponent<CanvasGroup>();
            m_Card = new GameObject("KeysCard", typeof(RectTransform)).GetComponent<RectTransform>();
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

            var heading = Label("Title", m_Card, new Vector2(450f, 145f), new Vector2(520f, 180f), 90f, TextAlignmentOptions.Midline);
            heading.Set(Loc.Get(Loc.UI, "key_title"));
            Rule(new Vector2(450f, 225f), new Vector2(510f, 1.5f));
            Rule(new Vector2(1220f, 225f), new Vector2(510f, 1.5f));
            m_Message = Label("Message", m_Card, new Vector2(1220f, 145f), new Vector2(540f, 150f), 34f, TextAlignmentOptions.Midline);
            m_Message.Text.textWrappingMode = TextWrappingModes.Normal;
            m_Message.Text.enableAutoSizing = true;     // the intro now also says what O does
            m_Message.Text.fontSizeMax = 34f;
            m_Message.Text.fontSizeMin = 22f;

            var rows = KeyBindings.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                float x = i < k_RowsAPage ? 450f : 1220f;
                float y = k_FirstRow + (i % k_RowsAPage) * k_RowPitch;
                m_Rows.Add(MakeRow(rows[i], i, new Vector2(x, y)));
            }

            var reset = TextButton("Reset", new Vector2(1220f, 810f), new Vector2(420f, 80f), "key_reset");
            reset.onClick.AddListener(() =>
            {
                KeyBindings.RestoreDefaults();
                m_Message.Set(Loc.Get(Loc.UI, "key_restored"));
            });
            var back = from.Find("Back");
            if (back != null)
            {
                var copy = Instantiate(back.gameObject, m_Card);
                copy.name = "Back";
                m_Back = copy.GetComponent<Button>();
                m_Back.onClick.AddListener(() => close());
            }
            KeyBindings.Changed += Refresh;
            SetVisible(false);
        }

        void OnDestroy() => KeyBindings.Changed -= Refresh;

        void OnDisable()
        {
            Cancel();
            // The frame's wait for input to come back may never finish now.
            if (!GameInput.Actions.enabled)
                GameInput.Actions.Enable();
        }

        RowView MakeRow(KeyBindings.Row row, int index, Vector2 point)
        {
            var button = TextButton("Row " + row.Id, point, new Vector2(510f, 52f), null);
            var name = Label("Name", button.transform, Vector2.zero, Vector2.zero, 38f, TextAlignmentOptions.MidlineLeft);
            Stretch(name.Text.rectTransform, 12f, 170f);
            name.Text.enableAutoSizing = true;
            name.Text.fontSizeMin = 26f;
            name.Text.fontSizeMax = 38f;
            name.Set(Loc.Get(Loc.UI, row.LabelKey));
            var key = Label("Key", button.transform, Vector2.zero, Vector2.zero, 38f, TextAlignmentOptions.MidlineRight);
            Stretch(key.Text.rectTransform, 300f, 12f);
            // A key must read at a glance: the book's italic draws its U as a swash V, so the keys are in the upright face the prompts use.
            if (m_Font.fallbackFontAssetTable != null && m_Font.fallbackFontAssetTable.Count > 0 && m_Font.fallbackFontAssetTable[0] != null)
                key.Text.font = m_Font.fallbackFontAssetTable[0];
            key.Text.enableAutoSizing = true;
            key.Text.fontSizeMin = 22f;
            key.Text.fontSizeMax = 34f;
            button.onClick.AddListener(() => Begin(index));
            return new RowView { Row = row, Key = key.Text };
        }

        static void Stretch(RectTransform rect, float left, float right)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-right, 0f);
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
            if (key != null)
            {
                var label = Label("Label", rect, Vector2.zero, Vector2.zero, 43f, TextAlignmentOptions.Center);
                Stretch(label.Text.rectTransform, 0f, 0f);
                label.Set(Loc.Get(Loc.UI, key));
            }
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
            m_Message.Set(Loc.Get(Loc.UI, "key_intro"));
            Refresh();
            SetVisible(true);
            if (m_Back != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(m_Back.gameObject);
        }

        public void Hide()
        {
            Cancel();
            m_Open = false;
            SetVisible(false);
        }

        void SetVisible(bool visible)
        {
            m_Group.alpha = visible ? 1f : 0f;
            m_Group.blocksRaycasts = m_Group.interactable = visible;
        }

        void Refresh()
        {
            for (int i = 0; i < m_Rows.Count; i++)
                m_Rows[i].Key.text = i == m_Waiting ? "…" : KeyBindings.LabelOf(m_Rows[i].Row);
        }

        // ---- Waiting for the key ----

        void Begin(int index)
        {
            if (m_Operation != null)
                return;
            var row = m_Rows[index].Row;
            m_Waiting = index;
            Refresh();
            m_Message.Set(Loc.Get(Loc.UI, "key_wait"));
            // Everything off until the key comes, so it opens nothing and Esc closes nothing; no row selected, or Space would also press it.
            GameInput.Actions.Disable();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            var result = KeyBindings.AssignResult.Same;
            KeyBindings.Row swapped = null;
            m_Operation = row.Action.PerformInteractiveRebinding(row.Binding)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f)
                .OnApplyBinding((_, path) => result = KeyBindings.Assign(row, path, out swapped))
                .OnComplete(_ => Finish(result, row, swapped))
                .OnCancel(_ => Finish(KeyBindings.AssignResult.Same, row, null))
                .Start();
        }

        void Finish(KeyBindings.AssignResult result, KeyBindings.Row row, KeyBindings.Row swapped)
        {
            m_Waiting = -1;
            m_Operation?.Dispose();
            m_Operation = null;
            switch (result)
            {
                case KeyBindings.AssignResult.Swapped:
                    m_Message.Set(Loc.Get(Loc.UI, "key_swapped"));
                    break;
                case KeyBindings.AssignResult.Refused:
                    m_Message.Set(Loc.Get(Loc.UI, "key_refused"));
                    break;
                default:
                    m_Message.Set(Loc.Get(Loc.UI, "key_intro"));
                    break;
            }
            Refresh();
            if (isActiveAndEnabled)
                StartCoroutine(InputBackNextFrame());
            else
                GameInput.Actions.Enable();
        }

        // The press that ended the wait is not also a press for the game (Esc would leave the page).
        static IEnumerator InputBackNextFrame()
        {
            yield return null;
            GameInput.Actions.Enable();
        }

        void Cancel()
        {
            if (m_Operation != null)
                m_Operation.Cancel();
        }
    }
}
