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

        /// <summary>Replaces the open scenes with this one, the way SceneManager.LoadSceneAsync(scene) does.</summary>
        public static SceneOpening OpenSingle(string scene)
        {
            if (IsPacked(scene))
                return new SceneOpening(Addressables.LoadSceneAsync(scene, LoadSceneMode.Single));
            return new SceneOpening(SceneManager.LoadSceneAsync(scene));
        }
    }

    /// <summary>A scene on its way, from the build or from a pack. A pack that fails leaves the old scene open.</summary>
    public sealed class SceneOpening
    {
        readonly AsyncOperation m_Local;
        AsyncOperationHandle<SceneInstance> m_Packed;
        readonly bool m_IsPacked;
        bool m_Failed;

        public SceneOpening(AsyncOperation local) => m_Local = local;

        public SceneOpening(AsyncOperationHandle<SceneInstance> packed)
        {
            m_Packed = packed;
            m_IsPacked = true;
        }

        public bool IsDone
        {
            get
            {
                if (!m_IsPacked)
                    return m_Local == null || m_Local.isDone;
                if (m_Failed)
                    return true;
                if (!m_Packed.IsValid() || !m_Packed.IsDone)
                    return !m_Packed.IsValid();
                if (m_Packed.Status != AsyncOperationStatus.Succeeded)
                {
                    m_Failed = true;
                    Debug.LogError($"[YBR] ContentGate: a scene's pack failed: {m_Packed.OperationException}");
                    Addressables.Release(m_Packed);
                }
                return true;
            }
        }

        /// <summary>The pack could not be had. Only ever true for a packed scene, once <see cref="IsDone"/>.</summary>
        public bool Failed => m_Failed;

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
