using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Localization.Settings;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.UI;

namespace YBR.WorldMap
{
    /// <summary>
    /// The big map's loader (docs/BIGMAP_DESIGN.md 2.2): opens the World at a chapter (from the map or the save),
    /// then keeps the tile Dorothy is in and the ones either side of it, loading ahead in the background and
    /// letting go of the one two behind. A wall stands on each seam until both tiles there are ready, and on the
    /// seam two behind her (she may walk back one chapter, no further). In a release build (no
    /// <see cref="ChapterFlow.DevFreeRoam"/>) a seam also stays shut until the chapter before it is done: as
    /// Dorothy comes up to it she says there is still something to do here, and the wall stops her softly.
    /// </summary>
    public class WorldStreamer : MonoBehaviour
    {
        [SerializeField] PlayerController m_Player;
        [Tooltip("One wall per seam: [0] between Chapters 1 and 2, [1] between 2 and 3, ...")]
        [SerializeField] Collider[] m_SeamGates;
        [Tooltip("Keep every tile loaded (for checks on a strong machine).")]
        [SerializeField] bool m_KeepAllLoaded;
        [Tooltip("Shut a seam until the chapter before it is done, even with ChapterFlow.DevFreeRoam. Off: only a release build holds her.")]
        [SerializeField] bool m_HoldForStory;
        [Tooltip("Metres into a chapter before the tile two behind is let go.")]
        [SerializeField] float m_UnloadAfter = 40f;

        readonly Dictionary<int, Scene> m_Loaded = new();
        readonly HashSet<int> m_Loading = new();
        readonly Dictionary<int, float> m_LoadedAt = new();
        readonly HashSet<int> m_Linked = new();
        readonly Dictionary<Transform, float> m_Stuck = new();
        bool m_Booted;
        bool m_TotoWaiting;

        float m_NudgedAt = -999f;
        float m_WrongWayAt = -999f, m_FarthestZ = float.NegativeInfinity, m_MarkerAtFarthest = -1f, m_LastZ = float.NaN;

        /// <summary>How far back along the road from the farthest she has been before the word, and the least time between two (N-129: she may mean to go back).</summary>
        const float k_WrongWayAfter = 45f, k_WrongWayAgain = 300f;
        int m_Releasing;

        /// <summary>Metres before a second-group tile's seam that it starts to load (Chapter 5's: before the first of Chapter 4's gulfs, so it is ready by the second).</summary>
        const float k_LoadAhead = 50f;

        /// <summary>Metres before that seam it loads whatever the tile behind is doing (a straggler can hold Chapter 3's for a while; Chapter 5's must be ready when the seam opens).</summary>
        const float k_LoadLatest = 25f;

        /// <summary>A tile still not ready this long after loading opens its seams anyway (never a wall for good).</summary>
        const float k_ReadyTimeout = 20f;
        /// <summary>How near a shut seam she says her line, and how long before she says it again.</summary>
        const float k_NudgeDistance = 9f, k_NudgeAgain = 25f;

        /// <summary>Seams wait for the story (a release build, or the switch on this streamer).</summary>
        bool Hold => m_HoldForStory || !ChapterFlow.DevFreeRoam;

        /// <summary>The seam after chapter <paramref name="before"/> would open for the story (the download hint says nothing at a seam the story holds).</summary>
        public bool StoryLetsThrough(int before) => !Hold || WorldStory.SeamOpen(before);

        /// <summary>A tile is being opened now (a background fetch waits rather than compete with it).</summary>
        public bool WakingTile => m_Waking > 0;

        /// <summary>She is on the map (the first tile open, the loading screen gone).</summary>
        public bool Booted => m_Booted;

        WorldPrefetch m_Prefetch;
        int m_Waking;
        /// <summary>When a tile last failed to open from its pack: not asked again for a few seconds, rather than every frame.</summary>
        readonly Dictionary<int, float> m_OpenFailedAt = new();
        const float k_OpenAgainAfter = 5f;

