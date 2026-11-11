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
            new(100f, 590f), new(285f, 535f), new(470f, 600f), new(655f, 535f),
            new(790f, 330f),        // low enough that the Tin Woodman's name clears the lion's ring (2026-11-01), and the lion's name the poppy field's
            new(630f, 200f), new(450f, 140f), new(275f, 210f), new(100f, 135f),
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

        public const string BootPath = "Assets/_Project/Scenes/" + Boot.SceneName + ".unity";

        /// <summary>
        /// The first scene of a split web build: a black camera and <see cref="Boot"/>, which goes on to the menu. Made in the release clone by
        /// WebGroups.Apply and removed by WebGroups.Restore; it never enters ApplySceneList, so Windows starts in the menu as always.
        /// </summary>
        public static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            new GameObject("Boot").AddComponent<Boot>();
            EditorSceneManager.SaveScene(scene, BootPath);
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
            // The balloon over the big map, opened on top of the World for a ride (docs/design/balloon_ride.md).
            paths.Add($"{TileExport.TileFolder}/{ChapterFlow.RideScene}.unity");
            paths.Add($"{TileExport.TileFolder}/{ChapterFlow.CityScene}.unity");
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
            // "Follow the / Yellow Brick Road" is a two-line picture (N-257, 2074 x 627): 1.44 x the Chinese one's height is about 140 px, as wide as the old
            // one-line picture was, with room above it (the logo) and below (Start).
            if (subtitleText.TryGetComponent<LetteringLabel>(out var subtitleLettering))
                SetFloat(subtitleLettering, "m_EnglishScale", 1.44f);

            var start = Emerald(Button("Start", column, new Vector2(k_TitleX, 0.345f), Vector2.zero, new Vector2(600f, 130f), "menu_start", Look.Ink, 66f));
            // Achievements between Start and Settings (the user, 2026-10-28: a button on the title page to see what has been collected).
            var achievements = Emerald(Button("Achievements", column, new Vector2(k_TitleX, 0.23f), Vector2.zero, new Vector2(460f, 110f), "menu_achievements", Look.Ink, 54f));
            achievements.gameObject.SetActive(false);        // N-272: for now N opens the achievements page; the button waits, hidden (its place stays in MenuLayout.json)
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
            // Where each part stands is in MenuLayout.json (N-215), applied by this.
            title.gameObject.AddComponent<MenuLayoutApplier>().Configure("title");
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
                // Two columns read downward, so the chapters stay in order. A line may take two rows of its own.
                // Seven to a column (13 achievements) start a little higher and stand closer, so the last line stays clear of the emerald row at -940.
                int perColumn = (all.Length + 1) / 2;
                float x = i < perColumn ? -450f : 450f;
                float firstRow = perColumn > 6 ? -236f : -242f, rowStep = Mathf.Min(106f, 600f / Mathf.Max(1, perColumn - 1));
                var row = Place(Rect("Row " + all[i].Id, card), new Vector2(0.5f, 1f), new Vector2(x, firstRow - i % perColumn * rowStep), new Vector2(860f, 100f));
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
            card.gameObject.AddComponent<MenuLayoutApplier>().Configure("achievements");
        }

        // ---------------------------------------------------------------- Map

        static void BuildMap(Transform root, MainMenu menu)
        {
            var map = Screen("Map", root);
            Solid("Night", map.transform, new Color(0.09f, 0.1f, 0.16f));
            // N-190: Codex's journey paper on a starry night (ART-080) fitted whole, never cropped, never stretched; what the
            // screen has left over is the night behind it.
            var sheet = Stretch(Rect("Sheet", map.transform), Vector2.zero, Vector2.one);
            if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_MapBackdrop.png") == null)
            {
                var fitter = sheet.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1536f / 1024f;
            }
            // N-210: when the painted backdrop is there (UI_MapBackdrop.png: 3:2, the paper as a 16:9 block in its middle, night and cloud all
            // round), it is the whole background; MapBackdrop lays it over the screen so the paper is always whole and fills the screen when
            // it can, and puts Sheet and Safe on the paper (their place is in MapLayout.json). Until it is there: the paper picture
            // fitted whole, with its two sky strips.
            var backdropTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_MapBackdrop.png");
            RectTransform backdropRect = null;
            if (backdropTexture != null)
            {
                backdropRect = Rect("Backdrop", map.transform);
                backdropRect.SetSiblingIndex(1);       // over the plain night, under the paper's block
                var backdropImage = backdropRect.gameObject.AddComponent<RawImage>();
                backdropImage.texture = backdropTexture;
                backdropImage.raycastTarget = false;
            }
            else
            {
                Picture("Paper", sheet, "UI_MapPaper");
                // Beside it the sky, hung on the paper's own edges so no seam shows (N-190): the paper picture's edge colour, fading to a plain night.
                BuildSky(sheet);
            }
            // Every control stays inside the paper's flat middle (x 76..1459, y 90..939 of the 1536 x 1024 picture), taken in by 4%
            // (131..1404 across, 124..905 down). Laid out at 1343 x 824, which is that box in canvas px at 1080p, and scaled to fit it.
            var safe = Rect("Safe", sheet);
            safe.anchorMin = new Vector2(131f / 1536f, 1f - 905f / 1024f);
            safe.anchorMax = new Vector2(1404f / 1536f, 1f - 124f / 1024f);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var design = Rect("Design", safe);
            safe.gameObject.AddComponent<FitWhole>().Configure(design, new Vector2(1343f, 824f));
            // Every control's place is in MapLayout.json (N-206), applied by this; the numbers below only stand for it until it runs.
            var layout = design.gameObject.AddComponent<MapLayoutApplier>();
            if (backdropRect != null)
                map.gameObject.AddComponent<MapBackdrop>().Setup(backdropRect, sheet, safe, new Vector2(backdropTexture.width, backdropTexture.height));

            // The road and its stops, in the page's own design space (origin at its lower left): the page as a whole is fitted inside the
            // paper, so no stop needs its own fitting any more (N-206).
            var area = Rect("Road", design);
            area.anchorMin = area.anchorMax = new Vector2(0f, 0f);
            area.pivot = Vector2.zero;
            area.anchoredPosition = Vector2.zero;
            area.sizeDelta = new Vector2(1343f, 824f);
            MakeRoadDots(area);

            var nodes = new ChapterNode[k_Stops.Length];
            for (int i = 0; i < k_Stops.Length; i++)
                nodes[i] = Stop(area, i);
            SetArray(menu, "m_Nodes", nodes);
            SetStrings(menu, "m_Scenes", MenuScenes());

            // The chosen chapter, on the right.
            // A column of fixed width on the right edge, its top always k_TopBar under the screen's top, below
            // Settings (they once sat on different anchors and met on narrow screens, 2026-11-01).
            var info = Rect("Info", design);
            info.anchorMin = Vector2.zero;       // the whole page, so its parts are placed in design space like everything else (N-206)
            info.anchorMax = Vector2.one;
            info.offsetMin = info.offsetMax = Vector2.zero;
            var infoGroup = info.gameObject.AddComponent<CanvasGroup>();
            var header = Place(Rect("Header", info), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(440f, 40f));
            Label("Text", header, 30f, Gold, TextAlignmentOptions.Center, "menu_map").Text.characterSpacing = 18f;
            var number = Place(Rect("Number", info), new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(440f, 50f));
            var numberText = Label("Text", number, 36f, Gold, TextAlignmentOptions.Center);
            var chapterName = Place(Rect("Name", info), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(440f, 100f));
            var nameText = Emerald(Label("Text", chapterName, 60f, WarmWhite, TextAlignmentOptions.Center), 6f);
            // The chosen chapter in its own lettering, as on its title card (ch_number_N, ch_title_N; the user,
            // 2026-11-01); the emerald ch_name_N is kept for a chapter without its title, the text after that.
            // Both cropped to their letters (number 46 px, name 84 px tall); the number sits on the foot of its
            // box and the name hangs from the top of its own, so 18 px always part them (the user, 2026-11-01).
            var numberLettering = ChoiceLettering(numberText.Text, (RectTransform)numberText.transform, 40f, ChapterKeys("ch_number_"), 420f, cropToInk: true);
            var nameLettering = ChoiceLettering(nameText.Text, (RectTransform)nameText.transform, 70f, ChapterKeys("ch_title_").Concat(ChapterKeys("ch_name_")).ToArray(), 440f, cropToInk: true);
            Pin(numberText.transform.Find("Lettering"), new Vector2(0.5f, 0f));
            Pin(nameText.transform.Find("Lettering"), new Vector2(0.5f, 1f));
            var ornament = Place(Rect("Ornament", info), new Vector2(0.5f, 1f), new Vector2(0f, -282f), new Vector2(400f, 54f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));
            var line = Place(Rect("Line", info), new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(420f, 190f));
            // Dark ink on the parchment: the warm white was nearly lost on it (the user, 2026-11-01).
            var lineText = Label("Text", line, 32f, new Color(0.29f, 0.204f, 0.125f), TextAlignmentOptions.Top);
            lineText.Text.lineSpacing = 18f;
            ShrinkToFit(lineText.Text, 22f);        // the longest English line needs it
            var go = Button("Go", info, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(440f, 110f), null, Look.Light);
            var goLabel = Emerald(Label("Label", go.transform, 42f, WarmWhite, TextAlignmentOptions.Center), 6f);
            var goLettering = ChoiceLettering(goLabel.Text, (RectTransform)goLabel.transform, 70f, new[] { "menu_go", "menu_coming" }, 400f);

            var back = Emerald(Button("Back", design, new Vector2(0f, 1f), new Vector2(232f, -52f), new Vector2(280f, 84f), "menu_back", Look.Light, 44f));
            var settings = Emerald(Button("Settings", design, new Vector2(1f, 1f), new Vector2(-232f, -52f), new Vector2(280f, 84f), "menu_settings", Look.Light, 44f));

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
            layout.Apply();
        }

        /// <summary>
        /// The sky beside the paper (N-190), two strips hung on the paper's left and right edges, so they meet it whatever the screen's
        /// shape. Each row takes the paper picture's own edge colour where it touches and fades to the plain night gradient further out.
        /// </summary>
        static void BuildSky(RectTransform sheet)
        {
            string path = SkyTexturePath();
            for (int side = 0; side < 2; side++)
            {
                var strip = Rect(side == 0 ? "SkyLeft" : "SkyRight", sheet);
                strip.anchorMin = new Vector2(side, 0f);
                strip.anchorMax = new Vector2(side, 1f);
                strip.offsetMin = new Vector2(side == 0 ? -k_SkyWidth : 0f, 0f);
                strip.offsetMax = new Vector2(side == 0 ? 0f : k_SkyWidth, 0f);
                var image = strip.gameObject.AddComponent<RawImage>();
                image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                image.uvRect = new Rect(side * 0.5f, 0f, 0.5f, 1f);
                image.raycastTarget = false;
            }
        }

        const float k_SkyWidth = 640f;

        /// <summary>The sky picture: left half for the left strip (paper on its right), right half for the right strip (paper on its left). Drawn once, kept as an asset.</summary>
        static string SkyTexturePath()
        {
            string path = $"{ArtFolder}/UI_MapSky.png";
            if (System.IO.File.Exists(path))
                return path;
            const int half = 640, h = 1024, blur = 45;
            var paper = new Texture2D(2, 2, TextureFormat.RGB24, false);
            ImageConversion.LoadImage(paper, System.IO.File.ReadAllBytes($"{ArtFolder}/UI_MapPaper.png"));
            var edge = new Color[2, h];
            for (int y = 0; y < h; y++)
            {
                int py = Mathf.Clamp(Mathf.RoundToInt(y / (h - 1f) * (paper.height - 1)), 0, paper.height - 1);
                Color l = Color.black, r = Color.black;
                for (int k = 0; k < 6; k++)
                {
                    l += paper.GetPixel(k, py);
                    r += paper.GetPixel(paper.width - 1 - k, py);
                }
                edge[0, y] = l / 6f;
                edge[1, y] = r / 6f;
            }
            Object.DestroyImmediate(paper);
            // The edge, smoothed down the rows so it does not streak.
            var soft = new Color[2, h];
            for (int s = 0; s < 2; s++)
                for (int y = 0; y < h; y++)
                {
                    Color sum = Color.black;
                    int n = 0;
                    for (int k = -blur; k <= blur; k++)
                    {
                        int yy = Mathf.Clamp(y + k, 0, h - 1);
                        sum += edge[s, yy];
                        n++;
                    }
                    soft[s, y] = sum / n;
                }
            var pixels = new Color[half * 2 * h];
            var random = new System.Random(5);
            for (int s = 0; s < 2; s++)
                for (int y = 0; y < h; y++)
                {
                    var night = Color.Lerp(new Color(0.17f, 0.13f, 0.31f), new Color(0.05f, 0.07f, 0.19f), y / (h - 1f));
                    for (int x = 0; x < half; x++)
                    {
                        // 0 at the far edge of the strip, 1 where it touches the paper.
                        float near = s == 0 ? (x + 0.5f) / half : 1f - (x + 0.5f) / half;
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((near - 0.3f) / 0.7f));
                        var c = Color.Lerp(night, soft[s, y], t);
                        c.a = 1f;
                        pixels[y * half * 2 + s * half + x] = c;
                    }
                }
            for (int star = 0; star < 120; star++)
            {
                int s = star % 2, cx = random.Next(half), cy = random.Next(h);
                float near = s == 0 ? (cx + 0.5f) / half : 1f - (cx + 0.5f) / half;
                float size = 0.8f + (float)random.NextDouble() * 1.6f, bright = (0.35f + (float)random.NextDouble() * 0.65f) * (1f - Mathf.Clamp01(near * 1.3f));
                if (bright <= 0.05f)
                    continue;
                int reach = Mathf.CeilToInt(size * 3f);
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        int px = cx + dx, py = cy + dy;
                        if (px < 0 || py < 0 || px >= half || py >= h)
                            continue;
                        int at = py * half * 2 + s * half + px;
                        pixels[at] = Color.Lerp(pixels[at], new Color(1f, 0.94f, 0.78f), Mathf.Exp(-(dx * dx + dy * dy) / (size * size)) * bright);
                    }
            }
            var texture = new Texture2D(half * 2, h, TextureFormat.RGB24, false);
            texture.SetPixels(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return path;
        }

        /// <summary>The road's dots are drawn at run time between the stops where the layout puts them (MapLayoutApplier); this makes the one dot they copy.</summary>
        static void MakeRoadDots(RectTransform area)
        {
            var road = Rect("Dots", area);
            Stretch(road, Vector2.zero, Vector2.one);
            var proto = Rect("Proto", road);
            proto.anchorMin = proto.anchorMax = Vector2.zero;
            proto.sizeDelta = Vector2.one * 11f;
            var protoImage = proto.gameObject.AddComponent<RawImage>();
            protoImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_Dot.png");
            protoImage.color = new Color(0.9f, 0.72f, 0.4f, 0.6f);
            protoImage.raycastTarget = false;
            proto.gameObject.SetActive(false);
        }

        /// <summary>Dots along a gentle curve between each pair of stops, like a road inked on a map (no longer used: MapLayoutApplier draws them).</summary>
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
                var control = mid + normal * ((i % 2 == 0 ? 1f : -1f) * 45f);
                float length = Vector2.Distance(a, b);
                int count = Mathf.RoundToInt(length / 20f);
                for (int d = 1; d < count; d++)
                {
                    float t = d / (float)count;
                    var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
                    // Leave a gap round each stop.
                    if (Vector2.Distance(p, a) < 82f || Vector2.Distance(p, b) < 82f)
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
        const float k_StopNameGap = 8f;        // ring to the top of the name's letters
        const float k_StopNameHeight = 36f;    // every stop name's letters, cropped from their picture
        const float k_StopNameWidth = 170f;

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
            const float size = 135f;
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
            card.gameObject.AddComponent<MenuLayoutApplier>().Configure("pause");
            return pause;
        }
    }
}
