using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Core;
using YBR.UI;

namespace YBR.EditorTools
{
    /// <summary>
    /// Builds the storybook UI pieces both the main menu and the in-game menu use: pictures, localized
    /// labels, soft buttons, sliders and the settings page. Two looks: Light (warm white on a dark
    /// painting) and Ink (dark brown ink on old paper).
    /// </summary>
    public static class MenuUi
    {
        public const string ArtFolder = "Assets/_Project/Art/UI";

        public static readonly Color WarmWhite = new(0.96f, 0.94f, 0.88f);
        public static readonly Color Ink = new(0.27f, 0.19f, 0.12f);
        public static readonly Color Gold = new(0.86f, 0.68f, 0.32f);

        public enum Look { Light, Ink }

        static TMP_FontAsset s_Font;

        /// <summary>
        /// The storybook face for all text that isn't Codex's lettering: Libre Baskerville for Latin
        /// letters, falling back to LXGW WenKai Medium for Chinese and Noto Sans SC for anything else
        /// (all OFL). Created on first use, dynamic so any character renders.
        /// </summary>
        public static TMP_FontAsset Font => s_Font != null ? s_Font : s_Font = StoryFont();

        const string k_FontFolder = "Assets/_Project/Localization/Fonts";

        static TMP_FontAsset StoryFont()
        {
            var noto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ProjectSetup.FontAssetPath);
            var wenkai = DynamicFont("LXGWWenKai-Medium.ttf", "LXGWWenKai SDF", noto);
            return DynamicFont("LibreBaskerville-Regular.ttf", "Storybook SDF", wenkai != null ? wenkai : noto) ?? noto;
        }

