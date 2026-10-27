using System.Collections;
using UnityEngine;

namespace YBR.Audio
{
    /// <summary>
    /// Birds in a tree: now and then a short song (AUD-002 SFX-32, a different phrase each time) from
    /// somewhere in the branches round this point.
    /// </summary>
    public class BirdSong : MonoBehaviour
    {
        [SerializeField] string m_Sound = "SFX-32";
        [SerializeField] float m_MinGap = 8f;
        [SerializeField] float m_MaxGap = 20f;
        [SerializeField] float m_Volume = 0.45f;
        [SerializeField] float m_Spread = 1.4f;

        public void Configure(string sound, float minGap, float maxGap, float volume, float spread)
        {
            m_Sound = sound;
            m_MinGap = minGap;
            m_MaxGap = maxGap;
            m_Volume = volume;
            m_Spread = spread;
        }

        IEnumerator Start()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(m_MinGap, m_MaxGap));
                var at = transform.position + new Vector3(Random.Range(-m_Spread, m_Spread), Random.Range(-0.5f, 0.5f), Random.Range(-m_Spread, m_Spread));
                AudioDirector.PlayAt(m_Sound, at, m_Volume);
            }
        }
    }
}
