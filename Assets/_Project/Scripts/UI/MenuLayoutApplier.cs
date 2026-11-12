using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// Puts one menu page's controls where MenuLayout.json says (N-215), so the layout is changed by editing a file (tools/menu_layout_editor),
    /// with no rebuild and no recompile. It sits on the page's sheet and finds each part by name. In the editor it follows the file while the
    /// game plays, a moment after each save; in a build it applies what was packed.
    ///   title:        the screen; x and y are fractions of it (y from the top), size in px at 1920 x 1080.
    ///   pause:        the 880 x 760 card; px from its top-left.
    ///   settings:     the book (1672 x 941); px from its top-left.
    ///   achievements: the 1800 x 1040 page; px from its top-left.
    /// </summary>
    public class MenuLayoutApplier : MonoBehaviour
    {
        [SerializeField] string m_Page = "title";

        public static readonly Vector2 PauseCard = new(880f, 760f);
        public static readonly Vector2 AchievementsPage = new(1800f, 1040f);

#if UNITY_EDITOR
        System.DateTime m_Stamp;
        float m_Next;
#endif

        public void Configure(string page)
        {
            m_Page = page;
            Apply();
        }

        void OnEnable() => Apply();

#if UNITY_EDITOR
        void Update()
        {
            if (Time.unscaledTime < m_Next)
                return;
            m_Next = Time.unscaledTime + 0.5f;
            var stamp = MenuLayoutData.FileStamp();
            if (stamp != m_Stamp)
                Apply();
        }
#endif

        public void Apply()
        {
#if UNITY_EDITOR
            m_Stamp = MenuLayoutData.FileStamp();
#endif
            var data = MenuLayoutData.Load();
            var page = data?.Page(m_Page);
            if (page == null)
                return;
            foreach (var item in page.items)
            {
                var rect = Find(item.id);
                if (rect == null)
                    continue;
                Put(rect, item);
            }
            if (m_Page == "achievements")
                ApplyRows(data.grid);
        }

        void Put(RectTransform rect, MenuItemBox item)
        {
            switch (m_Page)
            {
                case "title":
                    rect.anchorMin = rect.anchorMax = new Vector2(item.x, 1f - item.y);
                    rect.anchoredPosition = Vector2.zero;
                    break;
                case "pause":
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(item.x - PauseCard.x / 2f, PauseCard.y / 2f - item.y);
                    break;
                case "achievements":
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.anchoredPosition = new Vector2(item.x - AchievementsPage.x / 2f, -item.y);
                    break;
                default:      // settings: the book's own pixels from its top-left
                    rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(item.x, -item.y);
                    break;
            }
            rect.pivot = new Vector2(0.5f, 0.5f);
            // A slider's track is drawn at its first width, so a slider is only moved and scaled.
            if (item.w > 0f && item.h > 0f && !item.id.StartsWith("slider_"))
                rect.sizeDelta = new Vector2(item.w, item.h);
            rect.localScale = new Vector3(item.scale, item.scale, 1f);
            // A word button swells from its own scale, not from 1 (N-258).
            if (rect.TryGetComponent<HoverGrow>(out var grow))
                grow.Base = item.scale;
        }

        /// <summary>The achievements' rows: two columns read downward, the first column one more when the count is odd.</summary>
        void ApplyRows(MenuAchievementsGrid grid)
        {
            if (grid == null)
                return;
            var rows = new System.Collections.Generic.List<RectTransform>();
            foreach (Transform child in transform)
                if (child.name.StartsWith("Row ") && System.Array.Exists(YBR.Core.Achievements.All, entry => "Row " + entry.Id == child.name))
                    rows.Add((RectTransform)child);
            int perColumn = (rows.Count + 1) / 2;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                float x = i < perColumn ? grid.leftX : grid.rightX;
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
                row.pivot = new Vector2(0.5f, 0.5f);
                row.anchoredPosition = new Vector2(x - AchievementsPage.x / 2f, -(grid.firstY + i % Mathf.Max(1, perColumn) * grid.rowStep));
            }
        }

        RectTransform Find(string id)
        {
            string path = id switch
            {
                // title
                "logo" => "Column/Logo",
                "logoEn" => "Column/LogoEn",
                "subtitle" => "Column/Subtitle",
                "start" => "Column/Start",
                "achievements" => m_Page == "title" ? "Column/Achievements" : "Achievements",
                "settings" => m_Page == "title" ? "Column/Settings" : "Settings",
                "language" => "Language",
                // pause
                "title" => "Title",
                "ornament" => "Ornament",
                "resume" => "Resume",
                "toMap" => "ToMap",
                // achievements
                "count" => "Count",
                // settings (the book): ids are the names its parts were given
                "audio" => "Audio",
                "audio_rule" => "Audio rule",
                "settings_rule" => "Settings rule",
                "back" => "Back",
                "invert" => "Invert",
                _ => id.StartsWith("choice_") ? "Choice " + id.Substring(7) : id.StartsWith("slider_") ? "Slider " + id.Substring(7) : id,
            };
            if (m_Page == "settings" && id == "title")
                path = "Title";
            return transform.Find(path) as RectTransform;
        }
    }
}
