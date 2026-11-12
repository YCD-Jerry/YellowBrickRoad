using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YBR.Core
{
    /// <summary>
    /// Click the game to capture the mouse for looking around; Esc releases it. In a browser, Esc while
    /// the mouse is captured is used up by the browser to release it, so the game never sees the key:
    /// <see cref="LockLost"/> tells the in-game menu when the capture ends without us ending it.
    /// Holding Alt brings the pointer out while the key is down and hands the mouse straight back to the camera when it is
    /// let go (G-11, Genshin's habit): it is the player's own hand, so the camera is never taken from them, and walking goes on.
    /// </summary>
    public class CursorController : MonoBehaviour
    {
        bool m_AllowLock = true;
        bool m_Locked;
        bool m_Held;
        bool m_Peeking;

        public static bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

        public bool AllowLock => m_AllowLock;

        /// <summary>The pointer is out because Alt is held.</summary>
        public bool Peeking => m_Peeking;

        /// <summary>
        /// Set by the in-game menu while it is open. Separate from <see cref="SetAllowLock"/>, which the
        /// story owns, so a story change made while paused still holds once the menu closes.
        /// </summary>
        public bool Blocked
        {
            get => m_Blocked;
            set
            {
                if (value && !m_Blocked)
                    m_RelockAfterBlock = IsLocked || m_Peeking;
                bool closing = m_Blocked && !value;
                m_Blocked = value;
                if (value)
                {
                    EndPeek(relock: false);
                    Unlock();
                }
                else if (closing)
                {
                    // Opened by a key with the mouse captured: it comes straight back. Let go by Esc: the next click takes it
                    // back and is not also a next line (N-30). A browser may refuse the capture without a click: then the same.
                    if (m_RelockAfterBlock && m_AllowLock)
                        Lock();
                    else if (m_FreedByEsc && m_AllowLock)
                        GameInput.ClickCaptures = true;
                    m_RelockAfterBlock = m_FreedByEsc = false;
                }
            }
        }

        bool m_Blocked;
        bool m_RelockAfterBlock;
        bool m_FreedByEsc;

        /// <summary>The mouse was released by someone else (the browser), not by this script.</summary>
        public event Action LockLost;

        public void SetAllowLock(bool allow)
        {
            m_AllowLock = allow;
            if (!allow)
            {
                EndPeek(relock: false);
                Unlock();
                GameInput.ClickCaptures = false;
            }
        }

        void Awake() => GameInput.EnsureEnabled();

        void Update()
        {
            if (UI.TouchPreview.Enabled)
                return;

            // A browser grants the capture a frame or two after asking, so only a capture that was
            // really held counts as lost.
            if (m_Locked && IsLocked)
                m_Held = true;
            if (m_Locked && m_Held && !IsLocked)
            {
                m_Locked = m_Held = false;
                LockLost?.Invoke();
            }

            if (GameInput.ClickCaptures && IsLocked && (Mouse.current == null || !Mouse.current.leftButton.isPressed))
                GameInput.ClickCaptures = false;

            if (GameInput.Pause.WasPressedThisFrame())
            {
                bool held = IsLocked || m_RelockAfterBlock;
                m_RelockAfterBlock = false;
                if (held)
                {
                    m_FreedByEsc = true;
                    // The menu closed earlier this frame.
                    if (!m_Blocked && GamePause.IsPaused && m_AllowLock)
                        GameInput.ClickCaptures = true;
                }
                EndPeek(relock: false);
                Unlock();
                return;
            }

            bool alt = GameInput.ShowCursor.IsPressed();
            if (alt && IsLocked && Application.isFocused)
                BeginPeek();
            if (m_Peeking)
            {
                // Alt-Tab takes the focus with the key still down: the mouse stays free, as it does after any Alt-Tab.
                if (!Application.isFocused)
                    EndPeek(relock: false);
                else if (!alt)
                    EndPeek(relock: true);
                return;
            }

            var mouse = Mouse.current;
            if (m_AllowLock && !m_Blocked && !IsLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                Lock();
        }

        void OnDisable()
        {
            EndPeek(relock: false);
            Unlock();
            GameInput.ClickCaptures = false;
        }

        void BeginPeek()
        {
            m_Peeking = true;
            GameInput.ClickAdvances = false;
            Unlock();
        }

        void EndPeek(bool relock)
        {
            if (!m_Peeking)
                return;
            m_Peeking = false;
            GameInput.ClickAdvances = true;
            // A browser may still refuse a capture without a click: then the next click takes it, as ever.
            if (relock && m_AllowLock && !m_Blocked)
                Lock();
        }

        void Lock()
        {
            m_Locked = true;
            m_FreedByEsc = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Unlock()
        {
            m_Locked = m_Held = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
