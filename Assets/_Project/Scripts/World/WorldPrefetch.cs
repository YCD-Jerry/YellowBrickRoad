using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YBR.Core;
using YBR.UI;

namespace YBR.WorldMap
{
    /// <summary>
    /// The big map's tiles over the network, in a split web build (docs/WEB_PACKAGING.md, step 3; the user chose 「乙：先下所在块」). The loading
    /// screen has already fetched World and the tile she starts in; this fetches nearby tiles one at a time.
    /// <see cref="WorldStreamer"/> opens a tile only once it is here and releases its prefetch when unloading, so a seam to a
    /// tile still on its way stays shut by itself; near such a seam a small line in the corner says so, with how far it has come, and goes once the
    /// tile is here and the seam opens. A tile that fails is tried three times; if it still can't be had when she needs it, back to the map.
    /// Everywhere else (Windows, the editor, a whole web build) every tile is "here" from the start and none of this runs or shows.
    /// </summary>
    public class WorldPrefetch : MonoBehaviour
    {
        /// <summary>How near a seam whose far tile is still coming the line shows (the same as Dorothy's word at a seam the story holds).</summary>
        const float k_HintDistance = 9f;
        const float k_Fade = 0.4f;
        /// <summary>A frame longer than this while a tile comes is logged: the fetch took the main thread.</summary>
        const float k_Stall = 0.1f;

        WorldStreamer m_Streamer;
        Transform m_Player;
        readonly Dictionary<int, int> m_Failures = new();
        readonly HashSet<int> m_GaveUp = new();
        int m_Needed;

        CanvasGroup m_Group;
        TextMeshProUGUI m_Text;
        string m_Words, m_Format, m_FormatLanguage;
        float m_AskAgainAt;
        /// <summary>Seconds between asks for the line's words while their table is still loading.</summary>
        const float k_AskAgain = 1f;

        /// <summary>Starts fetching once she is on the map. Nothing happens where every tile is already here.</summary>
        public void Begin(WorldStreamer streamer, Transform player)
        {
            m_Streamer = streamer;
            m_Player = player;
            if (!AllHere())
                StartCoroutine(Run());
        }

        /// <summary>This tile's packs are here (always, but in a split web build): opening it waits on nothing.</summary>
        public static bool Here(int chapter) => ContentGate.Fetched(WorldLayout.TileScene(chapter));

        /// <summary>The streamer is waiting to open this tile: it goes first.</summary>
        public void Need(int chapter) => m_Needed = chapter;

        bool m_Leaving;

        /// <summary>A tile given up on in the background is tried again (three more times) once she comes to its seam, or stands in it.</summary>
        void TryAgainNear()
        {
            int here = WorldLayout.ChapterAt(m_Player.position.z);
            foreach (int n in new List<int>(m_GaveUp))
                if (n == here || NearSeam(n))
                {
                    m_GaveUp.Remove(n);
                    m_Failures.Remove(n);
                }
        }

        /// <summary>She is within the hint distance of the seam between her tile and this one, next to it.</summary>
        bool NearSeam(int other)
        {
            float z = m_Player.position.z;
            int here = WorldLayout.ChapterAt(z);
            return Mathf.Abs(other - here) == 1 && Mathf.Abs(z - WorldLayout.EntryWorldZ(Mathf.Max(here, other))) <= k_HintDistance;
        }

        static bool AllHere()
        {
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
                if (!Here(n))
                    return false;
            return true;
        }

        IEnumerator Run()
        {
            while (!m_Leaving)
            {
                TryAgainNear();
                int next = Next();
                // Nothing to fetch now (all given up and not needed), or, for one fetched only ahead of need, the screen is changing or a tile is
                // waking: wait, don't compete with it. A tile the streamer is waiting for goes at once.
                if (next < 0 || next != m_Needed && (LoadingScreen.Held || m_Streamer.WakingTile))
                {
                    yield return null;
                    continue;
                }
                yield return Fetch(next);
            }
            Hint(-1);
        }

        /// <summary>The tile to fetch next: the one the streamer is waiting for, else the nearest to her (ahead before behind), not given up on.</summary>
        int Next()
        {
            if (m_Needed > 0 && !Here(m_Needed) && !m_GaveUp.Contains(m_Needed))
                return m_Needed;
            float z = m_Player.position.z;
            int here = WorldLayout.ChapterAt(z), best = -1;
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
            {
                if (Here(n) || m_GaveUp.Contains(n) || !m_Streamer.ShouldPrefetch(n, z))
                    continue;
                if (best < 0 || Distance(n, here) < Distance(best, here))
                    best = n;
            }
            return best;
        }

        /// <summary>Tiles away from hers, a tile behind counting a little further than one ahead (she walks on more often than back).</summary>
        static float Distance(int n, int here) => n >= here ? n - here : here - n + 0.5f;