        // The loading screen is up from the first frame, before the tile has even begun to load.
        void Awake() => LoadingScreen.Begin(this, true);

        IEnumerator Start()
        {
            var rig = WorldRig.Instance;
            int chapter = WorldStart.Consume();
            // The balloon (ChapterFlow.Riding): every chapter as its story left it, so no director plays and none is waited for.
            bool riding = ChapterFlow.Riding;
            WorldStory.Reset(riding ? WorldLayout.Last + 1 : chapter);
            if (rig != null && rig.Hud != null)
                rig.Hud.SetFadeInstant(1f);
            SetGates(true);
            // The other tiles over the network, nearest first (a split web build only; the loading screen brought this one).
            m_Prefetch = gameObject.AddComponent<WorldPrefetch>();
            m_Prefetch.Begin(this, m_Player.transform);

            yield return Load(chapter);
            var chunk = ChunkRoot.ForChapter(chapter);
            for (float t = 0f; chunk != null && !chunk.Ready && t < 30f; t += Time.unscaledDeltaTime)
                yield return null;
            if (chunk != null && !riding)
                PlaceCast(chunk);
            Dress(chapter);
            SkipIdleChapters();
            if (riding)
                yield return OpenRide();

            // A chapter with a working director opens itself (black, title, fade in); otherwise open the picture here.
            var atmosphere = FindAnyObjectByType<WorldAtmosphere>();
            if (atmosphere != null)
                atmosphere.Switch(chapter, 0f);
            if (!HasWorkingDirector(chapter) && rig != null)
            {
                if (rig.Hud != null)
                    StartCoroutine(rig.Hud.FadeTo(0f, 1.5f));
                if (rig.Toto != null)
                    rig.Toto.Follow(m_Player.transform);
            }
            m_Booted = true;
            WorldWarmup.Release();
            LoadingScreen.End(this);
        }

        /// <summary>
        /// The ride's own scene on top of the World (the balloon, its way, its director) and the Emerald City it rises from (its looks only,
        /// BalloonCityBuilder; the director lets it go at the clouds), held until Dorothy is in the basket so the loading screen lifts on the
        /// ride. No ride scene: back to the menu rather than leave her standing in the World. No city: the ride begins over the poppies.
        /// </summary>
        IEnumerator OpenRide()
        {
            var load = OpenBeside(ChapterFlow.RideScene);
            var city = OpenBeside(ChapterFlow.CityScene);
            if (!load.Started)
            {
                Debug.LogWarning("[YBR] World: no balloon ride scene; build it with YBR/Build/Balloon Ride.");
                ChapterFlow.EndRide();
                yield break;
            }
            if (!city.Started)
                Debug.LogWarning("[YBR] World: no balloon city scene (YBR/Build/Balloon City); the ride begins over the poppies.");
            while (!load.IsDone || !city.IsDone)
                yield return null;
            for (float t = 0f; t < 10f && (BalloonRideDirector.Instance == null || !BalloonRideDirector.Instance.Ready); t += Time.unscaledDeltaTime)
                yield return null;
            if (load.Failed || BalloonRideDirector.Instance == null)
                ChapterFlow.EndRide();
        }

        static SceneOpening OpenBeside(string scene)
        {
#if UNITY_EDITOR
            string path = $"{WorldLayout.Folder}/{scene}.unity";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) == null)
                return new SceneOpening((AsyncOperation)null);
            return new SceneOpening(UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive)));
#else
            return ContentGate.OpenAdditive(scene);
