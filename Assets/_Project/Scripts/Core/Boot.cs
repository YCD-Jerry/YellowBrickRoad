using UnityEngine;
using YBR.UI;

namespace YBR.Core
{
    /// <summary>
    /// The first scene of a split web build, and only of that: nearly empty, so the first download holds the engine and little else, then the
    /// main menu comes from its pack under the loading screen (docs/WEB_PACKAGING.md, step 2). The scene is made by MenuBuilder.BuildBoot during
    /// the web build in the release clone and never committed; Windows, Steam and the editor start in the main menu as always, with no extra black.
    /// </summary>
    public class Boot : MonoBehaviour
    {
        public const string SceneName = "Boot";

        // Straight to the menu, not by ChapterFlow.Load: that marks the game as played, and a new player's first Start must still open the prologue.
        void Start() => LoadingScreen.LoadScene(ChapterFlow.MenuScene);
    }
}
