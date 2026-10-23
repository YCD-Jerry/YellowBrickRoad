using UnityEngine;
using UnityEngine.InputSystem;

namespace YBR.Core
{
    /// <summary>
    /// Gameplay input defined in code. The template's project-wide asset binds Interact
    /// with a Hold interaction, but we need press and hold on the same key.
    /// </summary>
    public static class GameInput
    {
        static InputActionMap s_Map;

        public static InputAction Move { get; private set; }
        public static InputAction Look { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Advance { get; private set; }
        public static InputAction Pause { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Map?.Dispose();
            s_Map = null;
        }

        public static void EnsureEnabled()
        {
            if (s_Map != null)
                return;

            s_Map = new InputActionMap("Gameplay");

            Move = s_Map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Look = s_Map.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");

            Sprint = s_Map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            Sprint.AddBinding("<Keyboard>/rightShift");
            Sprint.AddBinding("<Gamepad>/leftStickPress");

            Interact = s_Map.AddAction("Interact", InputActionType.Button, "<Keyboard>/f");
            Interact.AddBinding("<Gamepad>/buttonWest");

            Advance = s_Map.AddAction("Advance", InputActionType.Button, "<Keyboard>/space");
            Advance.AddBinding("<Keyboard>/enter");
            Advance.AddBinding("<Mouse>/leftButton");
            Advance.AddBinding("<Gamepad>/buttonSouth");

            Pause = s_Map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            Pause.AddBinding("<Gamepad>/start");

            s_Map.Enable();
        }
    }
}
