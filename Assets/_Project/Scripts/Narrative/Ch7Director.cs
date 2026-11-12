using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>Where everyone stands in Chapter 7, for the builder, the director and the checks alike. West is -x. The ground is flat at 0.</summary>
    public static class Ch7Layout
    {
        public const float West = 270f, East = 90f;
        public static readonly Vector3 WalkStart = new(70f, 0f, 0f);
        public const float SlopeX = 12f;
        public static readonly Vector3 Slope = new(9f, 0f, 0f);

        // The raids: she at the origin, whoever's turn it is ahead of her, the others beside and behind.
        public static readonly Vector3 Front = new(-3.6f, 0f, 0f);
        public static readonly Vector3 Dorothy = Vector3.zero;
        public static readonly Vector3 Toto = new(-0.4f, 0f, -1.1f);
        public static readonly Vector3 Beside = new(0.2f, 0f, 1.5f);
        public static readonly Vector3 Lion = new(1.4f, 0f, -2.5f);
    }

    /// <summary>
    /// Chapter 7, "The Search for the Wicked Witch" (docs/chapters/ch7_outline.md; book chapters XII to XIV). One scene, not on the big map, and one long walk west: the opening pages, the roadless waste,
    /// the four raids, the Winged Monkeys, the castle, the Witch, the rescue, the Golden Cap. Each is a stage with its own checkpoint: a stage puts everyone and everything where it needs them (<see cref="Arrange"/>),
    /// and going wrong only goes back to the start of the stage. All of it graybox so far; what is missing is listed in docs/chapters/ch7_assets.md and comes in at the same place.
    /// </summary>
    public partial class Ch7Director : StoryDirector
    {
        public enum Stage { Opening, Waste, Wolves, Crows, Bees, Winkies, Monkeys, Castle, Witch, Rescue, Home, Count }

        /// <summary>The checkpoint: in PlayerPrefs with the rest of the progress, gone when the chapter is done. YBR/Dev/Chapter 7 from... writes it.</summary>
        public const string k_StageKey = "ybr.ch7.stage";

        /// <summary>N-193 (round 8): the road west is cut for now. The waste, the four raids and the Monkeys are skipped, the opening pages tell them, and she starts at the castle gate.
        /// Their code stays; set this false to have them back.</summary>
        public const bool k_RoadCut = true;
        const string k_Table = "Ch7";

        [Header("Chapter 7: the cast")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] Transform m_TinMan;
        [Header("Narration pages (GPT, Art/Narration/N7_*)")]
        [SerializeField] Texture m_SoldierArt, m_WalkedArt, m_EyeArt, m_SmithArt, m_LostArt;
        [Tooltip("The King's story: free in the forest, Gayelette and Quelala, the river, the Cap.")]
        [SerializeField] Texture[] m_KingArt;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;
        [Header("The light")]
        [SerializeField] Light m_Sun;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);

        // ---- N-208: O passes whatever holds her up ----
        // O already passes a wait for F or for a place (StoryDirector reads DebugSkip); the jobs and the fight read it too. What it passes goes on as the
        // story would, with no achievement for it. The words saying so come only once she has been there a while, or has failed once.
        const float k_SkipHintAfter = 45f;
        Ch7SkipHint m_SkipHint;

        Ch7SkipHint SkipHint => m_SkipHint != null ? m_SkipHint
            : m_SkipHint = Ch7SkipHint.Create(m_Hud.GetComponentInChildren<TMPro.TMP_Text>(true).font, HudOrder() + 2, L("ch7_skip_hint"));

        new IEnumerator WaitForInteract(Interactable target) => WaitForInteract(target, null);

        new IEnumerator WaitForInteract(Interactable target, LocalizedString hint)
        {
            SkipHint.Arm(k_SkipHintAfter);
            yield return base.WaitForInteract(target, hint);
            SkipHint.Disarm();
        }

        new IEnumerator WaitWithHint(System.Func<bool> done, LocalizedString hint)
        {
            SkipHint.Arm(k_SkipHintAfter);
            yield return base.WaitWithHint(done, hint);
            SkipHint.Disarm();
        }

        static LocalizedString TinMan => L("ch7_spk_tin");
        static LocalizedString ScarecrowName => L("ch7_spk_scarecrow");
        static LocalizedString LionName => L("ch7_spk_lion");

        Transform m_DorothyView, m_View;
        float m_SunIntensity;
        Color m_Ambient;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow, m_TinMan, m_Lion };

        public override Transform TalkBodyOf(string role) => role switch
        {
            "tin" => m_TinMan,
            "scarecrow" => m_Scarecrow,
            "lion" => m_Lion,
            _ => TalkBodyOfOthers(role) ?? base.TalkBodyOf(role),
        };

        IEnumerator Start()
        {
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            m_DorothyView = m_PlayerCamera.Follow;
            m_SunIntensity = m_Sun.intensity;
            m_Ambient = RenderSettings.ambientLight;
            HookTheWolves();
            HookTheSounds();
            m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);
            yield return LocalizationSettings.InitializationOperation;

            var stage = (Stage)Mathf.Clamp(PlayerPrefs.GetInt(k_StageKey, 0), 0, (int)Stage.Count - 1);
            for (; stage < Stage.Count; stage++)
            {
                // A save from the middle of the road goes to the gate as well.
                if (k_RoadCut && stage > Stage.Opening && stage < Stage.Castle)
                    stage = Stage.Castle;
                PlayerPrefs.SetInt(k_StageKey, (int)stage);
                PlayerPrefs.Save();
                Arrange(stage);
                StageSound(stage);
                yield return Run(stage);
            }
            PlayerPrefs.DeleteKey(k_StageKey);
            PlayerPrefs.Save();
            yield return EndChapter(7, null);
        }

        IEnumerator Run(Stage stage) => stage switch
        {
            Stage.Opening => TheOpening(),
            Stage.Waste => TheWaste(),
            Stage.Wolves => TheWolves(),
            Stage.Crows => TheCrows(),
            Stage.Bees => TheBees(),
            Stage.Winkies => TheWinkies(),
            Stage.Monkeys => TheMonkeys(),
            Stage.Castle => TheCastle(),
            Stage.Witch => TheWitch(),
            Stage.Rescue => TheRescue(),
            _ => TheCap(),
        };

        void Update()
        {
            if (GamePause.IsPaused)
                return;
            if (m_Wolves.gameObject.activeSelf)
                m_Wolves.Tick(Time.deltaTime);
            TickFights();
            if (m_SteerWho != null)
                Steer();
        }

        // ---- Everyone in their place, whichever way the stage was reached ----

        void Arrange(Stage stage)
        {
            EndSteering();
            ViewOnDorothy();
            SetPlayerControl(false);
            StandAll();
            m_Wolves.gameObject.SetActive(stage == Stage.Wolves);
            m_Crows.gameObject.SetActive(stage == Stage.Crows);
            m_Winkies.gameObject.SetActive(stage == Stage.Winkies);
            m_BeeCloud.gameObject.SetActive(false);
            m_Lion.localScale = Vector3.one;
            ClearTheStraw();
            foreach (var spot in new[] { m_TakeStraw, m_CoverLion, m_CoverToto, m_CoverSelf, m_StuffBack })
                spot.enabled = false;
            SetDay(1f);
            switch (stage)
            {
                case Stage.Opening:
                case Stage.Waste:
                    Put(m_Player.transform, Ch7Layout.WalkStart, Ch7Layout.West);
                    Put(m_Toto.transform, Ch7Layout.WalkStart + new Vector3(0.9f, 0f, -0.8f), Ch7Layout.West);
                    Put(m_Scarecrow, Ch7Layout.WalkStart + new Vector3(1.6f, 0f, 1.5f), Ch7Layout.West);
                    Put(m_TinMan, Ch7Layout.WalkStart + new Vector3(2.2f, 0f, -1.8f), Ch7Layout.West);
                    Put(m_Lion, Ch7Layout.WalkStart + new Vector3(4.2f, 0f, 0.4f), Ch7Layout.West);
                    break;
                case Stage.Wolves:
                case Stage.Bees:
                    PutTheRaid(m_TinMan, m_Scarecrow);
                    break;
                case Stage.Crows:
                    PutTheRaid(m_Scarecrow, m_TinMan);
                    break;
                case Stage.Winkies:
                    Put(m_Lion, Ch7Layout.Front, Ch7Layout.West);
                    Put(m_Player.transform, new Vector3(2f, 0f, 0f), Ch7Layout.West);
                    Put(m_Toto.transform, new Vector3(2.2f, 0f, -1.2f), Ch7Layout.West);
                    Put(m_Scarecrow, new Vector3(2.4f, 0f, 1.5f), Ch7Layout.West);
                    Put(m_TinMan, new Vector3(3.6f, 0f, -0.6f), Ch7Layout.West);
                    break;
            }
            ArrangeOthers(stage);
        }

        /// <summary>Whose raid it is stands out in front; the other of the two beside her.</summary>
        void PutTheRaid(Transform front, Transform beside)
        {
            Put(m_Player.transform, Ch7Layout.Dorothy, Ch7Layout.West);
            Put(m_Toto.transform, Ch7Layout.Toto, Ch7Layout.West);
            Put(m_Lion, Ch7Layout.Lion, Ch7Layout.West);
            Put(front, Ch7Layout.Front, Ch7Layout.West);
            Put(beside, Ch7Layout.Beside, Ch7Layout.West);
        }

        /// <summary>Only ever under the black: to that spot the way each one moves.</summary>
        /// <summary>The point on whatever is walked on there: the castle's flagstones stand above the waste's ground (N-192).</summary>
        static Vector3 OnGround(Vector3 at) => GroundBelow(at, out float y) ? new Vector3(at.x, y, at.z) : at;

        void Put(Transform who, Vector3 at, float yaw)
        {
            at = OnGround(at);
            who.gameObject.SetActive(true);
            var facing = Quaternion.Euler(0f, yaw, 0f);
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

        void StandAll()
        {
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_LionFollower.Stay();
            m_TinFollower.Stay();
        }

        void FollowHer()
        {
            m_Toto.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_LionFollower.Follow(m_Player.transform);
            m_TinFollower.Follow(m_Player.transform);
        }

        /// <summary>The sun and the sky's light together, 1 the low gold of the waste, 0 the night or the Monkeys' dark.</summary>
        void SetDay(float day)
        {
            m_Sun.intensity = m_SunIntensity * Mathf.Lerp(0.12f, 1f, day);
            RenderSettings.ambientLight = m_Ambient * Mathf.Lerp(0.25f, 1f, day);
        }

        IEnumerator DayTo(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetDay(Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            SetDay(to);
        }

        // ---- Whose eyes and legs ----

        Transform m_SteerWho;
        NavMeshAgent m_SteerAgent;
        Animator m_SteerAnimator;
        HumanoidAnimator m_SteerWalk;
        const float k_SteerWalk = 2.4f;     // Chapter 4's
        const float k_SteerRun = 4.2f;      // Shift, as for her
        const float k_Leash = 9f;           // he is here to stand between them and the wolves
        bool m_LeashSaid;

        void ViewOn(Transform who, float height = 1.5f)
        {
            if (m_View != null)
                Destroy(m_View.gameObject);
            m_View = new GameObject("ViewTarget").transform;
            m_View.SetParent(who, false);
            m_View.localPosition = new Vector3(0f, height, 0f);
            m_PlayerCamera.Follow = m_View;
            m_PlayerCamera.LookAt = m_View;
            m_Look.SetYaw(who.eulerAngles.y);
        }

        void ViewOnDorothy()
        {
            if (m_View != null)
                Destroy(m_View.gameObject);
            m_View = null;
            m_PlayerCamera.Follow = m_DorothyView;
            m_PlayerCamera.LookAt = m_DorothyView;
            m_Look.SetYaw(m_Player.transform.eulerAngles.y);
        }

        /// <summary>The player walks this one (Chapter 4's way of it): her keys go to him, and with <paramref name="reach"/> F reaches what is near him.</summary>
        void SteerAs(Transform who, bool reach = false)
        {
            m_SteerWho = who;
            m_SteerAgent = who.GetComponent<NavMeshAgent>();
            m_SteerAnimator = who.GetComponentInChildren<Animator>();
            if (who.TryGetComponent(out m_SteerWalk))
                m_SteerWalk.enabled = false;
            m_Interactor.Origin = who;
            m_Interactor.enabled = reach;
        }

        void EndSteering()
        {
            m_SteerDash = default;
            if (m_SteerWalk != null)
                m_SteerWalk.enabled = true;
            m_SteerWho = null;
            m_SteerWalk = null;
            m_Interactor.Origin = null;
        }

        ForwardDash m_SteerDash;

        void Steer()
        {
            bool busy = m_SteerWho == m_TinMan && m_Wolves.gameObject.activeSelf && m_Wolves.TinBusy;
            var input = busy ? Vector2.zero : Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f);
            var view = Camera.main != null ? Camera.main.transform : m_SteerWho;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            var direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            bool dash = m_SteerDash.Step(m_SteerWho.forward, !busy, ref direction);
            float speed = dash || GameInput.Sprint.IsPressed() ? k_SteerRun : k_SteerWalk;
            bool moving = direction.sqrMagnitude > 0.0001f && m_SteerAgent != null && m_SteerAgent.enabled && m_SteerAgent.isOnNavMesh;
            if (moving)
            {
                MoveClear(direction * (speed * Time.deltaTime));
                m_SteerWho.rotation = Quaternion.RotateTowards(m_SteerWho.rotation, Quaternion.LookRotation(direction), 540f * Time.deltaTime);
            }
            if (m_SteerAnimator != null && m_SteerAnimator.runtimeAnimatorController != null)
                m_SteerAnimator.SetFloat("Speed", moving ? direction.magnitude * speed : 0f, 0.12f, Time.deltaTime);
        }

        /// <summary>His step, or as near it as leaves him clear of everyone (N-98), and no further from the others than he can guard them.</summary>
        void MoveClear(Vector3 step)
        {
            foreach (float turn in new[] { 0f, 40f, -40f, 75f, -75f })
            {
                var tried = Quaternion.Euler(0f, turn, 0f) * step;
                var next = m_SteerWho.position + tried;
                if (m_SteerLeashed && PlanarDistance(next, m_Player.transform.position) > k_Leash)
                {
                    if (!m_LeashSaid && !m_Hud.Talking)
                    {
                        m_LeashSaid = true;
                        StartCoroutine(Musing(0f, (TinMan, L("ch7_tin_leash"))));
                    }
                    continue;
                }
                if (HasRoom(m_SteerWho, next))
                {
                    m_SteerAgent.Move(tried);
                    return;
                }
            }
        }

        bool m_SteerLeashed;

        bool HasRoom(Transform who, Vector3 next)
        {
            if (m_Wolves.gameObject.activeSelf && !m_Wolves.HasRoomFor(who, next))
                return false;
            foreach (var other in Bystanders)
                if (other != who && other.gameObject.activeInHierarchy && !Ch7Wolves.Clear(who, next, other))
                    return false;
            return true;
        }

        void TakeAchievement(string id, bool newlyEarned)
        {
            if (newlyEarned)
                StartCoroutine(m_Hud.ShowAchievement(UI("ach_" + id)));
        }

        /// <summary>F, once, with nothing else asking for it.</summary>
        IEnumerator WaitForF()
        {
            yield return null;
            while (GamePause.IsPaused || !GameInput.Interact.WasPressedThisFrame())
                yield return null;
        }

        // ---- 0 and 1: the pages, and the first ground with no road ----

        IEnumerator TheOpening()
        {
            yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_soldier"), L("ch7_page_walked"), L("ch7_page_eye") }, new[] { m_SoldierArt, m_WalkedArt, m_EyeArt });
            // With the road cut, what happened on it in two pages: everything she sent failed, then the Monkeys, and the castle gate.
            if (k_RoadCut)
                yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_road_cut"), L("ch7_page_set_down") });
        }

        IEnumerator TheWaste()
        {
            FollowHer();
            SetPlayerControl(true);
            yield return m_Hud.FadeTo(0f, 1.5f);
            // Over the live picture, as she sets off: into a chapter there is only its title (N-91).
            yield return OpeningTitle(L("ch7_title"), 7);
            m_Hud.SetObjective(L("ch7_obj_west"));
            var slope = m_SlopeMark;
            Mark(slope);
            yield return WaitWithHint(() => m_Player.transform.position.x < Ch7Layout.SlopeX, L("ch7_hint_west"));
            Unmark(slope);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StandAll();
            yield return m_Hud.FadeTo(1f, 0.6f);
        }
    }
}
