using UnityEngine;

namespace YBR.Audio
{
    /// <summary>
    /// A looping sound that lives in the world (the brook's water): plays from the start and follows the
    /// player's SFX setting, which the AudioDirector only applies to its own sources.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientLoop : MonoBehaviour
    {
        [SerializeField] float m_Volume = 1f;

        AudioSource m_Source;

        public void Configure(float volume) => m_Volume = volume;

        void Awake() => m_Source = GetComponent<AudioSource>();

        void Start()
        {
            if (m_Source.clip != null && !m_Source.isPlaying)
                m_Source.Play();
        }

        void Update() => m_Source.volume = m_Volume * Core.GameSettings.Sfx;
    }
}
