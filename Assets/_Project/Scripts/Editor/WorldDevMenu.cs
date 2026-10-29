using UnityEditor;
using YBR.Core;

namespace YBR.EditorTools
{
    /// <summary>
    /// The big map's free-roam switch (<see cref="ChapterFlow.DevFreeRoam"/>): ticked, Dorothy may walk on into the
    /// next chapter before the story lets her (the editor's default); unticked, the seams stay shut until each
    /// chapter is done, as in a release build, so that can be tried in the editor.
    /// </summary>
    public static class WorldDevMenu
    {
        const string k_Path = "YBR/Dev/Free Roam Across Chapters";

        [MenuItem(k_Path)]
        static void Toggle() => ChapterFlow.DevFreeRoam = !ChapterFlow.DevFreeRoam;

        [MenuItem(k_Path, true)]
        static bool Check()
        {
            Menu.SetChecked(k_Path, ChapterFlow.DevFreeRoam);
            return true;
        }
    }
}
