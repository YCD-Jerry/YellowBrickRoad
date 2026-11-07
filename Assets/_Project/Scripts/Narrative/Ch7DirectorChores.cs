using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>The Witch's three jobs (N-168): walk up, F, a panel. Nothing fails; a finished job can be done again until the day is over, and it shows in the kitchen.</summary>
    public partial class Ch7Director
    {
        [SerializeField] GameObject m_Grime;
        [SerializeField] GameObject m_FloorAsh;
        [SerializeField] Transform m_Fire;
        [SerializeField] ParticleSystem m_Flame;
        [Tooltip("GPT's scrubbing pictures (N-194): dirty pot, clean pot, rag; readable. Empty: the pot is drawn.")]
        [SerializeField] Texture2D[] m_ScrubArt;
        [Tooltip("The kitchen behind each job, blurred, in Ch7ChorePanel.Kind's order.")]
        [SerializeField] Texture2D[] m_ChoreBackdrops;
        [Tooltip("GPT's sack, broom, dustpan, bin back and bin front (ART-331..334); empty ones are drawn.")]
        [SerializeField] Texture2D[] m_ChoreProps;
        [Tooltip("N-228's parts, in this order: hearth, the four fires (embers to blaze), the three logs, bead lit, bead dark, glint, the four rubbish heaps, the six stains (ART-346), the done seal (ART-348).")]
        [SerializeField] Texture2D[] m_ChoreTaskArt;

        // N-228: a job left half done is picked up where it was (the logs laid, the patches clean, the heaps in the pan stay).
        Ch7Scrub m_ScrubJob;
        Ch7Stoke m_StokeJob;
        Ch7Sweep m_SweepJob;

        Ch7ChorePanel m_ChorePanel;
        Vector3 m_FireWhole;
        float m_HearthWhole;
        bool m_KitchenKnown;
        /// <summary>The floor is swept and only the rubbish is left to take out (N-194): the sweeping job goes straight to the bin next time.</summary>
        bool m_SweptButBag;

        /// <summary>The kitchen as the jobs have left it: a dull fire, a dirty floor and pot, or all three done.</summary>
        void KitchenLooks(bool scrubbed, bool swept, bool fed)
        {
            if (!m_KitchenKnown)
            {
                m_KitchenKnown = true;
                m_FireWhole = m_Fire.localScale;
                m_HearthWhole = m_Hearth.intensity;
            }
            m_Grime.SetActive(!scrubbed);
            m_FloorAsh.SetActive(!swept);
            m_Fire.localScale = fed ? m_FireWhole : new Vector3(m_FireWhole.x * 0.55f, m_FireWhole.y * 0.35f, m_FireWhole.z * 0.55f);
            m_Hearth.intensity = fed ? m_HearthWhole : m_HearthWhole * 0.4f;
            if (m_Flame != null)
            {
                var main = m_Flame.main;
                main.startSizeMultiplier = fed ? 1f : 0.45f;
                var rate = m_Flame.emission;
                rate.rateOverTimeMultiplier = fed ? 1f : 0.35f;
            }
        }

        // N-208: how long into a job before "press O to skip" shows.
        const float k_SkipJobHintAfter = 40f;

        IEnumerator TheThreeJobs()
        {
            var jobs = new[] { m_ScrubPot, m_Sweep, m_FeedFire };
            var pending = new HashSet<Interactable>(jobs);
            bool scrubbed = false, swept = false, fed = false;
            m_SweptButBag = false;
            m_ScrubJob = null;
            m_StokeJob = null;
            m_SweepJob = null;
            KitchenLooks(false, false, false);
            Interactable chosen = null;
            void OnChosen(Interactable which) => chosen = which;
            foreach (var job in jobs)
            {
                job.enabled = true;
                job.Interacted += OnChosen;
                Mark(job.transform);
            }
            void ShowCount()
            {
                int done = jobs.Length - pending.Count;
                m_Hud.SetObjective(L("ch7_obj_jobs"), value => string.Format(value, done));
            }
            ShowCount();
            while (pending.Count > 0)
            {
                yield return WaitWithHint(() => chosen != null, L("ch7_hint_jobs"));
                var which = chosen;
                chosen = null;
                bool done = false;
                if (which == null)
                {
                    // O passed it: the next still waiting, unplayed.
                    foreach (var first in pending)
                    {
                        which = first;
                        break;
                    }
                    done = true;
                }
                else
                {
                    SetPlayerControl(false);
                    yield return Face(m_Player.transform, which.transform.position, 0.25f);
                    // N-229: the job has the screen: no objective line or markers over its title, the skip hint in the corner Leave doesn't use.
                    m_Hud.ClearObjective();
                    m_Hud.Markers.gameObject.SetActive(false);
                    SkipHint.Corner(true);
                    SkipHint.Arm(k_SkipJobHintAfter);
                    yield return PlayJob(which, finished => done = finished);
                    SkipHint.Disarm();
                    SkipHint.Corner(false);
                    m_Hud.Markers.gameObject.SetActive(true);
                    ShowCount();
                    SetPlayerControl(true);
                }
                if (!done)
                    continue;
                if (pending.Remove(which))
                    Unmark(which.transform);
                // N-252: each job once: done, it takes no more F (no prompt, no marker).
                which.Interacted -= OnChosen;
                which.enabled = false;
                scrubbed |= which == m_ScrubPot;
                swept |= which == m_Sweep;
                fed |= which == m_FeedFire;
                KitchenLooks(scrubbed, swept || m_SweptButBag, fed);
                ShowCount();
            }
            foreach (var job in jobs)
            {
                job.Interacted -= OnChosen;
                job.enabled = false;
            }
        }

        IEnumerator PlayJob(Interactable job, System.Action<bool> ended)
        {
            if (m_ChorePanel == null)
                m_ChorePanel = Ch7ChorePanel.Create(m_Hud.GetComponentInChildren<TMP_Text>(true).font, HudOrder() - 1);
            var cursor = FindFirstObjectByType<CursorController>();
            Ch7ChorePanel.Backdrops = m_ChoreBackdrops;
            if (m_ChoreProps != null && m_ChoreProps.Length == 5)
                (Ch7ChorePanel.Sack, Ch7ChorePanel.Broom, Ch7ChorePanel.Dustpan, Ch7ChorePanel.BinBack, Ch7ChorePanel.BinFront) = (m_ChoreProps[0], m_ChoreProps[1], m_ChoreProps[2], m_ChoreProps[3], m_ChoreProps[4]);
            if (m_ChoreTaskArt != null && m_ChoreTaskArt.Length >= 11)
            {
                var a = m_ChoreTaskArt;
                Ch7ChorePanel.Hearth = a[0];
                Ch7ChorePanel.Fires = a[1..5];
                Ch7ChorePanel.Logs = a[5..8];
                (Ch7ChorePanel.BeadLit, Ch7ChorePanel.BeadDark, Ch7ChorePanel.Glint) = (a[8], a[9], a[10]);
                Ch7ChorePanel.Rubbish = a.Length >= 15 ? a[11..15] : null;
                Ch7ChorePanel.Stains = a.Length >= 21 ? a[15..21] : null;
                Ch7ChorePanel.DoneSeal = a.Length >= 22 ? a[21] : null;
            }
            if (m_ScrubArt != null && m_ScrubArt.Length == 3)
            {
                Ch7ChorePanel.ScrubDirty = m_ScrubArt[0];
                Ch7ChorePanel.ScrubClean = m_ScrubArt[1];
                Ch7ChorePanel.ScrubRag = m_ScrubArt[2];
            }
            if (job == m_ScrubPot)
            {
                m_ScrubJob ??= new Ch7Scrub(Ch7ChorePanel.HaveScrubArt ? Ch7ChorePanel.PotAt : null);
                yield return m_ChorePanel.Play(Ch7ChorePanel.Kind.Scrub, m_ScrubJob, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"), cursor, ended);
                if (m_ScrubJob.Done || m_ChorePanel.LastSkipped)
                    m_ScrubJob = null;
            }
            else if (job == m_Sweep)
            {
                // Sweep, then take the rubbish out (N-194): one job, "challenge complete" only at the end. Leaving at the bin keeps the floor swept.
                if (!m_SweptButBag)
                {
                    bool swept = false;
                    m_SweepJob ??= new Ch7Sweep(Random.Range(0, 1000));
                    yield return m_ChorePanel.Play(Ch7ChorePanel.Kind.Sweep, m_SweepJob, L("ch7_chore_sweep"), L("ch7_chore_sweep_how"), L("ch7_chore_leave"), L("ch7_chore_done"), cursor, finished => swept = finished, false);
                    if (swept)
                        m_SweepJob = null;
                    if (!swept)
                    {
                        ended(false);
                        yield break;
                    }
                    if (m_ChorePanel.LastSkipped)
                    {
                        // Passed with O: the rubbish goes with it, one O for the one job (N-208).
                        m_FloorAsh.SetActive(false);
                        ended(true);
                        yield break;
                    }
                    m_SweptButBag = true;
                    m_FloorAsh.SetActive(false);
                }
                yield return m_ChorePanel.Play(Ch7ChorePanel.Kind.Trash, new Ch7Trash(), L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"), cursor, ended);
            }
            else
            {
                m_StokeJob ??= new Ch7Stoke();
                yield return m_ChorePanel.Play(Ch7ChorePanel.Kind.Stoke, m_StokeJob, L("ch7_chore_stoke"), L("ch7_chore_stoke_how"), L("ch7_chore_leave"), L("ch7_chore_done"), cursor, ended);
                if (m_StokeJob.Done || m_ChorePanel.LastSkipped)
                    m_StokeJob = null;
            }
        }
    }
}
