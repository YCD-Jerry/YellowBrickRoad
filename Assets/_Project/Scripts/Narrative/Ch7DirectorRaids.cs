using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>Chapter 7's four raids (the outline's stage 2). The Witch blows her silver whistle from the castle door, one line each; each raid is played by a different friend, all with F.</summary>
    public partial class Ch7Director
    {
        [Header("The wolves")]
        [SerializeField] Ch7Wolves m_Wolves;
        [SerializeField] Transform m_SlopeMark;
        [Tooltip("His downward chop (Chapter 4's A_TinWoodman_Chop); empty with the box stand-in, who bows instead.")]
        [SerializeField] AnimationClip m_ChopClip;
        [Tooltip("Seconds into the clip when the axe comes down (measured by the builder).")]
        [SerializeField] float m_ChopHit = 0.86f;
        [SerializeField] ParticleSystem m_Dust;

        enum Fight { None, Wolves, Crows, Winkies }
        Fight m_Fight;
        bool m_WolvesFailed;
        float m_LastGrowl = -9f;
        int m_Blow;

        void TickFights()
        {
            if (m_Fight == Fight.Wolves && GameInput.Interact.WasPressedThisFrame())
                m_Wolves.Press();
            if (m_Crows.gameObject.activeSelf)
            {
                if (m_Fight == Fight.Crows && GameInput.Interact.WasPressedThisFrame())
                    m_Crows.Press();
                m_Crows.Tick(Time.deltaTime);
                var model = m_Scarecrow.GetComponentInChildren<Animator>();
                if (model != null)
                    model.transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 42f) * 14f * m_Crows.Shake, 0f);
            }
            if (m_Fight == Fight.Winkies || (m_Winkies.gameObject.activeSelf && m_Winkies.Roared))
                m_Winkies.Tick(Time.deltaTime, m_Fight == Fight.Winkies && GameInput.Interact.IsPressed());
            TickWitchFight();
        }

        // ---- 2a: the wolves. The sounds are stand-ins: no wolf voice yet ----

        void HookTheWolves()
        {
            m_Wolves.SwingBegan += () => StartCoroutine(Chop(++m_Blow));
            m_Wolves.Struck += OnStruck;
            m_Wolves.Whiffed += () => AudioDirector.PlayAt("SFX-04", m_TinMan.position + Vector3.up, 0.8f);
            m_Wolves.Told += OnTold;
            m_Wolves.Clanged += OnClang;
            m_Wolves.Breached += OnBreach;
            m_Wolves.FlankCalled += OnFlank;
            m_Wolves.Left += wolf => Unmark(wolf.Root);
            m_Wolves.CountChanged += ShowWolfCount;
            m_Wolves.WaveFailed += () => m_WolvesFailed = true;
            m_Crows.Shook += thrown =>
            {
                AudioDirector.PlayAt("SFX-62_corn_rustle", m_Scarecrow.position + Vector3.up, thrown > 0 ? 0.9f : 0.4f);
                if (thrown > 0)
                    StartCoroutine(Together("SFX-92", m_Scarecrow.position + Vector3.up * 2f, Mathf.Min(thrown, 3), 0.55f));
            };
            m_Crows.Landed += () => AudioDirector.PlayAt("SFX-92", m_Scarecrow.position + Vector3.up * 1.5f, 0.4f);
            m_Winkies.Roar += OnRoar;
        }

        IEnumerator TheWolves()
        {
            ViewOn(m_TinMan);
            m_SteerLeashed = true;
            m_Hud.SetFadeInstant(1f);
            yield return m_Hud.FadeTo(0f, 0.8f);
            Whistle();
            AudioDirector.PlayAt("SFX-90", m_TinMan.position + m_TinMan.forward * 12f, 1f);
            m_Hud.Say(null, L("ch7_narr_whistle_wolves"), 3.5f);
            // He says it with his back to them, facing the wolves.
            yield return Monologue((TinMan, L("ch7_tin_fight")));
            Sound?.PlayMusic(k_RaidTune, 2f);
            while (true)
            {
                m_WolvesFailed = false;
                SteerAs(m_TinMan);
                m_Fight = Fight.Wolves;
                m_Wolves.Begin();
                while (!m_Wolves.Finished && !m_WolvesFailed)
                    yield return null;
                m_Fight = Fight.None;
                if (m_Wolves.Finished)
                    break;
                // Three got to them: over the black, this stage again. Nothing lost.
                EndSteering();
                m_Hud.Say(null, L("ch7_narr_again"), 2.5f);
                yield return m_Hud.FadeTo(1f, 0.5f);
                foreach (var wolf in m_Wolves.All)
                    Unmark(wolf.Root);
                PutTheRaid(m_TinMan, m_Scarecrow);
                m_Wolves.Begin();
                yield return new WaitForSeconds(0.6f);
                yield return m_Hud.FadeTo(0f, 0.5f);
            }
            EndSteering();
            m_SteerLeashed = false;
            m_Hud.ClearObjective();
            Sound?.PlayMusic(k_WasteTune, 3f);
            yield return new WaitForSeconds(1.2f);
            yield return ConversationFacing(m_TinMan, (ScarecrowName, L("ch7_sc_end")));
            yield return m_Hud.FadeTo(1f, 0.6f);
        }

        void ShowWolfCount()
        {
            if (m_Fight != Fight.Wolves)
                return;
            m_Hud.SetObjective(L("ch7_obj_wolves"), value => string.Format(value, m_Wolves.Remaining, m_Wolves.Breaches, Ch7Wolves.MaxBreaches));
        }

        void OnStruck(Ch7Wolves.Wolf wolf)
        {
            var at = wolf.Root.position + Vector3.up * 0.7f;
            AudioDirector.PlayAt("SFX-56_chop", at, 0.9f);
            AudioDirector.PlayAt("SFX-08", at, 0.8f);
            m_CameraFx.Shake(wolf.Perfect ? 0.07f : 0.04f, 0.2f);
            // Dust, no blood (the user, 2026-11-05).
            if (m_Dust != null)
                m_Dust.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true }, wolf.Perfect ? 34 : 20);
        }

        void OnTold(Ch7Wolves.Wolf wolf)
        {
            // One growl at a time: with a dozen in, it would be a roar.
            if (Time.time - m_LastGrowl < 0.8f)
                return;
            m_LastGrowl = Time.time;
            AudioDirector.PlayAt("SFX-91", wolf.Root.position, 0.5f);
        }

        void OnClang(Ch7Wolves.Wolf wolf)
        {
            AudioDirector.PlayAt("SFX-12", m_TinMan.position + Vector3.up, 1f);
            m_CameraFx.Shake(0.05f, 0.25f);
        }

        void OnBreach(Ch7Wolves.Wolf wolf)
        {
            m_TotoBark.Bark();
            AudioDirector.PlayAt("SFX-91", wolf.Root.position, 0.8f);
            m_CameraFx.Shake(0.03f, 0.2f);
            if (!m_Hud.Talking)
                StartCoroutine(Musing(0f, (Dorothy, L("ch7_dor_help"))));
        }

        void OnFlank(Ch7Wolves.Wolf wolf)
        {
            Mark(wolf.Root);
            m_TotoBark.Bark();
        }

        /// <summary>
        /// One blow: Chapter 4's clip over his own controller in a graph of its own, quickened so that the axe comes down when the fight says it lands (<see cref="Ch7Wolves.WindUpSeconds"/>), then eased out over the recovery.
        /// </summary>
        IEnumerator Chop(int blow)
        {
            // He looks at the wolf he swings at, or along the blow when there is none (N-132). Once a blow: Attend takes his face from the pose at the time.
            var facing = TalkFacing.Of(m_TinMan);
            var aimed = m_Wolves.AimedAt;
            var aim = aimed != null ? aimed.position : m_TinMan.position + m_TinMan.forward * 3f;
            facing.Attend(new Vector3(aim.x, m_TinMan.position.y + 0.6f, aim.z));
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_ChopClip == null || animator == null || animator.avatar == null)
            {
                yield return Bow(m_TinMan, 34f, m_Wolves.WindUpSeconds * 2f);
                if (blow == m_Blow)
                    facing.EndAttend();
                yield break;
            }
            var graph = PlayableGraph.Create("TinChop7");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Chop", animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var own = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            own.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(graph, m_ChopClip);
            clip.SetApplyFootIK(true);
            clip.SetSpeed(m_ChopHit / m_Wolves.WindUpSeconds);
            graph.Connect(own, 0, mixer, 0);
            graph.Connect(clip, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
            const float fadeIn = 0.06f, fadeOut = 0.14f;
            float t = 0f;
            bool coming = true;
            // The next blow, pressed in time, takes over from this one.
            while (blow == m_Blow && m_Wolves.SwingStage is Ch7Wolves.Swing.WindUp or Ch7Wolves.Swing.Recover)
            {
                t += Time.deltaTime;
                if (coming && m_Wolves.SwingStage == Ch7Wolves.Swing.Recover)
                {
                    coming = false;
                    clip.SetSpeed(1.5f);
                }
                float w = Mathf.Clamp01(t / fadeIn);
                if (!coming)
                    w = Mathf.Min(w, Mathf.Clamp01(m_Wolves.RecoverLeft / fadeOut));
                mixer.SetInputWeight(0, 1f - w);
                mixer.SetInputWeight(1, w);
                yield return null;
            }
            graph.Destroy();
            if (blow == m_Blow)
                facing.EndAttend();
        }
    }
}
