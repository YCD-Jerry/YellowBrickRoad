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

        /// <summary>All the actions, for KeyBindings (saved overrides, the keyboard page).</summary>
        public static InputActionMap Actions { get { EnsureEnabled(); return s_Map; } }
        /// <summary>Space or Enter as an action (the keyboard page); read it through <see cref="Advance"/>, which adds the click.</summary>
        public static InputAction AdvanceAction { get { EnsureEnabled(); return s_Advance; } }

        // Each action builds the map on first use, so a script reload in play mode (which clears these
        // statics without running Awake again) can't leave callers holding null.
        public static InputAction Move { get { EnsureEnabled(); return s_Move; } }
        public static InputAction Look { get { EnsureEnabled(); return s_Look; } }
        public static InputAction Sprint { get { EnsureEnabled(); return s_Sprint; } }
        public static InputAction Dash { get { EnsureEnabled(); return s_Dash; } }
        static InputAction s_Dash;
        public static InputAction Interact { get { EnsureEnabled(); return s_Interact; } }
        public static AdvanceInput Advance { get { EnsureEnabled(); return default; } }

        /// <summary>Space, Enter, the gamepad, or a click; the click is its own action so Alt can take it without rebinding anything.</summary>
        public readonly struct AdvanceInput
        {
            public bool WasPressedThisFrame() => s_Advance.WasPressedThisFrame() || (CanClick && s_AdvanceClick.WasPressedThisFrame());
            public bool IsPressed() => s_Advance.IsPressed() || (CanClick && s_AdvanceClick.IsPressed());
            static bool CanClick => !UI.TouchPreview.Enabled && ClickAdvances && !ClickCaptures && !ClickTaken;
        }

        /// <summary>False while the pointer is out on Alt: a click is then for what is under it, not for moving the story on.</summary>
        public static bool ClickAdvances { get; set; } = true;
        /// <summary>A menu closed with the mouse let go: the next click only takes it back, and moves no line on (N-30; CursorController).</summary>
        public static bool ClickCaptures { get; set; }
        /// <summary>The pointer is on one of the HUD's own marks (HudStatus): the click is for that, not the story.</summary>
        public static bool ClickTaken { get; set; }
        public static InputAction Pause { get { EnsureEnabled(); return s_Pause; } }
        /// <summary>E skips the whole scene, to where Dorothy can move again (the user, 2026-10-31; Hud). Space goes line by line; interact stays F.</summary>
        public static InputAction Skip { get { EnsureEnabled(); return s_Skip; } }
        /// <summary>M opens the journey map over the game, U the settings, at any time (the user, 2026-11-03, N-30); again or Esc closes.</summary>
        /// <summary>O passes the next step: a line, a narration page, or an interaction that waits for F (the user, 2026-11-10; DebugSkip). Rebindable.</summary>
        public static InputAction StepSkip { get { EnsureEnabled(); return s_StepSkip; } }
        /// <summary>I turns story skip mode on or off (the user, 2026-10-31; Hud, saved in GameSettings).</summary>
        public static InputAction SkipMode { get { EnsureEnabled(); return s_SkipMode; } }
        /// <summary>R starts the story playing by itself (lines and pages move on after a reading pause); R again stops it (the user, 2026-11-01; Hud).</summary>
        public static InputAction AutoPlay { get { EnsureEnabled(); return s_AutoPlay; } }
        public static InputAction Map { get { EnsureEnabled(); return s_MapKey; } }
        public static InputAction Settings { get { EnsureEnabled(); return s_SettingsKey; } }
        /// <summary>B opens the bag (G-4; PauseMenu); again or Esc closes.</summary>
        public static InputAction BagKey { get { EnsureEnabled(); return s_BagKey; } }
        /// <summary>Alt, held, brings the mouse pointer out over the game (G-11, like Genshin; CursorController).</summary>
        public static InputAction ShowCursor { get { EnsureEnabled(); return s_ShowCursor; } }
        /// <summary>H shows the folded hint again for a few seconds (N-233; HudHint).</summary>
        public static InputAction HintKey { get { EnsureEnabled(); return s_HintKey; } }
        /// <summary>N opens and closes the achievements page, in the main menu and in every chapter (N-272).</summary>
        public static InputAction AchievementsKey { get { EnsureEnabled(); return s_AchievementsKey; } }
        static InputAction s_StepSkip, s_AchievementsKey, s_HintKey, s_ShowCursor, s_AdvanceClick, s_BagKey, s_Move, s_Look, s_Sprint, s_Interact, s_Advance, s_Pause, s_Skip, s_SkipMode, s_AutoPlay, s_MapKey, s_SettingsKey;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Map?.Dispose();
            s_Map = null;
            ClickAdvances = true;
            ClickCaptures = false;
            ClickTaken = false;
        }

        public static void EnsureEnabled()
        {
            if (s_Map != null)
                return;

            s_Map = new InputActionMap("Gameplay");

            s_Move = s_Map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            s_Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            s_Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            s_Move.AddBinding("<Gamepad>/leftStick");

            s_Look = s_Map.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");

            s_Sprint = s_Map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            s_Sprint.AddBinding("<Keyboard>/rightShift");
            s_Sprint.AddBinding("<Gamepad>/leftStickPress");
            s_Dash = s_Map.AddAction("Dash", InputActionType.Button, "<Mouse>/rightButton");

            s_Interact = s_Map.AddAction("Interact", InputActionType.Button, "<Keyboard>/f");
            s_Interact.AddBinding("<Gamepad>/buttonWest");

            s_Advance = s_Map.AddAction("Advance", InputActionType.Button, "<Keyboard>/space");
            s_Advance.AddBinding("<Keyboard>/enter");
            s_Advance.AddBinding("<Gamepad>/buttonSouth");
            s_AdvanceClick = s_Map.AddAction("AdvanceClick", InputActionType.Button, "<Mouse>/leftButton");
            s_AdvanceClick.AddBinding("<Touchscreen>/primaryTouch/press");

            s_Pause = s_Map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            s_Pause.AddBinding("<Gamepad>/start");

            s_Skip = s_Map.AddAction("Skip", InputActionType.Button, "<Keyboard>/e");
            s_Skip.AddBinding("<Gamepad>/buttonNorth");

            s_StepSkip = s_Map.AddAction("StepSkip", InputActionType.Button, "<Keyboard>/o");
            s_SkipMode = s_Map.AddAction("SkipMode", InputActionType.Button, "<Keyboard>/i");
            s_AutoPlay = s_Map.AddAction("AutoPlay", InputActionType.Button, "<Keyboard>/r");

            s_MapKey = s_Map.AddAction("Map", InputActionType.Button, "<Keyboard>/m");
            s_MapKey.AddBinding("<Gamepad>/select");
            s_SettingsKey = s_Map.AddAction("Settings", InputActionType.Button, "<Keyboard>/u");
            s_BagKey = s_Map.AddAction("Bag", InputActionType.Button, "<Keyboard>/b");
            s_BagKey.AddBinding("<Gamepad>/dpad/up");

            s_HintKey = s_Map.AddAction("Hint", InputActionType.Button, "<Keyboard>/h");
            s_AchievementsKey = s_Map.AddAction("Achievements", InputActionType.Button, "<Keyboard>/n");
            s_ShowCursor = s_Map.AddAction("ShowCursor", InputActionType.Button, "<Keyboard>/leftAlt");
            s_ShowCursor.AddBinding("<Keyboard>/rightAlt");

            KeyBindings.Load();
            s_Map.Enable();
        }
    }
}