        IEnumerator Fetch(int chapter)
        {
            string tile = WorldLayout.TileScene(chapter);
            var fetching = ContentGate.Fetch(WorldLayout.WorldScene, tile);
            float started = Time.realtimeSinceStartup, stalled = 0f;
            int stalls = 0;
            while (!fetching.IsDone)
            {
                yield return null;
                if (Time.unscaledDeltaTime > k_Stall)
                {
                    stalls++;
                    stalled += Time.unscaledDeltaTime;
                }
            }
            if (!fetching.Failed)
            {
                if (m_Needed == chapter)
                    m_Needed = 0;
                Debug.Log($"[YBR] World: {tile} fetched in the background in {Time.realtimeSinceStartup - started:F1} s; {stalls} frames over {k_Stall} s ({stalled:F1} s).");
                yield break;
            }
            int failures = m_Failures.TryGetValue(chapter, out int f) ? f + 1 : 1;
            m_Failures[chapter] = failures;
            if (failures < LoadingScreen.k_Tries)
            {
                yield return new WaitForSecondsRealtime(LoadingScreen.k_RetryAfter * failures);
                yield break;
            }
            m_GaveUp.Add(chapter);
            if (!m_Streamer.Booted || chapter == WorldLayout.ChapterAt(m_Player.position.z) || NearSeam(chapter))
            {
                // She is at its seam (or in it, at the start) and it can't be had: back to the map rather than wait at a wall for good.
                Debug.LogWarning($"[YBR] World: {tile} could not be downloaded after {failures} tries; back to the map.");
                m_Leaving = true;
                ChapterFlow.OpenMap();
            }
            else
                Debug.LogWarning($"[YBR] World: {tile} could not be downloaded after {failures} tries; tried again when she comes to its seam.");
        }

        void Update()
        {
            if (m_Player == null || m_Group == null && AllHere())
                return;
            Hint(SeamAhead());
            if (m_Group != null)
                m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, m_Words != null ? 1f : 0f, Time.unscaledDeltaTime / k_Fade);
        }

        /// <summary>The tile across the seam she is near, if it is still on its way and the story would let her through; else -1.</summary>
        int SeamAhead()
        {
            if (ChapterFlow.MapOverlayOpen || GamePause.IsPaused || LoadingScreen.Showing)
                return -1;
            int here = WorldLayout.ChapterAt(m_Player.position.z);
            foreach (int other in new[] { here + 1, here - 1 })
                if (WorldLayout.Has(other) && !Here(other) && NearSeam(other) && m_Streamer.StoryLetsThrough(Mathf.Min(here, other)))
                    return other;
            return -1;
        }

        /// <summary>The corner line for this tile (its download's percent), or none for -1.</summary>
        void Hint(int chapter)
        {
            if (chapter < 0)
            {
                m_Words = null;
                return;
            }
            if (m_Group == null && !Build())
                return;
            var fetching = ContentGate.FetchingOf(WorldLayout.TileScene(chapter));
            int percent = Mathf.FloorToInt(Mathf.Clamp01(fetching.IsDone ? 0f : fetching.Percent) * 100f);
            // The words once per language, not every frame (each ask is an operation of its own). The language from GameSettings, never
            // SelectedLocale: read before Localization is ready, that throws on the web (the black screen, 48173bb7). The table not here yet
            // (TextNow null): asked again at most once a second, the line hidden meanwhile.
            string language = GameSettings.CurrentLanguage();
            if ((m_Format == null || m_FormatLanguage != language) && Time.unscaledTime >= m_AskAgainAt)
            {
                m_Format = Loc.TextNow(Loc.Get(Loc.UI, "seam_downloading"));
                m_FormatLanguage = language;
                m_AskAgainAt = m_Format == null ? Time.unscaledTime + k_AskAgain : 0f;
            }
            m_Words = m_Format != null && m_Format.Contains("{0}") ? string.Format(m_Format, percent) : null;
            if (m_Words != null && m_Text.text != m_Words)
                m_Text.text = m_Words;
        }

        /// <summary>The corner line on its own canvas over the HUD, in the HUD's font (ordinary words are typed, never drawn): 48 in, as N-189.</summary>
        bool Build()
        {
            var rig = WorldRig.Instance;
            var font = rig != null && rig.Hud != null ? rig.Hud.GetComponentInChildren<TMP_Text>(true)?.font : null;
            if (font == null)
                return false;
            var go = new GameObject("SeamDownloadHint");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            m_Group = go.AddComponent<CanvasGroup>();
            m_Group.alpha = 0f;
            m_Group.blocksRaycasts = m_Group.interactable = false;

            var rect = new GameObject("Words", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(go.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(700f, 40f);
            rect.anchoredPosition = new Vector2(-48f, 48f);
            m_Text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            m_Text.font = font;
            m_Text.fontSize = 26f;
            m_Text.color = new Color(1f, 0.96f, 0.88f, 0.85f);
            m_Text.alignment = TextAlignmentOptions.BottomRight;
            m_Text.raycastTarget = false;
            StoryLayout.AddShadow(m_Text);
            return true;
        }
    }
}
