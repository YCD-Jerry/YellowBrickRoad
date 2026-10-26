using UnityEngine.Localization;

namespace YBR.Core
{
    /// <summary>String table names and a shorthand for building LocalizedStrings in code.</summary>
    public static class Loc
    {
        public const string UI = "UI";
        public const string Ch0 = "Ch0";
        public const string Ch1 = "Ch1";

        public static LocalizedString Get(string table, string key) => new LocalizedString(table, key);
    }
}
