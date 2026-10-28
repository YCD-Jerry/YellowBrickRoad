using UnityEngine;
using UnityEngine.SceneManagement;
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

        static bool s_OpenMap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_OpenMap = false;

        /// <summary>Has this player started the game before (a chapter opened, or one finished)? If not, the title is skipped.</summary>
        public static bool HasPlayed => PlayerPrefs.GetInt(k_Played, 0) == 1 || GameSettings.UnlockedChapter > 0;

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
            PlayerPrefs.SetInt(k_Played, 1);
            PlayerPrefs.Save();
            int mark = entry.IndexOf('#');
            if (mark > 0 && int.TryParse(entry.Substring(mark + 1), out int chapter))
            {
                WorldStart.Request(chapter);
                entry = entry.Substring(0, mark);
            }
            SceneManager.LoadScene(entry);
        }

        /// <summary>A chapter is over: on to the next one's opening, or the map when there is no next one yet.</summary>
        public static void AfterChapter(int chapter) => Open(chapter + 1);

        /// <summary>The journey map itself (not the title page).</summary>
        public static void OpenMap()
        {
            s_OpenMap = true;
            SceneManager.LoadScene(MenuScene);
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
