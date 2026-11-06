using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YBR.Core;
using YBR.UI;
using static YBR.EditorTools.MenuUi;

namespace YBR.EditorTools
{
    /// <summary>
    /// Generates the main menu scene (PRD 4.8), modelled on littleprince.dev: a title page over Codex's
    /// prologue painting (ART-062), a journey map on old paper with one round stop per chapter joined
    /// by a dotted road, and the settings page. Also builds the in-game menu for chapter scenes.
    /// Never hand-edit the scene: change this and run "YBR/Build/Main Menu".
    /// </summary>
    public static class MenuBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        public const string SceneName = "MainMenu";

        /// <summary>Chapter scenes in map order; empty until a chapter is built.</summary>
        static readonly string[] k_ChapterScenes = ChapterFlow.Scenes;

        /// <summary>
        /// Chapters 1-4 as one big map (docs/BIGMAP_DESIGN.md): the map's stops open the World at that chapter,
        /// and the build ships the World and its tiles instead of those chapters' own scenes. Off, everything is
        /// exactly as before (the fallback, design 6); rebuild the main menu after changing it.
        /// </summary>
        public static bool k_UseWorld => ChapterFlow.UseWorld;      // the switch lives in ChapterFlow (the game reads it too)

        static bool OnTheBigMap(int chapter) => k_UseWorld && WorldMap.WorldLayout.Has(chapter);

        /// <summary>What each stop on the map opens: a chapter's scene, or "World#N".</summary>
        static string[] MenuScenes() =>
            k_ChapterScenes.Select((scene, chapter) => string.IsNullOrEmpty(scene) ? scene : ChapterFlow.Entry(chapter)).ToArray();

        /// <summary>The road on the map (canvas px inside the map area, origin bottom-left): it winds
        /// right along the top and back along the bottom, like a path drawn across a page.</summary>
        static readonly Vector2[] k_Stops =
        {
            new(140f, 800f), new(400f, 720f), new(660f, 810f), new(920f, 720f),
            new(1100f, 500f),       // lowered from 520 so the Tin Woodman's name clears the lion's ring (2026-11-01)
            new(920f, 320f), new(660f, 240f), new(400f, 330f), new(140f, 250f),
        };

        /// <summary>Centre of the title column (Chinese): the open sky between the trees and the Emerald City (ART-090).</summary>
        const float k_TitleX = 0.66f;
        /// <summary>The English title is wider, so its column sits this much further left (px at 1920).</summary>
        const float k_EnglishShift = -30f;

        [MenuItem("YBR/Build/Main Menu")]
        public static void Build()
        {
            ConfigureTextures();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.05f, 0.05f);
            cameraGo.AddComponent<AudioListener>();
            EventSystem();

            var canvas = Canvas("Menu", 0);
            var root = canvas.transform;
            var menu = canvas.gameObject.AddComponent<MainMenu>();

            BuildTitle(root, menu);
            BuildMap(root, menu);
            BuildAchievements(root, menu);

            var settings = Screen("Settings", root);
            Solid("Dim", settings.transform, new Color(0.03f, 0.025f, 0.02f, 0.55f));
            Set(menu, "m_Settings", settings);
            Set(menu, "m_SettingsPanel", SettingsPage(settings.transform));

            var fade = Screen("Fade", root);
            Solid("Black", fade.transform, Color.black);
            fade.blocksRaycasts = false;
            Set(menu, "m_Fade", fade);

