using System.Collections;
using UnityEngine;
using YBR.Audio;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 7's sound (docs/chapters/ch7_assets.md): each stage's music, the castle's air, and what the fights' events sound like.
    /// The music follows the stage, so a checkpoint comes back to the right tune.
    /// </summary>
    public partial class Ch7Director
    {
        const string k_WasteTune = "MUS-70_wasteland", k_RaidTune = "MUS-71_raid", k_CastleTune = "MUS-72_castle_quiet", k_BattleTune = "MUS-73_battle", k_VictoryTune = "MUS-74_victory";

        [SerializeField] GameObject m_CastleAir;
        [SerializeField] GameObject m_NightAir;
        [SerializeField] Transform m_WellDrum;

        AudioSource m_BeeHum;
        float m_PumpWait;

        void HookTheSounds()
        {
            m_Boss.Began += move =>
            {
                if (move == WitchBoss.Move.Umbrella)
                    AudioDirector.PlayAt("SFX-100", m_Witch.position + Vector3.up, 0.9f);
            };
            m_Boss.Caught += move =>
            {
                WitchCaughtHer(move);
                if (move == WitchBoss.Move.Bar)
                    AudioDirector.PlayAt("SFX-99", m_Player.transform.position, 0.9f);
            };
            m_Hearts.Hurt += () => AudioDirector.PlayFlat("SFX-104", 0.9f);
        }

        void StageSound(Stage stage)
        {
            bool castle = stage is Stage.Castle or Stage.Witch;
            Sound?.PlayMusic(stage switch
            {
                Stage.Castle or Stage.Witch => k_CastleTune,
                Stage.Rescue or Stage.Home => k_VictoryTune,
                _ => k_WasteTune,
            }, 3f);
            // Cold wind and dripping, heard from the castle only: its voice fades out within the walls' reach.
            Sound?.SetAmbience(castle ? AudioDirector.Ambience.Silent : AudioDirector.Ambience.Oz);
            NightAir(false);
        }

        void NightAir(bool night)
        {
            m_CastleAir.SetActive(!night);
            m_NightAir.SetActive(night);
            NightSky(night);
        }

        static void Whistle() => AudioDirector.PlayFlat("SFX-97", 0.7f);

        /// <summary>A flock: several at once, some tens of milliseconds apart.</summary>
        IEnumerator Together(string key, Vector3 at, int count, float volume, float apart = 0.07f)
        {
            for (int i = 0; i < count; i++)
            {
                AudioDirector.PlayAt(key, at + Random.insideUnitSphere * 2f, volume);
                yield return new WaitForSeconds(Random.Range(apart * 0.5f, apart * 1.5f));
            }
        }

        /// <summary>Caws as they fly off (N-156): flat, so they're heard wherever the camera is, thinning out as they go.</summary>
        IEnumerator CrowsGoing(int crows)
        {
            for (int i = 0; i < crows; i++)
            {
                AudioDirector.PlayFlat("SFX-92", Mathf.Lerp(0.95f, 0.5f, i / Mathf.Max(1f, crows)));
                yield return new WaitForSeconds(Random.Range(0.09f, 0.26f));
            }
        }

        /// <summary>The wings of whoever is flying, for as long as they are up there.</summary>
        IEnumerator Wings(Transform[] monkeys, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.75f)
            {
                foreach (var monkey in monkeys)
                    if (monkey.gameObject.activeInHierarchy && monkey.position.y > 0.3f)
                    {
                        AudioDirector.PlayAt("SFX-95", monkey.position, 0.8f);
                        break;
                    }
                yield return new WaitForSeconds(0.75f);
            }
        }

        /// <summary>The swarm's hum, from the swarm: a loop, made when first wanted, since the clip lives in the AudioDirector.</summary>
        void BeeHum(bool on)
        {
            if (m_BeeHum == null)
            {
                var clip = Sound != null ? Sound.Find("SFX-93") : null;
                if (clip == null)
                    return;
                m_BeeHum = m_BeeCloud.gameObject.AddComponent<AudioSource>();
                m_BeeHum.clip = clip;
                m_BeeHum.loop = true;
                m_BeeHum.playOnAwake = false;
                m_BeeHum.spatialBlend = 0.85f;
                m_BeeHum.minDistance = 4f;
                m_BeeHum.maxDistance = 60f;
                m_BeeHum.rolloffMode = AudioRolloffMode.Linear;
                m_BeeHum.dopplerLevel = 0f;
            }
            m_BeeHum.volume = 0.8f * Core.GameSettings.Sfx;
            if (!on)
                m_BeeHum.Stop();
            else if (!m_BeeHum.isPlaying)
                m_BeeHum.Play();
        }

        /// <summary>The rope, while she is hauling on it.</summary>
        void PumpWhileDrawing(bool drawing)
        {
            m_PumpWait -= Time.deltaTime;
            if (drawing)
                m_WellDrum.Rotate(Vector3.right, 150f * Time.deltaTime, Space.Self);
            if (!drawing || m_PumpWait > 0f)
                return;
            m_PumpWait = 1.7f;
            AudioDirector.PlayAt("SFX-103", k_Well, 0.8f);
        }
    }
}
