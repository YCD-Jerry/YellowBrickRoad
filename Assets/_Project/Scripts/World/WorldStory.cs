using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>
    /// Whose turn it is on the big map (docs/BIGMAP_DESIGN.md 3.1): one chapter plays at a time, in order.
    /// A chapter's director waits until the chapter before is done and Dorothy has crossed into its tile
    /// (or the World was started at it); finished chapters stay done when their tile comes back.
    /// </summary>
    public static class WorldStory
    {
        static readonly HashSet<int> s_Done = new();
        static readonly HashSet<int> s_OpenEarly = new();
        static int s_BegunBySeam = -1;

        /// <summary>The chapter the World was started at (from the map, or the save).</summary>
        public static int StartChapter { get; private set; } = WorldLayout.First;

        /// <summary>The chapter being played, or the next to be (the first one not done).</summary>
        public static int Current { get; private set; } = WorldLayout.First;

        /// <summary>A chapter began (its director's turn came).</summary>
        public static event Action<int> Began;
        /// <summary>A chapter ended.</summary>
        public static event Action<int> Completed;

        /// <summary>A new World, starting at `chapter`: the chapters before it count as done.</summary>
        public static void Reset(int chapter)
        {
            s_Done.Clear();
            s_OpenEarly.Clear();
            for (int n = WorldLayout.First; n < chapter; n++)
                s_Done.Add(n);
            StartChapter = chapter;
            Current = chapter;
            s_BegunBySeam = -1;
        }

        public static bool IsDone(int chapter) => s_Done.Contains(chapter);

        /// <summary>
        /// The seam after this chapter opens before it is done: its last steps are on the next tile's ground (N-100: Chapter 4 ends on the river bank, past
        /// its seam). Its director is still at work, so walking through ends nothing.
        /// </summary>
        public static void OpenSeam(int chapter) => s_OpenEarly.Add(chapter);

        /// <summary>The seam was opened by OpenSeam, and the chapter is still playing.</summary>
        public static bool StillPlayingPastSeam(int chapter) => s_OpenEarly.Contains(chapter) && !s_Done.Contains(chapter);

        /// <summary>The story lets her through the seam after this chapter.</summary>
        public static bool SeamOpen(int chapter) => s_Done.Contains(chapter) || s_OpenEarly.Contains(chapter);

        /// <summary>Whether there is another chapter on the map after this one.</summary>
        public static bool HasNext(int chapter) => WorldLayout.Has(chapter + 1);

        /// <summary>Has Dorothy crossed the seam into this chapter's stretch of the road?</summary>
        public static bool Crossed(int chapter, Vector3 player) =>
            player.z >= WorldLayout.EntryWorldZ(chapter) + 1.5f;

        /// <summary>The chapter may begin: it is next, its tile is ready, and she has come into it (or the World started here).</summary>
        public static bool IsTurn(int chapter, Vector3 player)
        {
            if (chapter != Current || IsDone(chapter))
                return false;
            var chunk = ChunkRoot.ForChapter(chapter);
            if (chunk == null || !chunk.Ready)
                return false;
            return chapter == StartChapter || Crossed(chapter, player);
        }

        /// <summary>The chapter's director has its turn. Walked into across a seam, it opens without going black.</summary>
        public static void Begin(int chapter)
        {
            if (chapter != StartChapter)
                s_BegunBySeam = chapter;
            Began?.Invoke(chapter);
        }

        /// <summary>The chapter was walked into across a seam (so its opening keeps the picture: title over the live view).</summary>
        public static bool BegunBySeam(int chapter) => s_BegunBySeam == chapter;

        /// <summary>
        /// A chapter whose tile has no working director yet (its session hasn't wired it for the map): it counts as
        /// done straight away, so the road and the chapters after it are open. Not saved.
        /// </summary>
        public static void Skip(int chapter)
        {
            s_Done.Add(chapter);
            while (IsDone(Current) && WorldLayout.Has(Current + 1))
                Current++;
        }

        public static void Complete(int chapter)
        {
            if (!s_Done.Add(chapter))
                return;
            if (chapter == Current)
                Current = chapter + 1;
            WorldSave.Store(Current);
            Completed?.Invoke(chapter);
        }
    }
}
