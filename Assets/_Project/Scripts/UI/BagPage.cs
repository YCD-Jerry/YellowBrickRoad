using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// The bag (G-4, the user 2026-11-02: no emerald lettering here; 「好像我们玩家在读一本书」): the settings' open book
    /// with the book's ink type, the heading and a line on the left page, four rows on the right. B opens it (PauseMenu);
    /// B, Esc or Back closes it. Made at run time from the scene's settings book, so every chapter has it without
    /// rebuilding its scene. The icons are plain ink placeholders drawn in code until the real ones are ordered.
    /// </summary>
    public class BagPage : MonoBehaviour
    {
        const float k_FadeIn = 0.3f;
        const float k_FirstRow = 255f, k_RowPitch = 165f;
        static readonly Color k_Ink = new(0.22f, 0.12f, 0.065f);

        class Row
        {
            public RawImage Icon;
            public LocalizedTMP Name;
            public LocalizedTMP Line;
            public LocalizedTMP Use;
            public float Y;
        }

        CanvasGroup m_Group;
        LocalizedTMP m_Count;
        LocalizedTMP m_EmeraldCount;
        LoadingCrystal m_Emerald;
        readonly List<Row> m_Rows = new();
        Button m_Back;
        float m_ShownAt = -1f;
        TMP_FontAsset m_Font;
        RectTransform m_Card;
        Action m_Close;

        /// <summary>Builds the page beside the settings page; <paramref name="close"/> is what Back does.</summary>
        public static BagPage Create(SettingsPanel settings, Transform parent, Action close)
        {
            var root = new GameObject("BagPage", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var page = root.AddComponent<BagPage>();
            page.Build(settings, close);
            return page;
        }

        void Build(SettingsPanel settings, Action close)
        {
            m_Close = close;
            m_Group = gameObject.AddComponent<CanvasGroup>();
            m_Card = new GameObject("BagCard", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Card.SetParent(transform, false);
            m_Card.anchorMin = m_Card.anchorMax = m_Card.pivot = new Vector2(0.5f, 0.5f);
            m_Card.sizeDelta = BookSettingsLayout.DesignSize;
            m_Card.gameObject.AddComponent<BookSettingsLayout>();

            var from = settings.transform;
            var book = from.Find("Book");
            if (book != null)
                Instantiate(book.gameObject, m_Card).name = "Book";
            var title = from.Find("Title");
            m_Font = title != null && title.TryGetComponent<TMP_Text>(out var ink) ? ink.font : from.GetComponentInChildren<TMP_Text>(true).font;

            // Left page: the heading and rule where the settings book has them, a line of the book's own voice, the count.
            var heading = Label("Title", new Vector2(450f, 145f), new Vector2(520f, 180f), 90f, TextAlignmentOptions.Midline);
            heading.Set(Loc.Get(Loc.UI, "bag_title"));
            Rule(new Vector2(450f, 225f), new Vector2(510f, 1.5f));
            var intro = Label("Intro", new Vector2(450f, 390f), new Vector2(500f, 240f), 40f, TextAlignmentOptions.TopLeft);
            intro.Text.textWrappingMode = TextWrappingModes.Normal;
            intro.Text.lineSpacing = 12f;
            intro.Set(Loc.Get(Loc.UI, "bag_intro"));
            m_Count = Label("Count", new Vector2(450f, 660f), new Vector2(500f, 60f), 36f, TextAlignmentOptions.MidlineLeft);

            // Under it the emeralds (N-89, N-90), which take no slot: the loading screen's stone, and how many.
            var stone = new GameObject("Emerald", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(stone, new Vector2(245f, 585f), new Vector2(90f, 80f));
            m_Emerald = stone.gameObject.AddComponent<LoadingCrystal>();
            m_Emerald.Still = true;
            m_Emerald.Unit = 26f;
            m_Emerald.raycastTarget = false;
            m_EmeraldCount = Label("EmeraldCount", new Vector2(515f, 585f), new Vector2(420f, 60f), 36f, TextAlignmentOptions.MidlineLeft);

            // Right page: one row a slot.
            for (int i = 0; i < Bag.Capacity; i++)
                m_Rows.Add(MakeRow(k_FirstRow + i * k_RowPitch));

            var back = from.Find("Back");
            if (back != null)
            {
                var copy = Instantiate(back.gameObject, m_Card);
                copy.name = "Back";
                m_Back = copy.GetComponent<Button>();
                m_Back.onClick.AddListener(() => close());
            }
            SetVisible(false);
            Emeralds.Changed += RefreshEmeralds;
        }

        void OnDestroy() => Emeralds.Changed -= RefreshEmeralds;

        Row MakeRow(float y)
        {
            var row = new Row { Y = y };
            var iconRect = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(iconRect, new Vector2(930f, y), new Vector2(100f, 100f));
            row.Icon = iconRect.gameObject.AddComponent<RawImage>();
            row.Icon.raycastTarget = false;
            row.Name = Label("Name", new Vector2(1260f, y - 26f), new Vector2(520f, 60f), 46f, TextAlignmentOptions.MidlineLeft);
            row.Name.Text.enableAutoSizing = true;
            row.Name.Text.fontSizeMin = 30f;
            row.Name.Text.fontSizeMax = 46f;
            row.Line = Label("Line", new Vector2(1260f, y + 32f), new Vector2(520f, 48f), 28f, TextAlignmentOptions.TopLeft);
            row.Line.Text.enableAutoSizing = true;
            row.Line.Text.fontSizeMin = 22f;
            row.Line.Text.fontSizeMax = 28f;
            // Only the pail has a use (N-170). A word, no plate; it swells a little under the pointer, as the menu's words do.
            row.Use = Label("Use", new Vector2(1520f, y - 26f), new Vector2(120f, 60f), 36f, TextAlignmentOptions.Midline);
            row.Use.Text.raycastTarget = true;
            row.Use.Set(Loc.Get(Loc.UI, "bag_use"));
            var use = row.Use.gameObject.AddComponent<Button>();
            use.transition = Selectable.Transition.None;
            use.onClick.AddListener(() => UseWater(row));
            row.Use.gameObject.AddComponent<SwellsUnderPointer>();
            row.Use.gameObject.SetActive(false);
            return row;
        }

        void Place(RectTransform rect, Vector2 point, Vector2 size)
        {
            rect.SetParent(m_Card, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(point.x, -point.y);
            rect.sizeDelta = size;
        }

        LocalizedTMP Label(string name, Vector2 point, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            Place(rect, point, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = m_Font;
            text.fontSize = fontSize;
            text.color = k_Ink;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return rect.gameObject.AddComponent<LocalizedTMP>();
        }

        void Rule(Vector2 point, Vector2 size)
        {
            var rect = new GameObject("Rule", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(rect, point, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = k_Ink;
            image.raycastTarget = false;
        }

        void UseWater(Row row)
        {
            switch (BattleBag.UseWater())
            {
                case BattleBag.WaterUse.Thrown:
                    m_Close();
                    break;
                case BattleBag.WaterUse.TooFar:
                    row.Line.Set(Loc.Get(Loc.UI, "bag_water_too_far"));
                    break;
                default:
                    row.Line.Set(Loc.Get(Loc.UI, "bag_water_later"));
                    break;
            }
        }

        public void Show()
        {
            Refresh();
            SetVisible(true);
            m_ShownAt = Time.unscaledTime;
            m_Group.alpha = 0f;
            if (m_Back != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(m_Back.gameObject);
        }

        public void Hide()
        {
            m_ShownAt = -1f;
            SetVisible(false);
        }

        void SetVisible(bool visible)
        {
            m_Group.alpha = visible ? 1f : 0f;
            m_Group.blocksRaycasts = m_Group.interactable = visible;
        }

        void Update()
        {
            if (m_ShownAt < 0f)
                return;
            float k = Mathf.Clamp01((Time.unscaledTime - m_ShownAt) / k_FadeIn);
            m_Group.alpha = 1f - (1f - k) * (1f - k) * (1f - k);    // ease out, as the page settles
            if (k >= 1f)
                m_ShownAt = -1f;
        }

        void Refresh()
        {
            var items = Bag.Items;
            for (int i = 0; i < m_Rows.Count; i++)
            {
                var row = m_Rows[i];
                bool held = i < items.Count;
                string id = held ? items[i] : null;
                row.Icon.texture = BagIcons.Get(id);
                row.Icon.color = new Color(k_Ink.r, k_Ink.g, k_Ink.b, held ? 1f : 0.3f);
                row.Name.Set(Loc.Get(Loc.UI, held ? "bag_" + id : "bag_empty"));
                row.Name.Text.alpha = held ? 1f : 0.45f;
                // An empty row has one line: level with its ring, not above it.
                ((RectTransform)row.Name.transform).anchoredPosition = new Vector2(1260f, -(held ? row.Y - 26f : row.Y));
                row.Use.gameObject.SetActive(id == Bag.WaterBucket);
                if (held)
                    row.Line.Set(Loc.Get(Loc.UI, "bag_" + id + "_line"));
                else
                    row.Line.Clear();
            }
            int count = items.Count, all = Bag.Capacity;
            m_Count.Set(Loc.Get(Loc.UI, "bag_count"), s => string.Format(s, count, all));
            RefreshEmeralds();
        }

        void RefreshEmeralds()
        {
            int emeralds = Emeralds.Count;
            m_EmeraldCount.Set(Loc.Get(Loc.UI, "bag_emeralds"), s => string.Format(s, emeralds));
            m_Emerald.color = Color.white;
            m_Emerald.SetVerticesDirty();
        }
    }

    /// <summary>A word that swells a little under the pointer. Unscaled: the bag is open while the game is paused.</summary>
    public class SwellsUnderPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        float m_Target = 1f;

        public void OnPointerEnter(PointerEventData _) => m_Target = 1.12f;
        public void OnPointerExit(PointerEventData _) => m_Target = 1f;
        void OnDisable() => m_Target = 1f;

        void Update()
        {
            float scale = Mathf.MoveTowards(transform.localScale.x, m_Target, Time.unscaledDeltaTime * 1.5f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>Placeholder ink icons, drawn once from a few strokes: a bucket, a loaf, an empty ring. Replaced when real icons arrive.</summary>
    public static class BagIcons
    {
        const int k_Size = 128;
        static readonly Dictionary<string, Texture2D> s_Cache = new();

        public static Texture2D Get(string id)
        {
            string key = id ?? "";
            if (s_Cache.TryGetValue(key, out var texture) && texture != null)
                return texture;
            texture = Draw(id == Bag.WaterBucket ? Bucket() : id == Bag.Bread ? Loaf() : Ring(0.34f));
            s_Cache[key] = texture;
            return texture;
        }

        static List<Vector2[]> Bucket()
        {
            var strokes = new List<Vector2[]>
            {
                new[] { V(0.24f, 0.58f), V(0.32f, 0.14f), V(0.68f, 0.14f), V(0.76f, 0.58f), V(0.24f, 0.58f) },
            };
            var handle = new Vector2[17];
            for (int i = 0; i < handle.Length; i++)
            {
                float a = Mathf.PI * i / (handle.Length - 1);
                handle[i] = V(0.5f + 0.26f * Mathf.Cos(a), 0.58f + 0.3f * Mathf.Sin(a));
            }
            strokes.Add(handle);
            return strokes;
        }

        static List<Vector2[]> Loaf()
        {
            var outline = new Vector2[33];
            for (int i = 0; i < outline.Length; i++)
            {
                float a = Mathf.PI * 2f * i / (outline.Length - 1);
                outline[i] = V(0.5f + 0.38f * Mathf.Cos(a), 0.5f + 0.24f * Mathf.Sin(a));
            }
            return new List<Vector2[]>
            {
                outline,
                new[] { V(0.34f, 0.38f), V(0.4f, 0.62f) },
                new[] { V(0.47f, 0.36f), V(0.53f, 0.64f) },
                new[] { V(0.6f, 0.38f), V(0.66f, 0.62f) },
            };
        }

        static List<Vector2[]> Ring(float radius)
        {
            var ring = new Vector2[41];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = Mathf.PI * 2f * i / (ring.Length - 1);
                ring[i] = V(0.5f + radius * Mathf.Cos(a), 0.5f + radius * Mathf.Sin(a));
            }
            return new List<Vector2[]> { ring };
        }

        static Vector2 V(float x, float y) => new(x, y);

        static Texture2D Draw(List<Vector2[]> strokes)
        {
            const float width = 0.022f, soft = 0.012f;
            var pixels = new Color32[k_Size * k_Size];
            for (int y = 0; y < k_Size; y++)
            for (int x = 0; x < k_Size; x++)
            {
                var p = new Vector2((x + 0.5f) / k_Size, (y + 0.5f) / k_Size);
                float nearest = float.MaxValue;
                foreach (var stroke in strokes)
                    for (int i = 0; i + 1 < stroke.Length; i++)
                        nearest = Mathf.Min(nearest, ToSegment(p, stroke[i], stroke[i + 1]));
                byte alpha = (byte)(255f * (1f - Mathf.SmoothStep(0f, 1f, (nearest - width) / soft)));
                pixels[y * k_Size + x] = new Color32(255, 255, 255, alpha);
            }
            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