        /// <summary>A dynamic SDF font asset made from a font file in the Fonts folder, with one fallback.</summary>
        static TMP_FontAsset DynamicFont(string file, string name, TMP_FontAsset fallback)
        {
            string path = $"{k_FontFolder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>($"{k_FontFolder}/{file}");
                if (source == null)
                    return null;
                asset = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                asset.name = name;
                AssetDatabase.CreateAsset(asset, path);
                asset.atlasTextures[0].name = name + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
                asset.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            asset.fallbackFontAssetTable = fallback != null ? new System.Collections.Generic.List<TMP_FontAsset> { fallback } : new System.Collections.Generic.List<TMP_FontAsset>();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        public static Color TextColor(Look look) => look == Look.Light ? WarmWhite : Ink;

        // ---- Emerald lettering ----
        // Words Codex hasn't lettered yet echo the emerald title (ART-091): the storybook font in a
        // jade-to-forest-green gradient with a thin gold rim and a soft shadow.

        const string k_EmeraldMaterialPath = k_FontFolder + "/Storybook SDF Emerald.mat";

        static Material s_Emerald;

        public static TMP_FontAsset TitleFont => Font;

        /// <summary>The gold-rimmed material preset for the display font.</summary>
        public static Material EmeraldMaterial
        {
            get
            {
                if (s_Emerald != null)
                    return s_Emerald;
                ShaderUtilities.GetShaderPropertyIDs();
                var material = AssetDatabase.LoadAssetAtPath<Material>(k_EmeraldMaterialPath);
                if (material == null)
                {
                    material = new Material(TitleFont.material) { name = "Storybook SDF Emerald" };
                    AssetDatabase.CreateAsset(material, k_EmeraldMaterialPath);
                }
                material.SetTexture(ShaderUtilities.ID_MainTex, TitleFont.material.GetTexture(ShaderUtilities.ID_MainTex));
                material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.93f, 0.76f, 0.4f));
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
                material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.04f, 0.03f, 0.02f, 0.65f));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.45f);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.55f);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
                EditorUtility.SetDirty(material);
                return s_Emerald = material;
            }
        }

        /// <summary>Restyles a label as emerald lettering.</summary>
        public static LocalizedTMP Emerald(LocalizedTMP label, float spacing = 4f)
        {
            var text = label.Text;
            text.font = TitleFont;
            text.fontSharedMaterial = EmeraldMaterial;
            text.color = Color.white;
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(
                new Color(0.66f, 0.96f, 0.74f), new Color(0.66f, 0.96f, 0.74f),
                new Color(0.12f, 0.56f, 0.33f), new Color(0.12f, 0.56f, 0.33f));
            text.characterSpacing = spacing;
            return label;
        }

        /// <summary>Restyles a button's label as emerald lettering.</summary>
        public static Button Emerald(Button button)
        {
            var label = button.GetComponentInChildren<LocalizedTMP>(true);
            if (label != null)
                Emerald(label);
            return button;
        }

        /// <summary>Import settings for the menu's own textures: the circle is a sprite (for masks), the rest smooth RawImages.</summary>
        public static void ConfigureTextures()
        {
            foreach (var name in new[] { "UI_Circle", "UI_Ring", "UI_Glow", "UI_NodeMist", "UI_Dot" })
            {
                if (AssetImporter.GetAtPath($"{ArtFolder}/{name}.png") is not TextureImporter importer)
                    continue;
                importer.textureType = name == "UI_Circle" ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = name == "UI_NodeMist";
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            SyncLettering();
            // The map's backdrop (ART-330, N-210) is drawn full screen on a 4K window: up to 4096, mipmapped for smaller ones.
            if (AssetImporter.GetAtPath($"{ArtFolder}/UI_MapBackdrop.png") is TextureImporter backdrop &&
                (backdrop.maxTextureSize != 4096 || backdrop.textureCompression != TextureImporterCompression.CompressedHQ))
            {
                backdrop.textureType = TextureImporterType.Default;
                backdrop.alphaIsTransparency = false;
                backdrop.npotScale = TextureImporterNPOTScale.None;
                backdrop.mipmapEnabled = true;
                backdrop.wrapMode = TextureWrapMode.Clamp;
                backdrop.maxTextureSize = 4096;
                backdrop.textureCompression = TextureImporterCompression.CompressedHQ;
                backdrop.SaveAndReimport();
            }
            // Codex's menu painting (ART-090) and title lettering (ART-091, ART-097/098): full size, no power-of-two stretch.
            foreach (var name in new[] { "UI_MenuBackground", "UI_Logo_zh", "UI_Logo_en", "UI_SliderKnob", "UI_SettingsPanel" })
            {
                if (AssetImporter.GetAtPath($"{ArtFolder}/{name}.png") is not TextureImporter importer)
                    continue;
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = name != "UI_MenuBackground";
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = name != "UI_MenuBackground";      // drawn well below its size
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            // Codex's slider rails (ART-099, ART-101 v3) are sprites: the emerald one is a Filled image.
            foreach (var name in new[] { "UI_SliderTrack", "UI_SliderFill" })
            {
                if (AssetImporter.GetAtPath($"{ArtFolder}/{name}.png") is not TextureImporter importer)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            UiArt.ConfigureTextures();
        }

        // ---- Codex's lettering (ART-098) ----

        const string k_LetteringSource = "SourceArt/concept/lettering";
        public const string LetteringFolder = ArtFolder + "/Lettering";

        /// <summary>
        /// Title lettering Codex painted as its own art task rather than under an LT_ name, brought in
        /// under the key the game looks for: the prologue's weathered-pewter "灰色的家 / The Gray House".
        /// </summary>
        static readonly (string Source, string Target)[] k_ExtraLettering =
        {
            ("SourceArt/concept/ART-101_title_gray_house_zh_v1.png", "LT_ch_title_0_zh.png"),
            ("SourceArt/concept/ART-102_title_gray_house_en_v1.png", "LT_ch_title_0_en.png"),
        };

        /// <summary>The journey map's paper (ART-080) and one round picture per chapter stop (ART-081 ~ 088).</summary>
        static readonly (string Source, string Target)[] k_MapArt =
        {
            ("SourceArt/concept/ART-080_ui_journey_paper_v1.png", "UI_MapPaper.png"),
            ("SourceArt/concept/ART-330_ui_journey_paper_32_v1_3072.png", "UI_MapBackdrop.png"),     // N-210: 3:2, the paper in the middle, night and cloud all round
            ("SourceArt/concept/ART-081_node_first_day_v2.png", "UI_MapStop_1.png"),
            ("SourceArt/concept/ART-082_node_scarecrow_v1.png", "UI_MapStop_2.png"),
            ("SourceArt/concept/ART-083_node_tin_woodman_v1.png", "UI_MapStop_3.png"),
            ("SourceArt/concept/ART-084_node_cowardly_lion_v1.png", "UI_MapStop_4.png"),
            ("SourceArt/concept/ART-085_node_poppies_v1.png", "UI_MapStop_5.png"),
            ("SourceArt/concept/ART-276_node_emerald_city_v1.png", "UI_MapStop_6.png"),
            ("SourceArt/concept/ART-087_node_west_witch_v1.png", "UI_MapStop_7.png"),
            ("SourceArt/concept/ART-088_node_home_v2.png", "UI_MapStop_8.png"),
        };

        /// <summary>Copies every LT_*.png Codex has delivered into the project (new or changed ones only), and the map art.</summary>
        static void SyncLettering()
        {
            if (!System.IO.Directory.Exists(k_LetteringSource))
                return;
            ProjectSetup.EnsureFolder(LetteringFolder);
            var copies = new List<(string, string)>();
            foreach (var source in System.IO.Directory.GetFiles(k_LetteringSource, "LT_*.png"))
            {
                // GPT also leaves its working files beside the deliverables (LT_x_black_source_v1, LT_x_alpha_draft_v1).
                string file = System.IO.Path.GetFileName(source);
                if (file.Contains("_draft") || file.Contains("_source"))
                    continue;
                copies.Add((source, $"{LetteringFolder}/{file}"));
            }
            foreach (var (source, name) in k_ExtraLettering)
                if (System.IO.File.Exists(source))
                    copies.Add((source, $"{LetteringFolder}/{name}"));
            foreach (var (source, name) in k_MapArt)
                if (System.IO.File.Exists(source))
                    copies.Add((source, $"{ArtFolder}/{name}"));
            foreach (var (source, target) in copies)
            {
                bool fresh = !System.IO.File.Exists(target) || System.IO.File.GetLastWriteTimeUtc(source) > System.IO.File.GetLastWriteTimeUtc(target);
                if (!fresh)
                    continue;
                System.IO.File.Copy(source, target, true);
                AssetDatabase.ImportAsset(target);
                if (AssetImporter.GetAtPath(target) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
            }
        }

        /// <summary>Codex's picture of a word, or null while it isn't painted yet.</summary>
        /// <summary>Codex's picture of a word, or null while it isn't painted yet. A corrected redraw
        /// (LT_key_lang_v2.png, v3…) wins over the first one.</summary>
        public static Texture2D Lettering(string key, string language)
        {
            // One painted word (ART-217) for the same word in three places.
            if (key is "ach_title" or "menu_achievements")
                key = "pause_achievements";
            for (int version = 9; version >= 2; version--)
            {
                var redraw = AssetDatabase.LoadAssetAtPath<Texture2D>($"{LetteringFolder}/LT_{key}_{language}_v{version}.png");
                if (redraw != null)
                    return redraw;
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{LetteringFolder}/LT_{key}_{language}.png");
        }

        static readonly Dictionary<string, Rect> s_Ink = new();

        /// <summary>
        /// The part of a lettering picture that holds its letters (alpha over 40, a few pixels' margin), as a uvRect,
        /// so labels can size the letters themselves: GPT's pictures carry very different clear margins (the user,
        /// 2026-11-01). Read from the PNG file, so the texture needn't be readable; default when there is no picture.
        /// </summary>
        public static Rect InkRect(Texture2D picture)
        {
            if (picture == null)
                return default;
            string path = AssetDatabase.GetAssetPath(picture);
            if (s_Ink.TryGetValue(path, out var cached))
                return cached;
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            image.LoadImage(System.IO.File.ReadAllBytes(path));
            var pixels = image.GetPixels32();
            int w = image.width, h = image.height;
            Object.DestroyImmediate(image);
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (pixels[y * w + x].a > 40)
                    {
                        if (x < x0) x0 = x;
                        if (x > x1) x1 = x;
                        if (y < y0) y0 = y;
                        if (y > y1) y1 = y;
                    }
            var ink = new Rect(0f, 0f, 1f, 1f);
            if (x1 >= 0)
            {
                int pad = Mathf.Max(2, h / 128);
                x0 = Mathf.Max(0, x0 - pad); y0 = Mathf.Max(0, y0 - pad);
                x1 = Mathf.Min(w - 1, x1 + pad); y1 = Mathf.Min(h - 1, y1 + pad);
                ink = new Rect(x0 / (float)w, y0 / (float)h, (x1 - x0 + 1) / (float)w, (y1 - y0 + 1) / (float)h);
            }
            s_Ink[path] = ink;
            return ink;
        }

        /// <summary>Puts Codex's lettering on a label when there is any for its key; the text stays as the fallback.</summary>
        public static void AttachLettering(LocalizedTMP label, string key, float fontSize, TextAlignmentOptions alignment)
        {
            var chinese = Lettering(key, "zh");
            var english = Lettering(key, "en");
            if (chinese == null && english == null)
                return;
            var rect = Rect("Lettering", label.transform);
            float x = alignment == TextAlignmentOptions.Right ? 1f : alignment == TextAlignmentOptions.Left || alignment == TextAlignmentOptions.TopLeft ? 0f : 0.5f;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(x, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var lettering = label.gameObject.AddComponent<LetteringLabel>();
            lettering.Configure(chinese, english, image, fontSize * 1.8f);
            // Saved showing its picture: the empty image is a white square anywhere OnEnable doesn't run (the editor, screenshots).
            lettering.Show(false);
        }

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ---- Layout ----

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static CanvasGroup Screen(string name, Transform parent)
        {
            var rect = Stretch(Rect(name, parent), Vector2.zero, Vector2.one);
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        public static Image Solid(string name, Transform parent, Color color)
        {
            var image = Stretch(Rect(name, parent), Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A texture from Art/UI (or any asset path) stretched over the parent.</summary>
        public static RawImage Picture(string name, Transform parent, string texture, Color? color = null)
        {
            var image = Stretch(Rect(name, parent), Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            string path = texture.Contains("/") ? texture : $"{ArtFolder}/{texture}.png";
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            image.color = color ?? Color.white;
            image.raycastTarget = false;
            return image;
        }

        public static LocalizedTMP Label(string name, Transform parent, float size, Color color, TextAlignmentOptions alignment, string key = null)
        {
            var rect = Stretch(Rect(name, parent), Vector2.zero, Vector2.one);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            var localized = rect.gameObject.AddComponent<LocalizedTMP>();
            if (key != null)
            {
                rect.gameObject.AddComponent<StaticLabel>().Configure(Loc.UI, key);
                AttachLettering(localized, key, size, alignment);
            }
            return localized;
        }

        /// <summary>
        /// A button that is just its words (the user's call: no plate or band behind them); an invisible
        /// rect takes the clicks.
        /// </summary>
        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string key, Look look, float fontSize = 34f)
        {
            var rect = Place(Rect(name, parent), anchor, position, size);
            var back = rect.gameObject.AddComponent<RawImage>();
            back.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.pressedColor = colors.selectedColor = colors.disabledColor = Color.clear;
            colors.fadeDuration = 0.15f;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;     // no stuck "selected" look after a click
            button.navigation = navigation;
            rect.gameObject.AddComponent<HoverGrow>();
            if (key != null)
                Label("Label", rect, fontSize, TextColor(look), TextAlignmentOptions.Center, key);
            return button;
        }

        public static Slider Slider(Transform parent, Vector2 anchor, Vector2 position, float width, float min, float max, Look look)
        {
            var rect = Place(Rect("Slider", parent), anchor, position, new Vector2(width, 40f));
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            var navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;

            var trackSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/UI_SliderTrack.png");
            var fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/UI_SliderFill.png");
            var knob = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_SliderKnob.png");
            if (trackSprite != null && fillSprite != null && knob != null)
                return JewelSlider(slider, rect, width, trackSprite, fillSprite, knob);

            var circle = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/UI_Circle.png");
            var track = Place(Rect("Track", rect), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 6f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = look == Look.Light ? new Color(1f, 1f, 1f, 0.22f) : new Color(0.3f, 0.2f, 0.12f, 0.22f);

            var fillArea = Stretch(Rect("Fill Area", rect), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            fillArea.sizeDelta = new Vector2(0f, 6f);
            var fill = Stretch(Rect("Fill", fillArea), Vector2.zero, Vector2.one);
            fill.gameObject.AddComponent<Image>().color = Gold;

            var handleArea = Stretch(Rect("Handle Area", rect), Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);
            var handle = Rect("Handle", handleArea);
            // The slider stretches the handle to the full 40 px height; take 14 off so it stays round.
            handle.sizeDelta = new Vector2(26f, -14f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = circle;
            handleImage.color = look == Look.Light ? WarmWhite : new Color(0.98f, 0.95f, 0.88f);
            var ring = Picture("Ring", handle, "UI_Ring", Gold);
            ring.rectTransform.sizeDelta = new Vector2(6f, 6f);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            return slider;
        }

        /// <summary>
        /// Codex's jewelled slider: the dark gold-rimmed trough (ART-101 v3) underneath, the emerald rail
        /// (ART-099) revealed from the left up to the value, and the silver knob (ART-100) on top, its
        /// centre travelling between the centres of the two round end caps.
        /// </summary>
        static Slider JewelSlider(Slider slider, RectTransform rect, float width, Sprite trackSprite, Sprite fillSprite, Texture2D knob)
        {
            float railHeight = width * trackSprite.rect.height / trackSprite.rect.width;
            const float knobSize = 50f;
            rect.sizeDelta = new Vector2(width, knobSize + 6f);
            float cap = railHeight / 2f;

            var track = Place(Rect("Track", rect), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, railHeight));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = trackSprite;
            trackImage.raycastTarget = false;

            var fill = Place(Rect("Fill", rect), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, railHeight));
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = fillSprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.raycastTarget = false;
            fill.gameObject.AddComponent<SliderFill>().Configure(slider, cap / width, 1f - cap / width);

            var handleArea = Stretch(Rect("Handle Area", rect), Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(cap, 0f);
            handleArea.offsetMax = new Vector2(-cap, 0f);
            var handle = Rect("Handle", handleArea);
            // The slider stretches the handle to the area's height; this keeps it a knobSize circle.
            handle.sizeDelta = new Vector2(knobSize, knobSize - rect.sizeDelta.y);
            var handleImage = handle.gameObject.AddComponent<RawImage>();
            handleImage.texture = knob;

            // Clicks anywhere along the slider move it, not only on the knob.
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);

            slider.fillRect = null;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            return slider;
        }

        // ---- Settings page ----

        /// <summary>A plain paper book, with localized live ink text and controls on each page.</summary>
        public static SettingsPanel SettingsPage(Transform parent)
        {
            var card = Place(Rect("SettingsCard", parent), new Vector2(0.5f, 0.5f), Vector2.zero, BookSettingsLayout.DesignSize);
            card.gameObject.AddComponent<BookSettingsLayout>();
            Picture("Book", card, "UI_SettingsBook");
            var panel = card.gameObject.AddComponent<SettingsPanel>();
            var audio = BookLabel("Audio", card, new Vector2(450f, 145f), new Vector2(520f, 180f), 90f);
            audio.Text.text = "Audio";
            audio.Text.alignment = TextAlignmentOptions.Midline;
            Set(panel, "m_AudioHeading", audio.Text);
            var title = BookLabel("Title", card, new Vector2(1220f, 145f), new Vector2(550f, 180f), 90f, "set_title");
            title.Text.alignment = TextAlignmentOptions.Midline;
            BookLine(card, "Audio rule", new Vector2(450f, 225f), new Vector2(510f, 1.5f));
            BookLine(card, "Settings rule", new Vector2(1220f, 225f), new Vector2(510f, 1.5f));

            Slider SliderRow(string key, float x, float y, float min, float max)
            {
                BookLabel(key, card, new Vector2(x, y), new Vector2(530f, 72f), 43f, key);
                var slider = BookSlider(card, new Vector2(x, y + 61f), 500f, min, max);
                slider.name = "Slider " + key;        // a name of its own, so MenuLayout.json can place it (N-215)
                return slider;
            }
            (Button, LocalizedTMP) ChoiceRow(string key, float y)
            {
                BookLabel(key, card, new Vector2(1090f, y), new Vector2(300f, 72f), 42f, key);
                var button = BookButton("Choice " + key, card, new Vector2(1380f, y), new Vector2(260f, 76f));
                var value = BookLabel("Value", button.transform, new Vector2(130f, 38f), new Vector2(180f, 72f), 40f);
                value.Text.alignment = TextAlignmentOptions.Center;
                BookLabel("Previous", button.transform, new Vector2(12f, 38f), new Vector2(30f, 60f), 38f).Text.text = "‹";
                BookLabel("Next", button.transform, new Vector2(242f, 38f), new Vector2(30f, 60f), 38f).Text.text = "›";
                return (button, value);
            }
            Set(panel, "m_Master", SliderRow("set_master", 470f, 320f, 0f, 1f));
            Set(panel, "m_Music", SliderRow("set_music", 470f, 480f, 0f, 1f));
            Set(panel, "m_Sfx", SliderRow("set_sfx", 470f, 640f, 0f, 1f));
            var language = ChoiceRow("set_language", 320f);
            Set(panel, "m_LookSpeed", SliderRow("set_look", 1220f, 440f, 0.25f, 2f));
            BookLabel("set_invert", card, new Vector2(1125f, 605f), new Vector2(370f, 76f), 42f, "set_invert");
            var invertButton = BookButton("Invert", card, new Vector2(1380f, 605f), new Vector2(100f, 80f));
            foreach (var edge in new[] { new Vector2(50f, 19f), new Vector2(50f, 61f) })
                BookLine(invertButton.transform, "Checkbox horizontal", edge, new Vector2(42f, 2f));
            foreach (var edge in new[] { new Vector2(29f, 40f), new Vector2(71f, 40f) })
                BookLine(invertButton.transform, "Checkbox vertical", edge, new Vector2(2f, 42f));
            var invertMark = BookLabel("Mark", invertButton.transform, new Vector2(50f, 40f), new Vector2(50f, 60f), 54f);
            invertMark.Text.alignment = TextAlignmentOptions.Center;
            Set(panel, "m_InvertMark", invertMark.Text);
            // Keep the existing localized value binding for the controller; the checkbox shows its state.
            var invertValue = BookLabel("Value", invertButton.transform, Vector2.zero, Vector2.one, 1f);
            invertValue.gameObject.SetActive(false);
            var quality = ChoiceRow("set_quality", 725f);
            Set(panel, "m_Language", language.Item1);
            Set(panel, "m_LanguageValue", language.Item2);
            Set(panel, "m_Invert", invertButton);
            Set(panel, "m_InvertValue", invertValue);
            Set(panel, "m_Quality", quality.Item1);
            Set(panel, "m_QualityValue", quality.Item2);
            var back = BookButton("Back", card, new Vector2(300f, 810f), new Vector2(280f, 80f));
            BookLabel("Arrow", back.transform, new Vector2(30f, 40f), new Vector2(60f, 70f), 44f).Text.text = "←";
            BookLabel("Label", back.transform, new Vector2(175f, 40f), new Vector2(200f, 70f), 43f, "menu_back");
            Set(panel, "m_Back", back);
            card.gameObject.AddComponent<MenuLayoutApplier>().Configure("settings");
            return panel;
        }

        static TMP_FontAsset s_InkFont;
        static TMP_FontAsset InkFont => s_InkFont != null ? s_InkFont :
            s_InkFont = DynamicFont("IMFellEnglish-Italic.ttf", "Book Ink SDF", Font);

        static LocalizedTMP BookLabel(string name, Transform parent, Vector2 point, Vector2 size, float fontSize, string key = null)
        {
            var rect = Place(Rect(name, parent), new Vector2(0f, 1f), new Vector2(point.x, -point.y), size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = InkFont;
            text.fontSize = fontSize;
            text.color = new Color(0.22f, 0.12f, 0.065f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            var localized = rect.gameObject.AddComponent<LocalizedTMP>();
            if (key != null)
                rect.gameObject.AddComponent<StaticLabel>().Configure(Loc.UI, key);
            return localized;
        }

        static Image BookLine(Transform parent, string name, Vector2 point, Vector2 size)
        {
            var rect = Place(Rect(name, parent), new Vector2(0f, 1f), new Vector2(point.x, -point.y), size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Ink;
            image.raycastTarget = false;
            return image;
        }

        static Button BookButton(string name, Transform parent, Vector2 point, Vector2 size)
        {
            var button = Button(name, parent, new Vector2(0f, 1f), new Vector2(point.x, -point.y), size, null, Look.Ink);
            // Tint the actual ink on hover/focus, while retaining a generous invisible hit area.
            button.gameObject.AddComponent<BookInkFeedback>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.Automatic;
            button.navigation = navigation;
            return button;
        }

        static Slider BookSlider(Transform parent, Vector2 point, float width, float min, float max)
        {
            var rect = Place(Rect("Ink Slider", parent), new Vector2(0f, 1f), new Vector2(point.x, -point.y), new Vector2(width, 52f));
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            BookLine(rect, "Track", new Vector2(width / 2f, 26f), new Vector2(width, 2f));
            var area = Stretch(Rect("Fill Area", rect), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            area.sizeDelta = new Vector2(0f, 8f);
            var fill = Stretch(Rect("Fill", area), Vector2.zero, Vector2.one);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(Ink.r, Ink.g, Ink.b, 0.75f);
            fillImage.raycastTarget = false;
            var handleArea = Stretch(Rect("Handle Area", rect), Vector2.zero, Vector2.one);
            var handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(26f, -26f);
            var knob = handle.gameObject.AddComponent<Image>();
            knob.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/UI_Circle.png");
            knob.color = Ink;
            var center = Stretch(Rect("Paper center", handle), Vector2.zero, Vector2.one);
            center.offsetMin = Vector2.one * 3f;
            center.offsetMax = Vector2.one * -3f;
            var centerImage = center.gameObject.AddComponent<Image>();
            centerImage.sprite = knob.sprite;
            centerImage.color = new Color(0.9f, 0.81f, 0.62f);
            centerImage.raycastTarget = false;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            var colors = slider.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1.5f, 1.35f, 1.2f);
            slider.colors = colors;
            return slider;
        }

        /// <summary>Lettering for a value label that switches between <paramref name="keys"/> at runtime.</summary>
        static ChoiceLettering ChoiceLettering(LocalizedTMP value, float height, string[] keys) =>
            ChoiceLettering(value.Text, (RectTransform)value.transform, height, keys);

        /// <summary>
        /// Lettering centred on <paramref name="host"/> that switches between <paramref name="keys"/> at runtime,
        /// hiding <paramref name="text"/> while a picture shows. <paramref name="maxWidth"/> shrinks long words.
        /// </summary>
        public static ChoiceLettering ChoiceLettering(TMP_Text text, RectTransform host, float height, string[] keys, float maxWidth = 0f, bool cropToInk = false)
        {
            var rect = Place(Rect("Lettering", host), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 10f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var lettering = host.gameObject.AddComponent<ChoiceLettering>();
            Set(lettering, "m_Text", text);
            Set(lettering, "m_Image", image);
            SetFloat(lettering, "m_Height", height);
            SetFloat(lettering, "m_MaxWidth", maxWidth);
            SetStrings(lettering, "m_Keys", keys);
            SetArray(lettering, "m_Chinese", System.Array.ConvertAll(keys, k => (Object)Lettering(k, "zh")));
            SetArray(lettering, "m_English", System.Array.ConvertAll(keys, k => (Object)Lettering(k, "en")));
            if (cropToInk)
            {
                // The height is then the letters' own, whatever margin each picture has.
                SetRects(lettering, "m_ChineseInk", System.Array.ConvertAll(keys, k => InkRect(Lettering(k, "zh"))));
                SetRects(lettering, "m_EnglishInk", System.Array.ConvertAll(keys, k => InkRect(Lettering(k, "en"))));
            }
            return lettering;
        }

        /// <summary>Keys "prefix0" … "prefix8", one per chapter.</summary>
        public static string[] ChapterKeys(string prefix) =>
            System.Linq.Enumerable.Range(0, 9).Select(i => prefix + i).ToArray();

        /// <summary>A warm dark backdrop that fades out at every edge (no hard card corners), a bit larger than the card.</summary>
        public static void SoftBackdrop(RectTransform card)
        {
            var back = Picture("Backdrop", card, "UI_SubtitleBand", new Color(1f, 1f, 1f, 1f));
            back.rectTransform.offsetMin = new Vector2(-260f, -200f);
            back.rectTransform.offsetMax = new Vector2(260f, 200f);
            var second = Picture("Backdrop2", card, "UI_SubtitleBand", new Color(1f, 1f, 1f, 0.8f));
            second.rectTransform.offsetMin = new Vector2(-120f, -90f);
            second.rectTransform.offsetMax = new Vector2(120f, 90f);
        }

        static void Row(Transform card, string key, float y)
        {
            var rect = Place(Rect("Row " + key, card), new Vector2(0.5f, 1f), new Vector2(-280f, -y), new Vector2(460f, 80f));
            Emerald(Label("Label", rect, 44f, WarmWhite, TextAlignmentOptions.Right, key));
        }

        // ---- Serialized fields ----

        public static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[YBR] {target.GetType().Name} has no field {field}");
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRects(Object target, string field, Rect[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).rectValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetStrings(Object target, string field, string[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
