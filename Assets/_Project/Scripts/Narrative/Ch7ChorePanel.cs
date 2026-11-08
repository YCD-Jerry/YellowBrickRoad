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
    /// The panel the three jobs are played on (N-168), after the target pictures the commander approved for N-228 (SourceArt/concept/ART-341, 342, 344; 343 v2):
    /// the kitchen blurred and dark behind (<see cref="Backdrops"/>), the job's things large and sharp in the middle, painted (GPT's art; cut from the target
    /// pictures until ART-349/350 come), a row of copper beads under it, one lit per step. No boxes, no drawn shapes but light and shadow.
    /// Motion, as pure functions of the time (<see cref="OpenPose"/>, <see cref="DonePose"/>):
    /// GOAL: a chore in the middle of the kitchen, quick to read, every step answered; a short good moment at the end, then back to the game by itself.
    /// OPEN: 0.26 s, scale 0.94 to 1, ease-out quint, alpha in the first 0.16 s. STEP: the new bead swells to 1.3 and settles over 0.25 s (ease-out back).
    /// DONE: the job's own flourish (the fire roars, a shine crosses the pot, the sack swings away) for 0.35 s with the ding; the picture swells to 1.04 and settles
    /// over 0.45 s, the word comes 0.1 s into that and holds 0.45 s; then 0.2 s out.
    /// </summary>
    public class Ch7ChorePanel : MonoBehaviour
    {
        void OnEnable() => UiBusy.Enter(this);
        void OnDisable() => UiBusy.Leave(this);

        public enum Kind { Scrub, Sweep, Stoke, Trash }

        /// <summary>GPT's three pictures for the scrubbing (N-194): the dirty pot, the same pot clean, the rag. Readable textures.</summary>
        public static Texture2D ScrubDirty, ScrubClean, ScrubRag;
        public static bool HaveScrubArt => ScrubDirty != null && ScrubClean != null && ScrubDirty.isReadable && ScrubClean.isReadable;
        /// <summary>Where the pot is, from the clean picture's alpha.</summary>
        public static bool PotAt(float u, float v) => ScrubClean.GetPixelBilinear(u, v).a > 0.5f;
        /// <summary>Behind each job, by <see cref="Kind"/>: the kitchen where it is done, blurred (Art/UI/Chores/T_ChoreBg_*). A missing one is a dark warm screen.</summary>
        public static Texture2D[] Backdrops;
        /// <summary>GPT's things for the rubbish and the sweeping (ART-331..334), transparent.</summary>
        public static Texture2D Sack, Broom, Dustpan, BinBack, BinFront;
        /// <summary>
        /// N-228's parts (Art/UI/Chores/Task): the hearth unlit (ART-350), its four fires from embers to blaze, the three logs, the copper beads lit and dark,
        /// a glint, the heaps of rubbish (ART-349). Any missing one is left out.
        /// </summary>
        public static Texture2D Hearth, BeadLit, BeadDark, Glint, DoneSeal;
        public static Texture2D[] Fires, Logs, Rubbish, Stains;
        static bool HaveStains => Stains != null && Stains.Length == Ch7Scrub.Patches && System.Array.TrueForAll(Stains, s => s != null && s.isReadable);
        // The burnt layer's resolution over the picture (1296x810): fine enough that the stains' soft edges stay soft.
        const int k_ArtW = 768, k_ArtH = 480;

        // The clear ding when a job is done, before the word (音效's SFX-137, a small brass bell and a glass).
        const string k_Ding = "SFX-137_clean_ding";

        // The longest step the jobs are ticked by, whatever the frame took.
        const float k_MostStep = 0.05f;
        public const float k_Open = 0.26f, k_Swell = 0.45f, k_Hold = 0.45f, k_Close = 0.2f, k_DingLead = 0.35f, k_Pop = 0.25f;
        const float k_ScreenW = 1920f, k_ScreenH = 1080f, k_Edge = 48f, k_BeadY = -458f, k_BeadSize = 46f, k_BeadGap = 64f;
        // The rubbish job's picture: seven tenths the size, its foot 460 px below the middle, so the sack lifted and popping stays under the words; its beads under it.
        const float k_TrashScale = 0.7f, k_TrashFoot = -462f, k_TrashBeadY = -505f;
        static readonly Color k_Words = new(1f, 0.96f, 0.88f);

        Canvas m_Canvas;
        CanvasGroup m_Group;
        RectTransform m_Page, m_Picture;
        TMP_FontAsset m_Font;
        Ch7Chore m_Chore;
        bool m_Left;
        float m_PicW = 1440f, m_PicH = 810f;

        // The job's parts, one set for the job on the panel.
        Texture2D m_Grime;
        Color32[] m_GrimePixels, m_DirtyPixels;
        Image m_WallGlow;
        RectTransform m_BinBack, m_BinFront;
        Image m_Crease, m_NeckGlow;
        RectTransform m_Cloth, m_ClothShadow, m_Broom, m_BroomShadow, m_Bag, m_Rim, m_Shine, m_FireGlow, m_Hearth;
        RectTransform[] m_Logs, m_Heaps, m_Glints, m_Sparks, m_Fires;
        Image m_DustPuff;
        bool m_RimGlowOnly;
        Vector2 m_ClothWas;
        float m_ClothLean;
        RawImage[] m_Beads;
        int m_BeadsLit;
        float m_PopAt = -1f, m_Clock;
        LocalizedTMP m_DoneWord;
        RectTransform m_DoneSeal;
        float[] m_StainCover, m_GrimeAtStart;
        int m_GrimeVersion = -1;
        Image m_DoneScrim;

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

        /// <summary>The finished picture, t seconds after the last step: its scale, the word's alpha, the panel's alpha.</summary>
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

        /// <summary>A bead lit this long ago: its scale (ease-out back from 1.3).</summary>
        public static float PopScale(float since)
        {
            if (since < 0f || since >= k_Pop)
                return 1f;
            float k = since / k_Pop;
            return 1f + 0.3f * (1f - k) * (1f - k);
        }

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

        /// <summary>Plays one job through. False if the player left it, unfinished: what was done stays done (the caller keeps <paramref name="chore"/>).</summary>
        /// <param name="celebrate">False when another job follows straight on (the sweeping, then the rubbish): no flourish and no word, the panel just goes.</param>
        public IEnumerator Play(Kind kind, Ch7Chore chore, LocalizedString title, LocalizedString how, LocalizedString leave, LocalizedString done, CursorController cursor, System.Action<bool> ended, bool celebrate = true)
        {
            Show(kind, chore, title, how, leave, done);
            bool wasBlocked = cursor != null && cursor.Blocked;
            if (cursor != null)
                cursor.Blocked = true;
            chore.Sounded += OnSound;
            float t = 0f;
            bool skipped = false;
            var last = new Vector2(0.5f, 0.5f);
            while (!chore.Done && !m_Left)
            {
                // N-208: O passes the job: counted as done, without the word.
                if (DebugSkip.Pressed && !GamePause.IsPaused)
                {
                    skipped = true;
                    break;
                }
                float dt = Mathf.Min(Time.deltaTime, k_MostStep);     // a long frame (opening, a hitch) is taken as a short one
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
                    last = pointer;
                }
                Draw(t, dt);
                yield return null;
            }
            if (chore.Done && celebrate)
            {
                // The ding first, the job's flourish with it, then the picture swells and the word comes; the panel goes by itself.
                AudioDirector.PlayFlat(k_Ding, 0.45f);
                for (float k = 0f; k < DoneSeconds; k += Time.deltaTime)
                {
                    float step = Mathf.Min(Time.deltaTime, k_MostStep);
                    chore.Tick(step, last, false, false);     // the job's own after-motion: the fire settling, the glint fading
                    ShowDone(k);
                    Draw(t + k, step);
                    yield return null;
                }
            }
            chore.Sounded -= OnSound;
            if (cursor != null)
                cursor.Blocked = wasBlocked;
            gameObject.SetActive(false);
            LastSkipped = skipped;
            ended?.Invoke(chore.Done || skipped);
        }

        void OnSound(string key, float volume) => AudioDirector.PlayFlat(key, volume);

        /// <summary>The pose after the last step, t seconds on. Public for the editor's samples.</summary>
        public void ShowDone(float t)
        {
            var pose = DonePose(t);
            m_Picture.localScale = Vector3.one * pose.picture;
            m_DoneWord.Text.alpha = pose.word;
            m_DoneScrim.color = new Color(0.05f, 0.03f, 0.02f, 0.9f * pose.word);
            if (m_DoneSeal != null)
            {
                // Stamped on: in from a little small with an overshoot (ease-out back), as the word comes.
                float k = Mathf.Clamp01((t - 0.06f) / 0.3f) - 1f;
                float back = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
                m_DoneSeal.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, back);
                m_DoneSeal.GetComponent<RawImage>().color = new Color(1f, 1f, 1f, pose.word);
            }
            m_Group.alpha = pose.panel;
            float flourish = Mathf.Clamp01(t / (k_DingLead + k_Swell));
            switch (m_Chore)
            {
                case Ch7Scrub when m_Shine != null:
                    // A shine crossing the clean pot, left to right, once.
                    var image = m_Shine.GetComponent<Image>();
                    image.enabled = flourish < 1f;
                    m_Shine.anchoredPosition = new Vector2(Mathf.Lerp(-0.42f, 0.42f, Mathf.SmoothStep(0f, 1f, flourish)) * m_PicW, -0.02f * m_PicH);
                    image.color = new Color(1f, 0.97f, 0.88f, 0.32f * Mathf.Sin(flourish * Mathf.PI));
                    break;
                case Ch7Trash when m_Bag != null:
                    // Loose of the rim with a pop (a quick hop up, stretched a little), then it swings up and away to the right and is gone (ease-in), the rim rings.
                    float k = Mathf.Clamp01(t / k_DingLead);
                    float e = k * k * k;
                    float hop = Mathf.Sin(Mathf.Clamp01(t / 0.16f) * Mathf.PI);
                    var trash = (Ch7Trash)m_Chore;
                    m_Bag.localScale = new Vector3(1f - 0.05f * hop, 1f + 0.08f * hop, 1f);
                    m_Bag.anchoredPosition = PictureAt(new Vector2(trash.X, trash.Bottom)) + new Vector2(e * m_PicW * 0.6f, 30f * hop + Mathf.Sin(k * Mathf.PI) * 14f - e * 160f);
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, -38f * e);
                    m_Bag.GetComponent<RawImage>().color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((k - 0.7f) / 0.3f));
                    break;
            }
        }

        /// <summary>The editor's samples: one frame of the job as it stands, t seconds in.</summary>
        public void Sample(float t, float dt = 1f / 60f) => Draw(t, dt);

        /// <summary>The editor's samples: where the rag is held (0-1 over the picture), or null for the hand.</summary>
        public static Vector2? SampleRag;

        /// <summary>The editor's samples: the panel fully in.</summary>
        public void Opened()
        {
            m_Page.localScale = Vector3.one;
            m_Group.alpha = 1f;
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
            m_Clock = 0f;
            m_PopAt = -1f;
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

            // The job, large: the pot as the scrubbing art was fitted (N-194), the others at three quarters of the screen.
            (m_PicW, m_PicH) = kind == Kind.Scrub ? (1296f, 810f) : kind == Kind.Trash ? (1440f * k_TrashScale, 810f * k_TrashScale) : (1440f, 810f);
            m_Picture = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Picture.SetParent(m_Page, false);
            m_Picture.sizeDelta = new Vector2(m_PicW, m_PicH);
            m_Picture.anchoredPosition = new Vector2(0f, kind == Kind.Scrub ? -40f : kind == Kind.Trash ? k_TrashFoot + m_PicH * 0.5f : -30f);
            m_Shine = null;
            switch (kind)
            {
                case Kind.Scrub: BuildScrub(); break;
                case Kind.Sweep: BuildSweep(); break;
                case Kind.Trash: BuildTrash(); break;
                default: BuildStoke(); break;
            }

            // The words over the picture: the job's name and its one verb.
            var heading = Words("Title", m_Page, new Vector2(0f, k_ScreenH * 0.5f - 92f), new Vector2(1400f, 70f), 54f);
            heading.Set(title);
            var line = Words("How", m_Page, new Vector2(0f, k_ScreenH * 0.5f - 152f), new Vector2(1400f, 50f), 30f);
            line.Set(how);

            // The beads, centred under the job: one per step, the copper of the target pictures.
            int steps = chore.Steps;
            m_Beads = new RawImage[steps];
            m_BeadsLit = chore.StepsDone;
            for (int i = 0; i < steps; i++)
            {
                var bead = new GameObject("Bead", typeof(RectTransform)).GetComponent<RectTransform>();
                bead.SetParent(m_Page, false);
                bead.sizeDelta = Vector2.one * k_BeadSize;
                bead.anchoredPosition = new Vector2((i - (steps - 1) * 0.5f) * k_BeadGap, kind == Kind.Trash ? k_TrashBeadY : k_BeadY);
                m_Beads[i] = bead.gameObject.AddComponent<RawImage>();
                m_Beads[i].raycastTarget = false;
                m_Beads[i].texture = i < m_BeadsLit ? BeadLit : BeadDark;
                m_Beads[i].enabled = BeadLit != null && BeadDark != null;
            }

            // Leave, in the bottom-right corner, 48 in from the screen's edges (N-189); what was done stays done.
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

            // Not bold: bold widens the glyphs past their atlas cells and the underlay shadow then shows a box beside the word.
            // Over the art, like a stamp, so a soft dark ground behind it keeps it off the copper.
            m_DoneScrim = Part("DoneScrim", m_Page, Vector2.zero, new Vector2(820f, DoneSeal != null ? 620f : 320f), new Color(0.05f, 0.03f, 0.02f, 0f), SoftSprite).GetComponent<Image>();
            // ART-348's copper seal, the word under it (without the seal, the word alone in the middle).
            m_DoneSeal = DoneSeal != null ? Art("DoneSeal", DoneSeal, new Vector2(0f, 60f), 280f, new Vector2(0.5f, 0.5f)) : null;
            if (m_DoneSeal != null)
            {
                m_DoneSeal.SetParent(m_Page, false);
                m_DoneSeal.anchoredPosition = new Vector2(0f, 60f);
                m_DoneSeal.GetComponent<RawImage>().color = Color.clear;
            }
            m_DoneWord = Words("Done", m_Page, new Vector2(0f, DoneSeal != null ? -150f : 0f), new Vector2(1200f, 120f), 84f);
            m_DoneWord.Set(done);
            m_DoneWord.Text.color = new Color(k_Words.r, k_Words.g, k_Words.b, 0f);
            Draw(0f, 0f);
        }

        /// <summary>A plain image from its parent's middle (shadows, glows, sparks: light, never a box).</summary>
        RectTransform Part(string name, Transform parent, Vector2 at, Vector2 size, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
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
        RectTransform Shadow(Transform parent, Vector2 at, Vector2 size, float dark = 0.45f) => Part("Shadow", parent, at, size, new Color(0f, 0f, 0f, dark), SoftSprite);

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

        /// <summary>One of GPT's pictures in the job, at its own shape: this tall, its <paramref name="pivot"/> at <paramref name="at"/>. Null when it isn't in.</summary>
        RectTransform Art(string name, Texture texture, Vector2 at, float height, Vector2 pivot)
        {
            if (texture == null)
                return null;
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

        // ---- Scrub ----

        // Each stain over its patch: a little wider than the patch, its own shape kept (v squeezed as the picture is).
        const float k_StainWide = 2.7f;

        /// <summary>Stain p's colour and cover at (u, v) over the scrub picture; clear outside it.</summary>
        Color StainAt(int p, float u, float v)
        {
            var c = Ch7Scrub.PatchAt[p];
            var stain = Stains[p];
            float wide = c.z * k_StainWide, high = wide * stain.height / stain.width * m_PicW / m_PicH;
            // Laid on the pot's round, not flat: measured round the belly (arc length), so a stain squeezes towards the sides, and darkens there.
            float side = Mathf.Clamp((u - k_PotMiddle) / k_PotHalf, -0.999f, 0.999f);
            float round = k_PotHalf * Mathf.Asin(side), middle = k_PotHalf * Mathf.Asin(Mathf.Clamp((c.x - k_PotMiddle) / k_PotHalf, -0.999f, 0.999f));
            float x = (round - middle) / wide + 0.5f, y = (v - c.y) / high + 0.5f;
            if (x <= 0f || x >= 1f || y <= 0f || y >= 1f)
                return Color.clear;
            var colour = stain.GetPixelBilinear(x, y);
            float shade = Mathf.Lerp(1f, 0.68f, side * side);
            return new Color(colour.r * shade, colour.g * shade, colour.b * shade, colour.a);
        }

        // The pot's belly across the scrub picture: its middle and half its width (u), as ART-321 is fitted.
        const float k_PotMiddle = 0.5f, k_PotHalf = 0.235f;

        void BuildScrub()
        {
            m_DirtyPixels = null;
            if (!HaveScrubArt)
                return;
            // GPT's clean pot under, the dirty one over it only where the patches are, the rag on the hand, tilted, its shadow under it.
            Shadow(m_Picture, PictureAt(new Vector2(0.5f, 0.105f)), new Vector2(m_PicW * 0.56f, m_PicH * 0.13f), 0.75f);
            Stretch("Clean", ScrubClean);
            m_DirtyPixels = new Color32[k_ArtW * k_ArtH];
            m_StainCover = null;
            if (HaveStains)
            {
                // ART-346's six stains, one on each patch, its cover the patch's shape (a fresh job is reshaped to them, so what is rubbed is what shows).
                var scrub = (Ch7Scrub)m_Chore;
                if (scrub.Fresh)
                    scrub.Reshape((p, u, v) => StainAt(p, u, v).a);
                m_StainCover = new float[k_ArtW * k_ArtH];
                // The grime as it stands now (the whole stain, or what a half-done job left): what shows is the stain times the part of it still there.
                m_GrimeAtStart = (float[])scrub.Grime.Clone();
                m_GrimeVersion = -1;
                for (int y = 0; y < k_ArtH; y++)
                    for (int x = 0; x < k_ArtW; x++)
                    {
                        float u = (x + 0.5f) / k_ArtW, v = (y + 0.5f) / k_ArtH;
                        Color best = Color.clear;
                        for (int p = 0; p < Ch7Scrub.Patches; p++)
                        {
                            var c = StainAt(p, u, v);
                            if (c.a > best.a)
                                best = c;
                        }
                        best.a *= ScrubClean.GetPixelBilinear(u, v).a;     // only on the metal, its edge as soft as the pot's
                        m_StainCover[x + y * k_ArtW] = best.a;
                        m_DirtyPixels[x + y * k_ArtW] = best;
                    }
            }
            else
            for (int y = 0; y < k_ArtH; y++)
                for (int x = 0; x < k_ArtW; x++)
                {
                    // The patches are burnt: the pot's own light kept, the colour pulled to a brown-black char.
                    Color c = ScrubDirty.GetPixelBilinear((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH);
                    float light = (c.r + c.g + c.b) / 3f;
                    m_DirtyPixels[x + y * k_ArtW] = new Color(0.1f + light * 0.32f, 0.06f + light * 0.2f, 0.03f + light * 0.12f, c.a);
                }
            m_Grime = new Texture2D(k_ArtW, k_ArtH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            m_GrimePixels = new Color32[k_ArtW * k_ArtH];
            Stretch("Burnt", m_Grime);
            // A glint for each patch, waiting for it to come clean.
            m_Glints = new RectTransform[Ch7Scrub.Patches];
            for (int p = 0; p < Ch7Scrub.Patches; p++)
            {
                var c = Ch7Scrub.PatchAt[p];
                m_Glints[p] = Art("Glint", Glint, PictureAt(new Vector2(c.x, c.y)), 150f, new Vector2(0.5f, 0.5f));
            }
            // The shine that crosses the pot at the end.
            m_Shine = Part("Shine", m_Picture, Vector2.zero, new Vector2(170f, m_PicH * 0.95f), new Color(1f, 1f, 1f, 0f), SoftSprite);
            m_Shine.localRotation = Quaternion.Euler(0f, 0f, -16f);
            var ragSize = new Vector2(m_PicW * 0.22f, m_PicW * 0.22f * 0.75f);
            m_ClothShadow = Rag("RagShadow", ragSize, new Color(0f, 0f, 0f, 0.38f));
            m_Cloth = Rag("Rag", ragSize, Color.white);
            m_Cloth.anchoredPosition = m_ClothWas = PictureAt(k_RagRest);     // it starts where it rests, beside the pot
        }

        RectTransform Rag(string name, Vector2 size, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_Picture, false);
            rect.sizeDelta = size;
            var rag = go.AddComponent<RawImage>();
            rag.texture = ScrubRag;
            rag.color = tint;
            rag.raycastTarget = false;
            return rect;
        }

        // ---- Sweep ----

        // The broom as ART-343 has it, the picture's main thing: most of the picture tall, leaning, its head wider than a heap (ART-333's own head is narrow
        // for its length, so it is drawn wider than it is).
        const float k_BroomHigh = 720f, k_BroomWide = 2.1f;

        void BuildSweep()
        {
            // The kitchen floor is the backdrop: the pan on the right, its open edge to the left, the rubbish across the left, the broom in the hand.
            Shadow(m_Picture, PictureAt(Ch7Sweep.PanAt) + new Vector2(20f, -40f), new Vector2(m_PicH * 0.5f, m_PicH * 0.42f), 0.5f);
            Art("Pan", Dustpan, PictureAt(Ch7Sweep.PanAt), m_PicH * 0.6f, new Vector2(0.36f, 0.5f));     // ART-334: its scoop (the left third) at the pan's place
            m_Heaps = new RectTransform[Ch7Sweep.Count];
            for (int i = 0; i < m_Heaps.Length; i++)
            {
                var art = Rubbish != null && Rubbish.Length > 0 ? Rubbish[i % Rubbish.Length] : null;
                m_Heaps[i] = Art("Rubbish", art, Vector2.zero, 200f, new Vector2(0.5f, 0.42f));
                if (m_Heaps[i] != null && i >= (Rubbish?.Length ?? 0))
                    m_Heaps[i].localScale = new Vector3(-1f, 1f, 1f);       // with fewer heaps than places, the first again, turned over
            }
            m_DustPuff = Part("Dust", m_Picture, Vector2.zero, new Vector2(170f, 110f), new Color(0.75f, 0.7f, 0.62f, 0f), SoftSprite).GetComponent<Image>();
            m_BroomShadow = Art("BroomShadow", Broom, Vector2.zero, k_BroomHigh, new Vector2(0.5f, 0.04f));
            if (m_BroomShadow != null)
                m_BroomShadow.GetComponent<RawImage>().color = new Color(0f, 0f, 0f, 0.35f);
            m_Broom = Art("Broom", Broom, Vector2.zero, k_BroomHigh, new Vector2(0.5f, 0.04f));     // ART-333: held by the bristles' tips
        }

        // ---- Stoke ----

        // Where the fire sits in the picture (on the logs already in ART-350's hearth, at 420, 505 of its 829x678), and how tall the hearth is.
        static readonly Vector2 k_FireFoot = new(0.5047f, 0.2086f);
        static readonly Vector2 k_HearthAt = new(0.5f, 0.4625f), k_WallAt = new(0.5f, 0.568f);
        const float k_HearthHigh = 840f / 810f;
        // Each fire's size against the hearth: small, then up to the pot's foot, then a blaze round the pot.
        static readonly float[] k_FireSize = { 1f, 0.62f, 0.9f, 1.18f };
        const float k_HearthArtHigh = 678f;
        // Each fire's foot (its pivot), as a fraction of its own picture: the flames stand on their base, the embers lie round their middle.
        static readonly Vector2[] k_FirePivot = { new(0.5f, 0.4f), new(0.5f, 0.06f), new(0.5f, 0.05f), new(0.5f, 0.04f) };

        void BuildStoke()
        {
            // The hearth in the middle (N-231), its fire down to embers; the glow and the fire over its grate; the pile and three loose logs bottom left.
            m_Hearth = Art("Hearth", Hearth, PictureAt(k_HearthAt), m_PicH * k_HearthHigh, new Vector2(0.5f, 0.5f));
            // The firelight on the hearth's inside walls, warming as the fire grows.
            m_WallGlow = Part("WallGlow", m_Picture, PictureAt(k_WallAt), new Vector2(760f, 560f), new Color(1f, 0.58f, 0.22f, 0f), SoftSprite).GetComponent<Image>();
            m_FireGlow = Part("Glow", m_Picture, PictureAt(k_FireFoot + new Vector2(0f, 0.12f)), new Vector2(560f, 420f), new Color(1f, 0.55f, 0.18f, 0f), SoftSprite);
            // The fires at the hearth's own scale, all at the one foot; the drawing crossfades between the two nearest the fire's size.
            float scale = m_PicH * k_HearthHigh / k_HearthArtHigh;
            m_Fires = new RectTransform[Fires?.Length ?? 0];
            for (int i = 0; i < m_Fires.Length; i++)
                m_Fires[i] = Art("Fire", Fires[i], PictureAt(k_FireFoot), Fires[i] != null ? Fires[i].height * scale * k_FireSize[Mathf.Min(i, k_FireSize.Length - 1)] : 0f,
                    k_FirePivot[Mathf.Min(i, k_FirePivot.Length - 1)]);
            m_Sparks = new RectTransform[12];
            for (int i = 0; i < m_Sparks.Length; i++)
            {
                m_Sparks[i] = Art("Spark", Glint, Vector2.zero, 32f, new Vector2(0.5f, 0.5f));
                if (m_Sparks[i] != null)
                    m_Sparks[i].GetComponent<RawImage>().color = new Color(1f, 0.7f, 0.3f, 0f);
            }
            // The pile's shadow on the floor, under the logs.
            Shadow(m_Picture, PictureAt(new Vector2(0.125f, 0.035f)), new Vector2(340f, 80f), 0.55f);
            m_Logs = new RectTransform[Ch7Stoke.Logs];
            for (int i = 0; i < m_Logs.Length; i++)
                m_Logs[i] = Art("Log", Logs != null && Logs.Length > 0 ? Logs[i % Logs.Length] : null, Vector2.zero, 150f, new Vector2(0.5f, 0.5f));
        }

        // ---- The rubbish ----

        void BuildTrash()
        {
            // Outside the kitchen door: the bin standing on the flagstones, the sack in it, a shadow on the stones.
            float binW = Ch7Trash.BinHalf * 2f * m_PicW, binH = Ch7Trash.Rim * m_PicH;
            var binAt = new Vector2((Ch7Trash.BinX - 0.5f) * m_PicW, -m_PicH * 0.5f + binH * 0.5f);
            Shadow(m_Picture, new Vector2(binAt.x + binW * 0.18f, -m_PicH * 0.5f + 6f), new Vector2(binW * 1.7f, 70f));
            var binFoot = new Vector2(binAt.x, -m_PicH * 0.5f);
            // ART-331 v1n (1000x1300): the bin's foot is at 1149 px down the canvas, the front of its rim at 267 px, its sides at 176 and 817. The rim goes at the chore's rim height.
            float binArtHigh = binH * 1300f / (1149f - 267f), mouthW = binArtHigh * 641f / 1300f;
            var binPivot = new Vector2(0.5f, (1300f - 1149f) / 1300f);
            m_BinBack = Art("BinBack", BinBack, binFoot, binArtHigh, binPivot);
            // The sack goes between the bin's back and its front, so only what is above the rim shows; a little narrower than the bin's mouth (commander).
            m_Bag = Art("Bag", Sack, Vector2.zero, Ch7Trash.BagHeight * m_PicH * 1.15f, new Vector2(0.5f, 0.02f));     // ART-332
            if (m_Bag != null)
                m_Bag.sizeDelta = new Vector2(Mathf.Min(m_Bag.sizeDelta.x, mouthW * 0.9f), m_Bag.sizeDelta.y);
            m_Crease = Part("Crease", m_Picture, Vector2.zero, new Vector2(mouthW * 0.85f, 34f), new Color(0.1f, 0.05f, 0.02f, 0f), SoftSprite).GetComponent<Image>();
            m_NeckGlow = Part("NeckGlow", m_Picture, Vector2.zero, new Vector2(mouthW * 0.75f, 110f), new Color(1f, 0.8f, 0.45f, 0f), SoftSprite).GetComponent<Image>();
            m_BinFront = Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);
            // The rim: only a warm glow where the sack rubs on it.
            m_RimGlowOnly = true;
            m_Rim = Part("Rim", m_Picture, new Vector2(binAt.x, -m_PicH * 0.5f + binH), new Vector2(binW + 24f, 26f), new Color(0.95f, 0.72f, 0.5f, 0f), SoftSprite);
        }

        // ---- Each frame ----

        void Draw(float t, float dt)
        {
            m_Clock = t;
            // A bead for each step done; the newest swells.
            if (m_Chore.StepsDone > m_BeadsLit)
            {
                m_BeadsLit = m_Chore.StepsDone;
                m_PopAt = t;
            }
            for (int i = 0; i < m_Beads.Length; i++)
            {
                m_Beads[i].texture = i < m_BeadsLit ? BeadLit : BeadDark;
                m_Beads[i].rectTransform.localScale = Vector3.one * (i == m_BeadsLit - 1 && m_PopAt >= 0f ? PopScale(t - m_PopAt) : 1f);
            }
            switch (m_Chore)
            {
                case Ch7Scrub scrub when m_DirtyPixels != null:
                    // The burnt patches, as much of them as is left (redrawn only when the grime has changed); a glint where one has just come clean.
                    // Only where the cloth has been since the last frame (the whole picture at first and when a patch goes at once).
                    if (scrub.TakeChanged(out var changed) || m_GrimeVersion < 0)
                    {
                        if (m_GrimeVersion < 0)
                            changed = new Rect(0f, 0f, 1f, 1f);
                        m_GrimeVersion = scrub.Version;
                        int x0 = Mathf.Max(0, Mathf.FloorToInt(changed.xMin * k_ArtW)), x1 = Mathf.Min(k_ArtW, Mathf.CeilToInt(changed.xMax * k_ArtW));
                        int y0 = Mathf.Max(0, Mathf.FloorToInt(changed.yMin * k_ArtH)), y1 = Mathf.Min(k_ArtH, Mathf.CeilToInt(changed.yMax * k_ArtH));
                        for (int y = y0; y < y1; y++)
                            for (int x = x0; x < x1; x++)
                            {
                                int i = x + y * k_ArtW;
                                var dirty = m_DirtyPixels[i];
                                float grime = scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH);
                                if (m_StainCover != null)
                                {
                                    // The part of the stain still there: the grime now over the grime it started with, both read the same way, so untouched is exactly whole.
                                    float start = Ch7Scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH, m_GrimeAtStart);
                                    dirty.a = (byte)(dirty.a * (start > 0.001f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(grime / start * 1.15f)) : 0f));
                                }
                                else
                                    dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, grime * 1.15f) * 0.92f);     // a soft edge to each stroke, the copper faintly through
                                m_GrimePixels[i] = dirty;
                            }
                        m_Grime.SetPixels32(m_GrimePixels);
                        m_Grime.Apply();
                    }
                    for (int p = 0; p < m_Glints.Length; p++)
                    {
                        if (m_Glints[p] == null)
                            continue;
                        float since = scrub.Since[p], k = Mathf.Clamp01(since / 0.6f);
                        bool on = since >= 0f && k < 1f;
                        m_Glints[p].gameObject.SetActive(on);
                        if (!on)
                            continue;
                        // Up fast and turning a little, then fading: ease-out cubic.
                        float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(k / 0.4f), 3f);
                        m_Glints[p].localScale = Vector3.one * Mathf.Lerp(0.3f, 1.15f, grow);
                        m_Glints[p].localRotation = Quaternion.Euler(0f, 0f, 25f * k);
                        m_Glints[p].GetComponent<RawImage>().color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((k - 0.35f) / 0.65f));
                    }
                    MoveCloth(dt);
                    break;
                case Ch7Sweep sweep:
                    int order = 0;
                    for (int i = 0; i < m_Heaps.Length; i++)
                    {
                        if (m_Heaps[i] == null)
                            continue;
                        int mine = sweep.Gathered[i] ? order++ : 0;
                        m_Heaps[i].anchoredPosition = PictureAt(sweep.Shown(i, mine));
                        float inPan = sweep.Gathered[i] ? Mathf.Clamp01(sweep.Since[i] / 0.22f) : 0f;
                        float flip = Mathf.Sign(m_Heaps[i].localScale.x);
                        m_Heaps[i].localScale = new Vector3(flip, 1f, 1f) * Mathf.Lerp(1f, 0.55f, inPan);
                    }
                    if (m_Broom != null)
                    {
                        // Down, the bristles on the floor, its shadow close; lifted, a little higher and larger, the shadow left behind.
                        var at = PictureAt(sweep.Broom);
                        float lift = sweep.Down ? 0f : 1f;
                        m_Broom.anchoredPosition = at + new Vector2(0f, 22f * lift);
                        m_Broom.localScale = new Vector3(k_BroomWide, 1f, 1f) * (1f + 0.04f * lift);
                        m_Broom.localRotation = Quaternion.Euler(0f, 0f, -30f - 10f * sweep.Lean);
                        m_BroomShadow.localScale = m_Broom.localScale;
                        m_BroomShadow.anchoredPosition = at + new Vector2(18f + 14f * lift, -14f - 10f * lift);
                        m_BroomShadow.localRotation = m_Broom.localRotation;
                        m_DustPuff.rectTransform.anchoredPosition = at + new Vector2(-30f * sweep.Lean, 26f);
                        float puff = sweep.Down ? Mathf.Clamp01(Mathf.Abs(sweep.Lean) * 1.6f) : 0f;
                        m_DustPuff.color = new Color(0.75f, 0.7f, 0.62f, Mathf.MoveTowards(m_DustPuff.color.a, puff * 0.45f, Mathf.Max(dt, 0.016f) * 3f));
                    }
                    break;
                case Ch7Stoke stoke:
                    // The fire: embers, then the next fire up per log (crossfaded as it grows), flickering on its own clock; the glow behind it with it; a burst
                    // of sparks as each log takes. The embers stay under the flames.
                    float level = stoke.Fire / Ch7Stoke.Logs;
                    float flicker = 1f + 0.05f * Mathf.Sin(t * 7.3f) + 0.03f * Mathf.Sin(t * 13.1f + 1.3f);
                    for (int i = 0; i < m_Fires.Length; i++)
                    {
                        if (m_Fires[i] == null)
                            continue;
                        float show = i == 0 ? 1f : Mathf.Clamp01(1f - Mathf.Abs(stoke.Fire - i)) + (i == m_Fires.Length - 1 && stoke.Fire > i ? 1f : 0f);
                        show = Mathf.Clamp01(show);
                        m_Fires[i].gameObject.SetActive(show > 0.01f);
                        float swell = i == 0 ? 1f : (1f + 0.22f * stoke.Flare) * Mathf.Lerp(0.85f, 1f, show);
                        m_Fires[i].localScale = i == 0 ? Vector3.one : new Vector3(swell * (2f - flicker), swell * flicker, 1f);
                        m_Fires[i].GetComponent<RawImage>().color = new Color(1f, 1f, 1f, show);
                    }
                    m_FireGlow.GetComponent<Image>().color = new Color(1f, 0.55f, 0.18f, Mathf.Lerp(0.12f, 0.42f, level) + 0.25f * stoke.Flare);
                    m_FireGlow.localScale = Vector3.one * (0.8f + 0.4f * level + 0.2f * stoke.Flare);
                    m_WallGlow.color = new Color(1f, 0.58f, 0.22f, Mathf.Lerp(0f, 0.58f, level) * (0.94f + 0.06f * flicker) + 0.12f * stoke.Flare);
                    float blaze = Mathf.Clamp01((stoke.Fire - 2.4f) / 0.6f);
                    for (int i = 0; i < m_Sparks.Length; i++)
                    {
                        if (m_Sparks[i] == null)
                            continue;
                        float since = stoke.SinceCaught - i * 0.03f;
                        float k = Mathf.Clamp01(since / 0.9f);
                        bool burst = since >= 0f && k < 1f;
                        // At the blaze they keep rising on their own, each on its own clock, when no burst is on.
                        if (!burst && blaze > 0f)
                            k = Mathf.Repeat(t * 0.55f + i / (float)m_Sparks.Length, 1f);
                        bool on = burst || blaze > 0f;
                        m_Sparks[i].gameObject.SetActive(on);
                        if (!on)
                            continue;
                        // Each its own way up, slowing, fading (seeded by its number).
                        float spread = Mathf.Sin(i * 2.399f) * (burst ? 0.16f : 0.09f), rise = 0.24f + 0.12f * Mathf.Abs(Mathf.Cos(i * 1.7f));
                        float e = 1f - (1f - k) * (1f - k);
                        m_Sparks[i].anchoredPosition = PictureAt(k_FireFoot + new Vector2(spread * e + 0.01f * Mathf.Sin(t * 3f + i), 0.12f + rise * e));
                        m_Sparks[i].GetComponent<RawImage>().color = new Color(1f, 0.72f, 0.32f, (1f - k) * (burst ? 1f : blaze));
                    }
                    for (int i = 0; i < m_Logs.Length; i++)
                    {
                        var log = m_Logs[i];
                        if (log == null)
                            continue;
                        log.anchoredPosition = PictureAt(stoke.At[i]);
                        log.localRotation = Quaternion.Euler(0f, 0f, stoke.Turn[i]);
                        bool held = stoke.Is[i] == Ch7Stoke.State.Held;
                        log.localScale = Vector3.one * (held ? 1.08f : 1f);
                        // On the grate it is under the fire and darkens as it burns; anywhere else it is over everything.
                        bool laid = stoke.Is[i] == Ch7Stoke.State.Laid;
                        log.SetSiblingIndex(laid ? m_Hearth != null ? m_Hearth.GetSiblingIndex() + 1 : 0 : m_Picture.childCount - 1);
                        log.GetComponent<RawImage>().color = laid ? new Color(0.86f, 0.74f, 0.66f) : Color.white;       // on the grate a little sooty, still plainly a log
                    }
                    // The flames over the laid logs, under the one in the hand.
                    for (int i = 0; i < m_Fires.Length; i++)
                        m_Fires[i]?.SetSiblingIndex(m_Picture.childCount - 1 - (stoke.HeldLog >= 0 ? 1 : 0));
                    break;
                case Ch7Trash trash when m_Bag != null && !trash.Done:     // done, ShowDone has the sack (the pop and the fling)
                    // The sack: where the rules have it, leaning to the hand when caught, swinging as it is carried; pinched narrow and a little short where the rim
                    // bites. The bin rocks on its foot when it catches (a damped shake, a few degrees).
                    // It leans about where it rests on the rim (while it is in the bin), so leaning never sinks it back in.
                    float angle = -18f * trash.Lean + 7f * trash.Swing;
                    var foot = PictureAt(new Vector2(trash.X, trash.Bottom));
                    var hinge = new Vector2(foot.x, PictureAt(new Vector2(0f, Mathf.Clamp(Ch7Trash.Rim, trash.Bottom, trash.Bottom + Ch7Trash.BagHeight))).y);
                    m_Bag.anchoredPosition = hinge + (Vector2)(Quaternion.Euler(0f, 0f, angle) * (foot - hinge));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, angle);
                    float bulge = trash.Hover ? 1f + 0.025f * (0.5f + 0.5f * Mathf.Sin(t * 7f)) : 1f, squeeze = trash.Holding ? 0.97f : 1f;
                    m_Bag.localScale = new Vector3((1f - 0.2f * trash.Pinch) * bulge * squeeze, (1f - 0.05f * trash.Pinch) * bulge, 1f);
                    var neck = hinge + (Vector2)(Quaternion.Euler(0f, 0f, angle) * (foot + new Vector2(0f, Ch7Trash.BagHeight * m_PicH * 1.02f) - hinge));
                    m_NeckGlow.rectTransform.anchoredPosition = neck;
                    m_NeckGlow.color = new Color(1f, 0.8f, 0.45f, trash.Hover ? 0.42f + 0.12f * Mathf.Sin(t * 7f) : trash.Holding ? 0.22f : 0f);
                    m_Crease.rectTransform.anchoredPosition = new Vector2(hinge.x, hinge.y + 14f);
                    m_Crease.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle * 0.5f);
                    m_Crease.color = new Color(0.1f, 0.05f, 0.02f, 0.85f * trash.Pinch);
                    float rock = trash.Rock * trash.Rock * Mathf.Sin(t * 38f) * 2.2f;
                    if (m_BinBack != null)
                        m_BinBack.localRotation = m_BinFront.localRotation = Quaternion.Euler(0f, 0f, rock);
                    m_Rim.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.5f, 0.75f * trash.Pinch);
                    break;
            }
        }

        /// <summary>Where the rag lies while nobody holds it: right of the pot and low, clear of the words (commander's review).</summary>
        static readonly Vector2 k_RagRest = new(0.84f, 0.2f);

        /// <summary>
        /// The rag: on the pointer while the button or F is held, otherwise eased back to its place right of the pot. Tilted, leaning a little the way it
        /// moves, squashed a little along its stroke; its shadow a little down and right of it. Never up over the title and the line under it.
        /// </summary>
        void MoveCloth(float dt)
        {
            var mouse = Mouse.current;
            bool held = (mouse != null && mouse.leftButton.isPressed) || GameInput.Interact.IsPressed();
            var want = SampleRag.HasValue ? PictureAt(SampleRag.Value) : held && mouse != null ? PictureAt(PointerOnPicture(mouse.position.ReadValue())) : PictureAt(k_RagRest);
            float wordsBottom = k_ScreenH * 0.5f - 152f - 25f - m_Picture.anchoredPosition.y;
            want.y = Mathf.Min(want.y, wordsBottom - m_Cloth.sizeDelta.y * 0.55f - 16f);
            dt = Mathf.Max(dt, 1f / 120f);
            var at = Application.isPlaying ? Vector2.Lerp(m_Cloth.anchoredPosition, want, 1f - Mathf.Exp(-dt / (held ? 0.03f : 0.2f))) : want;
            var speed = (at - m_ClothWas) / dt;
            float lean = Mathf.Clamp(speed.x * -0.01f, -8f, 8f);
            m_ClothLean = Mathf.Lerp(m_ClothLean, lean, 1f - Mathf.Exp(-dt / 0.08f));
            m_ClothWas = at;
            float squash = Mathf.Clamp01(speed.magnitude / 2400f) * 0.05f;
            m_Cloth.anchoredPosition = at;
            m_Cloth.localRotation = Quaternion.Euler(0f, 0f, -14f + m_ClothLean);
            m_Cloth.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            m_ClothShadow.anchoredPosition = at + new Vector2(16f, -22f);
            m_ClothShadow.localRotation = m_Cloth.localRotation;
        }

        // ---- Light, made once ----

        static Sprite s_Soft;

        /// <summary>A blur: full in the middle, nothing at the edge (glow, shadow, dust).</summary>
        static Sprite SoftSprite
        {
            get
            {
                if (s_Soft != null)
                    return s_Soft;
                const int n = 64;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2((x + 0.5f) / n - 0.5f, (y + 0.5f) / n - 0.5f).magnitude * 2f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-d * d * 3.2f) - 0.04f)));
                    }
                texture.Apply();
                return s_Soft = Sprite.Create(texture, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
        }
    }
}
