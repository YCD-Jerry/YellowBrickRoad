using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// What Dorothy carries (G-4, the user 2026-11-02: 「背包里头可以放下的东西不多」). Four slots, each item at most
    /// once, kept in PlayerPrefs with the rest of the progress, so it survives closing the game and moves between
    /// chapters by itself. Item ids: water_bucket, bread. An item's name and line are the UI table keys
    /// bag_&lt;id&gt; and bag_&lt;id&gt;_line; add a row to <see cref="Known"/> when a chapter gains one.
    /// </summary>
    public static class Bag
    {
        public const int Capacity = 4;

        public const string WaterBucket = "water_bucket";
        public const string Bread = "bread";

        /// <summary>Every item the game has, in the order the bag page shows them when picked up together.</summary>
        public static readonly string[] Known = { WaterBucket, Bread };

        const string k_Items = "ybr.bag";

        static readonly List<string> s_Items = new();
        static bool s_Loaded;

        /// <summary>Raised after the contents change (from Add or Remove, not when nothing happened).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Items.Clear();
            s_Loaded = false;
            Changed = null;
        }

        /// <summary>The items held, in the order they were picked up.</summary>
        public static IReadOnlyList<string> Items
        {
            get
            {
                EnsureLoaded();
                return s_Items;
            }
        }

        public static int Count => Items.Count;
        public static bool IsFull => Count >= Capacity;

        /// <summary>Puts an item in the bag; false if it is already there or the bag is full (the caller tells the player).</summary>
        public static bool Add(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id) || id.Contains(',') || s_Items.Contains(id) || s_Items.Count >= Capacity)
                return false;
            s_Items.Add(id);
            Store();
            Audio.AudioDirector.PlayFlat("UI-03", 0.5f);     // a small chime as it joins the bag (docs/audio/sfx_gaps_20261106.md; silent where the scene lacks the clip)
            return true;
        }

        public static bool Has(string id)
        {
            EnsureLoaded();
            return s_Items.Contains(id);
        }

        /// <summary>Takes an item out (used, poured, eaten); false if it wasn't there.</summary>
        public static bool Remove(string id)
        {
            EnsureLoaded();
            if (!s_Items.Remove(id))
                return false;
            Store();
            return true;
        }

        static void EnsureLoaded()
        {
            if (s_Loaded)
                return;
            s_Loaded = true;
            s_Items.Clear();
            foreach (string id in PlayerPrefs.GetString(k_Items, "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (!s_Items.Contains(id) && s_Items.Count < Capacity)
                    s_Items.Add(id);
        }

        /// <summary>Erase Data (ChapterFlow.EraseProgress).</summary>
        public static void Forget()
        {
            s_Loaded = true;
            s_Items.Clear();
            Store();
        }

        static void Store()
        {
            PlayerPrefs.SetString(k_Items, string.Join(",", s_Items));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
