using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// The black loading screen with the rolling emerald (<see cref="LoadingCrystal"/>) in its lower right
    /// corner (the user, 2026-10-29: 「如果要加载的话，黑屏的时候可以显现一个加载界面」). Shown for every load:
    /// a change of scene (<see cref="LoadScene"/>: choosing a chapter, the map, a chapter's end), and the big
    /// map's first tile. Whoever is loading holds it with <see cref="Begin"/> and lets go with <see cref="End"/>;
    /// it fades out once nobody holds it. It lives across scenes and is built in code (no scene needs rebuilding).
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        const float k_In = 0.25f, k_Out = 0.6f;
        /// <summary>Let go this long before it fades, so a load that hands over to the next (scene, then tile) shows no gap.</summary>
        const float k_Grace = 0.2f;

        static LoadingScreen s_Instance;

        readonly HashSet<object> m_Holders = new();
        CanvasGroup m_Group;
        LoadingCrystal m_Crystal;
        float m_FreeFor;
        bool m_Loading;

        public static bool Showing => s_Instance != null && s_Instance.m_Group.alpha > 0f;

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
                screen.m_Crystal.Clock = 0f;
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
            var op = SceneManager.LoadSceneAsync(scene);
            if (op != null)
                while (!op.isDone)
                    yield return null;
            // A frame for the new scene's Start, where the big map takes the screen over for its tile.
            yield return null;
            yield return null;
            m_Loading = false;
            End(this);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            m_Holders.RemoveWhere(h => h is Object o && o == null);
            if (m_Holders.Count > 0)
            {
                m_FreeFor = 0f;
                m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, 1f, dt / k_In);
            }
            else if ((m_FreeFor += dt) > k_Grace)
                m_Group.alpha = Mathf.MoveTowards(m_Group.alpha, 0f, dt / k_Out);
            m_Group.blocksRaycasts = m_Group.alpha > 0f;
            m_Crystal.enabled = m_Group.alpha > 0f;
        }

        static LoadingScreen Build()
        {
            var go = new GameObject("LoadingScreen");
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

            var crystal = new GameObject("Crystal", typeof(RectTransform));
            crystal.transform.SetParent(go.transform, false);
            screen.m_Crystal = crystal.AddComponent<LoadingCrystal>();
            screen.m_Crystal.raycastTarget = false;
            var rect = (RectTransform)crystal.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = screen.m_Crystal.StripSize;
            rect.anchoredPosition = new Vector2(-96f, 84f);
            return screen;
        }
    }
}
