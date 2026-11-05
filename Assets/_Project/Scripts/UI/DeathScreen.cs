using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// The page when the story has gone wrong (N-55, the user, 2026-11-04): a picture if there is one, a title and one way on, a word that swells under the
    /// pointer like the menu's. Made when it is wanted, so no chapter scene needs building for it; any chapter calls it through StoryDirector.DorothyDies.
    /// Under the notices, so an achievement shows on top of it. Waits on unscaled time; the mouse, F, Space or Enter go on.
    /// </summary>
    public static class DeathScreen
    {
#if UNITY_EDITOR
        public static bool t_Press;     // ch4_flow_sim.cs: as if a key went down
#endif
        const int k_SortingOrder = 32000;      // Hud's notices are at 32100
        const float k_Fade = 0.8f, k_Hover = 1.08f;
        static readonly Color k_Ink = new(0.93f, 0.89f, 0.8f);
        static readonly Color k_Red = new(0.86f, 0.07f, 0.05f);     // the title, large and alone on black (N-131, the user, 2026-11-05)

        public static IEnumerator Show(TMP_FontAsset font, Texture art, LocalizedString title, LocalizedString button)
        {
            var root = new GameObject("DeathScreen");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = k_SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var black = new GameObject("Black").AddComponent<Image>();
            black.transform.SetParent(root.transform, false);
            black.color = Color.black;
            Fill(black.rectTransform, Vector2.zero, Vector2.one);
            if (art != null)
            {
                // FitInParent fits to the parent and takes the anchors over, so the frame is what keeps the picture above the words.
                var frame = new GameObject("Frame", typeof(RectTransform));
                frame.transform.SetParent(root.transform, false);
                Fill((RectTransform)frame.transform, new Vector2(0.14f, 0.3f), new Vector2(0.86f, 0.96f));
                var picture = new GameObject("Picture").AddComponent<RawImage>();
                picture.transform.SetParent(frame.transform, false);
                picture.texture = art;
                var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = (float)art.width / art.height;
            }
            var heading = Words("Title", root.transform, font, art != null ? 64f : 150f, art != null ? new Vector2(0.1f, 0.15f) : new Vector2(0.1f, 0.48f), art != null ? new Vector2(0.9f, 0.3f) : new Vector2(0.9f, 0.68f));
            var word = Words("Button", root.transform, font, 42f, art != null ? new Vector2(0.3f, 0.04f) : new Vector2(0.3f, 0.3f), art != null ? new Vector2(0.7f, 0.14f) : new Vector2(0.7f, 0.42f));
            heading.color = k_Red;
            heading.fontStyle = FontStyles.Bold;
            var titleOp = title.GetLocalizedStringAsync();
            yield return titleOp;
            heading.text = titleOp.Result;
            var buttonOp = button.GetLocalizedStringAsync();
            yield return buttonOp;
            word.text = buttonOp.Result;

            for (float t = 0f; t < k_Fade; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / k_Fade;
                yield return null;
            }
            group.alpha = 1f;
            float size = 1f;
            while (true)
            {
                var mouse = Mouse.current;
                bool over = mouse != null && RectTransformUtility.RectangleContainsScreenPoint(word.rectTransform, mouse.position.ReadValue());
                size = Mathf.MoveTowards(size, over ? k_Hover : 1f, Time.unscaledDeltaTime * 0.8f);
                word.transform.localScale = Vector3.one * size;
                var keys = Keyboard.current;
                if ((over && mouse.leftButton.wasPressedThisFrame) || (keys != null && (keys.fKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)))
                    break;
#if UNITY_EDITOR
                if (t_Press)
                {
                    t_Press = false;
                    break;
                }
#endif
                yield return null;
            }
            YBR.Audio.AudioDirector.PlayFlat("UI-01", 0.7f);
            Object.Destroy(root);
        }

        static void Fill(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI Words(string name, Transform under, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
        {
            var text = new GameObject(name).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(under, false);
            Fill(text.rectTransform, min, max);
            if (font != null)
                text.font = font;
            text.fontSize = size;
            text.color = k_Ink;
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }
    }
}
