using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.WorldMap
{
    /// <summary>
    /// The root of one chapter's tile on the big map (docs/BIGMAP_DESIGN.md 2.1): everything in the tile hangs
    /// under it in the chapter's own coordinates, and this transform carries them to their place on the map.
    /// It converts between the two, holds the chapter's land frame, and in the World runs the tile's heavy
    /// work (bending roads, sowing grass, baking the NavMesh) a few milliseconds a frame until the tile is ready.
    /// Tiles are written by TileExport; a chapter's own scene has no ChunkRoot, and everything works as before.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class ChunkRoot : MonoBehaviour
    {
        [SerializeField] int m_Chapter;
        [SerializeField] LandFrame m_Frame;
        [Tooltip("Where Dorothy stands when the chapter is started from the map (the chapter's own start).")]
        [SerializeField] Transform m_ChapterStart;
        [Tooltip("Where Toto stands then.")]
        [SerializeField] Transform m_TotoStart;
        [Tooltip("Agents the tile was saved with switched off, to switch on once its NavMesh is baked (no agent wakes with no NavMesh under it).")]
        [SerializeField] NavMeshAgent[] m_HeldAgents = new NavMeshAgent[0];
        [SerializeField] AudioClip[] m_ChapterAudio = System.Array.Empty<AudioClip>();

        /// <summary>Milliseconds of tile work per frame; more while the loading screen hides the picture.</summary>
        const float k_BudgetMs = 4f, k_LoadingBudgetMs = 40f;

        static readonly List<ChunkRoot> s_All = new();
        readonly Queue<(Object owner, IEnumerator steps)> m_Work = new();
        bool m_Baking;
        float m_WokeAt;

        public static IReadOnlyList<ChunkRoot> All => s_All;

        public int Chapter => m_Chapter;
        public IReadOnlyList<AudioClip> ChapterAudio => m_ChapterAudio;
        public LandFrame Frame => m_Frame;
        public Transform ChapterStart => m_ChapterStart;
        public Transform TotoStart => m_TotoStart;

        /// <summary>Roads, grass and the NavMesh are all done.</summary>
        public bool Ready => m_Work.Count == 0 && !m_Baking;

        public void Configure(int chapter, LandFrame frame, Transform chapterStart, Transform totoStart)
        {
            m_Chapter = chapter;
            m_Frame = frame;
            m_ChapterStart = chapterStart;
            m_TotoStart = totoStart;
        }

        /// <summary>TileExport: these agents are saved off and switched on when the tile's NavMesh is ready.</summary>
        public void HoldAgents(NavMeshAgent[] agents) => m_HeldAgents = agents ?? new NavMeshAgent[0];

        /// <summary>The tile a component belongs to, or null in a chapter's own scene.</summary>
        public static ChunkRoot Of(Component c) => c != null ? c.GetComponentInParent<ChunkRoot>(true) : null;

        public static ChunkRoot ForChapter(int chapter)
        {
            foreach (var chunk in s_All)
                if (chunk != null && chunk.m_Chapter == chapter)
                    return chunk;
            return null;
        }

        // ---- Coordinates ----

        public Vector3 ToLand(Vector3 world) => transform.InverseTransformPoint(world);
        public Vector3 ToWorld(Vector3 land) => transform.TransformPoint(land);
        public Vector3 ToLandDirection(Vector3 world) => transform.InverseTransformDirection(world);
        public Vector3 ToWorldDirection(Vector3 land) => transform.TransformDirection(land);

        /// <summary>The ground's world height under a world point (OzLand in this chapter's frame).</summary>
        public float GroundHeight(Vector3 world)
        {
            var land = ToLand(world);
            return ToWorld(new Vector3(land.x, OzLand.GroundHeight(land.x, land.z, m_Frame), land.z)).y;
        }

        /// <summary>Same, but works in a chapter's own scene too: OzLand as it was when no tile holds `c`.</summary>
        public static float GroundHeightAt(Component c, Vector3 world)
        {
            var chunk = Of(c);
            return chunk != null ? chunk.GroundHeight(world) : OzLand.GroundHeight(world.x, world.z);
        }

        // ---- Tile work, a slice a frame ----

        /// <summary>Whether components in this tile should hand their heavy work to Enqueue instead of doing it at once.</summary>
        public static bool Defers(Component c) => Application.isPlaying && WorldRig.Instance != null && Of(c) != null;

        /// <summary>Runs `steps` a few at a time; each MoveNext should be a small piece of work. Stops if the owner goes.</summary>
        public void Enqueue(Object owner, IEnumerator steps) => m_Work.Enqueue((owner, steps));

        /// <summary>Bakes the tile's NavMesh in the background from its own colliders only.</summary>
        public void BakeAsync(NavMeshSurface surface, NavMeshSurface walkers = null) => StartCoroutine(Bake(surface, walkers));

        IEnumerator Bake(NavMeshSurface surface, NavMeshSurface walkers)
        {
            m_Baking = true;
            // Wait for the roads' colliders (queued as the tile wakes); then bake.
            yield return null;
            while (m_Work.Count > 0)
                yield return null;
            float worked = Time.realtimeSinceStartup;
            var bake = StartBake(surface);
            // A bake that fails or never ends must not hold the tile (and its seam) shut.
            for (float t = 0f; bake != null && !bake.isDone && t < 30f; t += Time.unscaledDeltaTime)
                yield return null;
            if (walkers != null)
            {
                bake = StartBake(walkers);
                for (float t = 0f; bake != null && !bake.isDone && t < 30f; t += Time.unscaledDeltaTime)
                    yield return null;
            }
            float now = Time.realtimeSinceStartup;
            UnityEngine.Debug.Log($"[YBR] Tile Ch{m_Chapter} ready {now - m_WokeAt:F1} s after waking: grass and roads {worked - m_WokeAt:F1} s, NavMesh {now - worked:F1} s");
            // The agents held off until now go on the NavMesh where they stand (copies the cast dropped are gone).
            foreach (var agent in m_HeldAgents)
                if (agent != null && agent.gameObject.activeInHierarchy && !agent.enabled
                    && NavMesh.SamplePosition(agent.transform.position, out var hit, 4f, NavMesh.AllAreas))
                {
                    agent.transform.position = hit.position;
                    agent.enabled = true;
                }
            // Agents that woke before there was a NavMesh under them: put them on it.
            foreach (var agent in GetComponentsInChildren<NavMeshAgent>())
                if (agent.isActiveAndEnabled && !agent.isOnNavMesh)
                    agent.Warp(agent.transform.position);
            m_Baking = false;
        }

        static AsyncOperation StartBake(NavMeshSurface surface)
        {
            try
            {
                surface.collectObjects = CollectObjects.Children;
                var data = new NavMeshData(surface.agentTypeID)
                {
                    name = surface.gameObject.name,
                    position = surface.transform.position,
                    rotation = surface.transform.rotation,
                };
                surface.navMeshData = data;
                surface.AddData();
                return surface.UpdateNavMesh(data);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogException(e, surface);
                return null;
            }
        }

        void Awake()
        {
            m_WokeAt = Time.realtimeSinceStartup;
            s_All.Add(this);
            if (WorldRig.Instance != null)
            {
                WorldCast.SettleTile(this);
                if (ChapterFlow.Riding)
                    HideRideCharacters();
            }
        }

        void HideRideCharacters()
        {
            // Completed chapters can still activate their villagers. Hide their renderers for the lifetime of
            // this ride's tile, leaving the chapter's scenery and completed-state logic in place.
            foreach (var actor in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (actor is CastMember or HumanoidAnimator or BeastGait or PerchedBird or CrowFlight or StorkFlight or FootGrounder)
                    foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true))
                        renderer.forceRenderingOff = true;
            }
        }

        void OnDestroy() => s_All.Remove(this);

        void Update()
        {
            if (m_Work.Count == 0)
                return;
            var clock = Stopwatch.StartNew();
            float budget = YBR.UI.LoadingScreen.Showing ? k_LoadingBudgetMs : k_BudgetMs;
            while (m_Work.Count > 0 && clock.Elapsed.TotalMilliseconds < budget)
            {
                var (owner, steps) = m_Work.Peek();
                bool more;
                try
                {
                    more = owner != null && steps.MoveNext();
                }
                catch (System.Exception e)
                {
                    // A piece that fails is dropped, never left blocking the tile (its seam would stay shut).
                    UnityEngine.Debug.LogException(e, owner);
                    more = false;
                }
                if (!more)
                    m_Work.Dequeue();
            }
        }
    }
}
