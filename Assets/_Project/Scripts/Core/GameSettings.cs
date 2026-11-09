using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace YBR.Core
{
    /// <summary>
    /// The player's settings and progress (PRD 4.7, 4.8), kept in PlayerPrefs, which a web build stores
    /// in the browser's IndexedDB. Loaded and applied once at startup; menus change a value, then call
    /// <see cref="Apply"/> and <see cref="Save"/>.
    /// </summary>
    public static class GameSettings
    {
        public const int ChapterCount = 9;     // chapters 0-8 on the journey map (PRD 5)

        const string k_Language = "ybr.language";
        const string k_Master = "ybr.master";
        const string k_Music = "ybr.music";
        const string k_Sfx = "ybr.sfx";
        const string k_LookSpeed = "ybr.lookSpeed";
        const string k_InvertY = "ybr.invertY";
        const string k_Quality = "ybr.quality";
        const string k_Unlocked = "ybr.unlocked";
        const string k_StorySkip = "ybr.storySkip";

        public static readonly string[] Languages = { "zh-Hans", "en" };

        /// <summary>Locale code, or empty to keep the Localization package's own choice.</summary>
        public static string Language = "";
        public static float Master = 1f;
        public static float Music = 0.8f;
        public static float Sfx = 1f;
        /// <summary>Multiplier on the camera's own look speed, 0.25-2.</summary>
        public static float LookSpeed = 1f;
        public static bool InvertY;
        /// <summary>0 smooth (the lighter quality level), 1 detailed (the heaviest).</summary>
        public static int Quality = 1;
        /// <summary>Highest chapter that can be entered; chapter 0 always can.</summary>
        public static int UnlockedChapter;
        /// <summary>Story skip mode (I, the user 2026-10-31): every scene passes behind black, only walking and F are left.</summary>
        public static bool StorySkip;

        /// <summary>
        /// Developer mode (G-1, the user 2026-11-02): the achievements page shows every name and line; in player mode, the
        /// default, an achievement not yet earned shows only its chapter. The switch is YBR/Dev/Developer Mode, in the
        /// editor only: a build is always in player mode and has no way in.
        /// </summary>
#if UNITY_EDITOR
        public static bool DeveloperMode
        {
            get => PlayerPrefs.GetInt("ybr.dev.mode", 0) == 1;
            set => PlayerPrefs.SetInt("ybr.dev.mode", value ? 1 : 0);
        }
#else
        public static bool DeveloperMode => false;
#endif

        /// <summary>
        /// Every chapter on the map can be entered without finishing the ones before it (the user, 2026-10-27): in the
        /// editor and development builds, whichever mode the achievements page is in. A release build unlocks them in order.
        /// </summary>
        public static bool AllChaptersOpen => Application.isEditor || Debug.isDebugBuild;

        /// <summary>Raised after <see cref="Apply"/>, so open screens can refresh.</summary>
        public static event Action Changed;

        static bool s_Loaded;

        // Before the first scene wakes: menus read the saved values in Awake / OnEnable.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Load();
            Apply();
        }

        public static void Load()
        {
            Language = PlayerPrefs.GetString(k_Language, "");
            if (string.IsNullOrEmpty(Language))
                Language = FromSystem();
            Master = PlayerPrefs.GetFloat(k_Master, 1f);
            Music = PlayerPrefs.GetFloat(k_Music, 0.8f);
            Sfx = PlayerPrefs.GetFloat(k_Sfx, 1f);
            LookSpeed = PlayerPrefs.GetFloat(k_LookSpeed, 1f);
            InvertY = PlayerPrefs.GetInt(k_InvertY, 0) == 1;
            // Until the player picks, keep the platform's own default (the web build starts on the lighter level).
            Quality = PlayerPrefs.GetInt(k_Quality, QualitySettings.GetQualityLevel() == 0 ? 0 : 1);
            UnlockedChapter = Mathf.Clamp(PlayerPrefs.GetInt(k_Unlocked, 0), 0, ChapterCount - 1);
            StorySkip = PlayerPrefs.GetInt(k_StorySkip, 0) == 1;
            s_Loaded = true;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(k_Language, Language);
            PlayerPrefs.SetFloat(k_Master, Master);
            PlayerPrefs.SetFloat(k_Music, Music);
            PlayerPrefs.SetFloat(k_Sfx, Sfx);
            PlayerPrefs.SetFloat(k_LookSpeed, LookSpeed);
            PlayerPrefs.SetInt(k_InvertY, InvertY ? 1 : 0);
            PlayerPrefs.SetInt(k_Quality, Quality);
            PlayerPrefs.SetInt(k_Unlocked, UnlockedChapter);
            PlayerPrefs.SetInt(k_StorySkip, StorySkip ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            if (!s_Loaded)
                Load();
            AudioListener.volume = Master;
            int level = Mathf.Clamp(Quality == 0 ? 0 : QualitySettings.names.Length - 1, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != level)
                QualitySettings.SetQualityLevel(level, true);
            ApplyLanguage();
            Changed?.Invoke();
        }

        /// <summary>Unlocks an achievement; true only the first time (it is saved).</summary>
        public static bool UnlockAchievement(string id)
        {
            string key = "ybr.ach." + id;
            if (PlayerPrefs.GetInt(key, 0) == 1)
                return false;
            Emeralds.Prepare();     // loaded (and the old ones backfilled) before this one is saved, so this one still counts as new
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            Emeralds.Claim(id);     // an emerald with each achievement, at once (N-181)
            return true;
        }

        public static bool HasAchievement(string id) => PlayerPrefs.GetInt("ybr.ach." + id, 0) == 1;

        /// <summary>Erase Data (ChapterFlow.EraseProgress): the map's progress and the achievements. The settings stay.</summary>
        public static void ForgetProgress()
        {
            if (!s_Loaded)
                Load();
            UnlockedChapter = 0;
            foreach (var entry in Achievements.All)
                PlayerPrefs.DeleteKey("ybr.ach." + entry.Id);
            Save();
        }

        /// <summary>Finishing a chapter opens the next one on the map.</summary>
        public static void CompleteChapter(int chapter)
        {
            UnlockedChapter = Mathf.Clamp(Mathf.Max(UnlockedChapter, chapter + 1), 0, ChapterCount - 1);
            Save();
        }

        /// <summary>The language in use now (the saved one, else whatever the package picked).</summary>
        public static string CurrentLanguage()
        {
            if (!string.IsNullOrEmpty(Language))
                return Language;
            // SelectedLocale waits for the package to finish, and the web cannot wait: it throws, and whatever was
            // starting up (the main menu, once: a black screen) stops there. Playing, read it only when it is ready.
            bool ready = LocalizationSettings.HasSettings && (!Application.isPlaying || LocalizationSettings.InitializationOperation.IsDone);
            var locale = ready ? LocalizationSettings.SelectedLocale : null;
            return locale != null ? locale.Identifier.Code : Languages[0];
        }

        /// <summary>Is the game in English now? Safe at any moment, the first frame on the web included: use this, never SelectedLocale.</summary>
        public static bool IsEnglish => CurrentLanguage().StartsWith("en");

        /// <summary>Nobody has chosen yet: what the browser or the system speaks (N-124). Chinese of any kind is the Chinese we have, anything else English. On the web Unity reads the browser's language.</summary>
        static string FromSystem() =>
            Application.systemLanguage is SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional ? "zh-Hans" : "en";

        static void ApplyLanguage()
        {
            if (string.IsNullOrEmpty(Language) || !LocalizationSettings.HasSettings)
                return;
            var init = LocalizationSettings.InitializationOperation;
            if (init.IsDone)
                SelectLocale();
            else
                init.Completed += _ => SelectLocale();
        }

        static void SelectLocale()
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(Language));
            if (locale != null && LocalizationSettings.SelectedLocale != locale)
                LocalizationSettings.SelectedLocale = locale;
        }
    }

    /// <summary>Whether the in-game menu has the game paused; gameplay input ignores the player meanwhile.</summary>
    public static class GamePause
    {
        static bool s_Paused;
        static int s_ResumedFrame = -1;

        /// <summary>
        /// Still true for the rest of the frame the menu closes in: the Esc or Enter that closed it is not also a skip or a
        /// next line for whatever runs after it in that frame (N-30).
        /// </summary>
        public static bool IsPaused
        {
            get => s_Paused || Time.frameCount == s_ResumedFrame;
            set
            {
                if (s_Paused && !value)
                    s_ResumedFrame = Time.frameCount;
                s_Paused = value;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Paused = false;
            s_ResumedFrame = -1;
        }
    }
}
