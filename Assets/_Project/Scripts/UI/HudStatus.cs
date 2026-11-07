using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// Two small marks at the top right (N-93). Play or pause: the story is moving on by itself, or waiting for the player;
    /// R, a click or a touch on it changes which. A lock, only to look at: Dorothy can't be moved just now, this is a scene and
    /// not a fault (the user: 「告诉玩家，刚才遇到的并不是 bug，而是我们的设计」); it goes as soon as she can. Made at run time like
    /// BagNotice, so every chapter has them without rebuilding its scene; drawn in code, in the objective's warm white.
    /// </summary>
    public class HudStatus : MonoBehaviour
    {
        const float k_Size = 56f, k_Gap = 14f, k_Top = -48f, k_Right = -48f;     // 48 from the screen's edges: the one corner margin (N-189)
        /// <summary>Over a page or card, Skip has the corner: they stand to its left.</summary>
        const float k_RightOfSkip = -322f;     // 48 + Skip's 260 + the marks' own gap of 14
        const float k_Idle = 0.72f, k_LockAfter = 0.4f, k_LockFade = 0.25f;

        Hud m_Hud;
        RectTransform m_Root, m_PlayRect;
        RawImage m_Play;
        CanvasGroup m_Lock;
        float m_HeldFor;
        Texture2D m_PlayIcon, m_PauseIcon, m_LockIcon;
        RectTransform m_LockRect;
        CanvasGroup m_Hint;
        float m_HintFirstFor;
        const string k_HintSeen = "ybr.hint.lock";
        const float k_HintFirst = 7f;

        public void Bind(Hud hud)
        {
            m_Hud = hud;
            var root = new GameObject("HudStatus", typeof(RectTransform));
            m_Root = (RectTransform)root.transform;
            m_Root.SetParent(hud.ObjectiveRect.parent, false);
            // Above the pages and cards (it goes on working there), under the fade.
            m_Root.SetSiblingIndex(hud.FadeRect.GetSiblingIndex());
            m_Root.anchorMin = m_Root.anchorMax = m_Root.pivot = Vector2.one;
            m_Root.sizeDelta = new Vector2(2f * k_Size + k_Gap, k_Size);
            m_Root.anchoredPosition = new Vector2(k_Right, k_Top);
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;

            var tint = hud.ObjectiveLabel.Text.color;
            m_PlayIcon = Draw(Triangle);
            m_PauseIcon = Draw(Bars);
            m_LockIcon = Draw(Padlock);
            m_Play = Mark("Play", 0f, tint, m_PauseIcon);
            m_PlayRect = m_Play.rectTransform;
            var lockImage = Mark("Lock", k_Size + k_Gap, tint, m_LockIcon);
            m_Lock = lockImage.gameObject.AddComponent<CanvasGroup>();
            m_Lock.alpha = 0f;
            m_LockRect = lockImage.rectTransform;
            BuildHint(tint);
        }

        /// <summary>The small line under the marks (N-128): the first time the lock ever shows, for a few seconds, and whenever a free mouse is on it.</summary>
        void BuildHint(Color tint)
        {
            var rect = new GameObject("LockHint", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(m_Root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(720f, 44f);
            rect.anchoredPosition = new Vector2(0f, -k_Size - 6f);
            var text = rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            text.font = m_Hud.ObjectiveLabel.Text.font;
            text.fontSize = 27f;
            text.color = tint;
            text.alignment = TMPro.TextAlignmentOptions.TopRight;
            text.raycastTarget = false;
            StoryLayout.AddShadow(text);
            rect.gameObject.AddComponent<LocalizedTMP>().Set(Loc.Get(Loc.UI, "hud_lock_hint"));
            m_Hint = rect.gameObject.AddComponent<CanvasGroup>();
            m_Hint.alpha = 0f;
        }

        void UpdateHint()
        {
            bool showing = m_Lock.alpha > 0.9f;
            // Not spent under the black a chapter opens in: nobody would see it (Chapter 1's first real one is before the Witch speaks).
            if (showing && m_HintFirstFor <= 0f && !m_Hud.ScreenBlack && PlayerPrefs.GetInt(k_HintSeen, 0) == 0)
            {
                m_HintFirstFor = k_HintFirst;
                PlayerPrefs.SetInt(k_HintSeen, 1);
                PlayerPrefs.Save();
            }
            m_HintFirstFor = Mathf.Max(0f, m_HintFirstFor - Time.unscaledDeltaTime);
            var mouse = Mouse.current;
            bool hover = mouse != null && Cursor.lockState != CursorLockMode.Locked && RectTransformUtility.RectangleContainsScreenPoint(m_LockRect, mouse.position.ReadValue(), null);
            bool on = showing && (m_HintFirstFor > 0f || hover);
            m_Hint.alpha = Mathf.MoveTowards(m_Hint.alpha, on ? 1f : 0f, Time.unscaledDeltaTime / k_LockFade);
        }

        RawImage Mark(string name, float fromRight, Color tint, Texture texture)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(m_Root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(k_Size, k_Size);
            rect.anchoredPosition = new Vector2(-fromRight, 0f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = new Color(tint.r, tint.g, tint.b, k_Idle);
            image.raycastTarget = false;
            return image;
        }

        void OnDisable() => GameInput.ClickTaken = false;

        void OnDestroy()
        {
            Destroy(m_PlayIcon);
            Destroy(m_PauseIcon);
            Destroy(m_LockIcon);
        }

        void Update()
        {
            m_Root.anchoredPosition = new Vector2(m_Hud.NarrationShowing ? k_RightOfSkip : k_Right, k_Top);
            m_Play.texture = Hud.AutoPlaying ? m_PlayIcon : m_PauseIcon;

            bool over = PointerOver(out bool pressed);
            GameInput.ClickTaken = over || HudHint.Over;
            var tint = m_Play.color;
            tint.a = Mathf.MoveTowards(tint.a, over ? 1f : k_Idle, Time.unscaledDeltaTime * 4f);
            m_Play.color = tint;
            float scale = Mathf.MoveTowards(m_PlayRect.localScale.x, over ? 1.1f : 1f, Time.unscaledDeltaTime * 1.2f);
            m_PlayRect.localScale = new Vector3(scale, scale, 1f);
            if (pressed && !GamePause.IsPaused)
                m_Hud.ToggleAutoPlay();

            // A moment first: a line picked up in passing doesn't blink it.
            m_HeldFor = m_Hud.PlayerHeld && !m_Hud.NarrationShowing && !Hud.SceneSkipping && !Hud.SkipMode ? m_HeldFor + Time.unscaledDeltaTime : 0f;
            m_Lock.alpha = Mathf.MoveTowards(m_Lock.alpha, m_HeldFor >= k_LockAfter ? 1f : 0f, Time.unscaledDeltaTime / k_LockFade);
            UpdateHint();
        }

        /// <summary>A touch anywhere, or the mouse when it is out (locked, it stays in the middle of the game and clicks are not for this).</summary>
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

        bool Inside(Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(m_PlayRect, screen, null);

        // ---- The marks, from distances: inside below zero, on a soft edge ----

        static float Triangle(Vector2 p)
        {
            float a = Edge(p, new Vector2(0.3f, 0.16f), new Vector2(0.3f, 0.84f));
            float b = Edge(p, new Vector2(0.3f, 0.84f), new Vector2(0.84f, 0.5f));
            float c = Edge(p, new Vector2(0.84f, 0.5f), new Vector2(0.3f, 0.16f));
            return Mathf.Max(a, Mathf.Max(b, c));
        }

        static float Bars(Vector2 p) => Mathf.Min(RoundBox(p, new Vector2(0.36f, 0.5f), new Vector2(0.075f, 0.3f), 0.025f), RoundBox(p, new Vector2(0.64f, 0.5f), new Vector2(0.075f, 0.3f), 0.025f));

        static float Padlock(Vector2 p)
        {
            // N-191: the classic padlock. Body and shackle together fill a square exactly (0.2 to 0.8 across, 0.2 to 0.8 up): a rounded body with a
            // keyhole cut out, and a shackle of half a ring on two short legs that stop at the body's top; nothing hangs below the body.
            float body = RoundBox(p, new Vector2(0.5f, 0.35f), new Vector2(0.3f, 0.15f), 0.05f);
            float keyhole = -Mathf.Min((p - new Vector2(0.5f, 0.37f)).magnitude - 0.04f, Box(p, new Vector2(0.5f, 0.31f), new Vector2(0.018f, 0.055f)));
            var arc = p - new Vector2(0.5f, 0.57f);
            const float middle = 0.1925f, half = 0.0375f;
            float shackle = arc.y >= 0f
                ? Mathf.Abs(arc.magnitude - middle) - half
                : Mathf.Max(Mathf.Abs(Mathf.Abs(arc.x) - middle) - half, -0.09f - arc.y);
            return Mathf.Min(Mathf.Max(body, keyhole), shackle);
        }

        internal static float RoundBox(Vector2 p, Vector2 centre, Vector2 half, float radius)
        {
            var d = new Vector2(Mathf.Abs(p.x - centre.x) - half.x + radius, Mathf.Abs(p.y - centre.y) - half.y + radius);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
        }

        // Clockwise points: negative on the inside.
        static float Edge(Vector2 p, Vector2 a, Vector2 b)
        {
            var along = (b - a).normalized;
            return along.x * (a.y - p.y) - along.y * (a.x - p.x);
        }

        static float Box(Vector2 p, Vector2 centre, Vector2 half)
        {
            var d = new Vector2(Mathf.Abs(p.x - centre.x) - half.x, Mathf.Abs(p.y - centre.y) - half.y);
            return Mathf.Max(d.x, d.y);
        }

        /// <summary>How much of its square a mark's longer side fills (N-189): every mark is scaled to this and centred, so the play, pause and lock marks share one visual size and one midline.</summary>
        const float k_MarkFill = 0.6f;

        internal static Texture2D Draw(System.Func<Vector2, float> shape, float darkness = 0.45f, float spread = 0.015f)
        {
            const int size = 128;
            const float soft = 1.5f / size, shadow = 0.02f;
            // Where the mark really sits in its square, then re-centred and scaled to k_MarkFill.
            Vector2 low = Vector2.one, high = Vector2.zero;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var q = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    if (shape(q) >= 0f)
                        continue;
                    low = Vector2.Min(low, q);
                    high = Vector2.Max(high, q);
                }
            var centre = (low + high) * 0.5f;
            float span = Mathf.Max(high.x - low.x, high.y - low.y, 0.01f);
            float scale = span / k_MarkFill;
            var inner = shape;
            // The mark is drawn at its own size; what is asked of it here is the distance in the scaled, centred square (scaled back, so the edge stays soft).
            shape = p => inner(centre + (p - new Vector2(0.5f, 0.5f)) * scale) / scale;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float mark = Mathf.Clamp01(0.5f - shape(p) / soft);
                    // A soft dark edge, so it reads on a bright sky: the words' own shadow.
                    float under = Mathf.Clamp01(0.5f - (shape(p + new Vector2(-shadow, shadow)) - spread) / (soft * 8f)) * darkness;
                    float alpha = mark + under * (1f - mark);
                    byte light = (byte)(255f * (alpha > 0f ? mark / alpha : 0f));
                    pixels[y * size + x] = new Color32(light, light, light, (byte)(255f * alpha));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
