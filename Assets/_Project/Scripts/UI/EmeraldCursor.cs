using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// The Emerald Dart, the game's mouse pointer (G-11; the user, 2026-11-02: 「定制一个鼠标，一个翡翠小鼠标……要好看，还要耐看，
    /// 还要有识别度」). A hardware cursor (Cursor.SetCursor, CursorMode.Auto): the system draws it, so it has no frame of lag, on the
    /// PC and in the browser. Three states, swapped only when they change: normal, over something clickable (brighter, a gold
    /// spark by the tip) and pressed (sinks toward the tip, which never moves). The size follows the screen; the browser
    /// keeps to 32 px (MDN: 32 is the recommended size there, and image cursors reaching over the browser's own toolbars
    /// are commonly blocked). Installs itself, in every scene.
    /// </summary>
    public class EmeraldCursor : MonoBehaviour
    {
        enum State { Normal, Hover, Press }

        static readonly int[] k_Sizes = { 32, 48, 64 };
        const float k_TipUnits = 3f / 64f;      // the tip in the drawing's 64-unit grid (gen_ui_art.py TIP)

        readonly Dictionary<(int, State), Texture2D> m_Textures = new();
        readonly List<RaycastResult> m_Hits = new();
        PointerEventData m_Pointer;
        State m_State = (State)(-1);
        int m_Size;
        int m_NextProbe;
        bool m_Hover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<EmeraldCursor>() != null)
                return;
            var go = new GameObject("EmeraldCursor");
            DontDestroyOnLoad(go);
            go.AddComponent<EmeraldCursor>();
        }

        /// <summary>Which drawn size suits a screen: 32 at 1080p and 100%, up with screen height or Windows scale; 32 in a browser.</summary>
        public static int SizeFor(int screenHeight, float dpi, bool web)
        {
            if (web)
                return 32;
            float want = 32f * Mathf.Max(screenHeight / 1080f, dpi > 0f ? dpi / 96f : 1f);
            foreach (int size in k_Sizes)
                if (want <= size + 4f)
                    return size;
            return k_Sizes[^1];
        }

        void Update()
        {
            if (Cursor.lockState == CursorLockMode.Locked || !Cursor.visible)
                return;
            var mouse = Mouse.current;
            bool press = mouse != null && mouse.leftButton.isPressed;
            // A raycast of the UI every few frames, only while the pointer shows, is all this costs.
            if (Time.frameCount >= m_NextProbe)
            {
                m_NextProbe = Time.frameCount + 4;
                m_Hover = mouse != null && OverSomethingClickable(mouse.position.ReadValue());
            }
            Apply(press ? State.Press : m_Hover ? State.Hover : State.Normal);
        }

        bool OverSomethingClickable(Vector2 at)
        {
            var events = EventSystem.current;
            if (events == null)
                return false;
            m_Pointer ??= new PointerEventData(events);
            m_Pointer.position = at;
            m_Hits.Clear();
            events.RaycastAll(m_Pointer, m_Hits);
            if (m_Hits.Count == 0)
                return false;
            var selectable = m_Hits[0].gameObject.GetComponentInParent<Selectable>();
            return selectable != null
                ? selectable.IsInteractable()
                : ExecuteEvents.GetEventHandler<IPointerClickHandler>(m_Hits[0].gameObject) != null;
        }

        void Apply(State state)
        {
            int size = SizeFor(Screen.height, Screen.dpi, Application.platform == RuntimePlatform.WebGLPlayer);
            if (state == m_State && size == m_Size)
                return;
            var texture = Load(size, state);
            if (texture == null)
                return;
            m_State = state;
            m_Size = size;
            float tip = Mathf.Floor(size * k_TipUnits);
            Cursor.SetCursor(texture, new Vector2(tip, tip), CursorMode.Auto);
        }

        Texture2D Load(int size, State state)
        {
            if (!m_Textures.TryGetValue((size, state), out var texture))
                m_Textures[(size, state)] = texture = Resources.Load<Texture2D>($"UiMotion/Cursor_{size}_{state.ToString().ToLowerInvariant()}");
            return texture;
        }

        void OnDestroy() => Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}
