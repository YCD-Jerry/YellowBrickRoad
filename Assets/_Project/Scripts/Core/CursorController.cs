using UnityEngine;
using UnityEngine.InputSystem;

namespace YBR.Core
{
    /// <summary>Click the game to capture the mouse for looking around; Esc releases it.</summary>
    public class CursorController : MonoBehaviour
    {
        bool m_AllowLock = true;

        public static bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

        public void SetAllowLock(bool allow)
        {
            m_AllowLock = allow;
            if (!allow)
                Unlock();
        }

        void Awake() => GameInput.EnsureEnabled();

        void Update()
        {
            if (GameInput.Pause.WasPressedThisFrame())
            {
                Unlock();
                return;
            }

            var mouse = Mouse.current;
            if (m_AllowLock && !IsLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                Lock();
        }

        void OnDisable() => Unlock();

        static void Lock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        static void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
