using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YBR.Core;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace YBR.UI
{
    /// <summary>Touch controls for the two-chapter web preview. A virtual gamepad feeds the existing gameplay actions.</summary>
    [DefaultExecutionOrder(-3000)]
    public sealed class TouchPreview : MonoBehaviour
    {
        public static bool Enabled =>
#if YBR_MOBILE_PREVIEW && !UNITY_EDITOR
            true;
#else
            false;
#endif
        public static Vector2 LookDelta { get; private set; }

        const int k_NoFinger = -1;
        const float k_TapSlop = 0.025f;
        Gamepad m_Gamepad;
        Canvas m_Canvas;
        RectTransform m_Stick, m_Knob, m_Interact, m_Pause;
        UnityEngine.UI.Image m_InteractFace;
        Texture2D m_CircleTexture;
        Sprite m_Circle;
        int m_MoveFinger = k_NoFinger, m_LookFinger = k_NoFinger, m_InteractFinger = k_NoFinger;
        Vector2 m_MoveStart, m_LookStart, m_LookPosition, m_Move;
        bool m_LookDragged;
        bool m_Gameplay;
        float m_Unit;
        Rect m_LastSafeArea;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!Enabled)
                return;
            var go = new GameObject("Touch Controls");
            DontDestroyOnLoad(go);
            go.AddComponent<TouchPreview>();
        }

        void Awake()
        {
            Application.targetFrameRate = 30;
            EnhancedTouchSupport.Enable();
            m_Gamepad = InputSystem.AddDevice<Gamepad>("YBRTouch");
            SceneManager.activeSceneChanged += SceneChanged;
            MakeCanvas();
            SceneChanged(default, SceneManager.GetActiveScene());
        }

        void SceneChanged(Scene previous, Scene next)
        {
            m_Gameplay = next.name == ChapterFlow.Scenes[0] || next.name == ChapterFlow.Scenes[1];
            ResetFingers();
            if (m_Gameplay)
            {
                var hud = FindFirstObjectByType<Hud>();
                var font = hud != null ? hud.GetComponentInChildren<TMP_Text>(true)?.font : null;
                if (font != null)
                {
                    m_Interact.GetComponentInChildren<TextMeshProUGUI>().font = font;
                    m_Pause.GetComponentInChildren<TextMeshProUGUI>().font = font;
                }
            }
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (m_Gamepad != null && m_Gamepad.added)
                InputSystem.RemoveDevice(m_Gamepad);
            EnhancedTouchSupport.Disable();
            Destroy(m_Circle);
            Destroy(m_CircleTexture);
            LookDelta = Vector2.zero;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ResetFingers();
        }

        void ResetFingers()
        {
            m_MoveFinger = m_LookFinger = m_InteractFinger = k_NoFinger;
            m_Move = LookDelta = Vector2.zero;
            if (m_Gamepad != null && m_Gamepad.added)
                InputState.Change(m_Gamepad, new GamepadState());
        }

        void Update()
        {
            bool show = m_Gameplay && !GamePause.IsPaused && !LoadingScreen.Showing && !Hud.SceneSkipping &&
                        Screen.width > Screen.height && Application.isFocused;
            if (!show)
            {
                if (m_Canvas.enabled)
                    ResetFingers();
                m_Canvas.enabled = false;
                return;
            }
            m_Canvas.enabled = true;

            var state = new GamepadState();
            var safe = Screen.safeArea;
            if (safe != m_LastSafeArea)
            {
                ResetFingers();
                m_LastSafeArea = safe;
            }
            m_Unit = safe.height / 393f;
            var stickHome = new Vector2(safe.xMin + 90f * m_Unit, safe.yMin + 85f * m_Unit);
            var interact = new Vector2(safe.xMax - 72f * m_Unit, safe.yMin + 73f * m_Unit);
            var pause = new Vector2(safe.xMax - 30f * m_Unit, safe.yMax - 28f * m_Unit);
            LookDelta = Vector2.zero;

            foreach (var touch in Touch.activeTouches)
            {
                int id = touch.touchId;
                var point = touch.screenPosition;
                if (touch.phase == TouchPhase.Began)
                {
                    if (Within(point, interact, 38f))
                    {
                        if (m_InteractFinger == k_NoFinger)
                            m_InteractFinger = id;
                    }
                    else if (Within(point, pause, 25f))
                        state = state.WithButton(GamepadButton.Start);
                    else if (point.x < safe.center.x && point.y < safe.yMin + safe.height * 0.64f && m_MoveFinger == k_NoFinger)
                    {
                        m_MoveFinger = id;
                        m_MoveStart = point;
                    }
                    else if (point.x >= safe.center.x && m_LookFinger == k_NoFinger)
                    {
                        m_LookFinger = id;
                        m_LookStart = m_LookPosition = point;
                        m_LookDragged = false;
                    }
                }

                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                if (id == m_MoveFinger)
                {
                    m_Move = ended ? Vector2.zero : Vector2.ClampMagnitude((point - m_MoveStart) / (48f * m_Unit), 1f);
                    if (ended)
                        m_MoveFinger = k_NoFinger;
                }
                if (id == m_InteractFinger && ended)
                    m_InteractFinger = k_NoFinger;
                if (id == m_LookFinger)
                {
                    m_LookDragged |= (point - m_LookStart).sqrMagnitude > Mathf.Pow(k_TapSlop * safe.height, 2f);
                    if (ended)
                    {
                        if (!m_LookDragged && touch.phase == TouchPhase.Ended)
                            state = state.WithButton(GamepadButton.South);
                        m_LookFinger = k_NoFinger;
                    }
                    else if (touch.phase == TouchPhase.Moved)
                    {
                        if (m_LookDragged)
                            LookDelta += (point - m_LookPosition) * (900f / safe.height);
                        m_LookPosition = point;
                    }
                }
            }

            state.leftStick = m_Move;
            if (m_Move.sqrMagnitude > 0.85f * 0.85f)
                state = state.WithButton(GamepadButton.LeftStick);
            bool holding = m_InteractFinger != k_NoFinger;
            if (holding)
                state = state.WithButton(GamepadButton.West);
            InputState.Change(m_Gamepad, state);

            Vector2 stick = m_MoveFinger == k_NoFinger ? stickHome : m_MoveStart;
            stick.x = Mathf.Clamp(stick.x, safe.xMin + 63f * m_Unit, safe.center.x - 63f * m_Unit);
            stick.y = Mathf.Clamp(stick.y, safe.yMin + 63f * m_Unit, safe.yMax - 63f * m_Unit);
            Place(m_Stick, stick, 118f);
            Place(m_Knob, stick + m_Move * (37f * m_Unit), 49f);
            Place(m_Interact, interact, 68f);
            Place(m_Pause, pause, 44f);
            m_InteractFace.color = holding ? new Color(0.34f, 0.62f, 0.46f, 0.95f) : new Color(0.10f, 0.22f, 0.16f, 0.85f);
        }

        bool Within(Vector2 point, Vector2 center, float radius) =>
            (point - center).sqrMagnitude <= radius * radius * m_Unit * m_Unit;

        void Place(RectTransform rect, Vector2 point, float size)
        {
            rect.anchoredPosition = point;
            rect.sizeDelta = Vector2.one * (size * m_Unit);
        }

        void MakeCanvas()
        {
            m_Canvas = new GameObject("Touch HUD", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            m_Canvas.transform.SetParent(transform, false);
            m_Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_Canvas.sortingOrder = 40;
            m_CircleTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                    pixels[y * 64 + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(31.5f - distance)));
                }
            m_CircleTexture.SetPixels32(pixels);
            m_CircleTexture.Apply(false, true);
            m_Circle = Sprite.Create(m_CircleTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f));

            m_Stick = Disc("Stick", new Color(0.12f, 0.17f, 0.14f, 0.55f));
            m_Knob = Disc("Thumb", new Color(0.63f, 0.78f, 0.58f, 0.82f));
            m_Interact = Disc("Interact F", Color.white);
            m_InteractFace = m_Interact.GetComponent<UnityEngine.UI.Image>();
            Label(m_Interact, "F");
            m_Pause = Disc("Pause", new Color(0.12f, 0.17f, 0.14f, 0.75f));
            Label(m_Pause, "II");
        }

        RectTransform Disc(string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            image.transform.SetParent(m_Canvas.transform, false);
            image.sprite = m_Circle;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
            return image.rectTransform;
        }

        static void Label(RectTransform parent, string value)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 180f;
            label.margin = new Vector4(0f, 4f, 0f, 4f);
            label.color = new Color(1f, 0.95f, 0.8f);
            label.raycastTarget = false;
            label.text = value;
        }
    }
}
