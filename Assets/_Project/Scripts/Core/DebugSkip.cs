namespace YBR.Core
{
    /// <summary>
    /// O passes the next step: a line, a narration page, or a "press F" that waits for the player. The official key (the user,
    /// 2026-11-10: it skips interactions too, so the settings show it and let it be changed): the action GameInput.StepSkip,
    /// saved with the other keys. The waits in StoryDirector, Ch0Director and Ch1Director and the Hud's scene skip all read it.
    /// Never while a menu has the game paused, nor in the frame it closed (GamePause), so a key pressed in a menu moves no story on.
    /// </summary>
    public static class DebugSkip
    {
        public static bool Pressed => !GamePause.IsPaused && GameInput.StepSkip.WasPressedThisFrame();
    }
}
