using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace YBR.Core
{
    /// <summary>
    /// The one door to a change of scene (docs/WEB_PACKAGING.md section 4). A scene in the build's own list opens as it
    /// always has, by SceneManager: that is the Windows and Steam player, the editor, and a web build that isn't split.
    /// Only in a web player, and only for a scene that isn't in the list, it comes through Addressables instead, its
    /// download counted. The packed branch compiles on every platform, so an ordinary recompile catches a break in it.
    /// Unloading needs nothing of its own: Addressables lets a packed scene's pack go when the scene is unloaded, by
    /// SceneManager like any other (its default, SceneReleaseMode.ReleaseSceneWhenSceneUnloaded).
    /// </summary>
    public static class ContentGate
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const bool k_WebPlayer = true;
#else
        const bool k_WebPlayer = false;
#endif

        /// <summary>Whether this scene has to come from a pack here.</summary>
        static bool IsPacked(string scene) => k_WebPlayer && !Application.CanStreamedLevelBeLoaded(scene);

        public const string HomecomingAddress = "WebFarmHomecoming";
        public static string HomecomingScene => IsPacked(ChapterFlow.Scenes[0]) ? HomecomingAddress : ChapterFlow.Scenes[0];

        /// <summary>Replaces the open scenes with this one, the way SceneManager.LoadSceneAsync(scene) does.</summary>
        public static SceneOpening OpenSingle(string scene)
        {
            if (IsPacked(scene))
                return new SceneOpening(Addressables.LoadSceneAsync(scene, LoadSceneMode.Single));
            return new SceneOpening(SceneManager.LoadSceneAsync(scene));
        }

        /// <summary>Each scene fetched ahead, with the download that holds its packs. One download may hold several scenes (fetched together).</summary>
        static readonly Dictionary<string, AsyncOperationHandle> s_Held = new();
        static string s_HeldFor;

        /// <summary>
        /// Downloads every pack these scenes need and keeps them loaded until <paramref name="owner"/> is unloaded, so a scene opened among them later
        /// waits for nothing on the network (the big map: World and the tile she starts in before she takes a step, then the others one by one).
        /// Done at once where nothing is packed, and for scenes already fetched or on their way. A fetch that failed is forgotten, so asking again tries again.
        /// Addressables.DownloadDependenciesAsync loads the bundles themselves (AddressablesImpl.cs:1062, LoadAssetsAsync of IAssetBundleResource), and
        /// a later load of the same bundle takes the loaded one from ResourceManager's cache instead of fetching it again (ResourceManager.cs:342).
        /// </summary>
        public static Fetching Fetch(string owner, params string[] scenes)
        {
            if (s_HeldFor != owner)
                LetGo();
            s_HeldFor = owner;
            var keys = new List<string>();
            AsyncOperationHandle already = default;
            foreach (string scene in scenes)
            {
                if (!IsPacked(scene))
                    continue;
                if (s_Held.TryGetValue(scene, out var held) && held.IsValid())
                    already = held;
                else
                    keys.Add(scene);
            }
            if (keys.Count == 0)
                return new Fetching(already, null);
            var handle = Addressables.DownloadDependenciesAsync(keys.Cast<object>().ToList(), Addressables.MergeMode.Union, false);
            foreach (string scene in keys)
                s_Held[scene] = handle;
            return new Fetching(handle, keys.ToArray());
        }

        /// <summary>This scene's packs are here (fetched and held, or it isn't packed at all): opening it waits for nothing on the network.</summary>
        public static bool Fetched(string scene) =>
            !IsPacked(scene) || s_Held.TryGetValue(scene, out var held) && held.IsValid() && held.IsDone && held.Status == AsyncOperationStatus.Succeeded;

        /// <summary>The fetch under way for this scene, if any (for its progress); an empty one, done, if none.</summary>
        public static Fetching FetchingOf(string scene) =>
            IsPacked(scene) && s_Held.TryGetValue(scene, out var held) && held.IsValid() ? new Fetching(held, new[] { scene }) : new Fetching(default, null);

        /// <summary>
        /// Lets go of one scene's fetch before its owner goes (the balloon's city, at the clouds), so its packs leave memory as the scene is unloaded.
        /// A download shared with other scenes still held stays until they go too. Nothing where the scene was never fetched or isn't packed.
        /// </summary>
        public static void Release(string scene)
        {
            if (!s_Held.TryGetValue(scene, out var handle))
                return;
            s_Held.Remove(scene);
            if (handle.IsValid() && !s_Held.Values.Any(h => h.Equals(handle)))
                Addressables.Release(handle);
        }

        /// <summary>The held packs go once their owner's scene does (a change of scene from the big map unloads World).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Watch()
        {
            s_Held.Clear();
            s_HeldFor = null;
            SceneManager.sceneUnloaded -= Unloaded;
            SceneManager.sceneUnloaded += Unloaded;
        }

        static void Unloaded(Scene scene)
        {
            if (scene.name == s_HeldFor)
                LetGo();
        }

        static void LetGo()
        {
            foreach (var handle in s_Held.Values.Distinct().ToList())
                if (handle.IsValid())
                    Addressables.Release(handle);
            s_Held.Clear();
            s_HeldFor = null;
        }

        /// <summary>A fetch that failed: every scene it held is forgotten and what it had is let go, so the next Fetch starts it again.</summary>
        internal static void Forget(AsyncOperationHandle failed)
        {
            foreach (string scene in s_Held.Where(p => p.Value.Equals(failed)).Select(p => p.Key).ToList())
                s_Held.Remove(scene);
            if (failed.IsValid())
                Addressables.Release(failed);
        }

        /// <summary>Opens this one beside the open scenes, the way SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive) does.</summary>
        public static SceneOpening OpenAdditive(string scene)
        {
            if (IsPacked(scene))
                return new SceneOpening(Addressables.LoadSceneAsync(scene, LoadSceneMode.Additive));
            return new SceneOpening(SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive));
        }
    }

    /// <summary>Packs on their way for <see cref="ContentGate.Fetch"/>. Nothing to fetch: done, never failed.</summary>
    public readonly struct Fetching
    {
        readonly AsyncOperationHandle m_Handle;
        readonly string[] m_Scenes;

        public Fetching(AsyncOperationHandle handle, string[] scenes)
        {
            m_Handle = handle;
            m_Scenes = scenes;
        }

        public bool IsDone => !m_Handle.IsValid() || m_Handle.IsDone;

        /// <summary>
        /// Some pack could not be had. Read it once, when done: that forgets the fetch and lets its packs go (after which this reads false), so asking
        /// <see cref="ContentGate.Fetch"/> for the same scenes again is a retry.
        /// </summary>
        public bool Failed
        {
            get
            {
                if (!m_Handle.IsValid() || !m_Handle.IsDone || m_Handle.Status == AsyncOperationStatus.Succeeded)
                    return false;
                Debug.LogError($"[YBR] ContentGate: the packs for {(m_Scenes != null ? string.Join(", ", m_Scenes) : "a scene")} failed: {m_Handle.OperationException}");
                ContentGate.Forget(m_Handle);
                return true;
            }
        }

        /// <summary>Bytes still to come over the network (none when the browser had them all).</summary>
        public bool Downloading => m_Handle.IsValid() && !m_Handle.IsDone && m_Handle.GetDownloadStatus().TotalBytes > 0;

        public float Percent => m_Handle.IsValid() ? m_Handle.GetDownloadStatus().Percent : 1f;
    }

    /// <summary>A scene on its way, from the build or from a pack. A pack that fails leaves the old scene open.</summary>
    public sealed class SceneOpening
    {
        readonly AsyncOperation m_Local;
        AsyncOperationHandle<SceneInstance> m_Packed;
        readonly bool m_IsPacked;
        bool m_Failed;
        Action m_OnFailed;

        public SceneOpening(AsyncOperation local) => m_Local = local;

        public SceneOpening(AsyncOperationHandle<SceneInstance> packed)
        {
            m_Packed = packed;
            m_IsPacked = true;
            if (m_Packed.IsValid())
                m_Packed.Completed += Finished;
            else
                Fail("no such pack");
        }

        void Finished(AsyncOperationHandle<SceneInstance> handle)
        {
            if (handle.Status != AsyncOperationStatus.Succeeded)
                Fail(handle.OperationException?.ToString());
        }

        void Fail(string why)
        {
            if (m_Failed)
                return;
            m_Failed = true;
            Debug.LogError($"[YBR] ContentGate: a scene's pack failed: {why}");
            if (m_Packed.IsValid())
                Addressables.Release(m_Packed);
            m_OnFailed?.Invoke();
        }

        /// <summary>Something was set going: false only for a scene the build doesn't have (SceneManager returns no operation then).</summary>
        public bool Started => m_IsPacked || m_Local != null;

        public bool IsDone => m_IsPacked ? m_Failed || (m_Packed.IsValid() && m_Packed.IsDone && m_Packed.Status == AsyncOperationStatus.Succeeded) : m_Local == null || m_Local.isDone;

        /// <summary>The pack could not be had. Only ever true for a packed scene.</summary>
        public bool Failed => m_Failed;

        /// <summary>Calls <paramref name="failed"/> if the pack can't be had (never, for a scene in the build); at once if it already couldn't.</summary>
        public SceneOpening WhenFailed(Action failed)
        {
            if (m_Failed)
                failed?.Invoke();
            else
                m_OnFailed += failed;
            return this;
        }

        /// <summary>As AsyncOperation.priority, for a scene in the build; a pack has its own order.</summary>
        public int Priority
        {
            set
            {
                if (m_Local != null)
                    m_Local.priority = value;
            }
        }

        /// <summary>Still coming over the network (never true for a scene in the build).</summary>
        public bool Downloading
        {
            get
            {
                if (!m_IsPacked || m_Failed || !m_Packed.IsValid() || m_Packed.IsDone)
                    return false;
                var status = m_Packed.GetDownloadStatus();
                return status.TotalBytes > 0 && !status.IsDone;
            }
        }

        /// <summary>How much of the download is here, 0 to 1.</summary>
        public float DownloadPercent => m_IsPacked && m_Packed.IsValid() ? m_Packed.GetDownloadStatus().Percent : 1f;

        /// <summary>The load's own progress, as AsyncOperation.progress has it: under 0.9 reading, then waking.</summary>
        public float Progress
        {
            get
            {
                if (!m_IsPacked)
                    return m_Local != null ? m_Local.progress : 1f;
                return m_Packed.IsValid() ? m_Packed.PercentComplete : 1f;
            }
        }
    }
}
