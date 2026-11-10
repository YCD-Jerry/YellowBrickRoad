using UnityEngine;

namespace YBR.Core
{
    /// <summary>
    /// A short interface sound that lives in Resources/UiSounds and plays on its own, with no scene's AudioDirector needed and
    /// through a pause (the big map opens over a frozen game and unloads its own scene). Volume follows the sound-effects slider.
    /// </summary>
    public static class UiCue
    {
        public const string MapOpen = "UI-MAP-OPEN", MapClose = "UI-MAP-CLOSE";

        public static void Play(string name, float volume = 0.6f)
        {
            if (!Application.isPlaying)
                return;
            var clip = Resources.Load<AudioClip>("UiSounds/" + name);
            if (clip == null)
                return;
            var go = new GameObject("UiCue " + name);
            Object.DontDestroyOnLoad(go);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.volume = volume * GameSettings.Sfx;
            source.Play();
            Object.Destroy(go, clip.length + 0.3f);
        }
    }
}
