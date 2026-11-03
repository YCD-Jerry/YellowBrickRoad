using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// The hold-F feedback for every Hold interaction in the game (G-12; the user, 2026-11-02: 「有时候我会先按个两秒，但看好像
    /// 没反应，我就直接松了……一上来给的反应相对较大一点，后面逐渐变小，等整个圈闭环了就可以了」). A ring round the F keycap of the
    /// prompt itself: the press answers at once (the ring tightens, a flash, the sweep already a tenth round), the sweep runs
    /// fast then slows (<see cref="Curve"/>; the time it takes is the Interactable's and has not changed), closing throws a
    /// ring and a spark outward, and letting go eases it back. Every look is a function of <see cref="Frame"/> (<see cref="Render"/>),
    /// so it can be sampled at fixed times without playing. The HUD's old ring image is left in the scene, transparent:
    /// this installs itself on any Hud when a scene loads, so no chapter needs rebuilding.
    /// </summary>
    public class HoldRing : MonoBehaviour
    {
        public struct Frame
        {
            public float Focus;      // 0..1 a Hold prompt is up
            public float Tension;    // 0..1 the key is down
            public float Sweep;      // 0..1 of the ring drawn
            public float Progress;   // 0..1 real time held
            public float PressAge;   // seconds since the key went down
            public float DoneAge;    // seconds since it closed
            public float Fade;       // the prompt's own fade, 0..1
        }

        /// <summary>Real progress to how much of the ring shows: starts at a tenth, then ease-out.</summary>
        public static float Curve(float progress) =>
            progress <= 0f ? 0f : 0.10f + 0.90f * (1f - Mathf.Pow(1f - Mathf.Clamp01(progress), 2.2f));

        /// <summary>Space each side of the keycap in a Hold prompt, in ems of its text: clear of the ring at its widest as it closes.</summary>
        public const string KeySpace = "<space=0.65em>";

        const float k_RingShare = 0.86f;        // the ring's radius in its texture (gen_ui_art.py HOLD_R)
        const float k_RingOverKey = 0.73f;      // ring radius / keycap height
        const float k_FlashSeconds = 0.24f;
        const float k_DoneSeconds = 0.62f;
        const float k_RetreatSeconds = 0.30f;

        static readonly Color k_Gold = new(0.98f, 0.82f, 0.45f, 1f);
        static readonly Color k_Cream = new(1f, 0.97f, 0.86f, 1f);

        Hud m_Hud;
        PlayerInteractor m_Interactor;
        CanvasGroup m_Group;
        TMP_Text m_Text;
        RectTransform m_Under, m_Over, m_Rig;
        Image m_Disc, m_Track, m_SweepImage, m_Head, m_Flash, m_Bloom, m_Spark, m_Key;
        TextMeshProUGUI m_KeyLetter;     // the player's own key in the ring, when interact is not on F (the keycap is a picture of F; N-31)
        float m_FindAt;
        bool m_WasPressed;
        float m_Focus, m_Tension, m_Sweep, m_RetreatFrom, m_RetreatAge = 99f, m_PressAge = 99f, m_DoneAge = 99f;
        float m_Diameter = 78f, m_KeySize = 43f;

        // ---- Installing ----

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            InstallAll();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => InstallAll();

        static void InstallAll()
        {
            foreach (var hud in Object.FindObjectsByType<Hud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Install(hud);
        }

        /// <summary>Finds the HUD's old ring by name, hides it, and builds this in its place. Null if that HUD has no prompt ring.</summary>
        public static HoldRing Install(Hud hud)
        {
            var existing = hud.GetComponentInChildren<HoldRing>(true);
            if (existing != null)
                return existing;
            Image old = null;
            foreach (var image in hud.GetComponentsInChildren<Image>(true))
                if (image.name == "HoldRing")
                {
                    old = image;
                    break;
                }
            if (old == null || UiMotion.Art("Hold_Sweep") == null)
                return null;

            var c = old.color;
            c.a = 0f;
            old.color = c;
            old.canvasRenderer.cullTransparentMesh = true;

            var prompt = (RectTransform)old.transform.parent;
            var host = new GameObject("HoldRingMotion", typeof(RectTransform));
            host.transform.SetParent(prompt.parent, false);
            var ring = host.AddComponent<HoldRing>();
            ring.Build(hud, prompt);
            return ring;
        }

        void Build(Hud hud, RectTransform prompt)
        {
            m_Hud = hud;
            m_Group = prompt.GetComponent<CanvasGroup>();
            m_Text = prompt.GetComponentInChildren<TMP_Text>(true);

            var self = (RectTransform)transform;
            self.anchorMin = Vector2.zero;
            self.anchorMax = Vector2.one;
            self.offsetMin = self.offsetMax = Vector2.zero;

            // The glow goes under the prompt's words, everything else over them.
            m_Under = Layer("HoldRingGlow", prompt.parent);
            m_Under.SetSiblingIndex(prompt.GetSiblingIndex());
            self.SetSiblingIndex(prompt.GetSiblingIndex() + 1);
            m_Over = Layer("Over", self);

            m_Disc = UiMotion.Part("Disc", m_Under, "Soft_Disc", 100f, k_Gold);
            m_Bloom = UiMotion.Part("Bloom", m_Over, "Ring_Thin", 100f, k_Gold);
            m_Flash = UiMotion.Part("Flash", m_Over, "Ring_Thin", 100f, Color.white);
            m_Rig = Layer("Rig", m_Over);
            m_Track = UiMotion.Part("Track", m_Rig, "Hold_Track", 100f, k_Cream);
            m_SweepImage = UiMotion.Part("Sweep", m_Rig, "Hold_Sweep", 100f, k_Gold);
            m_SweepImage.type = Image.Type.Filled;
            m_SweepImage.fillMethod = Image.FillMethod.Radial360;
            m_SweepImage.fillOrigin = (int)Image.Origin360.Top;
            m_SweepImage.fillClockwise = true;
            m_Head = UiMotion.Part("Head", m_Rig, "Soft_Dot", 20f, k_Cream);
            m_Key = UiMotion.Part("Key", m_Over, "Soft_Dot", 43f, Color.white);
            var sheet = m_Text != null && m_Text.spriteAsset != null ? m_Text.spriteAsset.spriteSheet as Texture2D : null;
            if (sheet != null)
                m_Key.sprite = Sprite.Create(sheet, new Rect(0f, 0f, sheet.width, sheet.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            m_Spark = UiMotion.Part("Spark", m_Over, "Spark_Star", 56f, k_Cream);
            var letter = new GameObject("KeyLetter", typeof(RectTransform)).GetComponent<RectTransform>();
            letter.SetParent(m_Over, false);
            letter.anchorMin = letter.anchorMax = letter.pivot = new Vector2(0.5f, 0.5f);
            letter.sizeDelta = new Vector2(160f, 60f);
            m_KeyLetter = letter.gameObject.AddComponent<TextMeshProUGUI>();
            if (m_Text != null)
                m_KeyLetter.font = m_Text.font;
            m_KeyLetter.alignment = TextAlignmentOptions.Center;
            m_KeyLetter.textWrappingMode = TextWrappingModes.NoWrap;
            m_KeyLetter.raycastTarget = false;
            m_KeyLetter.color = k_Cream;

            Render(new Frame { PressAge = 99f, DoneAge = 99f, Fade = 1f });
        }

        static RectTransform Layer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        void OnDestroy()
        {
            if (m_Interactor != null)
                m_Interactor.HoldCompleted -= OnCompleted;
            if (m_Under != null)
                Destroy(m_Under.gameObject);
        }

        public void OnCompleted()
        {
            m_DoneAge = 0f;
            m_Sweep = 1f;
            m_PressAge = 99f;
        }

        // ---- Each frame ----

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (m_Interactor == null && Time.unscaledTime >= m_FindAt)
            {
                m_FindAt = Time.unscaledTime + 0.5f;
                m_Interactor = FindAnyObjectByType<PlayerInteractor>();
                if (m_Interactor != null)
                    m_Interactor.HoldCompleted += OnCompleted;
            }

            var current = m_Interactor != null && m_Interactor.isActiveAndEnabled ? m_Interactor.Current : null;
            bool hold = current != null && current.Kind == InteractionKind.Hold && !m_Hud.NarrationShowing;
            bool pressed = hold && !GamePause.IsPaused && GameInput.Interact.IsPressed();
            float progress = hold ? m_Interactor.HoldProgress : 0f;
            if (hold)
                FindKey();
            Tick(dt, hold, pressed, progress, m_Group != null ? m_Group.alpha : 1f);
        }

        /// <summary>One step of the ring, with time given rather than read (the sampler walks it at fixed steps).</summary>
        public void Tick(float dt, bool hold, bool pressed, float progress, float fade)
        {
            if (pressed && !m_WasPressed)
            {
                m_PressAge = 0f;
                m_RetreatAge = 99f;
            }
            if (!pressed && m_WasPressed)
            {
                m_RetreatFrom = m_Sweep;
                m_RetreatAge = 0f;
            }
            m_WasPressed = pressed;

            m_PressAge += dt;
            m_DoneAge += dt;
            m_RetreatAge += dt;
            m_Focus = Mathf.MoveTowards(m_Focus, hold ? 1f : 0f, dt / (hold ? 0.18f : 0.12f));
            m_Tension = Mathf.MoveTowards(m_Tension, pressed ? 1f : 0f, dt / (pressed ? 0.07f : 0.18f));

            if (m_DoneAge < k_DoneSeconds)
                m_Sweep = 1f;
            else if (pressed)
                m_Sweep += (Curve(progress) - m_Sweep) * (1f - Mathf.Exp(-dt / 0.035f));
            else if (m_RetreatAge < k_RetreatSeconds)
                m_Sweep = m_RetreatFrom * (1f - UiMotion.InOutCubic(m_RetreatAge / k_RetreatSeconds));
            else
                m_Sweep = 0f;

            Render(new Frame
            {
                Focus = m_Focus,
                Tension = m_Tension,
                Sweep = m_Sweep,
                Progress = progress,
                PressAge = m_PressAge,
                DoneAge = m_DoneAge,
                Fade = fade,
            });
        }

        /// <summary>Keeps the ring on the prompt's own F keycap, wherever the sentence put it.</summary>
        public void FindKey()
        {
            if (m_Text == null)
                return;
            var info = m_Text.textInfo;
            for (int i = 0; info != null && i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (ch.elementType != TMP_TextElementType.Sprite || !ch.isVisible)
                    continue;
                var middle = (ch.bottomLeft + ch.topRight) * 0.5f;
                m_KeySize = Mathf.Abs(ch.topRight.y - ch.bottomLeft.y);
                m_Diameter = m_KeySize * k_RingOverKey * 2f / k_RingShare;
                PlaceAt(m_Text.rectTransform.TransformPoint(middle));
                return;
            }
            // A prompt without the key in its sentence: the ring stands above it, keycap and all.
            var rect = m_Text.rectTransform;
            PlaceAt(rect.TransformPoint(rect.rect.center + Vector2.up * 62f));
        }

        void PlaceAt(Vector3 world)
        {
            m_Under.position = world;
            m_Over.position = world;
        }

        /// <summary>The whole look at one moment; nothing here reads the clock.</summary>
        public void Render(Frame f)
        {
            bool closing = f.DoneAge < k_DoneSeconds;
            float d = f.DoneAge;
            float flash = f.PressAge < k_FlashSeconds ? 1f - UiMotion.OutCubic(f.PressAge / k_FlashSeconds) : 0f;
            float tension = UiMotion.OutCubic(f.Tension);
            float keep = closing ? 1f - UiMotion.InQuad((d - 0.12f) / (k_DoneSeconds - 0.12f)) : 1f;
            float alpha = closing ? keep : UiMotion.OutCubic(f.Focus) * f.Fade;

            // Tightens when pressed, opening again as the ring closes; on closing it grows on outward.
            float press = Mathf.Lerp(1f, 0.91f + 0.09f * f.Sweep, tension);
            float grow = closing ? 1f + 0.24f * UiMotion.OutExpo(d / k_DoneSeconds) : Mathf.Lerp(0.82f, 1f, UiMotion.OutCubic(f.Focus));
            m_Rig.localScale = Vector3.one * (grow * press);
            SetSize(m_Track, m_Diameter);
            SetSize(m_SweepImage, m_Diameter);

            UiMotion.Tint(m_Track, k_Cream, alpha * Mathf.Lerp(0.55f, 0.85f, Mathf.Max(tension, flash)));
            m_SweepImage.fillAmount = f.Sweep;
            UiMotion.Tint(m_SweepImage, Color.Lerp(k_Gold, k_Cream, closing ? 1f - keep : flash * 0.6f), f.Sweep > 0.001f ? alpha : 0f);

            float radius = m_Diameter * 0.5f * k_RingShare;
            float a = f.Sweep * Mathf.PI * 2f;
            ((RectTransform)m_Head.transform).anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
            SetSize(m_Head, m_Diameter * 0.30f * (1f + 0.25f * flash));
            UiMotion.Tint(m_Head, k_Cream, !closing && f.Sweep > 0.02f && f.Sweep < 0.999f ? alpha * Mathf.Lerp(0.6f, 1f, tension) : 0f);

            // The glow keeps growing with real time held, so the slow tail of the sweep is still visibly alive.
            float glow = closing
                ? 0.85f * (1f - UiMotion.OutCubic(d / k_DoneSeconds))
                : tension * (0.10f + 0.38f * f.Progress) + flash * 0.30f;
            SetSize(m_Disc, m_Diameter * (closing ? 1.7f + 0.9f * UiMotion.OutExpo(d / k_DoneSeconds) : 1.7f));
            UiMotion.Tint(m_Disc, k_Gold, glow * (closing ? 1f : alpha));

            // Ring_Thin's line sits at 0.92 of the picture's half.
            float thin = m_Diameter * k_RingShare / 0.92f;
            SetSize(m_Flash, thin * press * (1f + 0.16f * (1f - flash)));
            UiMotion.Tint(m_Flash, Color.white, flash * 0.8f * alpha);
            SetSize(m_Bloom, thin * (closing ? 1f + 1.05f * UiMotion.OutExpo(d / k_DoneSeconds) : 1f));
            UiMotion.Tint(m_Bloom, k_Gold, closing ? 0.9f * (1f - UiMotion.OutCubic(d / k_DoneSeconds)) : 0f);

            float sparkT = closing ? Mathf.Clamp01(d / 0.46f) : 1f;
            float spark = closing ? Mathf.Sin(sparkT * Mathf.PI) : 0f;
            var sparkRect = (RectTransform)m_Spark.transform;
            sparkRect.anchoredPosition = Vector2.up * (radius * grow);
            sparkRect.localScale = Vector3.one * Mathf.Max(0.001f, spark);
            sparkRect.localEulerAngles = new Vector3(0f, 0f, -35f * sparkT);
            UiMotion.Tint(m_Spark, k_Cream, spark);

            // A copy of the keycap over the sentence's own, so the key itself can answer.
            bool keyUp = f.Tension > 0.001f || closing;
            float keyScale = 1f + 0.10f * flash + (closing ? 0.16f * (1f - UiMotion.OutCubic(d / 0.32f)) : 0f);
            m_Key.transform.localScale = Vector3.one * keyScale;
            SetSize(m_Key, m_KeySize);
            bool ownKey = !KeyBindings.InteractIsDefault;
            UiMotion.Tint(m_Key, Color.Lerp(Color.white, new Color(1f, 0.93f, 0.72f, 1f), tension * 0.6f), !ownKey && keyUp ? (closing ? keep : 1f) * (closing ? 1f : f.Fade) : 0f);
            if (m_KeyLetter != null)
            {
                // No keycap in the sentence then, so the ring stands above it: the key shows whenever the ring does.
                m_KeyLetter.alpha = ownKey ? f.Focus * f.Fade : 0f;
                if (ownKey)
                {
                    m_KeyLetter.text = KeyBindings.InteractLabel;
                    m_KeyLetter.fontSize = m_KeySize * 0.7f;
                }
            }
        }

        static void SetSize(Image image, float size) => ((RectTransform)image.transform).sizeDelta = Vector2.one * size;
    }
}
