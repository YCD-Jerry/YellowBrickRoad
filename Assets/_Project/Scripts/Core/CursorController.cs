using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YBR.Core
{
    /// <summary>
    /// Click the game to capture the mouse for looking around; Esc releases it. In a browser, Esc while
    /// the mouse is captured is used up by the browser to release it, so the game never sees the key:
    /// <see cref="LockLost"/> tells the in-game menu when the capture ends without us ending it.
    /// </summary>
    public class CursorController : MonoBehaviour
    {
        bool m_AllowLock = true;
        bool m_Locked;
        bool m_Held;

        public static bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

        public bool AllowLock => m_AllowLock;

        /// <summary>
        /// Set by the in-game menu while it is open. Separate from <see cref="SetAllowLock"/>, which the
        /// story owns, so a story change made while paused still holds once the menu closes.
        /// </summary>
        public bool Blocked
        {
            get => m_Blocked;
            set
            {
                m_Blocked = value;
                if (value)
                    Unlock();
            }
        }

        bool m_Blocked;

        /// <summary>The mouse was released by someone else (the browser), not by this script.</summary>
        public event Action LockLost;

        public void SetAllowLock(bool allow)
        {
            m_AllowLock = allow;
            if (!allow)
                Unlock();
        }

        void Awake() => GameInput.EnsureEnabled();

        void Update()
        {
            // A browser grants the capture a frame or two after asking, so only a capture that was
            // really held counts as lost.
            if (m_Locked && IsLocked)
                m_Held = true;
            if (m_Locked && m_Held && !IsLocked)
            {
                m_Locked = m_Held = false;
                LockLost?.Invoke();
            }

            if (GameInput.Pause.WasPressedThisFrame())
            {
                Unlock();
                return;
            }

            var mouse = Mouse.current;
            if (m_AllowLock && !m_Blocked && !IsLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                Lock();
        }

        void OnDisable() => Unlock();

        void Lock()
        {
            m_Locked = true;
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
