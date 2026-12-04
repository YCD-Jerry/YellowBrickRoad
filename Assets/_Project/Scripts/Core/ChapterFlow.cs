using UnityEngine;
using UnityEngine.SceneManagement;
using YBR.UI;
using YBR.WorldMap;

namespace YBR.Core
{
    /// <summary>
    /// Where the game goes between chapters (the user, 2026-10-28 evening, via the commander): a chapter's end
    /// opens the next chapter straight away, never the title or the map; the pause menu's Map opens the journey
    /// map itself; and Start Journey the very first time goes straight into the prologue (MainMenu). Chapters 1-4 are the big map
    /// (docs/BIGMAP_DESIGN.md), opened as "World#N"; the others are their own scenes.
    /// </summary>
    public static class ChapterFlow
    {
        /// <summary>Chapter scenes in map order; empty until a chapter is built.</summary>
        public static readonly string[] Scenes = { "Ch0_Prologue", "Ch1_FirstDay", "Ch2_Scarecrow", "Ch3_TinWoodman", "Ch4_CowardlyLion", "Ch5_PoppyField", "Ch6_EmeraldCity", "Ch7_WickedWitch", "Ch8_HomeAgain" };

        /// <summary>
        /// Chapters 1-4 as one big map (the user, 2026-10-28 evening: 「把大地图做出来」). Off, each chapter is its
        /// own scene as before (rebuild the main menu after changing it).
        /// </summary>
        public static readonly bool UseWorld = true;

        public const string MenuScene = "MainMenu";
        const string k_Played = "ybr.played";

        const string k_FreeRoam = "ybr.dev.freeRoam";

        static bool s_OpenMap, s_OpenAchievements;

        /// <summary>
        /// The balloon over the big map is under way (the reward for every emerald, docs/design/balloon_ride.md): the World opens for it and not
        /// for the story. Set by <see cref="OpenRide"/>, cleared by anything else that loads a scene.
        /// </summary>
        public static bool Riding { get; private set; }

        /// <summary>The scene the WorldStreamer opens on top of the World for a ride (BalloonRideBuilder).</summary>
        public const string RideScene = "BalloonRide";

        /// <summary>The Emerald City the ride rises from, its looks only (BalloonCityBuilder), opened beside the ride and let go at the clouds.</summary>
        public const string CityScene = "BalloonCity";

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
            s_OpenAchievements = false;
            Riding = false;
            MapOverlayOpen = false;
            MapOverlayClosed = null;
        }

        /// <summary>
        /// Into the balloon (the achievements page's button, once every emerald is had): the World, opened at the last chapter on the map,
        /// where the way begins, with the ride on top. Saves nothing: the story's place on the map stays as it was.
        /// </summary>
        public static void OpenRide()
        {
            Load($"{WorldLayout.WorldScene}#{WorldLayout.Last}");
            Riding = true;
        }

        /// <summary>The ride is over (its end, or O): back to the achievements page it was started from.</summary>
        public static void EndRide()
        {
            Riding = false;
            s_OpenAchievements = true;
            WorldWarmup.Release();
            LoadingScreen.LoadScene(MenuScene);
        }

        /// <summary>The main menu asks once whether to open on the achievements page (after a ride).</summary>
        public static bool TakeOpenAchievements()
        {
            bool open = s_OpenAchievements;
            s_OpenAchievements = false;
            return open;
        }

        // Started straight in a chapter (from the editor, or a test build): that is playing too.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene()
        {
            // A split web build starts in Boot, on its way to the menu: that isn't playing either (or a new player's Start would skip the prologue).
            string first = SceneManager.GetActiveScene().name;
            if (first == MenuScene || first == Boot.SceneName)
                return;
            MarkPlayed();
        }

        /// <summary>Has this player started the game before (a chapter opened, or one finished)? If not, Start Journey goes straight into the prologue.</summary>
        public static bool HasPlayed => PlayerPrefs.GetInt(k_Played, 0) == 1 || GameSettings.UnlockedChapter > 0 || WorldSave.Has;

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

        public static bool Has(int chapter) => chapter >= 0 && chapter < (TouchPreview.Enabled ? 2 : Scenes.Length)
            && !string.IsNullOrEmpty(Scenes[chapter]);