            // Sound: the prologue's opening theme under the menu, the page-turn as the click.
            var music = canvas.gameObject.AddComponent<AudioSource>();
            music.clip = AudioArt.Clip("MUS-01");
            music.loop = true;
            music.playOnAwake = false;
            var click = new GameObject("Click").AddComponent<AudioSource>();
            click.transform.SetParent(root, false);
            click.clip = AudioArt.Clip("UI-01");
            click.playOnAwake = false;
            Set(menu, "m_Music", music);
            Set(menu, "m_Click", click);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + ScenePath);
        }

        /// <summary>Build order: the menu first (the web build starts there), then the chapters.</summary>
        public static void ApplySceneList()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            var paths = new List<string>();
            for (int n = 0; n < k_ChapterScenes.Length; n++)
            {
                if (!OnTheBigMap(n))
                {
                    if (!string.IsNullOrEmpty(k_ChapterScenes[n]))
                        paths.Add($"Assets/_Project/Scenes/{k_ChapterScenes[n]}.unity");
                    continue;
                }
                // The big map: the World once, where its first chapter stood, then each chapter's tile.
                if (n == WorldMap.WorldLayout.First)
                    paths.Add($"{TileExport.TileFolder}/{WorldMap.WorldLayout.WorldScene}.unity");
                paths.Add(TileExport.TilePath(n));
            }
            foreach (var path in paths)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------------------------------------------------------- Title

        static void BuildTitle(Transform root, MainMenu menu)
        {
            var title = Screen("Title", root);
            // Codex's ART-090: the four friends on the yellow brick road, the Emerald City far right.
            // It leaves calm sky top right for the title and a soft meadow below it for the buttons.
            var painting = Picture("Painting", title.transform, "UI_MenuBackground");
            var cover = painting.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 1672f / 941f;
            painting.gameObject.AddComponent<Drift>();

            // The emerald lettering in that sky, left of the Emerald City so the two never overlap:
            // 绿野仙踪 (ART-091) in Chinese, "The Wizard / of Oz" (ART-097 + ART-098 set as one, see
            // SourceArt/tools/compose_logo_en.py) in English. Clicking either starts too.
            // Everything in the title column sits in one full-screen layer the menu nudges per language.
            var column = Stretch(Rect("Column", title.transform), Vector2.zero, Vector2.one);
            var logo = Place(Rect("Logo", column), new Vector2(k_TitleX, 0.715f), Vector2.zero, new Vector2(420f, 386f));
            var logoImage = logo.gameObject.AddComponent<RawImage>();
            logoImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_Logo_zh.png");
            var logoButton = logo.gameObject.AddComponent<Button>();
            logoButton.transition = Selectable.Transition.None;
            var logoEn = Place(Rect("LogoEn", column), new Vector2(k_TitleX, 0.715f), Vector2.zero, new Vector2(560f, 410f));
            var logoEnImage = logoEn.gameObject.AddComponent<RawImage>();
            logoEnImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_Logo_en.png");
            logoEn.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            var subtitle = Place(Rect("Subtitle", column), new Vector2(k_TitleX, 0.465f), Vector2.zero, new Vector2(1000f, 90f));
            var subtitleText = Emerald(Label("Text", subtitle, 54f, WarmWhite, TextAlignmentOptions.Center, "menu_subtitle"), 10f);
            // "Follow the Yellow Brick Road" runs far longer than its Chinese, so it sits smaller.
            if (subtitleText.TryGetComponent<LetteringLabel>(out var subtitleLettering))
                SetFloat(subtitleLettering, "m_EnglishScale", 0.62f);

            var start = Emerald(Button("Start", column, new Vector2(k_TitleX, 0.345f), Vector2.zero, new Vector2(600f, 130f), "menu_start", Look.Ink, 66f));
            // Achievements between Start and Settings (the user, 2026-10-28: a button on the title page to see what has been collected).
            var achievements = Emerald(Button("Achievements", column, new Vector2(k_TitleX, 0.23f), Vector2.zero, new Vector2(460f, 110f), "menu_achievements", Look.Ink, 54f));
            var settings = Emerald(Button("Settings", column, new Vector2(k_TitleX, 0.115f), Vector2.zero, new Vector2(460f, 110f), "menu_settings", Look.Ink, 54f));

            // Language switch, top right, as on littleprince.dev.
            var language = Button("Language", title.transform, new Vector2(1f, 1f), new Vector2(-208f, -96f), new Vector2(320f, 96f), null, Look.Ink);
            var languageLabel = Emerald(Label("Value", language.transform, 46f, WarmWhite, TextAlignmentOptions.Center), 2f);

            Set(menu, "m_Title", title);
            Set(menu, "m_TitleColumn", column);
            SetFloat(menu, "m_EnglishShift", k_EnglishShift);
            Set(menu, "m_Start", start);
            Set(menu, "m_LogoButton", logoButton);
            Set(menu, "m_LogoButtonEn", logoEn.GetComponent<Button>());
            Set(menu, "m_LogoZh", logo.gameObject);
            Set(menu, "m_LogoEn", logoEn.gameObject);
            Set(menu, "m_TitleSettings", settings);
            Set(menu, "m_TitleAchievements", achievements);
            Set(menu, "m_Language", language);
            Set(menu, "m_LanguageLabel", languageLabel);
            var languageImage = Place(Rect("Lettering", language.transform), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 10f).gameObject.AddComponent<RawImage>();
            languageImage.raycastTarget = false;
            Set(menu, "m_LanguageImage", languageImage);
            Set(menu, "m_LanguageEnglishPicture", Lettering("lang", "en"));
            Set(menu, "m_LanguageChinesePicture", Lettering("lang", "zh"));
            SetFloat(menu, "m_LanguageHeight", 46f * 1.8f);
        }

        // ---------------------------------------------------------------- Achievements

        /// <summary>
        /// The achievements page, redone for N-158 (the user: 「这字完全没法读」): nearly black behind it, every achievement in
        /// <see cref="Achievements.All"/> as a row in two columns (name, the line under it, done or not yet), no shrinking and no
        /// scrolling; under them each hidden emerald by its place in the count; Back returns to the title.
        /// </summary>
        static void BuildAchievements(Transform root, MainMenu menu)
        {
            var screen = Screen("Achievements", root);
            Solid("Dim", screen.transform, new Color(0.02f, 0.018f, 0.015f, 0.93f));
            var card = Place(Rect("Page", screen.transform), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800f, 1040f));
            var title = Place(Rect("Title", card), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 90f));
            Emerald(Label("Text", title, 46f, WarmWhite, TextAlignmentOptions.Center, "ach_title"), 10f);
            var ornament = Place(Rect("Ornament", card), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(460f, 44f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));
            var count = Place(Rect("Count", card), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(900f, 42f));
            var countText = Label("Text", count, 30f, Gold, TextAlignmentOptions.Center);

            var all = Achievements.All;
            var ids = new string[all.Length];
            var names = new Object[all.Length];
            var lines = new Object[all.Length];
            var states = new Object[all.Length];
            var rows = new Object[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                ids[i] = all[i].Id;
                // Six to a column, the columns read downward, so the chapters stay in order. A line may take two rows of its own.
                int perColumn = (all.Length + 1) / 2;
                float x = i < perColumn ? -450f : 450f;
                var row = Place(Rect("Row " + all[i].Id, card), new Vector2(0.5f, 1f), new Vector2(x, -242f - i % perColumn * 106f), new Vector2(860f, 100f));
                rows[i] = row.gameObject.AddComponent<CanvasGroup>();
                var name = Place(Rect("Name", row), new Vector2(0f, 1f), new Vector2(340f, -22f), new Vector2(680f, 44f));
                names[i] = Label("Text", name, 34f, WarmWhite, TextAlignmentOptions.Left, all[i].NameKey);
                ShrinkToOneLine(((LocalizedTMP)names[i]).Text, 26f);
                var line = Place(Rect("Line", row), new Vector2(0f, 1f), new Vector2(340f, -72f), new Vector2(680f, 58f));
                lines[i] = Label("Text", line, 24f, new Color(0.88f, 0.85f, 0.78f), TextAlignmentOptions.TopLeft, all[i].LineKey);
                var state = Place(Rect("State", row), new Vector2(1f, 0.5f), new Vector2(-65f, 0f), new Vector2(130f, 48f));
                states[i] = Label("Text", state, 28f, Gold, TextAlignmentOptions.Right);
            }

            var slots = new Object[Emeralds.Hidden.Length];
            var slotStates = new Object[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = Place(Rect("Emerald " + Emeralds.Hidden[i], card), new Vector2(0.5f, 1f), new Vector2((i - (slots.Length - 1) / 2f) * 212f, -868f), new Vector2(204f, 66f));
                slots[i] = slot.gameObject.AddComponent<CanvasGroup>();
                var word = Place(Rect("Order", slot), new Vector2(0f, 1f), new Vector2(126f, -18f), new Vector2(156f, 34f));
                ShrinkToOneLine(Label("Text", word, 24f, WarmWhite, TextAlignmentOptions.Left, "emerald_order_" + (i + 1)).Text, 20f);
                var state = Place(Rect("State", slot), new Vector2(0f, 1f), new Vector2(126f, -49f), new Vector2(156f, 28f));
                slotStates[i] = Label("Text", state, 22f, Gold, TextAlignmentOptions.Left);
            }
            var back = Emerald(Button("Back", card, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(320f, 84f), "menu_back", Look.Light, 40f));

            Set(menu, "m_Achievements", screen);
            Set(menu, "m_AchievementsBack", back);
            Set(menu, "m_AchievementCount", countText);
            SetStrings(menu, "m_AchievementIds", ids);
            SetArray(menu, "m_AchievementNames", names);
            SetArray(menu, "m_AchievementLines", lines);
            SetArray(menu, "m_AchievementStates", states);
            SetArray(menu, "m_AchievementRows", rows);
            SetArray(menu, "m_EmeraldSlots", slots);
            SetArray(menu, "m_EmeraldStates", slotStates);
        }

        // ---------------------------------------------------------------- Map

        static void BuildMap(Transform root, MainMenu menu)
        {
            var map = Screen("Map", root);
            Solid("Night", map.transform, new Color(0.09f, 0.1f, 0.16f));
            // N-190: Codex's journey paper on a starry night (ART-080) fitted whole, never cropped, never stretched; what the
            // screen has left over is the night behind it.
            // Behind it the same picture the old way (covering the screen, dark), so the room beside the paper is its own starry night
            // and not a flat colour.
            var backdrop = Picture("Backdrop", map.transform, "UI_MapPaper", new Color(0.17f, 0.18f, 0.32f, 1f));
            var backdropFit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            backdropFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backdropFit.aspectRatio = 1536f / 1024f;
            var sheet = Stretch(Rect("Sheet", map.transform), Vector2.zero, Vector2.one);
            var fitter = sheet.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1536f / 1024f;
            Picture("Paper", sheet, "UI_MapPaper");
            // Every control stays inside the paper's flat middle (its torn edges and curls are outside this box, 150..1386 across and
            // 110..920 down of the 1536 x 1024 picture), laid out at 1920 x 1080 and scaled to fit the box: the same margins left
            // and right on any screen.
            var safe = Rect("Safe", sheet);
            safe.anchorMin = new Vector2(150f / 1536f, 1f - 920f / 1024f);
            safe.anchorMax = new Vector2(1386f / 1536f, 1f - 110f / 1024f);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var design = Rect("Design", safe);
            safe.gameObject.AddComponent<FitWhole>().Configure(design, new Vector2(1920f, 1080f));

            // The road and its stops, left of the chapter column and under Back: laid out at 1920x1080 and scaled
            // down to the room there, so on 16:10, 4:3 or a narrow window no stop runs under the column or the
            // buttons (the user, 2026-11-01). The stops reach 886 px up and 1246 px across (with the 70 px margin).
            var roadRoom = Rect("RoadRoom", design);
            roadRoom.anchorMin = Vector2.zero;
            roadRoom.anchorMax = Vector2.one;
            roadRoom.offsetMin = Vector2.zero;
            roadRoom.offsetMax = new Vector2(-(k_InfoRight + k_InfoWidth + 24f), -k_TopBar);
            var roadDesign = Rect("RoadDesign", roadRoom);
            var area = Rect("Road", roadDesign);
            area.anchorMin = area.anchorMax = new Vector2(0f, 0f);
            area.pivot = Vector2.zero;
            area.anchoredPosition = new Vector2(-16f, -64f);      // the first stop's ring 48 from the left, the lowest name 48 from the foot (N-190)
            area.sizeDelta = new Vector2(1200f, 1080f);
            roadRoom.gameObject.AddComponent<FitInside>().Configure(roadDesign, new Vector2(1270f, 900f));
            DrawRoad(area);

            var nodes = new ChapterNode[k_Stops.Length];
            for (int i = 0; i < k_Stops.Length; i++)
                nodes[i] = Stop(area, i);
            SetArray(menu, "m_Nodes", nodes);
            SetStrings(menu, "m_Scenes", MenuScenes());

            // The chosen chapter, on the right.
            // A column of fixed width on the right edge, its top always k_TopBar under the screen's top, below
            // Settings (they once sat on different anchors and met on narrow screens, 2026-11-01).
            var info = Rect("Info", design);
            info.anchorMin = new Vector2(1f, 0f);
            info.anchorMax = new Vector2(1f, 1f);
            info.offsetMin = new Vector2(-(k_InfoRight + k_InfoWidth), 68f);
            info.offsetMax = new Vector2(-k_InfoRight, -k_TopBar);
            var infoGroup = info.gameObject.AddComponent<CanvasGroup>();
            var header = Place(Rect("Header", info), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(520f, 40f));
            Label("Text", header, 34f, Gold, TextAlignmentOptions.Center, "menu_map").Text.characterSpacing = 18f;
            var number = Place(Rect("Number", info), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(520f, 50f));
            var numberText = Label("Text", number, 40f, Gold, TextAlignmentOptions.Center);
            var chapterName = Place(Rect("Name", info), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(520f, 110f));
            var nameText = Emerald(Label("Text", chapterName, 70f, WarmWhite, TextAlignmentOptions.Center), 6f);
            // The chosen chapter in its own lettering, as on its title card (ch_number_N, ch_title_N; the user,
            // 2026-11-01); the emerald ch_name_N is kept for a chapter without its title, the text after that.
            // Both cropped to their letters (number 46 px, name 84 px tall); the number sits on the foot of its
            // box and the name hangs from the top of its own, so 18 px always part them (the user, 2026-11-01).
            var numberLettering = ChoiceLettering(numberText.Text, (RectTransform)numberText.transform, 46f, ChapterKeys("ch_number_"), 480f, cropToInk: true);
            var nameLettering = ChoiceLettering(nameText.Text, (RectTransform)nameText.transform, 84f, ChapterKeys("ch_title_").Concat(ChapterKeys("ch_name_")).ToArray(), 520f, cropToInk: true);
            Pin(numberText.transform.Find("Lettering"), new Vector2(0.5f, 0f));
            Pin(nameText.transform.Find("Lettering"), new Vector2(0.5f, 1f));
            var ornament = Place(Rect("Ornament", info), new Vector2(0.5f, 1f), new Vector2(0f, -370f), new Vector2(460f, 60f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));
            var line = Place(Rect("Line", info), new Vector2(0.5f, 1f), new Vector2(0f, -500f), new Vector2(500f, 190f));
            // Dark ink on the parchment: the warm white was nearly lost on it (the user, 2026-11-01).
            var lineText = Label("Text", line, 34f, new Color(0.29f, 0.204f, 0.125f), TextAlignmentOptions.Top);
            lineText.Text.lineSpacing = 18f;
            ShrinkToFit(lineText.Text, 26f);        // the longest English line needs it
            var go = Button("Go", info, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(480f, 120f), null, Look.Light);
            var goLabel = Emerald(Label("Label", go.transform, 46f, WarmWhite, TextAlignmentOptions.Center), 6f);
            var goLettering = ChoiceLettering(goLabel.Text, (RectTransform)goLabel.transform, 84f, new[] { "menu_go", "menu_coming" }, 440f);

            var back = Emerald(Button("Back", design, new Vector2(0f, 1f), new Vector2(208f, -96f), new Vector2(320f, 96f), "menu_back", Look.Light, 50f));
            var settings = Emerald(Button("Settings", design, new Vector2(1f, 1f), new Vector2(-208f, -96f), new Vector2(320f, 96f), "menu_settings", Look.Light, 50f));

            Set(menu, "m_Map", map);
            Set(menu, "m_Info", infoGroup);
            Set(menu, "m_ChapterNumber", numberText);
            Set(menu, "m_ChapterName", nameText);
            Set(menu, "m_ChapterLine", lineText);
            Set(menu, "m_Go", go);
            Set(menu, "m_GoLabel", goLabel);
            Set(menu, "m_ChapterNumberLettering", numberLettering);
            Set(menu, "m_ChapterNameLettering", nameLettering);
            Set(menu, "m_GoLettering", goLettering);
            Set(menu, "m_MapBack", back);
            Set(menu, "m_MapSettings", settings);
        }

        /// <summary>Dots along a gentle curve between each pair of stops, like a road inked on a map.</summary>
        static void DrawRoad(RectTransform area)
        {
            var road = Rect("Dots", area);
            Stretch(road, Vector2.zero, Vector2.one);
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_Dot.png");
            for (int i = 0; i + 1 < k_Stops.Length; i++)
            {
                Vector2 a = k_Stops[i], b = k_Stops[i + 1];
                var mid = (a + b) / 2f;
                var normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                var control = mid + normal * ((i % 2 == 0 ? 1f : -1f) * 60f);
                float length = Vector2.Distance(a, b);
                int count = Mathf.RoundToInt(length / 22f);
                for (int d = 1; d < count; d++)
                {
                    float t = d / (float)count;
                    var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
                    // Leave a gap round each stop.
                    if (Vector2.Distance(p, a) < 92f || Vector2.Distance(p, b) < 92f)
                        continue;
                    var rect = Rect("Dot", road);
                    rect.anchorMin = rect.anchorMax = Vector2.zero;
                    rect.anchoredPosition = p;
                    rect.sizeDelta = Vector2.one * (d % 2 == 0 ? 11f : 8f);
                    var image = rect.gameObject.AddComponent<RawImage>();
                    image.texture = dot;
                    image.color = new Color(0.9f, 0.72f, 0.4f, 0.6f);
                    image.raycastTarget = false;
                }
            }
        }

        // The map page's frame: Back and Settings sit in the top k_TopBar px (their words reach 133 px down);
        // the chapter column is k_InfoWidth wide, k_InfoRight in from the right edge.
        const float k_TopBar = 170f;
        const float k_InfoWidth = 538f, k_InfoRight = 48f;

        const float k_RingWidth = 6f;          // the ring reaches this far past the 140 px picture
        const float k_StopNameGap = 10f;       // ring to the top of the name's letters
        const float k_StopNameHeight = 42f;    // every stop name's letters, cropped from their picture
        const float k_StopNameWidth = 230f;

        /// <summary>Lets a text get smaller, down to <paramref name="smallest"/>, rather than leave its box.</summary>
        static void ShrinkToFit(TMP_Text text, float smallest)
        {
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = smallest;
            text.enableAutoSizing = true;
        }

        static void ShrinkToOneLine(TMP_Text text, float smallest)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            ShrinkToFit(text, smallest);
        }

        /// <summary>Puts a lettering picture's pivot and anchor at <paramref name="at"/> of its box (keeping it there as it resizes).</summary>
        static void Pin(Transform letters, Vector2 at)
        {
            var rect = (RectTransform)letters;
            rect.anchorMin = rect.anchorMax = rect.pivot = at;
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>One round stop: glow, the picture in a circle mask, a ring and its name underneath.</summary>
        static ChapterNode Stop(RectTransform area, int chapter)
        {
            const float size = 140f;
            var rect = Rect("Stop " + chapter, area);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = k_Stops[chapter];
            rect.sizeDelta = new Vector2(size, size);
            // Invisible disc that catches the mouse.
            var hit = rect.gameObject.AddComponent<Image>();
            hit.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/UI_Circle.png");
            hit.color = new Color(1f, 1f, 1f, 0f);

            var glow = Picture("Glow", rect, "UI_Glow", new Color(1f, 0.85f, 0.5f, 0f));
            glow.rectTransform.offsetMin = Vector2.one * -45f;
            glow.rectTransform.offsetMax = Vector2.one * 45f;

            var mask = Stretch(Rect("Mask", rect), Vector2.zero, Vector2.one);
            var maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.sprite = hit.sprite;
            maskImage.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RawImage picture;
            if (chapter == 0)
            {
                // The little house on the prairie, cropped square from the prologue card.
                picture = Picture("Picture", mask, "UI_PrologueCard");
                picture.uvRect = new Rect(0.13f, 0.1f, 0.33f, 0.5f);
            }
            else
            {
                // Codex's round painting for the stop (ART-081 ~ 088), zoomed past its soft white rim.
                picture = Picture("Picture", mask, $"UI_MapStop_{chapter}");
                if (picture.texture == null)
                    picture.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_NodeMist.png");
                else
                    picture.uvRect = new Rect(0.1f, 0.1f, 0.8f, 0.8f);
            }
            var ring = Picture("Ring", rect, "UI_Ring");
            ring.rectTransform.offsetMin = Vector2.one * -k_RingWidth;
            ring.rectTransform.offsetMax = Vector2.one * k_RingWidth;

            // The stop's name in its chapter's own lettering (ch_title_N, as on the title card; the user, 2026-11-01),
            // centred under its ring with k_StopNameGap between: each picture is cropped to its letters, which then
            // all stand k_StopNameHeight tall (wider than k_StopNameWidth shrink as a whole). The emerald ch_name_N
            // stands in for a chapter without its title, the text (ch_name_N) after that.
            var label = Place(Rect("Name", rect), new Vector2(0.5f, 0f), new Vector2(0f, -k_RingWidth - k_StopNameGap), new Vector2(k_StopNameWidth, k_StopNameHeight));
            label.pivot = new Vector2(0.5f, 1f);
            var nameText = Label("Text", label, 32f, WarmWhite, TextAlignmentOptions.Center);
            nameText.gameObject.AddComponent<StaticLabel>().Configure(Loc.UI, "ch_name_" + chapter);
            string nameKey = Lettering("ch_title_" + chapter, "zh") != null || Lettering("ch_title_" + chapter, "en") != null ? "ch_title_" + chapter : "ch_name_" + chapter;
            var chinese = Lettering(nameKey, "zh");
            var english = Lettering(nameKey, "en");
            if (chinese != null || english != null)
            {
                var letters = Rect("Lettering", nameText.transform);
                letters.anchorMin = letters.anchorMax = letters.pivot = new Vector2(0.5f, 1f);
                letters.anchoredPosition = Vector2.zero;
                var image = letters.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                var lettering = nameText.gameObject.AddComponent<LetteringLabel>();
                lettering.Configure(chinese, english, image, k_StopNameHeight);
                lettering.ConfigureInk(InkRect(chinese), InkRect(english), k_StopNameWidth);
                lettering.Show(false);
            }

            var node = rect.gameObject.AddComponent<ChapterNode>();
            Set(node, "m_Picture", picture);
            Set(node, "m_Ring", ring);
            Set(node, "m_Glow", glow);
            return node;
        }

        // ---------------------------------------------------------------- In-game menu

        /// <summary>The Esc menu over a chapter's HUD: Resume, Settings, Back to the Map.</summary>
        public static PauseMenu BuildPauseMenu(Hud hud, CursorController cursor)
        {
            ConfigureTextures();
            var canvas = Canvas("PauseMenu", 50);
            var root = canvas.transform;
            var group = Screen("Group", root);
            Solid("Dim", group.transform, new Color(0.03f, 0.025f, 0.02f, 0.6f));

            var main = Screen("Main", group.transform);
            var card = Place(Rect("Card", main.transform), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 760f));
            SoftBackdrop(card);
            var title = Place(Rect("Title", card), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(600f, 90f));
            Emerald(Label("Text", title, 62f, WarmWhite, TextAlignmentOptions.Center, "pause_title"), 10f);
            var ornament = Place(Rect("Ornament", card), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(460f, 60f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));
            var resume = Emerald(Button("Resume", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(520f, 100f), "pause_resume", Look.Light, 60f));
            var settingsButton = Emerald(Button("Settings", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(520f, 100f), "pause_settings", Look.Light, 52f));
            var toMap = Emerald(Button("ToMap", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(520f, 100f), "pause_map", Look.Light, 52f));
            var toAchievements = Emerald(Button("Achievements", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -270f), new Vector2(520f, 100f), "pause_achievements", Look.Light, 52f));

            var settingsGroup = Screen("SettingsPage", group.transform);
            var panel = SettingsPage(settingsGroup.transform);

            var pause = canvas.gameObject.AddComponent<PauseMenu>();
            Set(pause, "m_Group", group);
            Set(pause, "m_Main", main);
            Set(pause, "m_SettingsGroup", settingsGroup);
            Set(pause, "m_Settings", panel);
            Set(pause, "m_Resume", resume);
            Set(pause, "m_OpenSettings", settingsButton);
            Set(pause, "m_ToMap", toMap);
            Set(pause, "m_ToAchievements", toAchievements);
            Set(pause, "m_Hud", hud);
            Set(pause, "m_Cursor", cursor);
            return pause;
        }
    }
}
