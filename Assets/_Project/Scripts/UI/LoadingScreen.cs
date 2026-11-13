using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The black loading screen with the rolling emerald (<see cref="LoadingCrystal"/>) in its lower right
    /// corner (the user, 2026-10-29: 「如果要加载的话，黑屏的时候可以显现一个加载界面」). Shown for every load:
    /// a change of scene (<see cref="LoadScene"/>: choosing a chapter, the map, a chapter's end), and the big
    /// map's first tile. Whoever is loading holds it with <see cref="Begin"/> and lets go with <see cref="End"/>;
    /// it fades out once nobody holds it. It lives across scenes and is built in code (no scene needs rebuilding).
    /// Each time it goes it logs how long it was up and every frame that took over 0.1 s, with what was loading
    /// then ("[YBR] Loading ...", in the browser's console too): a frame that long is the main thread stuck, when
    /// nothing on screen can move.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        const float k_In = 0.25f, k_Out = 0.6f;
        /// <summary>Let go this long before it fades, so a load that hands over to the next (scene, then tile) shows no gap.</summary>
        const float k_Grace = 0.2f;
        /// <summary>Downloads tried this many times before giving up (the commander, step 3), the waits between growing by this many seconds.</summary>
        public const int k_Tries = 3;
        public const float k_RetryAfter = 2f;

        static LoadingScreen s_Instance;

        readonly HashSet<object> m_Holders = new();
        CanvasGroup m_Group;
        LoadingCrystal m_Crystal;
        RectTransform m_DownloadBar;
        float m_FreeFor;
        bool m_Loading;

        // The stall log: what is loading now (the next frame's time goes to it), and the frames over k_Stall.
        const float k_Stall = 0.1f;
        string m_Phase = "", m_LastPhase = "";
        float m_UpFor, m_StallTotal;
        int m_Frames;
        readonly System.Text.StringBuilder m_Stalls = new();

        // The tip along the foot (N-292, the user: a line of small print on the loading screen, as many games have). One is drawn when the
        // screen comes up and another every k_TipEvery seconds it stays; the words are in Tips.tsv, the player's own keys in them (KeyBindings).
        const float k_TipEvery = 6f, k_TipFade = 0.45f;
        static readonly string[] k_TipKeys =
        {
            "tip_egg", "tip_emerald", "tip_keys", "tip_stepskip", "tip_sprint", "tip_map", "tip_interact",
            "tip_wheel", "tip_pause", "tip_bag", "tip_hint", "tip_achievements", "tip_toto",
        };
        /// <summary>The tips not yet shown this round, shuffled; and the last one shown, which never comes first in the next round.</summary>
        static readonly List<int> s_TipBag = new();
        static int s_TipLast = -1;
        static TMP_FontAsset s_TipFont;
        CanvasGroup m_TipGroup;
        TextMeshProUGUI m_TipLabel;
        LocalizedTMP m_TipText;
        float m_TipAge;
        bool m_TipOn;

        public static bool Showing => s_Instance != null && s_Instance.m_Group.alpha > 0f;

        /// <summary>Something is loading and holding the screen up now (it is not just fading away).</summary>
        public static bool Held => s_Instance != null && s_Instance.m_Holders.Count > 0;

        static LoadingScreen Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = Build();
                return s_Instance;
            }
        }

        /// <summary>Hold the screen up while something loads. <paramref name="instant"/>: black at once (the picture is already black).</summary>
        public static void Begin(object holder, bool instant = false)
        {
            var screen = Instance;
            if (screen.m_Holders.Count == 0 && screen.m_Group.alpha <= 0f)
            {
                screen.m_Crystal.Clock = 0f;
                screen.NextTip();
            }
            screen.m_Holders.Add(holder);
            screen.m_FreeFor = 0f;
            screen.m_Group.blocksRaycasts = true;
            if (instant)
                screen.m_Group.alpha = 1f;
        }

        public static void End(object holder)
        {
            if (s_Instance != null)
                s_Instance.m_Holders.Remove(holder);
        }

        /// <summary>Fade to the loading screen, load the scene in the background, and let go once it has woken.</summary>
        public static void LoadScene(string scene)
        {
            var screen = Instance;
            if (screen.m_Loading)
                return;
            screen.StartCoroutine(screen.Loading(scene));
        }

        IEnumerator Loading(string scene)
        {
            m_Loading = true;
            Begin(this);
            while (m_Group.alpha < 1f)
                yield return null;
            // The big map: World and the tile she starts in come before she takes a step (the user chose this, TEAM section 9: 「乙：先下所在块」);
            // the others follow in the background (WorldPrefetch). Tried three times, then back to the map. Nothing to fetch but in a split web build.
            if (scene == WorldMap.WorldLayout.WorldScene)
            {
                string tile = WorldMap.WorldLayout.TileScene(WorldMap.WorldStart.Peek());
                // The balloon (ChapterFlow.Riding): its scene and the Emerald City it rises from come before it too, each a fetch of its own
                // so the city's packs can go at the clouds (ContentGate.Release) while the rest stay.
                var wanted = Core.ChapterFlow.Riding
                    ? new[] { new[] { scene, tile }, new[] { Core.ChapterFlow.RideScene }, new[] { Core.ChapterFlow.CityScene } }
                    : new[] { new[] { scene, tile } };
                bool failed = true;
                for (int attempt = 1; attempt <= k_Tries && failed; attempt++)
                {
                    if (attempt > 1)
                        yield return new WaitForSecondsRealtime(k_RetryAfter * (attempt - 1));
                    failed = false;
                    for (int part = 0; part < wanted.Length && !failed; part++)
                    {
                        var fetching = ContentGate.Fetch(scene, wanted[part]);
                        while (!fetching.IsDone)
                        {
                            // One line across all of it: each part takes its share.
                            ShowDownload(fetching.Downloading, (part + fetching.Percent) / wanted.Length);
                            m_Phase = $"downloading {string.Join(" and ", wanted[part])}";
                            yield return null;
                        }
                        failed = fetching.Failed;
                    }
                }
                ShowDownload(false, 0f);
                if (failed)
                {
                    m_Phase = "";
                    m_Loading = false;
                    End(this);
                    Core.ChapterFlow.OpenMap();
                    yield break;
                }
            }
            var opening = ContentGate.OpenSingle(scene);
            while (!opening.IsDone)
            {
                bool downloading = opening.Downloading;
                ShowDownload(downloading, opening.DownloadPercent);
                m_Phase = downloading ? $"downloading {scene}" : opening.Progress < 0.9f ? $"reading {scene}" : $"waking {scene}";
                yield return null;
            }
            ShowDownload(false, 0f);
            if (opening.Failed && scene == Core.ChapterFlow.MenuScene)
            {
                // The way back is the menu itself: under the black, ask again until it comes.
                m_Phase = "";
                yield return new WaitForSecondsRealtime(3f);
                StartCoroutine(Loading(scene));
                yield break;
            }
            if (opening.Failed)
            {
                if (scene == ChapterFlow.Scenes[0]) WebPrologueIntro.Reset();
                // The old scene is still open behind the black, but whoever asked has already left it (its own fade is down): back to the map, which is in the build.
                m_Phase = "";
                m_Loading = false;
                End(this);
                Core.ChapterFlow.OpenMap();
                yield break;
            }
            // A frame for the new scene's Start, where the big map takes the screen over for its tile.
            m_Phase = $"{scene} Start";
            yield return null;
            yield return null;
            m_Phase = "";
            m_Loading = false;
            End(this);
        }

        /// <summary>A thin line along the foot of the screen while a chapter comes over the network. Only a split web build ever shows it.</summary>
        void ShowDownload(bool show, float percent)
        {
            if (m_DownloadBar.gameObject.activeSelf != show)
                m_DownloadBar.gameObject.SetActive(show);
            if (show)
                m_DownloadBar.anchorMax = new Vector2(Mathf.Clamp01(percent), 0f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            m_Holders.RemoveWhere(h => h is Object o && o == null);
            Measure(dt);
            if (m_Holders.Count > 0)
            {
                m_FreeFor = 0f;
                m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, 1f, dt / k_In);
            }
            else if ((m_FreeFor += dt) > k_Grace)
                m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, 0f, dt / k_Out);
            m_Group.blocksRaycasts = m_Group.alpha > 0f;
            m_Crystal.enabled = m_Group.alpha > 0f;
            UpdateTip(dt);
        }

        /// <summary>The tip fades in once the screen is up, and after k_TipEvery seconds fades out and gives way to the next.</summary>
        void UpdateTip(float dt)
        {
            if (m_Holders.Count == 0)
                return;
            if (m_TipOn)
            {
                m_TipAge += dt;
                m_TipGroup.alpha = Mathf.MoveTowards(m_TipGroup.alpha, 1f, dt / k_TipFade);
                if (m_TipAge > k_TipEvery)
                    m_TipOn = false;
            }
            else
            {
                m_TipGroup.alpha = Mathf.MoveTowards(m_TipGroup.alpha, 0f, dt / k_TipFade);
                if (m_TipGroup.alpha <= 0f)
                    NextTip();
            }
        }

        /// <summary>Draws the next tip, never the one just shown, and starts it from invisible.</summary>
        void NextTip()
        {
            if (m_TipText == null)
                return;
            if (s_TipBag.Count == 0)
            {
                for (int i = 0; i < k_TipKeys.Length; i++)
                    s_TipBag.Add(i);
                for (int i = s_TipBag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (s_TipBag[i], s_TipBag[j]) = (s_TipBag[j], s_TipBag[i]);
                }
                if (s_TipBag.Count > 1 && s_TipBag[^1] == s_TipLast)
                    (s_TipBag[^1], s_TipBag[0]) = (s_TipBag[0], s_TipBag[^1]);
            }
            s_TipLast = s_TipBag[^1];
            s_TipBag.RemoveAt(s_TipBag.Count - 1);
            if (s_TipFont == null)
                s_TipFont = FindTipFont();
            if (s_TipFont != null && m_TipLabel.font != s_TipFont)
            {
                m_TipLabel.font = s_TipFont;
                m_TipLabel.fontSharedMaterial = s_TipFont.material;
            }
            m_TipText.Set(Core.Loc.Get("Tips", k_TipKeys[s_TipLast]));
            m_TipGroup.alpha = 0f;
            m_TipAge = 0f;
            m_TipOn = true;
        }

        /// <summary>The game's UI face (Storybook, with LXGW WenKai behind it for Chinese): the menu has loaded it by now.</summary>
        static TMP_FontAsset FindTipFont()
        {
            TMP_FontAsset wenkai = null;
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font.name == "Storybook SDF")
                    return font;
                if (font.name == "LXGWWenKai SDF")
                    wenkai = font;
            }
            return wenkai;
        }

        /// <summary>
        /// Adds the frame just ended to the stall log, charged to what was loading during it, and writes the log
        /// out once the screen has gone.
        /// </summary>
        void Measure(float dt)
        {
            if (m_Holders.Count > 0 || m_Group.alpha > 0f)
            {
                m_UpFor += dt;
                m_Frames++;
                if (dt > k_Stall)
                {
                    m_StallTotal += dt;
                    m_Stalls.Append($"\n  {dt:F2} s at {m_UpFor:F1} s: {m_LastPhase}");
                }
            }
            else if (m_Frames > 0)
            {
                Debug.Log($"[YBR] Loading screen up {m_UpFor:F1} s, {m_Frames} frames; {m_StallTotal:F1} s of it in frames over {k_Stall} s (nothing could move):{m_Stalls}");
                m_UpFor = m_StallTotal = 0f;
                m_Frames = 0;
                m_Stalls.Clear();
            }
            m_LastPhase = PhaseNow();
        }

        /// <summary>What is loading now: the scene load's own step, else who holds the screen.</summary>
        string PhaseNow()
        {
            if (m_Phase.Length > 0)
                return m_Phase;
            var names = new List<string>();
            foreach (var holder in m_Holders)
                names.Add(holder is Object o ? o.GetType().Name : holder.ToString());
            return names.Count > 0 ? "held by " + string.Join(", ", names) : "fading out";
        }

        static LoadingScreen Build()
        {
            var go = new GameObject("LoadingScreen");
            if (Application.isPlaying)     // an edit-mode check builds one to look at (it throws there)
                DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var screen = go.AddComponent<LoadingScreen>();
            screen.m_Group = go.AddComponent<CanvasGroup>();
            screen.m_Group.alpha = 0f;

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(go.transform, false);
            var blackRect = (RectTransform)black.transform;
            blackRect.anchorMin = Vector2.zero;
            blackRect.anchorMax = Vector2.one;
            blackRect.offsetMin = blackRect.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;

            var crystal = new GameObject("Crystal", typeof(RectTransform), typeof(CanvasRenderer));
            crystal.transform.SetParent(go.transform, false);
            screen.m_Crystal = crystal.AddComponent<LoadingCrystal>();
            screen.m_Crystal.raycastTarget = false;
            var rect = (RectTransform)crystal.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = screen.m_Crystal.StripSize;
            rect.anchoredPosition = new Vector2(-96f, 84f);

            // The tip: one centred line at the very foot, under the crystal's row (it is 348 wide and 84 up from the corner, and a long tip on a 4:3 screen would reach it) and above the download line; warm white, half see-through.
            var tip = new GameObject("Tip", typeof(RectTransform), typeof(CanvasGroup));
            tip.transform.SetParent(go.transform, false);
            screen.m_TipGroup = tip.GetComponent<CanvasGroup>();
            screen.m_TipGroup.alpha = 0f;
            screen.m_TipGroup.blocksRaycasts = false;
            screen.m_TipGroup.interactable = false;
            var tipRect = (RectTransform)tip.transform;
            tipRect.anchorMin = tipRect.anchorMax = new Vector2(0.5f, 0f);
            tipRect.pivot = new Vector2(0.5f, 0f);
            tipRect.sizeDelta = new Vector2(1180f, 44f);
            tipRect.anchoredPosition = new Vector2(0f, 26f);
            var label = tip.AddComponent<TextMeshProUGUI>();
            screen.m_TipLabel = label;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.96f, 0.86f, 0.62f);
            label.enableAutoSizing = true;
            label.fontSizeMax = 26f;
            label.fontSizeMin = 17f;
            label.fontSize = 26f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            screen.m_TipText = tip.AddComponent<LocalizedTMP>();

            var download = new GameObject("Download", typeof(RectTransform), typeof(Image));
            download.transform.SetParent(go.transform, false);
            download.GetComponent<Image>().color = new Color(0.36f, 0.78f, 0.52f);
            download.GetComponent<Image>().raycastTarget = false;
            screen.m_DownloadBar = (RectTransform)download.transform;
            screen.m_DownloadBar.anchorMin = Vector2.zero;
            screen.m_DownloadBar.anchorMax = Vector2.zero;
            screen.m_DownloadBar.pivot = Vector2.zero;
            screen.m_DownloadBar.offsetMin = Vector2.zero;
            screen.m_DownloadBar.offsetMax = new Vector2(0f, 3f);
            download.SetActive(false);
            return screen;
        }
    }
}
