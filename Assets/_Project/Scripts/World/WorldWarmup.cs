using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>
    /// What the big map's first tile is made of (meshes, textures, materials), read into memory behind the prologue
    /// (N-3, the user, 2026-11-03: 「可以提前把第一章的大地图开始加载了」), so the scene load at its end has less to read.
    /// Not a held scene load (allowSceneActivation = false): that stops every load queued after it, the map on M and
    /// the pause menu's Map among them, there is no taking it back, and only one scene can wait so. This can be let go
    /// at any time. It does not shorten the tile's own work once it wakes (grass, roads, NavMesh). The list is written
    /// by WorldBuilder; a missing list loads nothing and the game goes on as before.
    /// </summary>
    public class WorldWarmup : ScriptableObject
    {
        const string k_Resource = "WorldWarmup";

        [SerializeField] Object[] m_Assets = new Object[0];

        static ResourceRequest s_Request;
        // A static reference keeps it all through the change of scene, which unloads whatever nothing holds.
        static Object s_Held;
        static float s_BeganAt;
        static int s_BeganFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Request = null;
            s_Held = null;
        }

#if UNITY_EDITOR
        public void Fill(Object[] assets) => m_Assets = assets;
#endif

        /// <summary>Starts reading, gently: a few milliseconds a frame, so the story playing over it keeps its frame rate.</summary>
        public static void Begin()
        {
            if (s_Request != null)
                return;
            s_BeganAt = Time.realtimeSinceStartup;
            s_BeganFrame = Time.frameCount;
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            s_Request = Resources.LoadAsync<WorldWarmup>(k_Resource);
            s_Request.completed += Done;
        }

        /// <summary>Something else is waiting behind it (loads run in turn), with the picture black or frozen: as fast as it goes.</summary>
        public static void Hurry()
        {
            if (s_Request != null && !s_Request.isDone)
                Application.backgroundLoadingPriority = ThreadPriority.High;
        }

        /// <summary>The tile is up, or the player went elsewhere: nothing holds it any more.</summary>
        public static void Release()
        {
            if (s_Request == null)
                return;
            Hurry();
            s_Request = null;
            s_Held = null;
        }

        static void Done(AsyncOperation operation)
        {
            Application.backgroundLoadingPriority = ThreadPriority.Normal;
            if (operation != s_Request)
                return;
            s_Held = s_Request.asset;
            float seconds = Time.realtimeSinceStartup - s_BeganAt;
            int frames = Mathf.Max(1, Time.frameCount - s_BeganFrame);
            Debug.Log($"[YBR] World warm-up: {(s_Held is WorldWarmup list ? list.m_Assets.Length : 0)} assets read in {seconds:F1} s, {frames} frames, {1000f * seconds / frames:F0} ms a frame on average");
        }
    }
}
