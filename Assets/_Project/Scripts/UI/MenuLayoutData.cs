using System;
using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// One placed thing on a menu page (N-215): its centre, its box, and a scale. What x and y count from depends on the page
    /// (see <see cref="MenuLayoutApplier"/>): the title page counts fractions of the screen, the others pixels on their own sheet.
    /// </summary>
    [Serializable]
    public class MenuItemBox
    {
        public string id;
        public float x, y, w, h, scale = 1f;
    }

    [Serializable]
    public class MenuPageData
    {
        public MenuItemBox[] items;
    }

    /// <summary>The achievements page's grid of rows, its row of stones and its ✕, which the page lays out itself from these.</summary>
    [Serializable]
    public class MenuAchievementsGrid
    {
        /// <summary>Centre of each of the two columns of rows, and of the first row, px from the page's top-left; rows stand rowStep apart.</summary>
        public float leftX = 450f, rightX = 1350f, firstY = 236f, rowStep = 100f;
        /// <summary>The row of emeralds hidden in the world: its centre line (px from the top of the page) and the pitch between stones.</summary>
        public float stonesY = 940f, stonesStep = 84f;
        /// <summary>The ✕: its centre's distance from the screen's top and right edges.</summary>
        public float closeFromTop = 76f, closeFromRight = 76f;
    }

    /// <summary>Everything the menu pages lay out (N-215). Read from Resources/MenuLayout.json; MenuLayoutDefault.json is the fallback.</summary>
    [Serializable]
    public class MenuLayoutData
    {
        public MenuPageData title, pause, settings, achievements;
        public MenuAchievementsGrid grid = new MenuAchievementsGrid();

        public const string LiveName = "MenuLayout";
        public const string DefaultName = "MenuLayoutDefault";
        const string k_LiveFile = "_Project/Resources/MenuLayout.json";

        /// <summary>The layout on disk now (the live file in the editor, the packed copy in a build), else the default.</summary>
        public static MenuLayoutData Load()
        {
            string json = null;
#if UNITY_EDITOR
            try
            {
                string path = System.IO.Path.Combine(Application.dataPath, k_LiveFile);
                if (System.IO.File.Exists(path))
                    json = System.IO.File.ReadAllText(path);
            }
            catch (Exception) { }
#endif
            var data = Parse(json);
            if (data == null)
                data = Parse(Resources.Load<TextAsset>(LiveName)?.text);
            if (data == null)
                data = Parse(Resources.Load<TextAsset>(DefaultName)?.text);
            return data;
        }

#if UNITY_EDITOR
        /// <summary>When the live file last changed, so a page can follow an edit made while the game plays.</summary>
        public static DateTime FileStamp()
        {
            try
            {
                string path = System.IO.Path.Combine(Application.dataPath, k_LiveFile);
                return System.IO.File.Exists(path) ? System.IO.File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }
#endif

        static MenuLayoutData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                var data = JsonUtility.FromJson<MenuLayoutData>(json);
                return data != null && data.title?.items != null && data.pause?.items != null && data.settings?.items != null && data.achievements?.items != null ? data : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public MenuPageData Page(string page) => page switch
        {
            "title" => title,
            "pause" => pause,
            "settings" => settings,
            "achievements" => achievements,
            _ => null,
        };
    }
}
