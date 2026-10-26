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
            ("SourceArt/concept/ART-081_node_first_day_v1.png", "UI_MapStop_1.png"),
            ("SourceArt/concept/ART-082_node_scarecrow_v1.png", "UI_MapStop_2.png"),
            ("SourceArt/concept/ART-083_node_tin_woodman_v1.png", "UI_MapStop_3.png"),
            ("SourceArt/concept/ART-084_node_cowardly_lion_v1.png", "UI_MapStop_4.png"),
            ("SourceArt/concept/ART-085_node_poppies_v1.png", "UI_MapStop_5.png"),
            ("SourceArt/concept/ART-086_node_emerald_city_v1.png", "UI_MapStop_6.png"),
            ("SourceArt/concept/ART-087_node_west_witch_v1.png", "UI_MapStop_7.png"),
            ("SourceArt/concept/ART-088_node_home_v1.png", "UI_MapStop_8.png"),
        };

        /// <summary>Copies every LT_*.png Codex has delivered into the project (new or changed ones only), and the map art.</summary>
        static void SyncLettering()
        {
            if (!System.IO.Directory.Exists(k_LetteringSource))
                return;
            ProjectSetup.EnsureFolder(LetteringFolder);
            var copies = new List<(string, string)>();
            foreach (var source in System.IO.Directory.GetFiles(k_LetteringSource, "LT_*.png"))
                copies.Add((source, $"{LetteringFolder}/{System.IO.Path.GetFileName(source)}"));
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
            for (int version = 9; version >= 2; version--)
            {
                var redraw = AssetDatabase.LoadAssetAtPath<Texture2D>($"{LetteringFolder}/LT_{key}_{language}_v{version}.png");
                if (redraw != null)
                    return redraw;
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{LetteringFolder}/LT_{key}_{language}.png");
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
            label.gameObject.AddComponent<LetteringLabel>().Configure(chinese, english, image, fontSize * 1.8f);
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

        /// <summary>
        /// The settings page on an old-paper card (the dark narration paper, so light text), centred on the parent. Rows: label on the left,
        /// slider or a click-to-change value on the right, Back underneath.
        /// </summary>
        public static SettingsPanel SettingsPage(Transform parent)
        {
            var card = Place(Rect("SettingsCard", parent), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 1000f));
            // GPT's night-blue paper panel with its gold filigree (ART-104), else the soft dark backdrop.
            if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_SettingsPanel.png") is { } paper)
            {
                var back = Picture("Panel", card, "UI_SettingsPanel");
                float width = 1500f, height = width * paper.height / paper.width;
                back.rectTransform.offsetMin = new Vector2(-(width - 1240f) / 2f, -(height - 1000f) / 2f);
                back.rectTransform.offsetMax = new Vector2((width - 1240f) / 2f, (height - 1000f) / 2f);
            }
            else
                SoftBackdrop(card);
            var title = Place(Rect("Title", card), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 90f));
            Emerald(Label("Text", title, 76f, WarmWhite, TextAlignmentOptions.Center, "set_title"), 12f);
            var ornament = Place(Rect("Ornament", card), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 72f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));

            var panel = card.gameObject.AddComponent<SettingsPanel>();
            float y = 235f;
            const float step = 92f;
            Slider SliderRow(string key, float min, float max)
            {
                Row(card, key, y);
                var slider = Slider(card, new Vector2(0.5f, 1f), new Vector2(230f, -y), 460f, min, max, Look.Light);
                y += step;
                return slider;
            }
            (Button, LocalizedTMP, ChoiceLettering) ChoiceRow(string key, params string[] valueKeys)
            {
                Row(card, key, y);
                var button = Button("Choice", card, new Vector2(0.5f, 1f), new Vector2(230f, -y), new Vector2(360f, 74f), null, Look.Light);
                var value = Emerald(Label("Value", button.transform, 42f, WarmWhite, TextAlignmentOptions.Center));
                y += step;
                return (button, value, ChoiceLettering(value, 42f * 1.8f, valueKeys));
            }

            var language = ChoiceRow("set_language", "lang");
            Set(panel, "m_Master", SliderRow("set_master", 0f, 1f));
            Set(panel, "m_Music", SliderRow("set_music", 0f, 1f));
            Set(panel, "m_Sfx", SliderRow("set_sfx", 0f, 1f));
            Set(panel, "m_LookSpeed", SliderRow("set_look", 0.25f, 2f));
            var invert = ChoiceRow("set_invert", "set_on", "set_off");
            var quality = ChoiceRow("set_quality", "set_quality_smooth", "set_quality_fine");
            Set(panel, "m_Language", language.Item1);
            Set(panel, "m_LanguageValue", language.Item2);
            Set(panel, "m_Invert", invert.Item1);
            Set(panel, "m_InvertValue", invert.Item2);
            Set(panel, "m_Quality", quality.Item1);
            Set(panel, "m_QualityValue", quality.Item2);
            Set(panel, "m_LanguageLettering", language.Item3);
            Set(panel, "m_InvertLettering", invert.Item3);
            Set(panel, "m_QualityLettering", quality.Item3);
            Set(panel, "m_Back", Emerald(Button("Back", card, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(380f, 92f), "menu_back", Look.Light, 52f)));
            return panel;
        }

        /// <summary>Lettering for a value label that switches between <paramref name="keys"/> at runtime.</summary>
        static ChoiceLettering ChoiceLettering(LocalizedTMP value, float height, string[] keys) =>
            ChoiceLettering(value.Text, (RectTransform)value.transform, height, keys);

        /// <summary>
        /// Lettering centred on <paramref name="host"/> that switches between <paramref name="keys"/> at runtime,
        /// hiding <paramref name="text"/> while a picture shows. <paramref name="maxWidth"/> shrinks long words.
        /// </summary>
        public static ChoiceLettering ChoiceLettering(TMP_Text text, RectTransform host, float height, string[] keys, float maxWidth = 0f)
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
