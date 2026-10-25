using UnityEngine;
using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>
    /// Toto's voice: a 3D bark the player can follow by ear, with a little hop. Barks are the CC0
    /// recordings (SFX-07, a different one each time); without them it falls back to a synthesized bark.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Barker : MonoBehaviour
    {
        [SerializeField] Transform m_Body;
        [SerializeField] float m_AutoInterval = 2.5f;
        [SerializeField] AudioClip[] m_Barks;

        AudioSource m_Source;
        float m_Timer;
        float m_HopTime = -1f;
        int m_LastBark = -1;
        Vector3 m_BodyRestPosition;

        /// <summary>Bark on a timer, e.g. while hiding so the player can find him.</summary>
        public bool AutoBark { get; set; }

        public float AutoInterval { get => m_AutoInterval; set => m_AutoInterval = value; }

        void Awake()
        {
            m_Source = GetComponent<AudioSource>();
            if (m_Source.clip == null)
                m_Source.clip = ProceduralSfx.CreateBark();
            if (m_Body != null)
                m_BodyRestPosition = m_Body.localPosition;
        }

        void Update()
        {
            if (AutoBark)
            {
                m_Timer -= Time.deltaTime;
                if (m_Timer <= 0f)
                    Bark();
            }

            if (m_Body != null && m_HopTime >= 0f)
            {
                m_HopTime += Time.deltaTime;
                float t = m_HopTime / 0.3f;
                m_Body.localPosition = m_BodyRestPosition + Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.08f);
                if (t >= 1f)
                    m_HopTime = -1f;
            }
        }

        float m_BaseVolume = -1f;

        public void Bark()
        {
            m_Timer = m_AutoInterval * Random.Range(0.8f, 1.2f);
            if (m_Barks != null && m_Barks.Length > 0)
            {
                int pick = Random.Range(0, m_Barks.Length);
                if (pick == m_LastBark && m_Barks.Length > 1)
                    pick = (pick + 1) % m_Barks.Length;
                m_LastBark = pick;
                m_Source.clip = m_Barks[pick];
            }
            m_Source.pitch = Random.Range(0.93f, 1.08f);
            if (m_BaseVolume < 0f)
                m_BaseVolume = m_Source.volume;
            m_Source.volume = m_BaseVolume * Core.GameSettings.Sfx;
            m_Source.Play();
            m_HopTime = 0f;
        }
    }
}
