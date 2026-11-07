using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The small "i" at the left edge for the folding hint (N-233, Hud.ShowHint): the hint line shows for about five seconds and folds
    /// away; the mark stays, brightens twice when a new hint comes, and the line comes back while the pointer is on it (Alt held,
    /// the pointer out), for five seconds after H, or after a touch. The first time one ever folds, a short line beside the mark says how
    /// to read it again. Made at run time like HudStatus, so every chapter has it without rebuilding its scene.
    /// </summary>
    public class HudHint : MonoBehaviour
    {
        const float k_Size = 56f, k_Left = 48f, k_Up = 120f;     // 48 from the screen's edge: the one margin (N-189); above the middle, clear of the subtitles
        const float k_Idle = 1f, k_PulseLength = 1.6f, k_NoteFor = 6f, k_Fade = 0.25f;
        const string k_Seen = "ybr.hint.i";

        static bool s_Over;

        /// <summary>The pointer or a touch is on the mark: the click is for it, not the story (HudStatus reads this).</summary>
        public static bool Over => s_Over;

        Hud m_Hud;
        RectTransform m_Root, m_IconRect;
        RawImage m_Icon, m_Halo;
        CanvasGroup m_Group, m_Note;
        Texture2D m_Texture;
        int m_Stamp;
        float m_PulseAt = -10f, m_NoteLeft;
        bool m_NoteShown;

        public void Bind(Hud hud)
        {
            m_Hud = hud;
            var root = new GameObject("HudHint", typeof(RectTransform));
            m_Root = (RectTransform)root.transform;
            m_Root.SetParent(hud.ObjectiveRect.parent, false);
            m_Root.SetSiblingIndex(hud.FadeRect.GetSiblingIndex());
            m_Root.anchorMin = m_Root.anchorMax = new Vector2(0f, 0.5f);
            m_Root.pivot = new Vector2(0f, 0.5f);
            m_Root.sizeDelta = new Vector2(760f, k_Size);
            m_Root.anchoredPosition = new Vector2(k_Left, k_Up);
            m_Group = root.AddComponent<CanvasGroup>();
            m_Group.alpha = 0f;
            m_Group.blocksRaycasts = m_Group.interactable = false;

            var tint = hud.ObjectiveLabel.Text.color;
            m_Texture = HudStatus.Draw(Info, 0.95f, 0.05f);
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            icon.SetParent(m_Root, false);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.sizeDelta = new Vector2(k_Size, k_Size);
            icon.anchoredPosition = new Vector2(k_Size / 2f, 0f);
            m_IconRect = icon;
            m_Icon = icon.GetComponent<RawImage>();
            m_Icon.texture = m_Texture;
            m_Icon.color = new Color(tint.r, tint.g, tint.b, k_Idle);
            m_Icon.raycastTarget = false;
            // A soft dark shadow so it reads on a bright sky or sand (N-233 review), and a halo that flares with a new hint.
            foreach (float down in new[] { 3f, 1f })
            {
                var shadow = icon.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
                shadow.effectDistance = new Vector2(0f, -down);
            }
            var halo = new GameObject("Halo", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            halo.SetParent(m_Root, false);
            halo.SetSiblingIndex(icon.GetSiblingIndex());
            halo.anchorMin = halo.anchorMax = new Vector2(0f, 0.5f);
            halo.pivot = new Vector2(0.5f, 0.5f);
            halo.sizeDelta = new Vector2(k_Size, k_Size);
            halo.anchoredPosition = new Vector2(k_Size / 2f, 0f);
            halo.localScale = new Vector3(1.5f, 1.5f, 1f);
            m_Halo = halo.GetComponent<RawImage>();
            m_Halo.texture = m_Texture;
            m_Halo.color = new Color(1f, 1f, 1f, 0f);
            m_Halo.raycastTarget = false;

            // The first-fold line, to the mark's right.
            var note = new GameObject("Note", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(CanvasGroup), typeof(LocalizedTMP));
            var rect = (RectTransform)note.transform;
            rect.SetParent(m_Root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(680f, 44f);
            rect.anchoredPosition = new Vector2(k_Size + 16f, 0f);
            var text = note.GetComponent<TextMeshProUGUI>();
            text.font = hud.ObjectiveLabel.Text.font;
            text.fontSize = 26f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            StoryLayout.AddGlow(text);
            note.GetComponent<LocalizedTMP>().Set(Loc.Get(Loc.UI, "hud_hint_note"));
            m_Note = note.GetComponent<CanvasGroup>();
            m_Note.alpha = 0f;
            m_Stamp = hud.HintStamp;
        }

        void OnDestroy()
        {
            Destroy(m_Texture);
            s_Over = false;
        }

        void OnDisable() => s_Over = false;

        void Update()
        {
            bool active = m_Hud.HintActive;
            m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, active ? 1f : 0f, Time.unscaledDeltaTime / k_Fade);

            if (m_Hud.HintStamp != m_Stamp)
            {
                m_Stamp = m_Hud.HintStamp;
                if (active)
                    m_PulseAt = Time.unscaledTime;
            }

            bool pressed = false;
            bool over = active && PointerOver(out pressed);
            s_Over = over;
            m_Hud.HoldHint(over);
            if (active && !GamePause.IsPaused && (pressed || GameInput.HintKey.WasPressedThisFrame()))
                m_Hud.PeekHint();

            // Two soft brightenings when a new hint comes; the mark swells a little with each.
            float t = Time.unscaledTime - m_PulseAt;
            float pulse = t >= 0f && t < k_PulseLength ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t / k_PulseLength * Mathf.PI * 4f)), 1.5f) : 0f;
            float level = Mathf.Max(over ? 1f : k_Idle, k_Idle + (1f - k_Idle) * pulse);
            var color = m_Icon.color;
            color.a = Mathf.MoveTowards(color.a, level, Time.unscaledDeltaTime * 6f);
            m_Icon.color = color;
            float scale = 1f + 0.12f * pulse + (over ? 0.1f : 0f);
            m_IconRect.localScale = new Vector3(scale, scale, 1f);
            m_Halo.color = new Color(1f, 1f, 1f, 0.5f * pulse);

            UpdateNote(active);
        }

        /// <summary>Once ever: the first time a hint folds, a line says how to bring it back. Never over a black screen, a story page or the pause menu.</summary>
        void UpdateNote(bool active)
        {
            if (!m_NoteShown && active && m_Hud.HintFolded && !m_Hud.ScreenBlack && !m_Hud.NarrationShowing && !GamePause.IsPaused
                && PlayerPrefs.GetInt(k_Seen, 0) == 0)
            {
                m_NoteShown = true;
                m_NoteLeft = k_NoteFor;
                PlayerPrefs.SetInt(k_Seen, 1);
                PlayerPrefs.Save();
            }
            m_NoteLeft = Mathf.Max(0f, m_NoteLeft - (GamePause.IsPaused ? 0f : Time.unscaledDeltaTime));
            m_Note.alpha = Mathf.MoveTowards(m_Note.alpha, m_NoteLeft > 0f && active ? 1f : 0f, Time.unscaledDeltaTime / k_Fade);
        }

        /// <summary>A touch on the mark, or the mouse when it is out (locked, it stays in the middle of the game).</summary>
        bool PointerOver(out bool pressed)
        {
            pressed = false;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed && Inside(touch.primaryTouch.position.ReadValue()))
            {
                pressed = touch.primaryTouch.press.wasPressedThisFrame;
                return true;
            }
            var mouse = Mouse.current;
            if (mouse == null || Cursor.lockState == CursorLockMode.Locked || !Inside(mouse.position.ReadValue()))
                return false;
            pressed = mouse.leftButton.wasPressedThisFrame;
            return true;
        }

        // The hit area is a little larger than the mark, so a hand does not have to be exact.
        bool Inside(Vector2 screen)
        {
            var corners = new Vector3[4];
            m_Root.GetWorldCorners(corners);
            float side = corners[2].y - corners[0].y;
            var box = new Rect(corners[0].x - side * 0.2f, corners[0].y - side * 0.2f, side * 1.4f, side * 1.4f);
            return box.Contains(screen);
        }

        /// <summary>A circle with a letter i in it: ring, dot, stem.</summary>
        static float Info(Vector2 p)
        {
            var c = p - new Vector2(0.5f, 0.5f);
            float ring = Mathf.Abs(c.magnitude - 0.41f) - 0.07f;
            float dot = (p - new Vector2(0.5f, 0.68f)).magnitude - 0.085f;
            float stem = HudStatus.RoundBox(p, new Vector2(0.5f, 0.42f), new Vector2(0.07f, 0.16f), 0.03f);
            return Mathf.Min(ring, Mathf.Min(dot, stem));
        }
    }
}
