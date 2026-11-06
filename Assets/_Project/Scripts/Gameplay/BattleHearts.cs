using System;
using UnityEngine;
using UnityEngine.UI;

namespace YBR.Gameplay
{
    /// <summary>
    /// The little hearts in the corner of the page (docs/chapters/ch7_plan.md: no health bar). Five, a moment's grace after each loss. Its own small canvas, so the shared Hud is untouched; GPT's full and empty
    /// heart (ART-285), or one drawn here if it has none. Works without its canvas, so a script can step a fight in edit mode.
    /// </summary>
    public class BattleHearts : MonoBehaviour
    {
        public const int Most = 5;
        const float k_Grace = 1.3f, k_Heart = 44f;

        [SerializeField] Sprite m_Full, m_Empty;

        Image[] m_Images;
        GameObject m_Canvas;
        float m_Grace, m_Pulse;
        static Sprite s_Heart;

        public int Hearts { get; private set; } = Most;
        public bool Empty => Hearts <= 0;
        public event Action Hurt;

        public void Configure(Sprite full, Sprite empty)
        {
            m_Full = full;
            m_Empty = empty;
        }

        public void Fill()
        {
            Hearts = Most;
            m_Grace = 0f;
            Paint();
        }

        /// <summary>One heart gone, unless she was hurt a moment ago.</summary>
        public bool Lose()
        {
            if (m_Grace > 0f || Hearts <= 0)
                return false;
            Hearts--;
            m_Grace = k_Grace;
            m_Pulse = 1f;
            Paint();
            Hurt?.Invoke();
            return true;
        }

        public void Heal(int hearts)
        {
            Hearts = Mathf.Min(Most, Hearts + hearts);
            m_Pulse = 1f;
            Paint();
        }

        public void Tick(float dt)
        {
            m_Grace = Mathf.Max(0f, m_Grace - dt);
            m_Pulse = Mathf.Max(0f, m_Pulse - dt * 3f);
            if (m_Images == null)
                return;
            float scale = 1f + m_Pulse * 0.25f;
            foreach (var image in m_Images)
                image.rectTransform.localScale = Vector3.one * scale;
        }

        /// <summary>Puts them on the screen, under the Hud's own canvas so its black still covers them.</summary>
        public void Show(int sortingOrder)
        {
            if (m_Canvas == null)
                Build(sortingOrder);
            m_Canvas.SetActive(true);
            Paint();
        }

        public void Hide()
        {
            if (m_Canvas != null)
                m_Canvas.SetActive(false);
        }

        void Build(int sortingOrder)
        {
            m_Canvas = new GameObject("BattleHeartsCanvas");
            m_Canvas.transform.SetParent(transform, false);
            var canvas = m_Canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = m_Canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            m_Images = new Image[Most];
            for (int i = 0; i < Most; i++)
            {
                var go = new GameObject("Heart" + i);
                go.transform.SetParent(m_Canvas.transform, false);
                var image = go.AddComponent<Image>();
                image.sprite = HeartSprite;
                image.raycastTarget = false;
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
                // N-214: they sat on the play/pause and lock marks. Now a row under them: the same right edge 48 in from the screen (N-189),
                // the marks' own gap of 14 below their 56 (HudStatus), the row's midline level across all five.
                rect.sizeDelta = new Vector2(k_Heart, k_Heart);
                rect.anchoredPosition = new Vector2(-48f - (Most - 1 - i) * (k_Heart + 8f), -48f - 56f - 14f);
                m_Images[i] = image;
            }
        }

        void Paint()
        {
            if (m_Images == null)
                return;
            for (int i = 0; i < Most; i++)
            {
                if (m_Full != null && m_Empty != null)
                {
                    m_Images[i].sprite = i < Hearts ? m_Full : m_Empty;
                    m_Images[i].color = Color.white;
                }
                else
                    m_Images[i].color = i < Hearts ? new Color(0.86f, 0.17f, 0.2f, 1f) : new Color(0.15f, 0.12f, 0.12f, 0.55f);
            }
        }

        static Sprite HeartSprite
        {
            get
            {
                if (s_Heart != null)
                    return s_Heart;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        // (x^2 + y^2 - 1)^3 - x^2 y^3 <= 0, the usual heart.
                        float u = (x + 0.5f) / size * 2.6f - 1.3f, v = (y + 0.5f) / size * 2.6f - 1.2f;
                        float a = u * u + v * v - 1f;
                        float inside = a * a * a - u * u * v * v * v;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(-inside * 40f)));
                    }
                texture.Apply();
                s_Heart = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
                return s_Heart;
            }
        }
    }
}
