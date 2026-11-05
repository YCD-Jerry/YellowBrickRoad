using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Audio;
using YBR.Core;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The panel the three jobs are played on (N-168): a page of the bag's book, its ink and paper, drawn in code until the art comes.
    /// Motion, as pure functions of the time (<see cref="OpenPose"/>, <see cref="DonePose"/>):
    /// GOAL: a chore in the middle of the kitchen, calm, and a small good moment at the end. OPEN: 0.26 s, scale 0.94 to 1, ease-out quint, alpha in the first 0.16 s, no overshoot.
    /// DONE: on the last stroke the picture swells to 1.04 and settles over 0.45 s; the word comes 0.1 s later and holds 0.7 s; then 0.2 s out. The world goes on behind it.
    /// </summary>
    public class Ch7ChorePanel : MonoBehaviour
    {
        public enum Kind { Scrub, Sweep, Stoke }

        public const float k_Open = 0.26f, k_Swell = 0.45f, k_Hold = 0.8f, k_Close = 0.2f;
        const float k_PageW = 880f, k_PageH = 640f, k_PicW = 720f, k_PicH = 450f;
        static readonly Color k_Ink = new(0.22f, 0.12f, 0.065f), k_Paper = new(0.91f, 0.84f, 0.68f), k_PaperDark = new(0.8f, 0.71f, 0.53f);

        Canvas m_Canvas;
        CanvasGroup m_Group;
        RectTransform m_Page, m_Picture;
        TMP_FontAsset m_Font;
        Ch7Chore m_Chore;
        bool m_Left;

        // The drawn parts, one set for the job on the panel.
        Texture2D m_Grime;
        Color32[] m_GrimePixels;
        RectTransform m_Cloth, m_Broom, m_BarMark, m_BarZone;
        Image[] m_AshDots;
        Image[] m_Flames, m_LogMarks;
        Image m_SparkDot;
        LocalizedTMP m_DoneWord;

        public Ch7Chore Chore => m_Chore;

        /// <summary>The panel opening, t seconds in: its scale and alpha.</summary>
        public static (float scale, float alpha) OpenPose(float t)
        {
            float k = Mathf.Clamp01(t / k_Open);
            float eased = 1f - Mathf.Pow(1f - k, 5f);
            return (Mathf.Lerp(0.94f, 1f, eased), Mathf.Clamp01(t / 0.16f));
        }

        /// <summary>The finished picture, t seconds after the last stroke: its scale, the word's alpha, the panel's alpha.</summary>
        public static (float picture, float word, float panel) DonePose(float t)
        {
            float k = Mathf.Clamp01(t / k_Swell);
            float picture = 1f + 0.04f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
            float word = Mathf.Clamp01((t - 0.1f) / 0.2f);
            float panel = 1f - Mathf.Clamp01((t - k_Swell - k_Hold) / k_Close);
            return (picture, word, panel);
        }

        public static float DoneSeconds => k_Swell + k_Hold + k_Close;

        public static Ch7ChorePanel Create(TMP_FontAsset font, int sortingOrder)
        {
            var go = new GameObject("ChorePanel");
            var panel = go.AddComponent<Ch7ChorePanel>();
            panel.m_Font = font;
            panel.m_Canvas = go.AddComponent<Canvas>();
            panel.m_Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            panel.m_Canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            panel.m_Group = go.AddComponent<CanvasGroup>();
            go.SetActive(false);
            return panel;
        }

        /// <summary>Plays one job through. False if the player left it, unfinished: it waits there as it was.</summary>
        public IEnumerator Play(Kind kind, Ch7Chore chore, LocalizedString title, LocalizedString how, LocalizedString leave, LocalizedString done, CursorController cursor, System.Action<bool> ended)
        {
            Show(kind, chore, title, how, leave, done);
            bool wasBlocked = cursor != null && cursor.Blocked;
            if (cursor != null)
                cursor.Blocked = true;
            chore.Sounded += OnSound;
            float t = 0f;
            while (!chore.Done && !m_Left)
            {
                float dt = Time.deltaTime;
                t += dt;
                // The menu closing hands the mouse back to the camera; the job still has it.
                if (cursor != null && !cursor.Blocked && !GamePause.IsPaused)
                    cursor.Blocked = true;
                var open = OpenPose(t);
                m_Page.localScale = Vector3.one * open.scale;
                m_Group.alpha = open.alpha;
                if (dt > 0f)
                {
                    var mouse = Mouse.current;
                    var pointer = PointerOnPicture(mouse != null ? mouse.position.ReadValue() : Vector2.zero);
                    bool held = (mouse != null && mouse.leftButton.isPressed) || GameInput.Interact.IsPressed();
                    bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || GameInput.Interact.WasPressedThisFrame();
                    chore.Tick(dt, pointer, held, pressed);
                }
                Draw(t);
                yield return null;
            }
            chore.Sounded -= OnSound;
            if (chore.Done)
            {
                AudioDirector.PlayFlat("SFX-25", 0.5f);
                for (float k = 0f; k < DoneSeconds; k += Time.deltaTime)
                {
                    ShowDone(k);
                    Draw(t + k);
                    yield return null;
                }
            }
            if (cursor != null)
                cursor.Blocked = wasBlocked;
            gameObject.SetActive(false);
            ended?.Invoke(chore.Done);
        }

        void OnSound(string key, float volume) => AudioDirector.PlayFlat(key, volume);

        /// <summary>The pose after the last stroke, t seconds on. Public for the editor's samples.</summary>
        public void ShowDone(float t)
        {
            var pose = DonePose(t);
            m_Picture.localScale = Vector3.one * pose.picture;
            m_DoneWord.Text.alpha = pose.word;
            m_Group.alpha = pose.panel;
        }

        Vector2 PointerOnPicture(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Picture, screen, null, out var local);
            var rect = m_Picture.rect;
            return new Vector2(Mathf.Clamp01((local.x - rect.xMin) / rect.width), Mathf.Clamp01((local.y - rect.yMin) / rect.height));
        }

        /// <summary>Builds the page for one job and shows it. Public for the editor's samples.</summary>
        public void Show(Kind kind, Ch7Chore chore, LocalizedString title, LocalizedString how, LocalizedString leave, LocalizedString done)
        {
            gameObject.SetActive(true);
            m_Chore = chore;
            m_Left = false;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                    Destroy(transform.GetChild(i).gameObject);
                else
                    DestroyImmediate(transform.GetChild(i).gameObject);
            }
            m_Group.alpha = 0f;

            var shade = Part("Shade", transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.35f));
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            m_Page = Part("Page", transform, Vector2.zero, new Vector2(k_PageW, k_PageH), k_Paper);
            Part("Edge", m_Page, Vector2.zero, new Vector2(k_PageW - 24f, k_PageH - 24f), k_PaperDark).GetComponent<Image>().color = new Color(k_PaperDark.r, k_PaperDark.g, k_PaperDark.b, 0.35f);
            var heading = Words("Title", m_Page, new Vector2(0f, k_PageH * 0.5f - 52f), new Vector2(k_PageW - 80f, 60f), 46f);
            heading.Set(title);
            var line = Words("How", m_Page, new Vector2(0f, -k_PageH * 0.5f + 42f), new Vector2(k_PageW - 220f, 50f), 28f);
            line.Set(how);

            var back = Words("Leave", m_Page, new Vector2(k_PageW * 0.5f - 74f, -k_PageH * 0.5f + 42f), new Vector2(110f, 44f), 26f);
            back.Set(leave);
            back.Text.raycastTarget = true;
            var button = back.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => m_Left = true);
            back.gameObject.AddComponent<SwellsUnderPointer>();

            m_Picture = Part("Picture", m_Page, new Vector2(0f, 6f), new Vector2(k_PicW, k_PicH), new Color(0.3f, 0.24f, 0.18f));
            m_Picture.gameObject.AddComponent<RectMask2D>();
            switch (kind)
            {
                case Kind.Scrub: BuildScrub(); break;
                case Kind.Sweep: BuildSweep(); break;
                default: BuildStoke(); break;
            }
            m_DoneWord = Words("Done", m_Page, new Vector2(0f, 6f), new Vector2(k_PicW, 90f), 64f);
            m_DoneWord.Set(done);
            m_DoneWord.Text.fontStyle = FontStyles.Bold;
            m_DoneWord.Text.color = new Color(1f, 0.96f, 0.84f, 0f);
            Draw(0f);
        }

        /// <summary>A plain rectangle, from the picture's middle.</summary>
        RectTransform Part(string name, Transform parent, Vector2 at, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        LocalizedTMP Words(string name, Transform parent, Vector2 at, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = m_Font;
            text.fontSize = fontSize;
            text.color = k_Ink;
            text.alignment = TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            return go.AddComponent<LocalizedTMP>();
        }

        Vector2 PictureAt(Vector2 uv) => new((uv.x - 0.5f) * k_PicW, (uv.y - 0.5f) * k_PicH);

        // ---- Scrub ----

        void BuildScrub()
        {
            var clean = new Texture2D(256, 160, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[256 * 160];
            for (int y = 0; y < 160; y++)
                for (int x = 0; x < 256; x++)
                {
                    float u = (x + 0.5f) / 256f, v = (y + 0.5f) / 160f;
                    if (!Ch7Scrub.IsMetal(u, v))
                    {
                        pixels[x + y * 256] = new Color(0.3f, 0.24f, 0.18f);
                        continue;
                    }
                    // Bright copper with one soft band of light down each.
                    float band = Mathf.Exp(-Mathf.Pow((Mathf.Repeat(u, 0.44f) - 0.2f) / 0.05f, 2f));
                    pixels[x + y * 256] = Color.Lerp(new Color(0.86f, 0.5f, 0.28f), new Color(1f, 0.92f, 0.76f), band);
                }
            clean.SetPixels32(pixels);
            clean.Apply();
            Stretch("Clean", clean);

            m_Grime = new Texture2D(Ch7Scrub.W, Ch7Scrub.H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_GrimePixels = new Color32[Ch7Scrub.W * Ch7Scrub.H];
            Stretch("Grime", m_Grime);
            m_Cloth = Part("Cloth", m_Picture, Vector2.zero, new Vector2(84f, 58f), new Color(0.82f, 0.78f, 0.66f));
        }

        void Stretch(string name, Texture texture)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_Picture, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        // ---- Sweep ----

        void BuildSweep()
        {
            m_Picture.GetComponent<Image>().color = new Color(0.52f, 0.46f, 0.38f);
            for (int i = 1; i < 6; i++)
                Part("Join", m_Picture, new Vector2((i / 6f - 0.5f) * k_PicW, 0f), new Vector2(3f, k_PicH), new Color(0.38f, 0.33f, 0.27f));
            for (int i = 1; i < 4; i++)
                Part("Join", m_Picture, new Vector2(0f, (i / 4f - 0.5f) * k_PicH), new Vector2(k_PicW, 3f), new Color(0.38f, 0.33f, 0.27f));
            var pan = Ch7Sweep.Pan;
            Part("Pan", m_Picture, PictureAt(pan.center), new Vector2(pan.width * k_PicW, pan.height * k_PicH), new Color(0.2f, 0.17f, 0.15f));
            m_AshDots = new Image[Ch7Sweep.Count];
            for (int i = 0; i < m_AshDots.Length; i++)
            {
                float size = 26f + (i * 37 % 19);
                m_AshDots[i] = Part("Ash", m_Picture, Vector2.zero, new Vector2(size, size * 0.8f), new Color(0.2f, 0.18f, 0.17f)).GetComponent<Image>();
                m_AshDots[i].sprite = RoundSprite;
            }
            m_Broom = Part("Broom", m_Picture, Vector2.zero, new Vector2(14f, 190f), new Color(0.42f, 0.29f, 0.16f));
            m_Broom.pivot = new Vector2(0.5f, 0f);
            var head = Part("Head", m_Broom, new Vector2(0f, -95f + 8f), new Vector2(96f, 46f), new Color(0.74f, 0.6f, 0.28f));
            head.anchorMin = head.anchorMax = new Vector2(0.5f, 0.5f);
        }

        // ---- Stoke ----

        void BuildStoke()
        {
            m_Picture.GetComponent<Image>().color = new Color(0.1f, 0.075f, 0.06f);
            Part("Grate", m_Picture, new Vector2(0f, -76f), new Vector2(360f, 22f), new Color(0.2f, 0.18f, 0.17f));
            m_Flames = new Image[3];
            var colors = new[] { new Color(0.86f, 0.28f, 0.08f), new Color(0.98f, 0.56f, 0.12f), new Color(1f, 0.86f, 0.42f) };
            for (int i = 0; i < 3; i++)
            {
                m_Flames[i] = Part("Flame", m_Picture, new Vector2(0f, -66f), new Vector2(200f, 200f), colors[i]).GetComponent<Image>();
                m_Flames[i].sprite = RoundSprite;
                m_Flames[i].rectTransform.pivot = new Vector2(0.5f, 0f);
            }
            m_SparkDot = Part("Sparks", m_Picture, new Vector2(0f, 40f), new Vector2(14f, 14f), new Color(1f, 0.8f, 0.4f)).GetComponent<Image>();
            m_SparkDot.sprite = RoundSprite;
            m_LogMarks = new Image[Ch7Stoke.Logs];
            for (int i = 0; i < m_LogMarks.Length; i++)
                m_LogMarks[i] = Part("Log", m_Picture, new Vector2((i - (m_LogMarks.Length - 1) * 0.5f) * 58f, -112f), new Vector2(48f, 18f), new Color(0.36f, 0.25f, 0.15f)).GetComponent<Image>();
            Part("Bar", m_Picture, new Vector2(0f, -176f), new Vector2(620f, 30f), new Color(0.28f, 0.24f, 0.2f));
            m_BarZone = Part("Zone", m_Picture, new Vector2(0f, -176f), new Vector2(620f * Ch7Stoke.ZoneWidth, 30f), new Color(0.98f, 0.62f, 0.18f));
            m_BarMark = Part("Mark", m_Picture, new Vector2(0f, -176f), new Vector2(10f, 54f), new Color(1f, 0.96f, 0.84f));
        }

        // ---- Each frame ----

        void Draw(float t)
        {
            switch (m_Chore)
            {
                case Ch7Scrub scrub:
                    for (int i = 0; i < m_GrimePixels.Length; i++)
                    {
                        // A little unevenness, fixed: it's grime, not a flat colour.
                        float mottle = 0.74f + 0.26f * Mathf.Abs(Mathf.Sin(i * 12.9898f));
                        m_GrimePixels[i] = new Color32((byte)(58f * mottle), (byte)(44f * mottle), (byte)(34f * mottle), (byte)(255f * Mathf.Sqrt(scrub.Grime[i])));
                    }
                    m_Grime.SetPixels32(m_GrimePixels);
                    m_Grime.Apply();
                    if (Mouse.current != null)
                        m_Cloth.anchoredPosition = PictureAt(PointerOnPicture(Mouse.current.position.ReadValue()));
                    break;
                case Ch7Sweep sweep:
                    for (int i = 0; i < m_AshDots.Length; i++)
                    {
                        m_AshDots[i].enabled = !sweep.Gathered[i];
                        m_AshDots[i].rectTransform.anchoredPosition = PictureAt(sweep.Ash[i]);
                    }
                    m_Broom.anchoredPosition = PictureAt(sweep.Broom) + new Vector2(0f, 8f);
                    m_Broom.localRotation = Quaternion.Euler(0f, 0f, -12f * sweep.Lean);
                    break;
                case Ch7Stoke stoke:
                    float level = Mathf.Lerp(0.3f, 0.98f, stoke.Progress) * (1f + 0.14f * stoke.Flare);
                    for (int i = 0; i < 3; i++)
                    {
                        // Each tongue its own slow flicker, on a whole number of nothing: it's a fire, it needn't loop.
                        float flicker = 1f + 0.05f * Mathf.Sin(t * (5.3f + i * 2.1f) + i * 1.7f);
                        float size = 1.15f - i * 0.28f;
                        m_Flames[i].rectTransform.localScale = new Vector3(level * size * (2f - flicker), level * size * flicker * 1.25f, 1f);
                    }
                    m_SparkDot.color = new Color(1f, 0.8f, 0.4f, stoke.Sparks);
                    m_SparkDot.rectTransform.anchoredPosition = new Vector2(30f * Mathf.Sin(t * 13f), 40f + (1f - stoke.Sparks) * 90f);
                    for (int i = 0; i < m_LogMarks.Length; i++)
                        m_LogMarks[i].color = i < stoke.Laid ? new Color(0.95f, 0.55f, 0.16f) : new Color(0.36f, 0.25f, 0.15f);
                    m_BarZone.anchoredPosition = new Vector2((stoke.Zone - 0.5f) * 620f, -176f);
                    m_BarMark.anchoredPosition = new Vector2((stoke.Mark - 0.5f) * 620f, -176f);
                    break;
            }
        }

        static Sprite s_Round;

        static Sprite RoundSprite
        {
            get
            {
                if (s_Round != null)
                    return s_Round;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 8f)));
                    }
                texture.Apply();
                return s_Round = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
