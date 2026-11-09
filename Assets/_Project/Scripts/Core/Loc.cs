using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace YBR.Core
{
    /// <summary>String table names and a shorthand for building LocalizedStrings in code.</summary>
    public static class Loc
    {
        public const string UI = "UI";
        public const string Ch0 = "Ch0";
        public const string Ch1 = "Ch1";

        /// <summary>Stands in for a line that isn't here yet where only its length matters: how long to show it.</summary>
        public static readonly string Unread = new string(' ', 40);

        /// <summary>The web can't wait for a load: asked to, it throws, and the coroutine or click that asked stops there.</summary>
        static bool CannotWait => Application.platform == RuntimePlatform.WebGLPlayer;

        public static LocalizedString Get(string table, string key) => new LocalizedString(table, key);

        /// <summary>
        /// Use this, never GetLocalizedString(). The words now if their table is here, as it is on the web once <see cref="LoadEveryTable"/> has finished.
        /// If not: elsewhere it waits, as GetLocalizedString() does; on the web it returns null, and asking has started the load.
        /// </summary>
        public static string TextNow(LocalizedString line)
        {
            var op = line.GetLocalizedStringAsync();
            if (op.IsDone)
                return op.Result;
            return CannotWait ? null : op.WaitForCompletion();
        }

        /// <summary>Runs <paramref name="then"/> once these tables are here: at once if they are, and always at once off the web. A table that failed counts as here.</summary>
        public static void WhenLoaded(Action then, params string[] tables)
        {
            foreach (var table in tables)
            {
                var op = LocalizationSettings.StringDatabase.GetTableAsync(table);
                if (CannotWait && !op.IsDone)
                {
                    op.Completed += _ => WhenLoaded(then, tables);
                    return;
                }
            }
            then();
        }

        /// <summary>
        /// On the web every table of the language comes at the start, and again after a change of language, which drops them all. They are under 0.14 MB
        /// and the game reads some of them without waiting. Elsewhere nothing changes.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LoadEveryTable()
        {
            if (!CannotWait || !LocalizationSettings.HasSettings)
                return;
            LocalizationSettings.SelectedLocaleChanged += _ => LocalizationSettings.StringDatabase.GetAllTables();
            LocalizationSettings.StringDatabase.GetAllTables();
        }
    }
}
