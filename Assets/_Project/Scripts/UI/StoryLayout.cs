using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// How story pages and title cards are set, in every language (the user, 2026-11-02: 「一切以玩家的观感为先」). The usual
    /// way of setting words over a picture: a protection gradient behind the words instead of a box; a measure of
    /// about 30 CJK characters or 70 Latin ones; one fixed size per language, so a long line never shrinks the type,
    /// it takes more lines; the divider and the gradient follow the block of text up, so nothing runs into anything;
    /// past four lines the text turns the page, at the end of a sentence. Pure layout, no story: D:/GameDev/_eval/card_layout_check.cs measures every page with these same calls.
    /// </summary>
    public static class StoryLayout
    {
        public const float BodySizeChinese = 40f, BodySizeEnglish = 36f;
        public const float MeasureChinese = 1240f, MeasureEnglish = 1300f;
        /// <summary>Lines on a page over a picture; a plain page has the room for twice as many.</summary>
        public const int MaxLinesIllustrated = 4, MaxLinesPlain = 9;
        /// <summary>Clear space between the divider's foot and the text's top.</summary>
        public const float DividerGap = 30f;
        public const float DividerWidth = 760f, DividerHeight = 98f;
        const float k_BodyLineSpacing = 22f;      // TMP's units: a little air, CJK needs it
        const float k_PageFoot = 132f;            // above the "continue" line
        const float k_SideMargin = 90f;
        const float k_ScrimOverText = 170f;       // how far the gradient fades out above the divider

        static Texture2D s_Scrim;

        /// <summary>
        /// A warm black that stays near full strength up to 60% of its height, then eases away to nothing:
        /// the words get a steady ground, whatever the painting does there.
        /// </summary>
        public static Texture2D Scrim
        {
            get
            {
                if (s_Scrim != null)
                    return s_Scrim;
                const int height = 256;
                s_Scrim = new Texture2D(4, height, TextureFormat.RGBA32, false) { name = "StoryScrim", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[4 * height];
                for (int y = 0; y < height; y++)
                {
                    float k = y / (height - 1f);
                    float alpha = 0.84f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, k)));
                    var colour = new Color32(12, 8, 6, (byte)(alpha * 255f));
                    for (int x = 0; x < 4; x++)
                        pixels[y * 4 + x] = colour;
                }
                s_Scrim.SetPixels32(pixels);
                s_Scrim.Apply(false, true);
                return s_Scrim;
            }
        }

        public static bool IsChinese(string text)
        {
            if (!string.IsNullOrEmpty(text))
                foreach (char c in text)
                    if (c >= 0x3000 && c <= 0x9FFF)
                        return true;
            return false;
        }

        /// <summary>A soft dark shadow under the letters, the second line of defence over a busy picture.</summary>
        public static void AddShadow(TMP_Text text)
        {
            var material = text.fontMaterial;     // the text's own copy
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.8f));
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.55f);
            material.SetFloat("_UnderlayDilate", 0.25f);
            material.SetFloat("_UnderlaySoftness", 0.55f);
            text.UpdateMeshPadding();
        }

        /// <summary>A wider, softer dark glow for small lines over a bright sky or sand: about 40% black, a few pixels of blur (N-233).</summary>
        public static void AddGlow(TMP_Text text)
        {
            var material = text.fontMaterial;
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            material.SetFloat("_UnderlayDilate", 1f);
            material.SetFloat("_UnderlaySoftness", 0.5f);
            // And a real dark outline round a slightly fuller face, so the letters hold their own against any ground: white on sand or
            // sky measured 1.4 to 1.8 : 1 with the glow alone; the outline is the fix (N-233, measured in docs/reviews/n233-fold-hint-20261107).
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", Color.black);
            material.SetFloat("_OutlineWidth", 0.25f);
            material.SetFloat("_OutlineSoftness", 0f);
            material.SetFloat("_FaceDilate", 0.2f);
            text.UpdateMeshPadding();
        }

        /// <summary>
        /// Sets `words` on a page: size and measure for its language, the block's height from the words, the divider above
        /// it, the gradient behind it. Returns the pages it takes, split at sentences; the first is already showing,
        /// the block keeps the tallest one's height so the divider stays put as they turn.
        /// </summary>
        public static string[] LayOutPage(TMP_Text body, RectTransform group, RectTransform divider, RectTransform scrim, bool illustrated, string words)
        {
            bool chinese = IsChinese(words);
            float measure = Measure(words, ((RectTransform)group.parent).rect.width);
            body.enableAutoSizing = false;
            body.fontSize = chinese ? BodySizeChinese : BodySizeEnglish;
            body.lineSpacing = k_BodyLineSpacing;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.alignment = TextAlignmentOptions.Top;
            body.overflowMode = TextOverflowModes.Overflow;

            // The real line height and the line count, at this size and measure.
            var rect = body.rectTransform;
            group.sizeDelta = new Vector2(measure, group.sizeDelta.y);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            int maxLines = illustrated ? MaxLinesIllustrated : MaxLinesPlain;
            var pages = SplitPages(body, words ?? string.Empty, measure, maxLines);
            float height = 0f;
            foreach (var page in pages)
                height = Mathf.Max(height, body.GetPreferredValues(page, measure, 0f).y);
            body.text = pages[0];

            float block = height + DividerGap + DividerHeight;
            group.pivot = new Vector2(0.5f, 0f);
            if (illustrated)
            {
                group.anchorMin = group.anchorMax = new Vector2(0.5f, 0f);
                group.anchoredPosition = new Vector2(0f, k_PageFoot);
            }
            else
            {
                group.anchorMin = group.anchorMax = new Vector2(0.5f, 0.5f);
                group.anchoredPosition = new Vector2(0f, -block / 2f);
            }
            group.sizeDelta = new Vector2(measure, height);
            if (divider != null)
            {
                divider.anchorMin = divider.anchorMax = new Vector2(0.5f, 1f);
                divider.pivot = new Vector2(0.5f, 0f);
                divider.sizeDelta = new Vector2(DividerWidth, DividerHeight);
                divider.anchoredPosition = new Vector2(0f, DividerGap);
            }
            if (scrim != null)
                SetScrim(scrim, k_PageFoot + block + k_ScrimOverText);

            return pages;
        }

        /// <summary>Lines `words` take at the body's current size.</summary>
        public static int CountLines(TMP_Text body, string words, float measure)
        {
            float one = body.GetPreferredValues("字", measure, 0f).y;
            float step = body.GetPreferredValues("字\n字", measure, 0f).y - one;
            return Mathf.Max(1, Mathf.RoundToInt((body.GetPreferredValues(words, measure, 0f).y - one) / step) + 1);
        }

        /// <summary>The widest a page's words may be, for this text on this canvas.</summary>
        public static float Measure(string words, float canvasWidth) =>
            Mathf.Min(IsChinese(words) ? MeasureChinese : MeasureEnglish, canvasWidth - 2f * k_SideMargin);

        /// <summary>
        /// Whole sentences to a page, as many as fit in `maxLines`. A sentence too long for a page alone is cut between words.
        /// </summary>
        static string[] SplitPages(TMP_Text body, string words, float measure, int maxLines)
        {
            if (CountLines(body, words, measure) <= maxLines)
                return new[] { words };
            var pages = new List<string>();
            string page = string.Empty;
            foreach (var sentence in Sentences(words))
            {
                string joined = page + sentence;
                if (page.Length > 0 && CountLines(body, joined.TrimEnd(), measure) > maxLines)
                {
                    pages.Add(page.TrimEnd());
                    joined = sentence;
                }
                // Longer than a page by itself: take off a page at a time at spaces (Chinese anywhere).
                while (CountLines(body, joined.TrimEnd(), measure) > maxLines)
                {
                    int cut = joined.Length;
                    while (cut > 1 && CountLines(body, joined.Substring(0, cut).TrimEnd(), measure) > maxLines)
                    {
                        int space = joined.LastIndexOf(' ', cut - 2);
                        cut = space > 0 ? space + 1 : cut - 1;
                    }
                    pages.Add(joined.Substring(0, cut).TrimEnd());
                    joined = joined.Substring(cut);
                }
                page = joined;
            }
            if (page.Trim().Length > 0)
                pages.Add(page.TrimEnd());
            return pages.ToArray();
        }

        /// <summary>The sentences of a text, each with its closing marks and the space after it.</summary>
        static IEnumerable<string> Sentences(string words)
        {
            int start = 0;
            for (int i = 0; i < words.Length; i++)
            {
                char c = words[i];
                if (c is not ('.' or '!' or '?' or '。' or '！' or '？' or '…'))
                    continue;
                int end = i + 1;
                while (end < words.Length && (words[end] is '.' or '…' or '"' or '\'' or '”' or '’' or '」' or ')' or '）'))
                    end++;
                bool latin = c is '.' or '!' or '?';
                if (latin && end < words.Length && words[end] != ' ' && words[end] != '\n')
                    continue;       // inside a word or a number
                while (end < words.Length && (words[end] == ' ' || words[end] == '\n'))
                    end++;
                yield return words.Substring(start, end - start);
                start = end;
                i = end - 1;
            }
            if (start < words.Length)
                yield return words.Substring(start);
        }

        /// <summary>The gradient across the foot of the screen (or down from its top), `height` tall.</summary>
        public static void SetScrim(RectTransform scrim, float height, bool fromTop = false)
        {
            scrim.anchorMin = new Vector2(0f, fromTop ? 1f : 0f);
            scrim.anchorMax = new Vector2(1f, fromTop ? 1f : 0f);
            scrim.pivot = new Vector2(0.5f, fromTop ? 1f : 0f);
            scrim.anchoredPosition = Vector2.zero;
            scrim.sizeDelta = new Vector2(0f, height);
            if (scrim.TryGetComponent<RawImage>(out var image))
            {
                image.texture = Scrim;
                image.uvRect = fromTop ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
            }
        }

        // ---- The chapter's title card ----

        public const float CardNameHeight = 180f, CardNameWidth = 1500f;
        public const float CardNumberHeight = 92f, CardNumberWidth = 900f;
        const float k_CardFoot = 96f;
        const float k_CardGap = 22f;
        const float k_CardTop = 40f;
        const float k_GlowShare = 0.13f;        // the light's radius, of the lettering's height

        /// <summary>Where one card's lettering goes and what lights it. By default: at the foot, centred, over the gradient, a dark light.</summary>
        public struct CardStyle
        {
            public bool AtTop;
            public bool AtMiddle;       // up and down the card's height
            public float CentreX;       // of the lettering, across the card's width, 0..1
            public float Scale;
            public Color Glow;
            public float ScrimAlpha;
            public float PaintingLight;     // the painting's brightness, all over
        }

        static readonly Color k_GlowDark = new(0.04f, 0.025f, 0.02f, 0.85f);
        static readonly Color k_GlowCream = new(1f, 0.96f, 0.84f, 0.92f);
        const float k_PrologueCardScale = 0.9f;

        public static CardStyle CardStyleFor(int chapter)
        {
            var style = new CardStyle { CentreX = 0.5f, Scale = 1f, Glow = k_GlowDark, ScrimAlpha = 1f, PaintingLight = 1f };
            if (chapter == 0)
            {
                // The user, N-67: no black shadow under the words, in the middle of the card.
                style.AtMiddle = true;
                style.Scale = k_PrologueCardScale;
                style.Glow = Color.clear;
                style.ScrimAlpha = 0f;
                style.PaintingLight = 0.8f;     // the whole dusk a little later, so the pewter letters stand off the sky with nothing under them
            }
            if (chapter == 1)
            {
                // The Munchkins: at the foot like the others, on the grass ART-218 v4 leaves under everyone's feet, in a cream light that lifts blue letters off the green; a little smaller, so the number stays under the witch's hem.
                style.Scale = 0.85f;
                style.Glow = k_GlowCream;
                style.ScrimAlpha = 0.35f;
            }
            return style;
        }

        /// <summary>
        /// The card's lettering, big, over its own gradient: the name, and the number above it, where this card's style says
        /// (at the foot of the painting unless the painting needs otherwise). Hosts are the lettering's parents, children of
        /// `title`, whose rect is set over that place here. Here as well as in the builder, for scenes built earlier.
        /// </summary>
        public static void LayOutCard(RectTransform title, RectTransform numberHost, RectTransform nameHost, ChoiceLettering number, ChoiceLettering name, RectTransform scrim, CardStyle style)
        {
            float nameHeight = CardNameHeight * style.Scale, numberHeight = CardNumberHeight * style.Scale;
            float block = nameHeight + k_CardGap + numberHeight;
            if (style.AtTop)
            {
                title.anchorMin = new Vector2(0f, 1f);
                title.anchorMax = Vector2.one;
                title.offsetMin = new Vector2(120f, -k_CardTop - block);
                title.offsetMax = new Vector2(-120f, -k_CardTop);
            }
            else
            {
                title.anchorMin = Vector2.zero;
                title.anchorMax = Vector2.one;
                float foot = style.AtMiddle ? (1080f - block) / 2f : k_CardFoot;
                title.offsetMin = new Vector2(120f, foot);
                title.offsetMax = new Vector2(-120f, -(1080f - foot - block));
            }
            foreach (var host in new[] { numberHost, nameHost })
            {
                host.anchorMin = host.anchorMax = new Vector2(style.CentreX, 0f);
                host.pivot = new Vector2(0.5f, 0.5f);
            }
            nameHost.anchoredPosition = new Vector2(0f, nameHeight / 2f);
            numberHost.anchoredPosition = new Vector2(0f, nameHeight + k_CardGap + numberHeight / 2f);
            number.SetSize(numberHeight, CardNumberWidth * style.Scale);
            name.SetSize(nameHeight, CardNameWidth * style.Scale);
            number.SetGlow(style.Glow, numberHeight * k_GlowShare);
            name.SetGlow(style.Glow, nameHeight * k_GlowShare);
            if (scrim == null)
                return;
            SetScrim(scrim, (style.AtTop ? k_CardTop : k_CardFoot) + block + k_ScrimOverText + 120f, style.AtTop);
            if (scrim.TryGetComponent<RawImage>(out var image))
                image.color = new Color(1f, 1f, 1f, style.ScrimAlpha);
        }

    }
}
