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
    /// The panel the three jobs are played on (N-168). Since the commander's review of N-194: no page and no flat boxes. The kitchen itself fills the screen,
    /// blurred and darkened round the edges (<see cref="Backdrops"/>, shots of the game), the job sharp and large in the middle, the words in warm white over it.
    /// Motion, as pure functions of the time (<see cref="OpenPose"/>, <see cref="DonePose"/>):
    /// GOAL: a chore in the middle of the kitchen, calm, and a small good moment at the end. OPEN: 0.26 s, scale 0.94 to 1, ease-out quint, alpha in the first 0.16 s, no overshoot.
    /// DONE: a clear ding on the last stroke; 0.35 s later the picture swells to 1.04 and settles over 0.45 s; the word comes 0.1 s into that and holds 0.7 s; then 0.2 s out.
    /// </summary>
    public class Ch7ChorePanel : MonoBehaviour
    {
        public enum Kind { Scrub, Sweep, Stoke, Trash }

        /// <summary>GPT's three pictures for the scrubbing (N-194): the dirty pot, the same pot clean, the rag. Readable textures; until they are in, the pot is drawn.</summary>
        public static Texture2D ScrubDirty, ScrubClean, ScrubRag;
        public static bool HaveScrubArt => ScrubDirty != null && ScrubClean != null && ScrubDirty.isReadable && ScrubClean.isReadable;
        /// <summary>Where the pot is, from the clean picture's alpha.</summary>
        public static bool PotAt(float u, float v) => ScrubClean.GetPixelBilinear(u, v).a > 0.5f;
        /// <summary>Behind each job, by <see cref="Kind"/>: the kitchen where it is done, blurred (Art/UI/Chores/T_ChoreBg_*). A missing one is a dark warm screen.</summary>
        public static Texture2D[] Backdrops;
        /// <summary>GPT's things for the rubbish and the sweeping (ART-331..334), transparent; each one missing is drawn instead.</summary>
        public static Texture2D Sack, Broom, Dustpan, BinBack, BinFront;
        const int k_ArtW = 480, k_ArtH = 300;

        // The clear ding when a job is done, before the word (音效's SFX-137, a small brass bell and a glass; the rub is Ch7Scrub's SFX-136).
        const string k_Ding = "SFX-137_clean_ding";

        public const float k_Open = 0.26f, k_Swell = 0.45f, k_Hold = 0.8f, k_Close = 0.2f, k_DingLead = 0.35f;
        const float k_ScreenW = 1920f, k_ScreenH = 1080f, k_Edge = 48f;
        static readonly Color k_Words = new(1f, 0.96f, 0.88f), k_Shadow = new(0f, 0f, 0f, 0.38f);

        Canvas m_Canvas;
        CanvasGroup m_Group;
        RectTransform m_Page, m_Picture;
        TMP_FontAsset m_Font;
        Ch7Chore m_Chore;
        bool m_Left;
        float m_PicW = 1120f, m_PicH = 700f;

        // The drawn parts, one set for the job on the panel.
        Texture2D m_Grime;
        Color32[] m_GrimePixels, m_DirtyPixels;
        RectTransform m_Cloth, m_ClothShadow, m_Broom, m_Needle, m_Bag, m_Rim;
        bool m_RimGlowOnly;
        Vector2 m_ClothWas;
        float m_ClothLean;
        Image[] m_DialTicks;
        Image[] m_AshDots;
        Image[] m_Flames;
        Image m_SparkDot;
        LocalizedTMP m_DoneWord;

        public Ch7Chore Chore => m_Chore;

        /// <summary>The last job was passed with O (N-208).</summary>
        public bool LastSkipped { get; private set; }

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
            t -= k_DingLead;
            float k = Mathf.Clamp01(t / k_Swell);
            float picture = 1f + 0.04f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
            float word = Mathf.Clamp01((t - 0.1f) / 0.2f);
            float panel = 1f - Mathf.Clamp01((t - k_Swell - k_Hold) / k_Close);
            return (picture, word, panel);
        }

        public static float DoneSeconds => k_DingLead + k_Swell + k_Hold + k_Close;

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
            scaler.referenceResolution = new Vector2(k_ScreenW, k_ScreenH);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            panel.m_Group = go.AddComponent<CanvasGroup>();
            go.SetActive(false);
            return panel;
        }

        /// <summary>Plays one job through. False if the player left it, unfinished: it waits there as it was.</summary>
        /// <param name="celebrate">False when another job follows straight on (the sweeping, then the rubbish): no swell and no word, the panel just goes.</param>
        public IEnumerator Play(Kind kind, Ch7Chore chore, LocalizedString title, LocalizedString how, LocalizedString leave, LocalizedString done, CursorController cursor, System.Action<bool> ended, bool celebrate = true)
        {
            Show(kind, chore, title, how, leave, done);
            bool wasBlocked = cursor != null && cursor.Blocked;
            if (cursor != null)
                cursor.Blocked = true;
            chore.Sounded += OnSound;
            float t = 0f;
            bool skipped = false;
            while (!chore.Done && !m_Left)
            {
                // N-208: O passes the job: counted as done, without the "challenge complete".
                if (DebugSkip.Pressed && !GamePause.IsPaused)
                {
                    skipped = true;
                    break;
                }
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
            if (chore.Done && celebrate)
            {
                // The ding first, then the picture swells and the word comes.
                AudioDirector.PlayFlat(k_Ding, 0.45f);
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
            LastSkipped = skipped;
            ended?.Invoke(chore.Done || skipped);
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

        /// <summary>Builds the screen for one job and shows it. Public for the editor's samples.</summary>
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

            // The kitchen, filling the screen whatever its shape (the picture is 16:9; wider or taller screens crop it, never stretch it).
            var behind = new GameObject("Kitchen", typeof(RectTransform)).GetComponent<RectTransform>();
            behind.SetParent(transform, false);
            behind.anchorMin = Vector2.zero;
            behind.anchorMax = Vector2.one;
            behind.offsetMin = behind.offsetMax = Vector2.zero;
            var photo = new GameObject("Photo", typeof(RectTransform)).GetComponent<RectTransform>();
            photo.SetParent(behind, false);
            var picture = photo.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            var backdrop = Backdrops != null && (int)kind < Backdrops.Length ? Backdrops[(int)kind] : null;
            if (backdrop != null)
                picture.texture = backdrop;
            else
                picture.color = new Color(0.12f, 0.09f, 0.07f);
            var fitter = photo.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            m_Page = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Page.SetParent(transform, false);
            m_Page.sizeDelta = new Vector2(k_ScreenW, k_ScreenH);
            var heading = Words("Title", m_Page, new Vector2(0f, k_ScreenH * 0.5f - 92f), new Vector2(1400f, 70f), 54f);
            heading.Set(title);
            var line = Words("How", m_Page, new Vector2(0f, k_ScreenH * 0.5f - 152f), new Vector2(1400f, 50f), 30f);
            line.Set(how);

            // Leave, in the bottom-right corner, 48 in from the screen's edges (N-189).
            var back = Words("Leave", transform, Vector2.zero, new Vector2(240f, 50f), 30f);
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(1f, 0f);
            backRect.anchoredPosition = new Vector2(-k_Edge, k_Edge);
            back.Text.alignment = TextAlignmentOptions.BottomRight;
            back.Set(leave);
            back.Text.raycastTarget = true;
            var button = back.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => m_Left = true);
            back.gameObject.AddComponent<SwellsUnderPointer>();

            // The job, large: the pot at three fifths of the screen's height (its art is four fifths of the picture), the others a little smaller.
            (m_PicW, m_PicH) = kind == Kind.Scrub ? (1296f, 810f) : (1120f, 700f);
            m_Picture = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Picture.SetParent(m_Page, false);
            m_Picture.sizeDelta = new Vector2(m_PicW, m_PicH);
            m_Picture.anchoredPosition = new Vector2(0f, kind == Kind.Scrub ? -40f : -60f);
            switch (kind)
            {
                case Kind.Scrub: BuildScrub(); break;
                case Kind.Sweep: BuildSweep(); break;
                case Kind.Trash: BuildTrash(); break;
                default: BuildStoke(); break;
            }
            // Not bold: bold widens the glyphs past their atlas cells and the underlay shadow then shows a box beside the word.
            m_DoneWord = Words("Done", m_Page, new Vector2(0f, 0f), new Vector2(1200f, 120f), 84f);
            m_DoneWord.Set(done);
            m_DoneWord.Text.color = new Color(k_Words.r, k_Words.g, k_Words.b, 0f);
            Draw(0f);
        }

        /// <summary>A shape from its parent's middle, drawn with one of the sprites below (sliced when the sprite has corners to keep).</summary>
        RectTransform Part(string name, Transform parent, Vector2 at, Vector2 size, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;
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
            text.color = k_Words;
            text.alignment = TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            StoryLayout.AddShadow(text);
            return go.AddComponent<LocalizedTMP>();
        }

        Vector2 PictureAt(Vector2 uv) => new((uv.x - 0.5f) * m_PicW, (uv.y - 0.5f) * m_PicH);

        /// <summary>A soft shadow under something resting on a surface: a dark blur, wider than tall.</summary>
        void Shadow(Transform parent, Vector2 at, Vector2 size, float dark = 0.45f) => Part("Shadow", parent, at, size, new Color(0f, 0f, 0f, dark), SoftSprite);

        // ---- Scrub ----

        void BuildScrub()
        {
            m_DirtyPixels = null;
            if (HaveScrubArt)
            {
                // GPT's clean pot under, the dirty one over it with the grime's share of its alpha, the rag on the pointer, tilted, its shadow under it.
                Shadow(m_Picture, PictureAt(new Vector2(0.5f, 0.105f)), new Vector2(m_PicW * 0.56f, m_PicH * 0.13f), 0.75f);
                Stretch("Clean", ScrubClean);
                m_DirtyPixels = new Color32[k_ArtW * k_ArtH];
                for (int y = 0; y < k_ArtH; y++)
                    for (int x = 0; x < k_ArtW; x++)
                        m_DirtyPixels[x + y * k_ArtW] = ScrubDirty.GetPixelBilinear((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH);
                m_Grime = new Texture2D(k_ArtW, k_ArtH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                m_GrimePixels = new Color32[k_ArtW * k_ArtH];
                Stretch("Dirty", m_Grime);
                var ragSize = new Vector2(m_PicW * 0.22f, m_PicW * 0.22f * 0.75f);
                m_ClothShadow = Rag("RagShadow", ragSize, new Color(0f, 0f, 0f, 0.38f));
                m_Cloth = Rag("Rag", ragSize, Color.white);
                m_Cloth.anchoredPosition = m_ClothWas = PictureAt(k_RagRest);     // it starts where it rests, beside the pot
                return;
            }
            var clean = new Texture2D(256, 160, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[256 * 160];
            for (int y = 0; y < 160; y++)
                for (int x = 0; x < 256; x++)
                {
                    float u = (x + 0.5f) / 256f, v = (y + 0.5f) / 160f;
                    if (!Ch7Scrub.IsMetal(u, v))
                    {
                        pixels[x + y * 256] = new Color32(0, 0, 0, 0);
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
            m_ClothShadow = Part("ClothShadow", m_Picture, Vector2.zero, new Vector2(110f, 76f), new Color(0f, 0f, 0f, 0.35f), SoftSprite);
            m_Cloth = Part("Cloth", m_Picture, Vector2.zero, new Vector2(110f, 76f), new Color(0.86f, 0.82f, 0.7f), RoundSprite);
            m_Cloth.anchoredPosition = m_ClothWas = PictureAt(k_RagRest);
        }

        RectTransform Rag(string name, Vector2 size, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_Picture, false);
            rect.sizeDelta = size;
            if (ScrubRag != null)
            {
                var rag = go.AddComponent<RawImage>();
                rag.texture = ScrubRag;
                rag.color = tint;
                rag.raycastTarget = false;
            }
            else
            {
                var image = go.AddComponent<Image>();
                image.sprite = RoundSprite;
                image.color = tint.a < 1f ? tint : new Color(0.86f, 0.82f, 0.7f);
                image.raycastTarget = false;
            }
            return rect;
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

        /// <summary>One of GPT's pictures in the job, at its own shape: this tall, its <paramref name="pivot"/> at <paramref name="at"/>.</summary>
        RectTransform Art(string name, Texture texture, Vector2 at, float height, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_Picture, false);
            rect.pivot = pivot;
            rect.sizeDelta = new Vector2(height * texture.width / texture.height, height);
            rect.anchoredPosition = at;
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return rect;
        }

        // ---- Sweep ----

        void BuildSweep()
        {
            // The kitchen floor is the backdrop: the pan, the ash and the broom on it, soft-edged, each with its shadow.
            var pan = Ch7Sweep.Pan;
            var panAt = PictureAt(pan.center);
            var panSize = new Vector2(pan.width * m_PicW, pan.height * m_PicH);
            Shadow(m_Picture, panAt + new Vector2(10f, -12f), panSize * 1.1f);
            if (Dustpan != null)
                Art("Pan", Dustpan, panAt, panSize.y * 1.5f, new Vector2(0.36f, 0.5f));     // ART-334: its scoop (the left third) over the pan's place, the handle out to the right
            else
            {
                Part("Pan", m_Picture, panAt, panSize, new Color(0.17f, 0.15f, 0.14f), RoundedSprite);
                Part("PanLip", m_Picture, panAt + new Vector2(-panSize.x * 0.5f + 8f, 0f), new Vector2(10f, panSize.y * 0.96f), new Color(0.34f, 0.31f, 0.28f), RoundedSprite);
            }
            m_AshDots = new Image[Ch7Sweep.Count];
            for (int i = 0; i < m_AshDots.Length; i++)
            {
                float size = 70f + (i * 37 % 41);     // soft heaps of ash, big enough to read on the flagstones
                m_AshDots[i] = Part("Ash", m_Picture, Vector2.zero, new Vector2(size, size * 0.75f), new Color(0.13f, 0.12f, 0.11f, 0.95f), SoftSprite).GetComponent<Image>();
            }
            if (Broom != null)
            {
                m_Broom = Art("Broom", Broom, Vector2.zero, 420f, new Vector2(0.5f, 0.04f));     // ART-333: held by the bristles' tips
                return;
            }
            m_Broom = Part("Broom", m_Picture, Vector2.zero, new Vector2(16f, 230f), new Color(0.46f, 0.31f, 0.17f), RoundedSprite);
            m_Broom.pivot = new Vector2(0.5f, 0f);
            var head = Part("Head", m_Broom, new Vector2(0f, -115f + 10f), new Vector2(116f, 56f), new Color(0.78f, 0.63f, 0.3f), RoundedSprite);
            head.anchorMin = head.anchorMax = new Vector2(0.5f, 0.5f);
        }

        // ---- Stoke ----

        // The dial at the bottom of the screen, under the hearth's fire (screen units from the middle).
        const float k_DialRadius = 170f, k_DialY = -470f, k_FireY = -245f;     // the fire on the logs of bg_stoke (shot again from higher, commander's review)
        const int k_DialTicks = 41;

        /// <summary>The dial's angle for a place along it, 0 left to 1 right, degrees from +x.</summary>
        static float DialAngle(float along) => Mathf.Lerp(170f, 10f, along);

        void BuildStoke()
        {
            // The hearth is the backdrop, its logs at the middle bottom: the fire is light over them, soft, growing with each good press.
            m_Flames = new Image[3];
            var colors = new[] { new Color(0.95f, 0.36f, 0.08f, 0.75f), new Color(1f, 0.6f, 0.16f, 0.75f), new Color(1f, 0.88f, 0.5f, 0.8f) };
            for (int i = 0; i < 3; i++)
            {
                m_Flames[i] = Part("Flame", m_Page, new Vector2(0f, k_FireY), new Vector2(230f, 230f), colors[i], SoftSprite).GetComponent<Image>();
                m_Flames[i].rectTransform.pivot = new Vector2(0.5f, 0.15f);
            }
            m_SparkDot = Part("Sparks", m_Page, new Vector2(0f, k_FireY + 80f), new Vector2(18f, 18f), new Color(1f, 0.8f, 0.4f), SoftSprite).GetComponent<Image>();
            // The dial: a soft dark ground under the ticks so they read on any picture, no box.
            Part("DialGround", m_Page, new Vector2(0f, k_DialY + k_DialRadius * 0.45f), new Vector2(k_DialRadius * 2.9f, k_DialRadius * 1.7f), new Color(0f, 0f, 0f, 0.5f), SoftSprite);
            m_DialTicks = new Image[k_DialTicks];
            for (int i = 0; i < k_DialTicks; i++)
            {
                float along = i / (k_DialTicks - 1f), angle = DialAngle(along) * Mathf.Deg2Rad;
                var tick = Part("Tick", m_Page, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * k_DialRadius + new Vector2(0f, k_DialY), new Vector2(26f, 8f), new Color(0.9f, 0.86f, 0.78f, 0.5f), RoundedSprite);
                tick.localRotation = Quaternion.Euler(0f, 0f, DialAngle(along));
                m_DialTicks[i] = tick.GetComponent<Image>();
            }
            m_Needle = Part("Needle", m_Page, new Vector2(0f, k_DialY), new Vector2(8f, k_DialRadius + 14f), k_Words, RoundedSprite);
            m_Needle.pivot = new Vector2(0.5f, 0f);
            m_Needle.anchoredPosition = new Vector2(0f, k_DialY);
            Part("Hub", m_Page, new Vector2(0f, k_DialY), new Vector2(26f, 26f), k_Words, RoundSprite);
        }

        // ---- The rubbish ----

        void BuildTrash()
        {
            // Outside the kitchen door: the bin standing on the flagstones, shaded like a tin drum, the sack in it, a shadow on the stones.
            float binW = Ch7Trash.BinHalf * 2f * m_PicW, binH = Ch7Trash.Rim * m_PicH;
            var binAt = new Vector2((Ch7Trash.BinX - 0.5f) * m_PicW, -m_PicH * 0.5f + binH * 0.5f);
            Shadow(m_Picture, new Vector2(binAt.x + binW * 0.18f, -m_PicH * 0.5f + 6f), new Vector2(binW * 1.7f, 70f));
            bool binArt = BinBack != null && BinFront != null;
            var binFoot = new Vector2(binAt.x, -m_PicH * 0.5f);
            // ART-331 v1n (1000x1300): the bin's foot is at 1149 px down the canvas, the front of its rim at 267 px, its sides at 176 and 817. The rim goes at the chore's rim height.
            float binArtHigh = binH * 1300f / (1149f - 267f), mouthW = binArtHigh * 641f / 1300f;
            var binPivot = new Vector2(0.5f, (1300f - 1149f) / 1300f);
            if (binArt)
                Art("BinBack", BinBack, binFoot, binArtHigh, binPivot);
            else
                Part("BinBack", m_Picture, binAt, new Vector2(binW, binH), new Color(0.22f, 0.21f, 0.2f), DrumSprite);
            // The bag goes between the bin's back and its front, so only what is above the rim shows.
            if (Sack != null)
            {
                m_Bag = Art("Bag", Sack, Vector2.zero, Ch7Trash.BagHeight * m_PicH * 1.15f, new Vector2(0.5f, 0.02f));     // ART-332
                // Commander: a sack wider than the bin cannot be in it. A little narrower than the bin's mouth, so only its neck shows over the rim.
                var size = m_Bag.sizeDelta;
                m_Bag.sizeDelta = new Vector2(Mathf.Min(size.x, (binArt ? mouthW : binW) * 0.9f), size.y);
            }
            else
            {
                m_Bag = Part("Bag", m_Picture, Vector2.zero, new Vector2(Ch7Trash.BagHalf * 2f * m_PicW, Ch7Trash.BagHeight * m_PicH), new Color(0.3f, 0.33f, 0.24f), SackSprite);
                m_Bag.pivot = new Vector2(0.5f, 0f);
                var knot = Part("Knot", m_Bag, new Vector2(0f, Ch7Trash.BagHeight * m_PicH * 0.5f + 16f), new Vector2(52f, 40f), new Color(0.34f, 0.37f, 0.27f), SackSprite);
                knot.anchorMin = knot.anchorMax = new Vector2(0.5f, 0.5f);
            }
            m_RimGlowOnly = binArt;
            if (binArt)
                Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);
            else
            {
                Part("BinFront", m_Picture, binAt, new Vector2(binW, binH), new Color(0.62f, 0.6f, 0.56f), DrumSprite);
                for (int i = -1; i <= 1; i += 2)
                    Part("Band", m_Picture, binAt + new Vector2(0f, i * binH * 0.25f), new Vector2(binW * 1.02f, 12f), new Color(0.4f, 0.38f, 0.35f), DrumSprite);
            }
            // The rim: drawn, or over GPT's bin only a warm glow when the sack catches on it.
            m_Rim = Part("Rim", m_Picture, new Vector2(binAt.x, -m_PicH * 0.5f + binH), new Vector2(binW + 24f, 26f), new Color(0.74f, 0.72f, 0.68f), binArt ? SoftSprite : RoundSprite);
        }

        // ---- Each frame ----

        void Draw(float t)
        {
            switch (m_Chore)
            {
                case Ch7Scrub scrub when m_DirtyPixels != null:
                    // GPT's dirty pot, as much of it as the grime left.
                    for (int y = 0; y < k_ArtH; y++)
                        for (int x = 0; x < k_ArtW; x++)
                        {
                            int i = x + y * k_ArtW;
                            var dirty = m_DirtyPixels[i];
                            dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH) * 1.3f));     // a soft edge to each stroke
                            m_GrimePixels[i] = dirty;
                        }
                    m_Grime.SetPixels32(m_GrimePixels);
                    m_Grime.Apply();
                    MoveCloth();
                    break;
                case Ch7Scrub scrub:
                    for (int i = 0; i < m_GrimePixels.Length; i++)
                    {
                        // A little unevenness, fixed: it's grime, not a flat colour.
                        float mottle = 0.74f + 0.26f * Mathf.Abs(Mathf.Sin(i * 12.9898f));
                        m_GrimePixels[i] = new Color32((byte)(58f * mottle), (byte)(44f * mottle), (byte)(34f * mottle), (byte)(255f * Mathf.Sqrt(scrub.Grime[i])));
                    }
                    m_Grime.SetPixels32(m_GrimePixels);
                    m_Grime.Apply();
                    MoveCloth();
                    break;
                case Ch7Sweep sweep:
                    for (int i = 0; i < m_AshDots.Length; i++)
                    {
                        m_AshDots[i].enabled = !sweep.Gathered[i];
                        m_AshDots[i].rectTransform.anchoredPosition = PictureAt(sweep.Ash[i]);
                    }
                    m_Broom.anchoredPosition = PictureAt(sweep.Broom) + new Vector2(0f, 10f);
                    m_Broom.localRotation = Quaternion.Euler(0f, 0f, -12f * sweep.Lean);
                    break;
                case Ch7Stoke stoke:
                    float level = Mathf.Lerp(0.35f, 1.05f, stoke.Progress) * (1f + 0.14f * stoke.Flare);
                    for (int i = 0; i < 3; i++)
                    {
                        // Each tongue its own slow flicker, on a whole number of nothing: it's a fire, it needn't loop.
                        float flicker = 1f + 0.06f * Mathf.Sin(t * (5.3f + i * 2.1f) + i * 1.7f);
                        float size = 1.15f - i * 0.28f;
                        m_Flames[i].rectTransform.localScale = new Vector3(level * size * (2f - flicker), level * size * flicker * 1.35f, 1f);
                    }
                    m_SparkDot.color = new Color(1f, 0.8f, 0.4f, stoke.Sparks);
                    m_SparkDot.rectTransform.anchoredPosition = new Vector2(34f * Mathf.Sin(t * 13f), k_FireY + 90f + (1f - stoke.Sparks) * 90f);
                    for (int i = 0; i < m_DialTicks.Length; i++)
                    {
                        bool good = Mathf.Abs(i / (k_DialTicks - 1f) - stoke.Zone) <= Ch7Stoke.ZoneWidth * 0.5f;
                        m_DialTicks[i].color = good ? new Color(1f, 0.66f, 0.2f) : new Color(0.9f, 0.86f, 0.78f, 0.5f);
                    }
                    m_Needle.localRotation = Quaternion.Euler(0f, 0f, DialAngle(stoke.Mark) - 90f);
                    break;
                case Ch7Trash trash:
                    m_Bag.anchoredPosition = PictureAt(new Vector2(trash.X, trash.Bottom));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, -9f * trash.Lean);
                    m_Rim.GetComponent<Image>().color = trash.Caught ? new Color(0.95f, 0.72f, 0.5f, m_RimGlowOnly ? 0.7f : 1f) : new Color(0.74f, 0.72f, 0.68f, m_RimGlowOnly ? 0f : 1f);
                    break;
            }
        }

        /// <summary>Where the rag lies while nobody holds it: right of the pot and low, clear of the words (commander's review).</summary>
        static readonly Vector2 k_RagRest = new(0.84f, 0.2f);

        /// <summary>
        /// The rag: on the pointer while the button or F is held, otherwise eased back to its place right of the pot. Tilted, leaning a little the way it
        /// moves; its shadow a little down and right of it. Never up over the title and the line under it.
        /// </summary>
        void MoveCloth()
        {
            var mouse = Mouse.current;
            bool held = (mouse != null && mouse.leftButton.isPressed) || GameInput.Interact.IsPressed();
            var want = held && mouse != null ? PictureAt(PointerOnPicture(mouse.position.ReadValue())) : PictureAt(k_RagRest);
            float wordsBottom = k_ScreenH * 0.5f - 152f - 25f - m_Picture.anchoredPosition.y;
            want.y = Mathf.Min(want.y, wordsBottom - m_Cloth.sizeDelta.y * 0.55f - 16f);
            float dt = Mathf.Max(Time.deltaTime, 1f / 120f);
            var at = Application.isPlaying ? Vector2.Lerp(m_Cloth.anchoredPosition, want, 1f - Mathf.Exp(-dt / (held ? 0.03f : 0.2f))) : want;
            float lean = Mathf.Clamp((at.x - m_ClothWas.x) / dt * -0.01f, -8f, 8f);
            m_ClothLean = Mathf.Lerp(m_ClothLean, lean, 1f - Mathf.Exp(-dt / 0.08f));
            m_ClothWas = at;
            m_Cloth.anchoredPosition = at;
            m_Cloth.localRotation = Quaternion.Euler(0f, 0f, -14f + m_ClothLean);
            m_ClothShadow.anchoredPosition = at + new Vector2(16f, -22f);
            m_ClothShadow.localRotation = m_Cloth.localRotation;
        }

        // ---- Shapes, made once ----

        static Sprite s_Round, s_Soft, s_Rounded, s_Drum, s_Sack;

        static Sprite Made(int w, int h, System.Func<float, float, Color> pixel, Vector4 border = default)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    texture.SetPixel(x, y, pixel((x + 0.5f) / w, (y + 0.5f) / h));
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>A disc with a crisp edge.</summary>
        static Sprite RoundSprite => s_Round != null ? s_Round : s_Round = Made(64, 64, (u, v) =>
        {
            float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 16f));
        });

        /// <summary>A blur: full in the middle, nothing at the edge (glow, shadow, ash).</summary>
        static Sprite SoftSprite => s_Soft != null ? s_Soft : s_Soft = Made(64, 64, (u, v) =>
        {
            float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-d * d * 3.2f) - 0.04f));
        });

        /// <summary>A rectangle with round corners (sliced, so it keeps them at any size).</summary>
        static Sprite RoundedSprite => s_Rounded != null ? s_Rounded : s_Rounded = Made(32, 32, (u, v) =>
        {
            var p = new Vector2(Mathf.Abs(u - 0.5f) * 32f, Mathf.Abs(v - 0.5f) * 32f) - new Vector2(10f, 10f);
            float d = new Vector2(Mathf.Max(p.x, 0f), Mathf.Max(p.y, 0f)).magnitude - 6f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
        }, new Vector4(12f, 12f, 12f, 12f));

        /// <summary>A tin drum's light, dark at both sides and bright a little left of the middle, top to bottom the same; tinted by the image.</summary>
        static Sprite DrumSprite => s_Drum != null ? s_Drum : s_Drum = Made(64, 8, (u, v) =>
        {
            float x = (u - 0.42f) * 2.1f;
            float light = Mathf.Clamp01(1f - x * x) * 0.75f + 0.25f + 0.2f * Mathf.Exp(-Mathf.Pow((u - 0.33f) / 0.05f, 2f));
            return new Color(light, light, light, 1f);
        });

        /// <summary>A sack: a round-topped lump, lit from the upper left, its edge soft.</summary>
        static Sprite SackSprite => s_Sack != null ? s_Sack : s_Sack = Made(64, 64, (u, v) =>
        {
            float dx = (u - 0.5f) * 2f, dy = (v - 0.45f) * 2f;
            float d = Mathf.Sqrt(dx * dx * (dy < 0f ? 0.8f : 1f) + dy * dy * 0.9f);
            float light = Mathf.Clamp01(0.6f + 0.45f * (-dx * 0.5f + dy * 0.6f));
            return new Color(light, light, light, Mathf.Clamp01((1.02f - d) * 10f));
        });
    }
}
