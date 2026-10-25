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

        public static TMP_FontAsset Font => s_Font != null ? s_Font : s_Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ProjectSetup.FontAssetPath);

        public static Color TextColor(Look look) => look == Look.Light ? WarmWhite : Ink;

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
            UiArt.ConfigureTextures();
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
                rect.gameObject.AddComponent<StaticLabel>().Configure(Loc.UI, key);
            return localized;
        }

        /// <summary>A soft pill-shaped button: the band texture brightens under the mouse.</summary>
        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string key, Look look, float fontSize = 34f)
        {
            var rect = Place(Rect(name, parent), anchor, position, size);
            var back = rect.gameObject.AddComponent<RawImage>();
            back.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/UI_SubtitleBand.png");
            back.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            var colors = button.colors;
            if (look == Look.Light)
            {
                colors.normalColor = new Color(1f, 1f, 1f, 0.55f);
                colors.highlightedColor = new Color(1f, 0.92f, 0.75f, 1f);
                colors.pressedColor = new Color(1f, 0.85f, 0.6f, 1f);
                colors.selectedColor = colors.normalColor;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.2f);
            }
            else
            {
                // On paper the band reads as a faint brown wash that deepens on hover.
                colors.normalColor = new Color(0.55f, 0.4f, 0.25f, 0.12f);
                colors.highlightedColor = new Color(0.55f, 0.38f, 0.2f, 0.32f);
                colors.pressedColor = new Color(0.5f, 0.32f, 0.16f, 0.45f);
                colors.selectedColor = colors.normalColor;
                colors.disabledColor = new Color(0.5f, 0.45f, 0.4f, 0.06f);
            }
            colors.fadeDuration = 0.15f;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;     // no stuck "selected" look after a click
            button.navigation = navigation;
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

        // ---- Settings page ----

        /// <summary>
        /// The settings page on an old-paper card (the dark narration paper, so light text), centred on the parent. Rows: label on the left,
        /// slider or a click-to-change value on the right, Back underneath.
        /// </summary>
        public static SettingsPanel SettingsPage(Transform parent)
        {
            var card = Place(Rect("SettingsCard", parent), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 900f));
            SoftBackdrop(card);
            var title = Place(Rect("Title", card), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 90f));
            Label("Text", title, 56f, WarmWhite, TextAlignmentOptions.Center, "set_title");
            var ornament = Place(Rect("Ornament", card), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 72f));
            Picture("Line", ornament, "UI_Ornament", new Color(0.88f, 0.72f, 0.45f, 0.9f));

            var panel = card.gameObject.AddComponent<SettingsPanel>();
            float y = 230f;
            const float step = 78f;
            Slider SliderRow(string key, float min, float max)
            {
                Row(card, key, y);
                var slider = Slider(card, new Vector2(0.5f, 1f), new Vector2(210f, -y), 420f, min, max, Look.Light);
                y += step;
                return slider;
            }
            (Button, LocalizedTMP) ChoiceRow(string key)
            {
                Row(card, key, y);
                var button = Button("Choice", card, new Vector2(0.5f, 1f), new Vector2(210f, -y), new Vector2(300f, 58f), null, Look.Light);
                var value = Label("Value", button.transform, 32f, WarmWhite, TextAlignmentOptions.Center);
                y += step;
                return (button, value);
            }

            var language = ChoiceRow("set_language");
            Set(panel, "m_Master", SliderRow("set_master", 0f, 1f));
            Set(panel, "m_Music", SliderRow("set_music", 0f, 1f));
            Set(panel, "m_Sfx", SliderRow("set_sfx", 0f, 1f));
            Set(panel, "m_LookSpeed", SliderRow("set_look", 0.25f, 2f));
            var invert = ChoiceRow("set_invert");
            var quality = ChoiceRow("set_quality");
            Set(panel, "m_Language", language.Item1);
            Set(panel, "m_LanguageValue", language.Item2);
            Set(panel, "m_Invert", invert.Item1);
            Set(panel, "m_InvertValue", invert.Item2);
            Set(panel, "m_Quality", quality.Item1);
            Set(panel, "m_QualityValue", quality.Item2);
            Set(panel, "m_Back", Button("Back", card, new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(300f, 66f), "menu_back", Look.Light));
            return panel;
        }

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
            var rect = Place(Rect("Row " + key, card), new Vector2(0.5f, 1f), new Vector2(-280f, -y), new Vector2(420f, 60f));
            Label("Label", rect, 32f, WarmWhite, TextAlignmentOptions.Right, key);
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
