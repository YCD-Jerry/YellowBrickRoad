using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>Which chapter the World opens at (docs/BIGMAP_DESIGN.md 3.4): set by the map before loading the World.</summary>
    public static class WorldStart
    {
        static int s_Requested;

        /// <summary>Open the World at this chapter next time it loads.</summary>
        public static void Request(int chapter) => s_Requested = chapter;

        /// <summary>The chapter asked for, else the saved one, else the first; asking again gives the default.</summary>
        public static int Consume()
        {
            int chapter = Peek();
            s_Requested = 0;
            return chapter;
        }

        /// <summary>The chapter <see cref="Consume"/> will give, without taking it (the loading screen fetches that tile before the World opens).</summary>
        public static int Peek() => Mathf.Clamp(s_Requested > 0 ? s_Requested : WorldSave.Load(), WorldLayout.First, WorldLayout.Last);
    }

    /// <summary>
    /// The big map's save (design 3.3): the chapter to resume at, never a spot inside one, since a chapter's
    /// story can't be resumed halfway. Chapter unlocks stay in GameSettings as before.
    /// </summary>
    public static class WorldSave
    {
        const string k_Chapter = "ybr.world.chapter";

        public static int Load() => PlayerPrefs.GetInt(k_Chapter, WorldLayout.First);

        /// <summary>Has the big map been played on this machine?</summary>
        public static bool Has => PlayerPrefs.HasKey(k_Chapter);

        /// <summary>Erase Data (ChapterFlow.EraseProgress).</summary>
        public static void Forget() => PlayerPrefs.DeleteKey(k_Chapter);

        public static void Store(int chapter)
        {
            PlayerPrefs.SetInt(k_Chapter, Mathf.Clamp(chapter, WorldLayout.First, WorldLayout.Last));
            PlayerPrefs.Save();
        }
    }
}
