using UnityEngine;
using UnityEngine.SceneManagement;
using YBR.UI;
using YBR.WorldMap;

namespace YBR.Core
{
    /// <summary>
    /// Where the game goes between chapters (the user, 2026-10-28 evening, via the commander): a chapter's end
    /// opens the next chapter straight away, never the title or the map; the pause menu's Map opens the journey
    /// map itself; and the very first start goes straight into the prologue. Chapters 1-4 are the big map
    /// (docs/BIGMAP_DESIGN.md), opened as "World#N"; the others are their own scenes.
    /// </summary>
    public static class ChapterFlow
    {
        /// <summary>Chapter scenes in map order; empty until a chapter is built.</summary>
        public static readonly string[] Scenes = { "Ch0_Prologue", "Ch1_FirstDay", "Ch2_Scarecrow", "Ch3_TinWoodman", "Ch4_CowardlyLion", "Ch5_PoppyField", "Ch6_EmeraldCity", "", "" };

        /// <summary>
        /// Chapters 1-4 as one big map (the user, 2026-10-28 evening: 「把大地图做出来」). Off, each chapter is its
        /// own scene as before (rebuild the main menu after changing it).
        /// </summary>
        public static readonly bool UseWorld = true;

        public const string MenuScene = "MainMenu";
        const string k_Played = "ybr.played";

        const string k_FreeRoam = "ybr.dev.freeRoam";

        static bool s_OpenMap;
        static bool s_ColdStart;

        /// <summary>The journey map is open over a chapter (M in play): the chapter waits underneath, frozen.</summary>
        public static bool MapOverlayOpen { get; private set; }
        /// <summary>The chapter under the map overlay (its stop is the one picked when the map opens).</summary>
        public static int OverlayChapter { get; private set; }
        /// <summary>The overlay was opened on the achievements page (the pause menu's Achievements), not the map.</summary>
        public static bool OverlayAchievements { get; private set; }
        public static event System.Action MapOverlayClosed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_OpenMap = false;
            s_ColdStart = true;
            MapOverlayOpen = false;
            MapOverlayClosed = null;
        }

        // Started straight in a chapter (from the editor, or a test build): that is playing too, and no cold start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene()
        {
            if (SceneManager.GetActiveScene().name == MenuScene)
                return;
            s_ColdStart = false;
            MarkPlayed();
        }

        /// <summary>Has this player started the game before (a chapter opened, or one finished)? If not, the title is skipped.</summary>
        public static bool HasPlayed => PlayerPrefs.GetInt(k_Played, 0) == 1 || GameSettings.UnlockedChapter > 0 || WorldSave.Has;

        /// <summary>
        /// Is the main menu opening as the game starts (not on the way back from a chapter, the pause menu's Map,
        /// or a chapter's end)? Asked once. Only then, with nothing played before, does it go straight to the
        /// prologue (the user, 2026-10-29: 「我是第一次玩的时候才应该直接进入序章的吧」).
        /// </summary>
        public static bool TakeColdStart()
        {
            bool cold = s_ColdStart;
            s_ColdStart = false;
            return cold;
        }

        /// <summary>
        /// Walk on into the next chapter before this one's story is done (the commander, 2026-10-29). On in the
        /// editor and development builds, off in a release build: there each seam on the big map stays shut until
        /// the chapter before it is finished. YBR/Dev/Free Roam Across Chapters overrides it (saved per machine).
        /// </summary>
        public static bool DevFreeRoam
        {
            get
            {
                int set = PlayerPrefs.GetInt(k_FreeRoam, -1);
                return set < 0 ? Application.isEditor || Debug.isDebugBuild : set == 1;
            }
            set
            {
                PlayerPrefs.SetInt(k_FreeRoam, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static void MarkPlayed()
        {
            PlayerPrefs.SetInt(k_Played, 1);
            PlayerPrefs.Save();
        }

        public static bool Has(int chapter) => chapter >= 0 && chapter < Scenes.Length && !string.IsNullOrEmpty(Scenes[chapter]);

        /// <summary>What a stop on the map opens: a chapter's scene, or "World#N" for one on the big map.</summary>
        public static string Entry(int chapter) =>
            UseWorld && WorldLayout.Has(chapter) ? $"{WorldLayout.WorldScene}#{chapter}" : Scenes[chapter];

        /// <summary>Open a chapter at its start.</summary>
        public static void Open(int chapter)
        {
            if (!Has(chapter))
            {
                OpenMap();
                return;
            }
            Load(Entry(chapter));
        }

        /// <summary>Load a map entry ("World#N" opens the big map at chapter N).</summary>
        public static void Load(string entry)
        {
            // From the map over a frozen chapter, or the pause menu: the next scene starts unfrozen.
            MapOverlayOpen = false;
            Time.timeScale = 1f;
            GamePause.IsPaused = false;
            AudioListener.pause = false;
            s_ColdStart = false;
            MarkPlayed();
            int mark = entry.IndexOf('#');
            if (mark > 0 && int.TryParse(entry.Substring(mark + 1), out int chapter))
            {
                WorldStart.Request(chapter);
                entry = entry.Substring(0, mark);
            }
            LoadingScreen.LoadScene(entry);
        }

        /// <summary>A chapter is over: on to the next one's opening, or the map when there is no next one yet.</summary>
        public static void AfterChapter(int chapter) => Open(chapter + 1);

        /// <summary>The journey map itself (not the title page).</summary>
        public static void OpenMap()
        {
            s_OpenMap = true;
            s_ColdStart = false;
            LoadingScreen.LoadScene(MenuScene);
        }

        /// <summary>
        /// The journey map over the chapter being played (M, the user, 2026-10-30): the main menu's scene loaded
        /// on top, opening on its map; Esc, M or its Back button close it again and play goes on where it was.
        /// A stop picked on it opens that chapter as from the title. The caller freezes the game first.
        /// </summary>
        public static void OpenMapOverlay(bool achievements = false)
        {
            if (MapOverlayOpen)
                return;
            MapOverlayOpen = true;
            OverlayAchievements = achievements;
            string here = SceneManager.GetActiveScene().name;
            int index = System.Array.IndexOf(Scenes, here);
            OverlayChapter = here == WorldLayout.WorldScene ? WorldStory.Current : Mathf.Max(index, 0);
            SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Additive);
        }

        public static void CloseMapOverlay()
        {
            if (!MapOverlayOpen)
                return;
            MapOverlayOpen = false;
            var menu = SceneManager.GetSceneByName(MenuScene);
            if (menu.IsValid() && menu.isLoaded)
                SceneManager.UnloadSceneAsync(menu);
            MapOverlayClosed?.Invoke();
        }

        /// <summary>The main menu asks once whether to open on the map.</summary>
        public static bool TakeOpenMap()
        {
            bool open = s_OpenMap;
            s_OpenMap = false;
            return open;
        }
    }
}