        /// <summary>What a stop on the map opens: a chapter's scene, or "World#N" for one on the big map.</summary>
        public static string Entry(int chapter) =>
            !TouchPreview.Enabled && UseWorld && WorldLayout.Has(chapter) ? $"{WorldLayout.WorldScene}#{chapter}" : Scenes[chapter];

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
            if (TouchPreview.Enabled && entry == $"{WorldLayout.WorldScene}#1")
                entry = Scenes[1];
            // From the map over a frozen chapter, or the pause menu: the next scene starts unfrozen.
            MapOverlayOpen = false;
            Riding = false;
            Time.timeScale = 1f;
            GamePause.IsPaused = false;
            AudioListener.pause = false;
            MarkPlayed();
            int mark = entry.IndexOf('#');
            if (mark > 0 && int.TryParse(entry.Substring(mark + 1), out int chapter))
            {
                WorldStart.Request(chapter);
                entry = entry.Substring(0, mark);
                WorldWarmup.Hurry();
            }
            else
                WorldWarmup.Release();
            LoadingScreen.LoadScene(entry);
        }

        /// <summary>
        /// Erase Data in the settings (N-121, the user): the saved chapter, achievements, emeralds, the bag and the map's progress go, and the game starts again from the
        /// main menu, its title page first, as if never played. Keys, volume, language, graphics, story skip and the developer switches are settings, and stay.
        /// </summary>
        public static void EraseProgress()
        {
            ForgetProgress();
            MapOverlayOpen = false;
            s_OpenMap = false;
            Time.timeScale = 1f;
            GamePause.IsPaused = false;
            AudioListener.pause = false;
            WorldWarmup.Release();
            MainMenu.ShowTitleNext();
            LoadingScreen.LoadScene(MenuScene);
        }

        /// <summary>The saved part of <see cref="EraseProgress"/>.</summary>
        const string k_MapHint = "ybr.hint.map";

        /// <summary>The word about M (N-284) has been shown, or M has been pressed: it is never needed again. A new key: nothing old changes meaning.</summary>
        public static void MapHintDone()
        {
            PlayerPrefs.SetInt(k_MapHint, 1);
            PlayerPrefs.Save();
        }

        public static bool MapHintWanted => PlayerPrefs.GetInt(k_MapHint, 0) == 0;

        public static void ForgetProgress()
        {
            GameSettings.ForgetProgress();
            Emeralds.Forget();
            Gameplay.Bag.Forget();
            WorldSave.Forget();
            PlayerPrefs.DeleteKey(k_Played);
            PlayerPrefs.DeleteKey("ybr.hint.lock");
            PlayerPrefs.DeleteKey(k_MapHint);
            PlayerPrefs.DeleteKey(MainMenu.BalloonShownKey);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// A chapter is over: on to the next one's opening, or the map when there is no next one yet. Coming on from the story, the next chapter
        /// starts from its beginning (N-215, the commander): its stage checkpoint, if one was left from an earlier play, is cleared first.
        /// The map and Continue don't come this way, and still go on from the saved stage.
        /// </summary>
        public static void AfterChapter(int chapter)
        {
            PlayerPrefs.DeleteKey(StageKey(chapter + 1));
            PlayerPrefs.Save();
            Open(chapter + 1);
        }

        /// <summary>Where a chapter keeps the stage it has reached (Chapters 7 and 8 so far: Ch7Director/Ch8Director.k_StageKey).</summary>
        public static string StageKey(int chapter) => $"ybr.ch{chapter}.stage";

        /// <summary>The journey map itself (not the title page).</summary>
        public static void OpenMap()
        {
            // The pause menu's Map during a ride: back to the achievements page the ride was started from.
            if (Riding)
            {
                EndRide();
                return;
            }
            s_OpenMap = true;
            WorldWarmup.Release();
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
            UiCue.Play(UiCue.MapOpen);     // two soft notes rising
            string here = SceneManager.GetActiveScene().name;
            int index = System.Array.IndexOf(Scenes, here);
            OverlayChapter = here == WorldLayout.WorldScene ? WorldStory.Current : Mathf.Max(index, 0);
            WorldWarmup.Hurry();
            // From its pack in a split web build; if that can't be had, the chapter is unfrozen as if the map had been closed.
            ContentGate.OpenAdditive(MenuScene).WhenFailed(CloseMapOverlay);
        }

        public static void CloseMapOverlay()
        {
            if (!MapOverlayOpen)
                return;
            MapOverlayOpen = false;
            UiCue.Play(UiCue.MapClose);     // the same two falling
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
