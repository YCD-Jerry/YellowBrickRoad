using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// What the HUD's small motions share: easings, a closed-form spring, and the textures drawn by
    /// docs/reviews/ui-motion-20261102/gen_ui_art.py (kept in Resources so no scene has to be rebuilt to get them).
    /// </summary>
    public static class UiMotion
    {
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
        public static float OutQuint(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u * u * u; }
        public static float OutExpo(float t) { t = Mathf.Clamp01(t); return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t); }
        public static float InQuad(float t) { t = Mathf.Clamp01(t); return t * t; }
        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        /// <summary>A spring from 0 to 1: <paramref name="zeta"/> is the damping ratio, <paramref name="hz"/> its natural frequency.</summary>
        public static float Spring(float seconds, float zeta, float hz)
        {
            if (seconds <= 0f)
                return 0f;
            float w = hz * Mathf.PI * 2f;
            if (zeta >= 1f)
                return 1f - (1f + w * seconds) * Mathf.Exp(-w * seconds);
            float wd = w * Mathf.Sqrt(1f - zeta * zeta);
            return 1f - Mathf.Exp(-zeta * w * seconds) * (Mathf.Cos(wd * seconds) + zeta * w / wd * Mathf.Sin(wd * seconds));
        }

        static readonly Dictionary<string, Sprite> s_Sprites = new();

        public static Sprite Art(string name)
        {
            if (!s_Sprites.TryGetValue(name, out var sprite) || sprite == null)
                s_Sprites[name] = sprite = Resources.Load<Sprite>("UiMotion/" + name);
            return sprite;
        }

        /// <summary>A picture on the HUD that never catches the mouse.</summary>
        public static Image Part(string name, Transform parent, string art, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * size;
            var image = go.AddComponent<Image>();
            image.sprite = Art(art);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void Tint(Image image, Color color, float alpha)
        {
            color.a *= alpha;
            image.color = color;
            bool show = color.a > 0.002f;
            if (image.enabled != show)
                image.enabled = show;
        }
    }
}