#endif
        }

        /// <summary>
        /// The tiles during a ride: all five where every tile is on the machine (the view from up there reaches far down the road); in a web build,
        /// where they come over the network and memory is shorter, the one under the balloon and one each side, either way along the road.
        /// No seams, no story, no one following on foot.
        /// </summary>
        void UpdateRide()
        {
            int here = WorldLayout.ChapterAt(m_Player.transform.position.z);
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
            {
                bool wanted = !web || m_KeepAllLoaded || Mathf.Abs(n - here) <= 1;
                if (wanted && !m_Loaded.ContainsKey(n) && !m_Loading.Contains(n) && m_Releasing == 0
                    && !(m_OpenFailedAt.TryGetValue(n, out float failedAt) && Time.time - failedAt < k_OpenAgainAfter))
                    StartCoroutine(Load(n));
                if (!wanted && m_Loaded.ContainsKey(n))
                    Unload(n);
            }
        }

        void Update()
        {
            if (!m_Booted || m_Player == null)
                return;
            if (ChapterFlow.Riding)
            {
                UpdateRide();
                return;
            }
            int here = WorldLayout.ChapterAt(m_Player.transform.position.z);
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
            {
                bool wanted = m_KeepAllLoaded || Wanted(n, here, m_Player.transform.position.z);
                if (wanted && !m_Loaded.ContainsKey(n) && !m_Loading.Contains(n)
                    && !(m_OpenFailedAt.TryGetValue(n, out float failedAt) && Time.time - failedAt < k_OpenAgainAfter))
                    StartCoroutine(Load(n));
                bool farInto = m_Player.transform.position.z > WorldLayout.EntryWorldZ(here) + m_UnloadAfter;
                if (!wanted && m_Loaded.ContainsKey(n) && n < here && farInto && CastAllPast(n))
                    Unload(n);
            }
            SkipIdleChapters();
            if (!Hold)
                RunAhead(here);
            RelinkSeams();
            KeepCastClose();
            for (int s = 0; s < m_SeamGates.Length; s++)
            {
                int before = WorldLayout.First + s, after = before + 1;
                bool open = Ready(before) && Ready(after)
                    && here <= after                                  // never more than one chapter back
                    && (!Hold || WorldStory.SeamOpen(before));
                if (m_SeamGates[s] != null)
                    m_SeamGates[s].enabled = !open;
            }
            if (Hold)
                NudgeAtSeam(here);
            WatchWrongWay();
        }

        /// <summary>
        /// A long way back down the road, with nothing marked that she is walking towards: a small word that the road goes the other way (N-129). Not while a scene holds her;
        /// not if a marker is getting nearer, since then she is going back on purpose. A move no feet could make (the story set her somewhere) starts the count again.
        /// </summary>
        void WatchWrongWay()
        {
            float z = m_Player.transform.position.z;
            var hud = WorldRig.Instance != null ? WorldRig.Instance.Hud : null;
            float marker = hud != null && hud.Markers != null && hud.Markers.NearestDistance(m_Player.transform.position, out float d) ? d : -1f;
            bool jumped = !float.IsNaN(m_LastZ) && Mathf.Abs(z - m_LastZ) > 3f;
            m_LastZ = z;
            if (z > m_FarthestZ || jumped)
            {
                m_FarthestZ = z;
                m_MarkerAtFarthest = marker;
                return;
            }
            if (m_FarthestZ - z < k_WrongWayAfter || Time.time - m_WrongWayAt < k_WrongWayAgain || hud == null || hud.Talking || !m_Player.InputEnabled)
                return;
            m_FarthestZ = z;
            if (marker >= 0f && m_MarkerAtFarthest >= 0f && marker < m_MarkerAtFarthest - 3f)
                return;
            m_WrongWayAt = Time.time;
            hud.Say(Loc.Get(Loc.UI, "spk_dorothy"), Loc.Get(Loc.UI, "seam_wrong_way"), 4f);
        }

        /// <summary>
        /// The tile she is in and those either side. With Chapter 5 on the map the tiles go in two groups, as the user's two maps (N-100): in the second, its own
        /// stay (the first group's last only until she is well in, and then the seam shuts behind her), and the next of them waits until she is near.
        /// </summary>
        bool Wanted(int n, int here, float z)
        {
            if (!WorldLayout.FifthOnMap || here < WorldLayout.SecondGroup)
                return Mathf.Abs(n - here) <= 1;
            if (n >= WorldLayout.SecondGroup)
                return n <= here || z >= WorldLayout.EntryWorldZ(n) - k_LoadAhead && (!TileStillGoing(n) || z >= WorldLayout.EntryWorldZ(n) - k_LoadLatest);
            return n == here - 1 && z <= WorldLayout.EntryWorldZ(here) + m_UnloadAfter;
        }

        /// <summary>The tile two before this one, or any other, has not given its memory back yet: three tiles at once is the peak to stay under (N-100).</summary>
        bool TileStillGoing(int n) => m_Releasing > 0 || m_Loaded.ContainsKey(n - 2);

        /// <summary>
        /// Near a seam the story still holds shut, Dorothy says to herself that something is left to do here
        /// (the commander, 2026-10-29): the chapter's own line "chN_seam_wait" in its table if it has one, else
        /// the common "seam_wait".
        /// </summary>
        void NudgeAtSeam(int here)
        {
            int after = here + 1;
            if (!WorldLayout.Has(after) || WorldStory.SeamOpen(here) || Time.time - m_NudgedAt < k_NudgeAgain)
                return;
            float seam = WorldLayout.EntryWorldZ(after);
            float z = m_Player.transform.position.z;
            var rig = WorldRig.Instance;
            if (z < seam - k_NudgeDistance || z > seam || rig == null || rig.Hud == null || rig.Hud.Talking || !m_Player.InputEnabled)
                return;
            m_NudgedAt = Time.time;
            StartCoroutine(SayWait(here, rig.Hud));
        }

        static IEnumerator SayWait(int chapter, Hud hud)
        {
            string table = $"Ch{chapter}", key = $"ch{chapter}_seam_wait";
            var op = LocalizationSettings.StringDatabase.GetTableAsync(table);
            yield return op;
            bool own = op.IsValid() && op.Result != null && op.Result.GetEntry(key) != null;
            hud.Say(Loc.Get(Loc.UI, "spk_dorothy"), own ? Loc.Get(table, key) : Loc.Get(Loc.UI, "seam_wait"));
        }

        bool Ready(int chapter)
        {
            var chunk = ChunkRoot.ForChapter(chapter);
            if (chunk == null)
                return false;
            if (chunk.Ready)
                return true;
            // Something in the tile never finished: say so, and let her through rather than leave a wall.
            if (m_LoadedAt.TryGetValue(chapter, out float at) && Time.time - at > k_ReadyTimeout)
            {
                if (m_Linked.Add(-chapter))
                    Debug.LogWarning($"[YBR] World: Chapter {chapter}'s tile is still not ready after {k_ReadyTimeout} s; its seams open anyway.");
                return true;
            }
            return false;
        }

        /// <summary>
        /// The seams' NavMesh links join two tiles' NavMeshes, which are baked after the links woke: each time a
        /// tile becomes ready, the links are put down again so they join what is there now (Toto and the others
        /// were left behind at the seam, the user, 2026-10-28).
        /// </summary>
        void RelinkSeams()
        {
            bool changed = false;
            foreach (var chunk in ChunkRoot.All)
                if (chunk != null && chunk.Ready && m_Linked.Add(chunk.Chapter))
                    changed = true;
            if (!changed)
                return;
            // Toto placed before his tile had a NavMesh (it timed out): on it now.
            var toto = WorldCast.Get(CastRole.Toto);
            if (m_TotoWaiting && toto != null)
                m_TotoWaiting = !Bring(toto, toto.position, true);
            foreach (var link in GetComponentsInChildren<NavMeshLink>(true))
            {
                WalkerMesh.AddLink(link);
                link.enabled = false;
                link.enabled = true;
            }
        }

        /// <summary>
        /// Everyone following her keeps up: one far behind, or stuck where his path can't reach her (a seam, a
        /// gulf), is brought up close behind the camera, out of sight, and walks on with her from there.
        /// </summary>
        void KeepCastClose()
        {
            var player = m_Player.transform.position;
            foreach (var role in new[] { CastRole.Toto, CastRole.Scarecrow, CastRole.TinWoodman, CastRole.Lion })
            {
                var member = WorldCast.Get(role);
                if (member == null || !member.TryGetComponent<CompanionFollower>(out var follower) || follower.CurrentMode != CompanionFollower.Mode.Follow)
                    continue;
                var gap = new Vector2(member.position.x - player.x, member.position.z - player.z).magnitude;
                var agent = follower.Agent;
                bool cutOff = agent == null || !agent.isOnNavMesh
                    || (!agent.pathPending && agent.hasPath && agent.pathStatus != NavMeshPathStatus.PathComplete)
                    || (!agent.pathPending && agent.velocity.sqrMagnitude < 0.01f && gap > 8f);
                float stuckFor = cutOff && gap > 8f ? (m_Stuck.TryGetValue(member, out float t) ? t : 0f) + Time.deltaTime : 0f;
                m_Stuck[member] = stuckFor;
                if (gap > 30f || stuckFor > 2f)
                {
                    Bring(member, BehindView(player));
                    follower.Follow(m_Player.transform);
                    m_Stuck[member] = 0f;
                }
            }
        }

        /// <summary>A spot a few metres behind the camera (so nobody sees him appear), near her.</summary>
        Vector3 BehindView(Vector3 player)
        {
            var camera = Camera.main;
            var back = camera != null ? -camera.transform.forward : -m_Player.transform.forward;
            back.y = 0f;
            back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back;
            float behind = camera != null ? Vector3.Distance(camera.transform.position, player) + 2f : 4f;
            return player + back * Mathf.Min(behind, 7f);
        }

        IEnumerator Load(int chapter)
        {
            if (m_Loaded.ContainsKey(chapter) || !m_Loading.Add(chapter))
                yield break;
            // Already open (in the editor, Play pressed with the tile open): take it as it is, never load it twice.
            var open = SceneManager.GetSceneByPath(WorldLayout.TilePath(chapter));
            if (open.IsValid() && open.isLoaded)
            {
                m_Loaded[chapter] = open;
                m_LoadedAt[chapter] = Time.time;
                m_Loading.Remove(chapter);
                yield break;
            }
            // A split web build: not opened until its packs are here (WorldPrefetch fetches it first now, three tries, then the map). Till then
            // it isn't Ready, so its seams stay shut. Everywhere else every tile is here and this doesn't wait.
            bool waited = false;
            while (!WorldPrefetch.Here(chapter))
            {
                m_Prefetch.Need(chapter);
                waited = true;
                yield return null;
            }
            // She may have walked on while it came: no tile she no longer wants (three at once is the peak to stay under, N-100).
            if (waited && m_Booted && !m_KeepAllLoaded && !ChapterFlow.Riding && m_Player != null)
            {
                float z = m_Player.transform.position.z;
                if (!Wanted(chapter, WorldLayout.ChapterAt(z), z))
                {
                    m_Loading.Remove(chapter);
                    yield break;
                }
            }
            m_Waking++;
#if UNITY_EDITOR
            // In the editor a tile needn't be in the build's scene list.
            var load = new SceneOpening(UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(WorldLayout.TilePath(chapter), new LoadSceneParameters(LoadSceneMode.Additive)));
#else
            // From its pack in a split web build (docs/WEB_PACKAGING.md); as before everywhere else.
            var load = ContentGate.OpenAdditive(WorldLayout.TileScene(chapter));
#endif
            if (!load.Started)
            {
                Debug.LogWarning($"[YBR] World: no tile for Chapter {chapter} ({WorldLayout.TilePath(chapter)}); build it with YBR/Build/World.");
                m_Loading.Remove(chapter);
                m_Waking--;
                yield break;
            }
            load.Priority = m_Booted ? 0 : 10;
            while (!load.IsDone)
                yield return null;
            m_Waking--;
            if (load.Failed)
            {
                // Its packs were here, so this is rare: its seam stays shut and the streamer asks again in a few seconds.
                Debug.LogWarning($"[YBR] World: Chapter {chapter}'s tile could not be opened from its pack; its seam stays shut.");
                m_Loading.Remove(chapter);
                m_OpenFailedAt[chapter] = Time.time;
                // Nothing under her feet yet: back to the map rather than stand in the void.
                if (!m_Booted)
                    ChapterFlow.OpenMap();
                yield break;
            }
            var scene = SceneManager.GetSceneByPath(WorldLayout.TilePath(chapter));
            if (!scene.IsValid())
                scene = SceneManager.GetSceneByName(WorldLayout.TileScene(chapter));
            m_Loaded[chapter] = scene;
            m_LoadedAt[chapter] = Time.time;
            m_Loading.Remove(chapter);
        }

        void Unload(int chapter)
        {
            var scene = m_Loaded[chapter];
            m_Loaded.Remove(chapter);
            m_LoadedAt.Remove(chapter);
            m_Linked.Remove(chapter);
            if (scene.IsValid() && scene.isLoaded)
                StartCoroutine(Release(scene));
        }

        /// <summary>Unloading a scene leaves its meshes and textures in memory until asked for them: without this every tile walked through stayed (N-100).</summary>
        IEnumerator Release(Scene scene)
        {
            m_Releasing++;
            yield return SceneManager.UnloadSceneAsync(scene);
            yield return Resources.UnloadUnusedAssets();
            m_Releasing--;
        }

        /// <summary>Everyone walking with her has left chapter n's stretch (nobody goes with the tile).</summary>
        bool CastAllPast(int chapter)
        {
            float exit = WorldLayout.Has(chapter + 1) ? WorldLayout.EntryWorldZ(chapter + 1) : float.PositiveInfinity;
            foreach (var role in new[] { CastRole.Toto, CastRole.Scarecrow, CastRole.TinWoodman, CastRole.Lion })
            {
                var member = WorldCast.Get(role);
                if (member == null || member.position.z >= exit)
                    continue;
                // A straggler more than a chapter behind: bring him up behind her, where she isn't looking.
                if (m_Player.transform.position.z - member.position.z > m_UnloadAfter)
                    Bring(member, m_Player.transform.position - m_Player.transform.forward * 3f);
                else
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Puts him near there, on the NavMesh if there is one; `wake` also switches on an agent that was waiting
        /// for one (Toto, saved off in the World). Never warps where there is no NavMesh ("Failed to create agent").
        /// </summary>
        static bool Bring(Transform who, Vector3 near, bool wake = false)
        {
            bool onMesh = NavMesh.SamplePosition(near, out var hit, 6f, NavMesh.AllAreas);
            if (onMesh)
                near = hit.position;
            who.TryGetComponent<NavMeshAgent>(out var agent);
            if (agent != null && agent.isActiveAndEnabled && onMesh)
            {
                agent.Warp(near);
                return true;
            }
            who.position = near;
            if (agent != null && wake && onMesh && !agent.enabled)
                agent.enabled = true;
            return agent == null || (onMesh && agent.enabled);
        }

        /// <summary>Dorothy and Toto where the chapter starts (its own start, carried to the map).</summary>
        void PlaceCast(ChunkRoot chunk)
        {
            if (chunk.ChapterStart != null && m_Player != null)
            {
                var controller = m_Player.GetComponent<CharacterController>();
                if (controller != null)
                    controller.enabled = false;
                m_Player.transform.SetPositionAndRotation(chunk.ChapterStart.position, chunk.ChapterStart.rotation);
                if (controller != null)
                    controller.enabled = true;
            }
            var toto = WorldCast.Get(CastRole.Toto);
            if (toto != null)
                m_TotoWaiting = !Bring(toto, chunk.TotoStart != null ? chunk.TotoStart.position : m_Player.transform.position + m_Player.transform.right, true);
        }

        /// <summary>
        /// She has walked on into a later chapter with the story behind her unfinished: those chapters end where
        /// they stand (their directors stop, the HUD lets go of them) and this one's story may begin.
        /// </summary>
        void RunAhead(int here)
        {
            if (here <= WorldStory.Current || !WorldStory.Crossed(here, m_Player.transform.position) || WorldStory.StillPlayingPastSeam(here - 1))
                return;
            var rig = WorldRig.Instance;
            for (int n = WorldStory.Current; n < here; n++)
            {
                var chunk = ChunkRoot.ForChapter(n);
                var director = chunk != null ? chunk.GetComponentInChildren<StoryDirector>(true) : null;
                if (director != null)
                {
                    director.StopAllCoroutines();
                    director.enabled = false;
                }
                WorldStory.Skip(n);
            }
            // Those who walk with her by this chapter are this tile's from now on: SettleTile had only looked when the tile woke, with the
            // story behind, and a skipped chapter's copy would have stood in its wood for good (N-32).
            foreach (var chunk in ChunkRoot.All)
                if (chunk != null)
                    WorldCast.SettleTile(chunk);
            if (rig != null && rig.Hud != null)
            {
                rig.Hud.ClearObjective();
                rig.Hud.HideTutorial();
                rig.Hud.SetFadeInstant(0f);
            }
            if (rig != null && rig.Player != null)
                rig.Player.InputEnabled = true;
            if (rig != null && rig.Toto != null)
                rig.Toto.Follow(m_Player.transform);
            Dress(here);
        }

        /// <summary>
        /// Dorothy as the story has her by this chapter: from Chapter 2 on in her Oz clothes (the second model
        /// Chapter 1 has her put on) and Oz in full colour; Chapter 1 opens in Kansas gray unless its story is off.
        /// </summary>
        void Dress(int chapter)
        {
            var rig = WorldRig.Instance;
            if (rig == null || rig.Player == null)
                return;
            if (rig.Grade != null && (chapter > WorldLayout.First || !HasWorkingDirector(chapter)))
                rig.Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);
            if (chapter <= WorldLayout.First)
                return;
            var player = rig.Player.transform;
            var kansas = player.Find("Body");
            var oz = player.Find("BodyOz");
            if (kansas == null || oz == null || oz.gameObject.activeSelf)
                return;
            kansas.gameObject.SetActive(false);
            oz.gameObject.SetActive(true);
            if (player.TryGetComponent<HumanoidAnimator>(out var driver))
                driver.Configure(oz.GetComponent<Animator>());
        }

        /// <summary>Chapters whose tile has no director at work (not wired for the map yet) don't hold the road.</summary>
        void SkipIdleChapters()
        {
            foreach (var chunk in ChunkRoot.All)
                if (chunk != null && !WorldStory.IsDone(chunk.Chapter) && chunk.Chapter <= WorldStory.Current && !HasWorkingDirector(chunk.Chapter))
                    WorldStory.Skip(chunk.Chapter);
        }

        static bool HasWorkingDirector(int chapter)
        {
            var chunk = ChunkRoot.ForChapter(chapter);
            if (chunk == null)
                return true;     // not loaded yet: assume it will run
            var director = chunk.GetComponentInChildren<StoryDirector>(true);
            return director != null && director.isActiveAndEnabled;
        }

        void SetGates(bool shut)
        {
            foreach (var gate in m_SeamGates)
                if (gate != null)
                    gate.enabled = shut;
        }
    }
}
