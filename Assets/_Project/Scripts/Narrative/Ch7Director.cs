using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Playables;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 7, "The Search for the Wicked Witch" (docs/chapters/ch7_outline.md). So far only the first graybox fight, to try how it feels before any art: the player is the Tin Woodman
    /// (as in Chapter 4), the forty wolves come on (<see cref="Ch7Wolves"/>), F swings the axe. Dorothy, Toto, the Scarecrow and the Lion stand behind him. Not on the big map.
    /// </summary>
    public class Ch7Director : StoryDirector
    {
        const string k_Table = "Ch7";
        const float k_TinWalkSpeed = 2.4f;     // Chapter 4's
        const float k_TinRunSpeed = 4.2f;      // his own run; Shift, as for her
        const float k_LeashMetres = 9f;        // he is here to stand between them and the wolves

        [Header("Chapter 7")]
        [SerializeField] Ch7Wolves m_Wolves;
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;
        [Tooltip("His downward chop (Chapter 4's A_TinWoodman_Chop); empty with the box stand-in, who bows instead.")]
        [SerializeField] AnimationClip m_ChopClip;
        [Tooltip("Seconds into the clip when the axe comes down (measured by the builder).")]
        [SerializeField] float m_ChopHit = 0.9f;
        [SerializeField] ParticleSystem m_Dust;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString TinMan => L("ch7_spk_tin");
        static LocalizedString ScarecrowName => L("ch7_spk_scarecrow");

        readonly Dictionary<Transform, (Vector3 at, Quaternion facing)> m_Marks = new();
        Transform m_TinView;
        HumanoidAnimator m_TinWalk;
        Animator m_TinAnimator;
        bool m_Steering, m_Retrying, m_LeashSaid;
        float m_LastGrowl = -9f;
        int m_Blow;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow, m_TinMan, m_Lion };

        public override Transform TalkBodyOf(string role) => role switch
        {
            "tin" => m_TinMan,
            "scarecrow" => m_Scarecrow,
            "lion" => m_Lion,
            _ => base.TalkBodyOf(role),
        };

        IEnumerator Start()
        {
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            foreach (var who in new[] { m_Player.transform, m_Toto.transform, m_Scarecrow, m_Lion, m_TinMan })
                m_Marks[who] = (who.position, who.rotation);
            StandStill();
            m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);

            m_Wolves.WaveBegan += OnWave;
            m_Wolves.SwingBegan += OnSwing;
            m_Wolves.Struck += OnStruck;
            m_Wolves.Whiffed += OnWhiff;
            m_Wolves.Told += OnTold;
            m_Wolves.Clanged += OnClang;
            m_Wolves.Breached += OnBreach;
            m_Wolves.FlankCalled += OnFlank;
            m_Wolves.Left += wolf => Unmark(wolf.Root);
            m_Wolves.CountChanged += ShowCount;
            m_Wolves.WaveFailed += () => StartCoroutine(TryTheWaveAgain());

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            TakeTheTin();
            m_Look.SetYaw(m_TinMan.eulerAngles.y);
            yield return m_Hud.FadeTo(0f, 1.2f);

            // He says it with his back to them, facing the wolves.
            yield return Monologue((TinMan, L("ch7_tin_fight")));
            while (true)
            {
                Sound?.PlayTension(2f);
                StartSteering();
                m_Wolves.Begin();
                while (!m_Wolves.Finished)
                    yield return null;
                m_Steering = false;
                m_Hud.ClearObjective();
                Sound?.SetPulse(false, 3f);
                Sound?.PlayMusic(null, 3f);
                yield return new WaitForSeconds(1.2f);
                if (m_TinWalk != null)
                    m_TinWalk.enabled = true;
                yield return ConversationFacing(m_TinMan, (ScarecrowName, L("ch7_sc_end")));
                m_Hud.SetObjective(L("ch7_obj_again"));
                yield return null;
                while (GamePause.IsPaused || !GameInput.Interact.WasPressedThisFrame())
                    yield return null;
                yield return m_Hud.FadeTo(1f, 0.4f);
                PutEveryoneBack();
                yield return m_Hud.FadeTo(0f, 0.4f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
                return;
            m_Wolves.Tick(Time.deltaTime);
            if (!m_Steering)
                return;
            if (GameInput.Interact.WasPressedThisFrame())
                m_Wolves.Press();
            Steer();
        }

        void StandStill()
        {
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_LionFollower.Stay();
            m_TinFollower.Stay();
        }

        // ---- Being the Tin Woodman (Chapter 4's way of it) ----

        void TakeTheTin()
        {
            m_TinView = new GameObject("TinCameraTarget").transform;
            m_TinView.SetParent(m_TinMan, false);
            m_TinView.localPosition = new Vector3(0f, 1.5f, 0f);
            m_PlayerCamera.Follow = m_TinView;
            m_PlayerCamera.LookAt = m_TinView;
            m_TinAnimator = m_TinMan.GetComponentInChildren<Animator>();
            m_TinMan.TryGetComponent(out m_TinWalk);
        }

        void StartSteering()
        {
            if (m_TinWalk != null)
                m_TinWalk.enabled = false;
            m_Steering = true;
        }

        void Steer()
        {
            var input = m_Wolves.TinBusy ? Vector2.zero : Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f);
            var view = Camera.main != null ? Camera.main.transform : m_TinMan;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            var direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            float speed = GameInput.Sprint.IsPressed() ? k_TinRunSpeed : k_TinWalkSpeed;
            bool moving = direction.sqrMagnitude > 0.0001f && m_TinAgent.enabled && m_TinAgent.isOnNavMesh;
            if (moving)
            {
                MoveClear(direction * (speed * Time.deltaTime));
                m_TinMan.rotation = Quaternion.RotateTowards(m_TinMan.rotation, Quaternion.LookRotation(direction), 540f * Time.deltaTime);
            }
            if (m_TinAnimator != null && m_TinAnimator.runtimeAnimatorController != null)
                m_TinAnimator.SetFloat("Speed", moving ? direction.magnitude * speed : 0f, 0.12f, Time.deltaTime);
        }

        /// <summary>His step, or as near it as leaves him clear of everyone (N-98), and no further from the others than he can guard them.</summary>
        void MoveClear(Vector3 step)
        {
            foreach (float turn in new[] { 0f, 40f, -40f, 75f, -75f })
            {
                var tried = Quaternion.Euler(0f, turn, 0f) * step;
                var next = m_TinMan.position + tried;
                if (PlanarDistance(next, m_Player.transform.position) > k_LeashMetres)
                {
                    if (!m_LeashSaid && !m_Hud.Talking)
                    {
                        m_LeashSaid = true;
                        StartCoroutine(Musing(0f, (TinMan, L("ch7_tin_leash"))));
                    }
                    continue;
                }
                if (m_Wolves.TinHasRoom(next))
                {
                    m_TinAgent.Move(tried);
                    return;
                }
            }
        }

        // ---- What the fight sounds and looks like (the sounds are stand-ins: no wolf voice yet) ----

        void ShowCount()
        {
            if (!m_Steering && !m_Retrying)
                return;
            m_Hud.SetObjective(L("ch7_obj_wolves"), value => string.Format(value, m_Wolves.Remaining, m_Wolves.Breaches, Ch7Wolves.MaxBreaches));
        }

        void OnWave(int wave)
        {
            if (wave > 0)
                m_TotoBark.Bark();
        }

        void OnSwing() => StartCoroutine(Chop(++m_Blow));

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

        void OnWhiff() => AudioDirector.PlayAt("SFX-04", m_TinMan.position + Vector3.up, 0.8f);

        void OnTold(Ch7Wolves.Wolf wolf)
        {
            // One growl at a time: with a dozen in, it would be a roar.
            if (Time.time - m_LastGrowl < 0.8f)
                return;
            m_LastGrowl = Time.time;
            AudioDirector.PlayAt("SFX-41", wolf.Root.position, 0.3f);
        }

        void OnClang(Ch7Wolves.Wolf wolf)
        {
            AudioDirector.PlayAt("SFX-12", m_TinMan.position + Vector3.up, 1f);
            m_CameraFx.Shake(0.05f, 0.25f);
        }

        void OnBreach(Ch7Wolves.Wolf wolf)
        {
            m_TotoBark.Bark();
            m_CameraFx.Shake(0.03f, 0.2f);
            if (!m_Hud.Talking)
                StartCoroutine(Musing(0f, (Dorothy, L("ch7_dor_help"))));
        }

        void OnFlank(Ch7Wolves.Wolf wolf)
        {
            Mark(wolf.Root);
            m_TotoBark.Bark();
        }

        /// <summary>Three got to them: over the black, this wave again, from where he began. Nothing lost but the wave.</summary>
        IEnumerator TryTheWaveAgain()
        {
            m_Steering = false;
            m_Retrying = true;
            m_Hud.Say(null, L("ch7_narr_again"), 2.5f);
            yield return m_Hud.FadeTo(1f, 0.5f);
            foreach (var wolf in m_Wolves.All)
                Unmark(wolf.Root);
            PutBack(m_TinMan);
            m_Wolves.RestartWave();
            yield return new WaitForSeconds(0.6f);
            yield return m_Hud.FadeTo(0f, 0.5f);
            m_Retrying = false;
            StartSteering();
            ShowCount();
        }

        void PutBack(Transform who)
        {
            var (at, facing) = m_Marks[who];
            if (who == m_Player.transform)
            {
                m_Player.Teleport(at, facing);
                return;
            }
            if (who.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled && agent.isOnNavMesh)
                agent.Warp(at);
            else
                who.position = at;
            who.rotation = facing;
        }

        void PutEveryoneBack()
        {
            foreach (var who in m_Marks.Keys)
                PutBack(who);
            StandStill();
        }

        /// <summary>
        /// One blow: Chapter 4's clip over his own controller in a graph of its own, quickened so that the axe comes down when the fight says it lands (<see cref="Ch7Wolves.WindUpSeconds"/>), then eased out over the recovery.
        /// </summary>
        IEnumerator Chop(int blow)
        {
            var animator = m_TinAnimator;
            if (m_ChopClip == null || animator == null || animator.avatar == null)
            {
                yield return Bow(m_TinMan, 34f, m_Wolves.WindUpSeconds * 2f);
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
        }
    }
}
