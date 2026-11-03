using UnityEditor;
using UnityEngine;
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
        const string k_Reset = "YBR/Dev/Reset Progress (play as for the first time)";

        [MenuItem(k_Menu)]
        static void Toggle() => GameSettings.DeveloperMode = !GameSettings.DeveloperMode;

        [MenuItem(k_Menu, true)]
        static bool Validate()
        {
            Menu.SetChecked(k_Menu, GameSettings.DeveloperMode);
            return true;
        }

        /// <summary>
        /// Forgets all progress, the settings stay: pressing Play in the main menu scene is then a first play (N-3). Every
        /// chapter stays open on the map in the editor (GameSettings.AllChaptersOpen). Starting Play in any other scene counts as having played.
        /// </summary>
        [MenuItem(k_Reset)]
        static void ResetProgress()
        {
            foreach (var key in new[] { "ybr.played", "ybr.unlocked", "ybr.world.chapter", "ybr.bag" })
                PlayerPrefs.DeleteKey(key);
            foreach (var achievement in Achievements.All)
                PlayerPrefs.DeleteKey("ybr.ach." + achievement.Id);
            PlayerPrefs.Save();
            GameSettings.UnlockedChapter = 0;
        }

        [MenuItem(k_Reset, true)]
        static bool CanReset() => !EditorApplication.isPlaying;
    }
}
