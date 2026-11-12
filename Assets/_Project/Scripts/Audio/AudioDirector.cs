using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Audio
{
    /// <summary>
    /// The prologue's sound (SourceArt AUD-001): music that crossfades between cues (with MUS-03's pulse
    /// as a layer that can be pulled out), ambience beds, and one-shots picked by their AUD-001 code with
    /// a random variant ("SFX-05" plays SFX-05_stick_land_a, _b or _c, never the same twice running).
    /// Outdoor sound is muffled while the player is indoors. The player's Music and Sound settings
    /// (GameSettings) scale music and everything else; Master is the listener volume.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public enum Ambience
        {
            Kansas,
            Cyclone,
            Flight,
            Oz,
            Silent,
            Forest,         // AMB-30: Chapter 3's dim wood (falls back to Oz where the clip is not in the scene yet)
            DeepForest,     // AMB-31: Chapter 4's deep wood
            Corn,           // AMB-20: the cornfield of Chapter 2
        }

        [SerializeField] AudioClip[] m_Clips;
        [SerializeField] AudioSource m_OutdoorWind;          // the WindController's loop (AMB-02), muffled indoors
        [SerializeField] float m_MusicVolume = 0.55f;
        [SerializeField] float m_AmbienceVolume = 0.7f;
        [SerializeField] float m_SfxVolume = 0.9f;
        [SerializeField] float m_IndoorCutoff = 900f;

        public static AudioDirector Instance { get; private set; }

        readonly Dictionary<string, AudioClip> m_Last = new();
        // Music sources' own levels (fades move these); the player's Music setting scales them live.
        readonly Dictionary<AudioSource, float> m_Level = new();
        AudioSource[] m_Music;
        AudioSource m_Pulse;
        int m_ActiveMusic;
        AudioSource m_Breeze, m_Cyclone, m_Storm, m_Rain, m_Meadow, m_Birds, m_Forest, m_Deep, m_Corn;
        AudioLowPassFilter m_BreezeFilter, m_WindFilter;
        AudioSource m_Sfx;
        int m_LastCueChapter = -1;
        Ambience m_Ambience = Ambience.Kansas;
        float m_PulseTarget;
        bool m_Indoors;

        void Awake()
        {
            Instance = this;
            m_Music = new[] { Source("Music A", true), Source("Music B", true) };
            m_Pulse = Source("Music Pulse", true);
            m_Breeze = Source("AMB-01", true, Find("AMB-01"));
            m_Cyclone = Source("AMB-03", true, Find("AMB-03"));
            m_Storm = Source("AMB-04", true, Find("AMB-04"));
            // A little rain in the clouds, under the storm (the user's note, 2026-11-02; SourceArt/audio/gen_rain_loop.py).
            m_Rain = Source("AMB-05", true, Find("AMB-05"));
            // Oz (AUD-002): the meadow's breeze and far birds, with a nearer morning chorus laid over it.
            m_Meadow = Source("AMB-10", true, Find("AMB-10"));
            m_Birds = Source("AMB-12", true, Find("AMB-12"));
            // The woods and the cornfield (docs/audio/sfx_gaps_20261106.md, P0 #3): the meadow's birds do not belong in them.
            m_Forest = Source("AMB-30", true, Find("AMB-30"));
            m_Deep = Source("AMB-31", true, Find("AMB-31"));
            m_Corn = Source("AMB-20", true, Find("AMB-20"));
            m_Sfx = Source("SFX", false);
            m_BreezeFilter = m_Breeze.gameObject.AddComponent<AudioLowPassFilter>();
            m_BreezeFilter.cutoffFrequency = 22000f;
            if (m_OutdoorWind != null)
            {
                // Not `??`: a missing component is Unity's fake null, which `??` does not see.
                if (!m_OutdoorWind.TryGetComponent(out m_WindFilter))
                    m_WindFilter = m_OutdoorWind.gameObject.AddComponent<AudioLowPassFilter>();
                m_WindFilter.cutoffFrequency = 22000f;
            }
            foreach (var bed in new[] { m_Breeze, m_Cyclone, m_Storm, m_Rain, m_Meadow, m_Birds, m_Forest, m_Deep, m_Corn })
            {
                bed.volume = 0f;
                if (bed.clip != null)
                    bed.Play();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        AudioSource Source(string name, bool loop, AudioClip clip = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = clip;
            return source;
        }

        // ---- Clips ----

        public static bool MatchesCue(string clipName, string cue)
        {
            if (string.IsNullOrEmpty(cue) || !clipName.StartsWith(cue, System.StringComparison.Ordinal))
                return false;
            // SFX-10 should match its variants, not the unrelated SFX-100 through SFX-109.
            return clipName.Length == cue.Length || !char.IsDigit(cue[cue.Length - 1]) || !char.IsDigit(clipName[cue.Length]);
        }

        IEnumerable<AudioClip> AvailableClips()
        {
            foreach (var clip in m_Clips)
                yield return clip;

            if (gameObject.scene.name != YBR.WorldMap.WorldLayout.WorldScene)
                yield break;

            var tile = YBR.WorldMap.ChunkRoot.ForChapter(CurrentChapter());
            if (tile != null)
                foreach (var clip in tile.ChapterAudio)
                    yield return clip;

            var ride = YBR.WorldMap.BalloonRideDirector.Instance;
            if (ride != null)
                foreach (var clip in ride.RideAudio)
                    yield return clip;
        }

        /// <summary>The clip named exactly `key`, or a random one whose name starts with it (not the last one picked).</summary>
        public AudioClip Find(string key)
        {
            int chapter = CurrentChapter();
            if (chapter != m_LastCueChapter)
            {
                m_Last.Clear();
                m_LastCueChapter = chapter;
            }
            var matches = new List<AudioClip>();
            foreach (var clip in AvailableClips())
                if (clip != null && MatchesCue(clip.name, key))
                    matches.Add(clip);
            if (matches.Count == 0)
                return null;
            m_Last.TryGetValue(key, out var last);
            if (matches.Count > 1)
                matches.Remove(last);
            var pick = matches[Random.Range(0, matches.Count)];
            m_Last[key] = pick;
            return pick;
        }

        // ---- Each chapter's own music (N-154) ----

        /// <summary>
        /// The chapters ask for two generic cues, "MUS-02" (play) and "MUS-06" (story). They have always played the
        /// prologue's two tunes in every chapter; now each resolves to the clip of the chapter being played:
        /// MUS-C&lt;n&gt;_ for play, MUS-C&lt;n&gt;b_ for story (either one stands in for the other, and a chapter with neither keeps the old tune).
        /// The prologue asks for its tunes by full name, so none of this touches it.
        /// </summary>
        string ChapterCue(string key)
        {
            // The prologue's calm Kansas tune stands in for its intro and fetch cues, in the prologue only:
            // the main menu asks for MUS-01 by itself and keeps it.
            if ((key == "MUS-01_intro" || key == "MUS-02_fetch") && CurrentChapter() == 0 && HasClip("MUS-C0_"))
                return "MUS-C0_";
            if (key != "MUS-02" && key != "MUS-06")
                return key;
            int chapter = CurrentChapter();
            if (chapter < 1)
                return key;
            string play = $"MUS-C{chapter}_", story = $"MUS-C{chapter}b_";
            foreach (string candidate in key == "MUS-06" ? new[] { story, play } : new[] { play, story })
                if (HasClip(candidate))
                    return candidate;
            return key;
        }

        /// <summary>Whether any loaded clip starts with this code (a set made later falls back to an older one when it is missing).</summary>
        public static bool Has(string key) => Instance != null && Instance.HasClip(key);

        /// <summary>`key` where the scene has such a clip, else `fallback`: a new sound replaces an old stand-in only where it has arrived.</summary>
        public static string Prefer(string key, string fallback) => Has(key) ? key : fallback;

        bool HasClip(string prefix)
        {
            foreach (var clip in AvailableClips())
                if (clip != null && MatchesCue(clip.name, prefix))
                    return true;
            return false;
        }

        /// <summary>The chapter being played: on the big map the story's current chapter, else the chapter scene's number (-1 elsewhere).</summary>
        public static int CurrentChapter()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene == YBR.WorldMap.WorldLayout.WorldScene)
                return YBR.WorldMap.WorldStory.Current;
            return System.Array.IndexOf(YBR.Core.ChapterFlow.Scenes, scene);
        }

        // ---- One-shots ----

        /// <summary>Plays a one-shot by AUD-001 code. With a position it is heard from there (3D), else flat.</summary>
        public void Play(string key, float volume = 1f, Vector3? at = null)
        {
            var clip = Find(key);
            if (clip == null)
                return;
            if (at == null)
            {
                m_Sfx.PlayOneShot(clip, volume * m_SfxVolume * Core.GameSettings.Sfx);
                return;
            }
            var go = new GameObject(key);
            go.transform.position = at.Value;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume * m_SfxVolume * Core.GameSettings.Sfx;
            source.spatialBlend = 0.85f;
            source.minDistance = 2f;
            source.maxDistance = 30f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.pitch = Random.Range(0.96f, 1.04f);
            source.Play();
            Destroy(go, clip.length + 0.2f);
        }

        public static void PlayAt(string key, Vector3 at, float volume = 1f) => Instance?.Play(key, volume, at);

        public static void PlayFlat(string key, float volume = 1f) => Instance?.Play(key, volume);

        // ---- Music ----

        /// <summary>Crossfades to a music cue (exact clip name or code). Null fades the music out.</summary>
        public void PlayMusic(string key, float fade = 2.5f, bool loop = true)
        {
            var clip = key != null ? Find(ChapterCue(key)) : null;
            var current = m_Music[m_ActiveMusic];
            if (clip != null && current.clip == clip && current.isPlaying)
                return;
            m_ActiveMusic = 1 - m_ActiveMusic;
            var next = m_Music[m_ActiveMusic];
            next.clip = clip;
            next.loop = loop;
            if (clip != null)
            {
                m_Level[next] = 0f;
                next.volume = 0f;
                next.Play();
                StartCoroutine(Fade(next, m_MusicVolume, fade));
            }
            StartCoroutine(Fade(current, 0f, fade, stopAtEnd: true));
            SetPulse(false, fade);
        }

        /// <summary>MUS-03: the tension bed plus its pulse layer, started together so they stay in time.</summary>
        public void PlayTension(float fade = 3f)
        {
            PlayMusic("MUS-03_wind_bed", fade);
            m_Pulse.clip = Find("MUS-03_wind_pulse");
            m_Pulse.timeSamples = 0;
            m_Level[m_Pulse] = 0f;
            m_Pulse.volume = 0f;
            m_Pulse.Play();
            SetPulse(true, fade);
        }

        public void SetPulse(bool on, float fade = 2f)
        {
            m_PulseTarget = on ? m_MusicVolume * 0.9f : 0f;
            StartCoroutine(Fade(m_Pulse, m_PulseTarget, fade));
        }

        IEnumerator Fade(AudioSource source, float target, float seconds, bool stopAtEnd = false)
        {
            m_Level.TryGetValue(source, out float start);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                m_Level[source] = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            m_Level[source] = target;
            if (stopAtEnd && target <= 0f)
                source.Stop();
        }

        // ---- Ambience ----

        public void SetAmbience(Ambience ambience)
        {
            m_Ambience = ambience;
            if (gameObject.scene.name != YBR.WorldMap.WorldLayout.WorldScene)
                return;

            BindBed(m_Forest, ambience == Ambience.Forest ? Find("AMB-30") : null);
            BindBed(m_Deep, ambience == Ambience.DeepForest ? Find("AMB-31") : null);
            BindBed(m_Corn, ambience == Ambience.Corn ? Find("AMB-20") : null);
            BindBed(m_Storm, ambience == Ambience.Flight ? Find("AMB-04") : null);
            BindBed(m_Rain, ambience == Ambience.Flight ? Find("AMB-05") : null);
        }

        static void BindBed(AudioSource source, AudioClip clip)
        {
            if (source == null || source.clip == clip)
                return;
            source.Stop();
            source.clip = clip;
            if (clip != null)
            {
                source.volume = 0f;
                source.Play();
            }
        }

        /// <summary>Indoors the outdoor breeze and wind are heard through the walls: duller and quieter.</summary>
        public void SetIndoors(bool indoors) => m_Indoors = indoors;

        void Update()
        {
            float wind = Gameplay.WindController.GlobalIntensity;
            float breeze = 0f, cyclone = 0f, storm = 0f, rain = 0f, meadow = 0f, birds = 0f, forest = 0f, deep = 0f, corn = 0f;
            var ambience = m_Ambience;
            // A scene built before the wood and cornfield beds existed has no such clip: it keeps the meadow it always had.
            if ((ambience == Ambience.Forest && m_Forest.clip == null) || (ambience == Ambience.DeepForest && m_Deep.clip == null))
                ambience = Ambience.Oz;
            else if (ambience == Ambience.Corn && m_Corn.clip == null)
                ambience = Ambience.Kansas;
            switch (ambience)
            {
                case Ambience.Kansas:
                    breeze = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(wind * 1.6f));
                    break;
                case Ambience.Cyclone:
                    cyclone = 1f;
                    break;
                case Ambience.Flight:
                    storm = 1f;
                    rain = 0.16f;       // about 4 dB under the storm bed: only just there
                    break;
                case Ambience.Oz:
                    meadow = 1f;
                    birds = 0.6f;
                    break;
                case Ambience.Forest:
                    forest = 1f;
                    break;
                case Ambience.DeepForest:
                    deep = 1f;
                    break;
                case Ambience.Corn:
                    corn = 1f;
                    break;
            }
            float music = Core.GameSettings.Music;
            foreach (var pair in m_Level)
                pair.Key.volume = pair.Value * music;

            float indoorGain = (m_Indoors && m_Ambience == Ambience.Kansas ? 0.55f : 1f) * Core.GameSettings.Sfx;
            float step = Time.unscaledDeltaTime * 0.6f;
            m_Breeze.volume = Mathf.MoveTowards(m_Breeze.volume, breeze * indoorGain * m_AmbienceVolume, step);
            float sfx = Core.GameSettings.Sfx;
            m_Cyclone.volume = Mathf.MoveTowards(m_Cyclone.volume, cyclone * m_AmbienceVolume * sfx, step * 2f);
            m_Storm.volume = Mathf.MoveTowards(m_Storm.volume, storm * m_AmbienceVolume * sfx, step);
            m_Rain.volume = Mathf.MoveTowards(m_Rain.volume, rain * m_AmbienceVolume * sfx, step * 0.25f);
            m_Meadow.volume = Mathf.MoveTowards(m_Meadow.volume, meadow * m_AmbienceVolume * sfx, step);
            m_Birds.volume = Mathf.MoveTowards(m_Birds.volume, birds * m_AmbienceVolume * sfx, step);
            m_Forest.volume = Mathf.MoveTowards(m_Forest.volume, forest * m_AmbienceVolume * sfx, step);
            m_Deep.volume = Mathf.MoveTowards(m_Deep.volume, deep * m_AmbienceVolume * sfx, step);
            m_Corn.volume = Mathf.MoveTowards(m_Corn.volume, corn * m_AmbienceVolume * sfx, step);

            float cutoff = m_Indoors && m_Ambience == Ambience.Kansas ? m_IndoorCutoff : 22000f;
            m_BreezeFilter.cutoffFrequency = Mathf.Lerp(m_BreezeFilter.cutoffFrequency, cutoff, Time.unscaledDeltaTime * 3f);
            if (m_WindFilter != null)
                m_WindFilter.cutoffFrequency = m_BreezeFilter.cutoffFrequency;
        }
    }
}
