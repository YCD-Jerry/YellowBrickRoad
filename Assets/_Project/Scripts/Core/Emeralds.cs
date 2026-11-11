using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Core
{
    /// <summary>
    /// The emeralds she has collected (N-89, N-90, the user: 「比谁拿得多」): one for claiming each achievement on its page, one
    /// for each hidden in the world. Apart from the bag's four slots: there is no limit. Saved in PlayerPrefs with the rest of
    /// the progress; ids, not a bare count, so nothing can be had twice.
    /// </summary>
    public static class Emeralds
    {
        const string k_Claimed = "ybr.emerald.claimed", k_Found = "ybr.emerald.found";

        /// <summary>The ones hidden in the world, each at its own place in the count (index + 1 is its UI key emerald_order_N; WorldEmerald.Id).</summary>
        public static readonly string[] Hidden = { "ch0", "ch1", "ch2", "ch3", "ch4", "ch5", "ch6", "ch7", "ch6_screen" };

        static readonly HashSet<string> s_Claimed = new(), s_Found = new();
        static bool s_Loaded;

        /// <summary>Raised after one is added.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Claimed.Clear();
            s_Found.Clear();
            s_Loaded = false;
            Changed = null;
        }

        public static int Count
        {
            get
            {
                EnsureLoaded();
                return s_Claimed.Count + s_Found.Count;
            }
        }

        /// <summary>Reads what is saved (and gives the old achievements their emeralds) now.</summary>
        public static void Prepare() => EnsureLoaded();

        public static bool IsClaimed(string achievement)
        {
            EnsureLoaded();
            return s_Claimed.Contains(achievement);
        }

        /// <summary>
        /// An achievement's emerald, given the moment it is earned (N-181, the user: no more Claim button); false if it isn't earned or
        /// was given already. Anything earned before and never given is given at load (EnsureLoaded), without a sound.
        /// </summary>
        public static bool Claim(string achievement)
        {
            EnsureLoaded();
            if (!GameSettings.HasAchievement(achievement) || !s_Claimed.Add(achievement))
                return false;
            Store();
            PlayGainSound();
            return true;
        }

        /// <summary>The reward sound for every emerald gained: UI-EMERALD once the audio session has made it, UI-02 in its place until then.</summary>
        public const string k_GainSound = "UI-EMERALD", k_GainSoundStandIn = "UI-02";

        static void PlayGainSound()
        {
            string key = YBR.Audio.AudioDirector.Has(k_GainSound) ? k_GainSound : k_GainSoundStandIn;
            YBR.Audio.AudioDirector.PlayFlat(key, 0.7f);
        }

        public static bool IsFound(string id)
        {
            EnsureLoaded();
            return s_Found.Contains(id);
        }

        /// <summary>An emerald picked up in the world; false if it was found before.</summary>
        public static bool Find(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id) || !s_Found.Add(id))
                return false;
            Store();
            PlayGainSound();
            return true;
        }

        /// <summary>How many open the balloon (the user, 2026-11-11, third round: 20 of the 22 there are).</summary>
        public const int ForBalloon = 20;

        /// <summary>
        /// How many are still to be had for the balloon: ForBalloon less those she has, the stones hidden in the world and the achievements',
        /// counted id by id, since an old save may hold a dropped achievement's stone (bread_carried) that Count includes.
        /// </summary>
        public static int StillToFind
        {
            get
            {
                EnsureLoaded();
                int have = 0;
                foreach (var id in Hidden)
                    if (s_Found.Contains(id))
                        have++;
                foreach (var entry in Achievements.All)
                    if (s_Claimed.Contains(entry.Id))
                        have++;
                return Mathf.Max(0, ForBalloon - have);
            }
        }

        /// <summary>Every emerald there is: the balloon's button opens.</summary>
        public static bool AllFound => StillToFind == 0;

        /// <summary>Erase Data (ChapterFlow.EraseProgress).</summary>
        public static void Forget()
        {
            s_Loaded = true;
            s_Claimed.Clear();
            s_Found.Clear();
            Store();
        }

        static void EnsureLoaded()
        {
            if (s_Loaded)
                return;
            s_Loaded = true;
            s_Claimed.UnionWith(PlayerPrefs.GetString(k_Claimed, "").Split(',', StringSplitOptions.RemoveEmptyEntries));
            s_Found.UnionWith(PlayerPrefs.GetString(k_Found, "").Split(',', StringSplitOptions.RemoveEmptyEntries));
            // Earned on an older save and never claimed: given now (N-181).
            bool added = false;
            foreach (var entry in Achievements.All)
                if (GameSettings.HasAchievement(entry.Id) && s_Claimed.Add(entry.Id))
                    added = true;
            if (added)
                Store();
        }

        static void Store()
        {
            PlayerPrefs.SetString(k_Claimed, string.Join(",", s_Claimed));
            PlayerPrefs.SetString(k_Found, string.Join(",", s_Found));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
