using System.Text.RegularExpressions;

namespace YBR.UI
{
    /// <summary>
    /// Where a line may not break (G-3, the user's screenshot of "... across (press / F)"): a short bracketed
    /// aside such as "(press F)" or "（按 F）" stays in one piece, and the last two English words stay together, so
    /// no line ever starts with a lone word or a stray bracket.
    /// </summary>
    public static class LineBreaks
    {
        static readonly Regex k_Aside = new(@"[(（][^()（）<>]{1,20}[)）]");

        public static string Keep(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;
            string kept = k_Aside.Replace(value, "<nobr>$0</nobr>");
            if (kept.EndsWith("</nobr>"))
                return kept;
            int last = kept.LastIndexOf(' ');
            // Only between two plain words, never inside a tag;   is TMP's no-break space (a plain space if the font has none).
            if (last <= 0 || kept.IndexOf('>', last) >= 0 || kept.Length - last > 16)
                return kept;
            return kept.Substring(0, last) + " " + kept.Substring(last + 1);
        }
    }
}
