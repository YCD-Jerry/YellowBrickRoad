using UnityEditor;
using YBR.Core;

namespace YBR.EditorTools
{
    /// <summary>
    /// The player / developer switch (G-1). Editor only, so a build has no way in. Off, the achievements page shows what a
    /// player sees: only the chapter of an achievement not yet earned. On, it shows every name and line.
    /// </summary>
    public static class DevModeMenu
    {
        const string k_Menu = "YBR/Dev/Developer Mode (see every achievement)";

        [MenuItem(k_Menu)]
        static void Toggle() => GameSettings.DeveloperMode = !GameSettings.DeveloperMode;

        [MenuItem(k_Menu, true)]
        static bool Validate()
        {
            Menu.SetChecked(k_Menu, GameSettings.DeveloperMode);
            return true;
        }
    }
}
