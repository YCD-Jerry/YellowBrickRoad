using System.Collections;
using UnityEngine;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>The second, third and fourth raids: the crows on the Scarecrow, the black bees and the straw, the Winkies and the Lion's roar.</summary>
    public partial class Ch7Director
    {
        [Header("The crows")]
        [SerializeField] Ch7Crows m_Crows;
        [Header("The bees")]
        [SerializeField] Transform m_BeeCloud;
        [SerializeField] ParticleSystem m_Bees;
        [SerializeField] Interactable m_TakeStraw;
        [SerializeField] Interactable m_CoverLion;
        [SerializeField] Interactable m_CoverToto;
        [SerializeField] Interactable m_CoverSelf;
        [SerializeField] Interactable m_StuffBack;
        [SerializeField] GameObject m_HeapLion;
        [SerializeField] GameObject m_HeapToto;
        [SerializeField] GameObject m_HeapSelf;
        [SerializeField] GameObject m_StrawCarried;
        [Header("The Winkies")]
        [SerializeField] Ch7Winkies m_Winkies;

        const float k_BeeSeconds = 26f;
        static readonly Vector3 k_BeeFrom = new(-72f, 3f, 0f);
        static readonly Vector3 k_TinStepsOut = new(-10f, 0f, 0f);

        // ---- 2b: the crows ----

        IEnumerator TheCrows()
        {
            ViewOn(m_Scarecrow);
            m_Crows.Prepare();
            yield return m_Hud.FadeTo(0f, 0.8f);
            Whistle();
            StartCoroutine(Together("SFX-92", m_Scarecrow.position + m_Scarecrow.forward * 14f + Vector3.up * 6f, 6, 0.8f));
            m_Hud.Say(null, L("ch7_narr_whistle_crows"), 3.5f);
            yield return Monologue((ScarecrowName, L("ch7_sc_crows")));
            Sound?.PlayMusic(k_RaidTune, 2f);
            while (true)
            {
                SteerAs(m_Scarecrow);
                m_Crows.Begin();
                m_Fight = Fight.Crows;
                ShowCrowCount();
                while (!m_Crows.Failed && !m_Crows.Won)
                {
                    ShowCrowCount();
                    yield return null;
                }
                m_Fight = Fight.None;
                if (!m_Crows.Failed)
                {
                    // The last of them, away over the waste.
                    StartCoroutine(CrowsGoing(5));
                    break;
                }
                EndSteering();
                m_Hud.Say(null, L("ch7_narr_crows_again"), 2.5f);
                yield return m_Hud.FadeTo(1f, 0.5f);
                PutTheRaid(m_Scarecrow, m_TinMan);
                yield return new WaitForSeconds(0.6f);
                yield return m_Hud.FadeTo(0f, 0.5f);
            }
            EndSteering();
            m_Hud.ClearObjective();
            Sound?.PlayMusic(k_WasteTune, 3f);
            yield return new WaitForSeconds(0.8f);
            yield return Conversation((ScarecrowName, L("ch7_sc_crows_end")), (Dorothy, L("ch7_dor_crows_end")));
            yield return m_Hud.FadeTo(1f, 0.6f);
        }

        int m_CrowsShown = -1;

        void ShowCrowCount()
        {
            int shown = m_Crows.Perched * 100 + m_Crows.GoneCount;
            if (shown == m_CrowsShown)
                return;
            m_CrowsShown = shown;
            m_Hud.SetObjective(L("ch7_obj_crows"), value => string.Format(value, m_Crows.Perched, Ch7Crows.Full, m_Crows.Total - m_Crows.GoneCount));
        }

        // ---- 2c: the black bees and the straw ----

        IEnumerator TheBees()
        {
            foreach (var spot in new[] { m_TakeStraw, m_CoverLion, m_CoverToto, m_CoverSelf, m_StuffBack })
                spot.enabled = false;
            yield return m_Hud.FadeTo(0f, 0.8f);
            Whistle();
            m_Hud.Say(null, L("ch7_narr_whistle_bees"), 3.5f);
            yield return Conversation((ScarecrowName, L("ch7_sc_bees")), (Dorothy, L("ch7_dor_bees")));
            Sound?.PlayMusic(k_RaidTune, 2f);
            while (true)
            {
                yield return OneTryAtTheStraw();
                if (m_HeapSelf.activeSelf)
                    break;
                m_Hud.ClearObjective();
                m_Hud.Say(null, L("ch7_narr_bees_again"), 2.5f);
                yield return m_Hud.FadeTo(1f, 0.5f);
                ClearTheStraw();
                PutTheRaid(m_TinMan, m_Scarecrow);
                yield return new WaitForSeconds(0.6f);
                yield return m_Hud.FadeTo(0f, 0.5f);
            }
            // She lies under the straw and the bees find only him: their stings break on the tin.
            m_Hud.ClearObjective();
            m_BeeCloud.position = new Vector3(m_TinMan.position.x, 1.4f, m_TinMan.position.z);
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
                yield return null;
            AudioDirector.PlayAt("SFX-12", m_TinMan.position + Vector3.up, 0.9f);
            m_Bees.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            BeeHum(false);
            yield return new WaitForSeconds(1.4f);
            Sound?.PlayMusic(k_WasteTune, 3f);
            yield return m_Hud.ShowNarration(null, L("ch7_page_bees_end"));
            yield return m_Hud.FadeTo(1f, 0.3f);
            ClearTheStraw();
            m_BeeCloud.gameObject.SetActive(false);
            SquashScarecrow(3);
            yield return m_Hud.FadeTo(0f, 0.5f);
            // Everyone helps, and the player's is the last armful.
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_straw_back"));
            yield return WaitForInteract(m_StuffBack, L("ch7_hint_straw_back"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            SquashScarecrow(0);
            yield return Conversation((ScarecrowName, L("ch7_sc_straw_back")));
            yield return m_Hud.FadeTo(1f, 0.6f);
        }

        /// <summary>From the far sky to him in the time they give her. Takes straw, lays straw; true at the end if she lay down under the last in time.</summary>
        IEnumerator OneTryAtTheStraw()
        {
            m_BeeCloud.gameObject.SetActive(true);
            m_BeeCloud.position = k_BeeFrom;
            m_Bees.Play(true);
            BeeHum(true);
            m_TinFollower.MoveTo(k_TinStepsOut, false);
            SetPlayerControl(true);

            var covered = new System.Collections.Generic.Dictionary<Interactable, GameObject>
            {
                { m_CoverLion, m_HeapLion }, { m_CoverToto, m_HeapToto }, { m_CoverSelf, m_HeapSelf },
            };
            Interactable chosen = null;
            void OnChosen(Interactable which) => chosen = which;
            m_TakeStraw.Interacted += OnChosen;
            foreach (var spot in covered.Keys)
                spot.Interacted += OnChosen;
            bool carrying = false;
            int trips = 0;
            var targetAt = new Vector3(k_TinStepsOut.x, 1.4f, k_TinStepsOut.z);
            void Offer()
            {
                m_TakeStraw.enabled = !carrying && trips < 3;
                m_CoverLion.enabled = carrying && !m_HeapLion.activeSelf;
                m_CoverToto.enabled = carrying && !m_HeapToto.activeSelf;
                // Herself last, with the others under theirs.
                m_CoverSelf.enabled = carrying && m_HeapLion.activeSelf && m_HeapToto.activeSelf;
                m_StrawCarried.SetActive(carrying);
            }
            Offer();
            float left = k_BeeSeconds;
            int shown = -1;
            while (left > 0f && !m_HeapSelf.activeSelf)
            {
                if (!GamePause.IsPaused)
                    left -= Time.deltaTime;
                m_BeeCloud.position = Vector3.Lerp(targetAt, k_BeeFrom, left / k_BeeSeconds);
                int seconds = Mathf.CeilToInt(left);
                if (seconds != shown)
                {
                    shown = seconds;
                    m_Hud.SetObjective(L(carrying ? "ch7_obj_bees_lay" : "ch7_obj_bees_take"), value => string.Format(value, seconds));
                }
                if (chosen != null)
                {
                    var which = chosen;
                    chosen = null;
                    if (which == m_TakeStraw)
                    {
                        carrying = true;
                        trips++;
                        SquashScarecrow(trips);
                    }
                    else
                    {
                        carrying = false;
                        covered[which].SetActive(true);
                    }
                    AudioDirector.PlayAt("SFX-62_corn_rustle", which.transform.position, 0.8f);
                    shown = -1;
                    Offer();
                }
                yield return null;
            }
            m_TakeStraw.Interacted -= OnChosen;
            foreach (var spot in covered.Keys)
            {
                spot.Interacted -= OnChosen;
                spot.enabled = false;
            }
            m_TakeStraw.enabled = false;
            m_StrawCarried.SetActive(false);
            SetPlayerControl(false);
            StandAll();
        }

        void ClearTheStraw()
        {
            m_HeapLion.SetActive(false);
            m_HeapToto.SetActive(false);
            m_HeapSelf.SetActive(false);
            m_StrawCarried.SetActive(false);
            SquashScarecrow(0);
        }

        /// <summary>Thinner with every armful out (the outline: flattened for now; the 建模 session may give an emptied body).</summary>
        void SquashScarecrow(int armfuls)
        {
            var model = m_Scarecrow.GetComponentInChildren<Animator>();
            if (model == null)
                return;
            float k = armfuls / 3f;
            model.transform.localScale = new Vector3(Mathf.Lerp(1f, 0.7f, k), Mathf.Lerp(1f, 0.82f, k), Mathf.Lerp(1f, 0.55f, k));
        }

        // ---- 2d: the Winkies and the Lion ----

        IEnumerator TheWinkies()
        {
            ViewOn(m_Lion, 1.7f);
            m_Winkies.Prepare();
            m_Winkies.Begin();
            yield return m_Hud.FadeTo(0f, 0.8f);
            Whistle();
            m_Hud.Say(null, L("ch7_narr_whistle_winkies"), 3.5f);
            yield return Monologue((LionName, L("ch7_lion_afraid")));
            Sound?.PlayMusic(k_RaidTune, 2f);
            m_Fight = Fight.Winkies;
            m_Hud.SetObjective(L("ch7_obj_winkies"), value => string.Format(value, 0));
            int shown = -1;
            while (!m_Winkies.Roared)
            {
                int percent = Mathf.RoundToInt(m_Winkies.Charge * 100f);
                if (percent != shown)
                {
                    shown = percent;
                    m_Hud.SetObjective(L("ch7_obj_winkies"), value => string.Format(value, percent));
                }
                // The chest fills, the moment F goes down (QUALITY_BAR G3).
                float chest = 1f + m_Winkies.Charge * 0.1f;
                m_Lion.localScale = new Vector3(chest, chest, chest);
                yield return null;
            }
            m_Lion.localScale = Vector3.one;
            m_Fight = Fight.None;
            m_Hud.ClearObjective();
            Sound?.PlayMusic(k_WasteTune, 3f);
            while (!m_Winkies.AllGone)
                yield return null;
            m_Winkies.Hide();
            yield return Conversation((ScarecrowName, L("ch7_sc_winkies_end")), (LionName, L("ch7_lion_winkies_end")));
            yield return m_Hud.FadeTo(1f, 0.6f);
        }

        void OnRoar(bool close)
        {
            AudioDirector.PlayAt(close ? "SFX-41" : "SFX-40", m_Lion.position + Vector3.up, close ? 1f : 0.6f);
            // Their spears go down as they turn.
            if (close)
                StartCoroutine(Together("SFX-94", m_Lion.position + m_Lion.forward * 8f, 6, 0.8f, 0.22f));
            m_CameraFx.Shake(close ? 0.14f : 0.05f, close ? 0.7f : 0.3f);
            if (!close && !m_Hud.Talking)
                m_Hud.Say(null, L("ch7_narr_roar_early"), 2.2f);
        }
    }
}
