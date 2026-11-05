using UnityEngine.InputSystem;

namespace YBR.Core
{
    /// <summary>
    /// O passes the next step, for hunting bugs fast (the user, 2026-11-05): a line, a page, or a "press F" that waits for the
    /// player. The waits in StoryDirector, Ch0Director and Ch1Director and the Hud's scene skip all read it. Not rebindable, no
    /// action in the map: it is a tool, not a control.
    /// </summary>
    public static class DebugSkip
    {
        public static bool Pressed => Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame;
    }
}
