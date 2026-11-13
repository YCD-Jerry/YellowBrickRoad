using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using YBR.UI;

namespace YBR.Core
{
    public static class WebPrologueIntro
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int YBR_ShowPrologueIntro(string language);
        [DllImport("__Internal")] static extern int YBR_PrologueIntroFinished();
        [DllImport("__Internal")] static extern void YBR_HidePrologueIntro();
        [DllImport("__Internal")] static extern void YBR_SetPrologueProgress(float progress);
#endif

        static bool s_Seen;

        public static bool TryShow()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return !GameSettings.StorySkip && !Application.CanStreamedLevelBeLoaded(ChapterFlow.Scenes[0])
                && YBR_ShowPrologueIntro(GameSettings.IsEnglish ? "en" : "zh") != 0;
#else
            return false;
#endif
        }

        public static IEnumerator PlayAndLoad()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string scene = ChapterFlow.Scenes[0];
            Debug.Log("[YBR] Prologue opening shown while the farm downloads.");
            var fetch = ContentGate.Fetch(ChapterFlow.MenuScene, scene);
            while (YBR_PrologueIntroFinished() == 0 || !fetch.IsDone)
            {
                YBR_SetPrologueProgress(fetch.Percent);
                yield return null;
            }
            // Clear a failed prefetch before the regular scene loader retries it.
            if (fetch.Failed)
                Debug.LogWarning("[YBR] Retrying the prologue through the scene loader.");
            s_Seen = true;
            ChapterFlow.Load(scene);
            YBR_HidePrologueIntro();
#else
            yield break;
#endif
        }

        public static bool TakeSeen()
        {
            bool seen = s_Seen;
            s_Seen = false;
            return seen;
        }

        public static void Reset() => s_Seen = false;
    }
}
