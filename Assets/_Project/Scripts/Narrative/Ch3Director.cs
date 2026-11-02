using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 3, "The Tin Woodman" (docs/chapters/ch3_tin_woodman.md; book chapter V, the start of IV
    /// and VI): Dorothy, Toto and the Scarecrow walk the yellow brick road through a dark forest, follow
    /// a groan to a man of tin rusted stiff with his axe in the air, fetch the oil-can from the high shelf
    /// on the bench by his cottage door, oil his neck, arms and legs in turn, hear
    /// his story, and go on together: he chops the branches that block the road, steps on a beetle and
    /// weeps till his jaw rusts, is oiled once more, and they walk out of the trees into the open
    /// (the Emerald City's far glint is chapter 4's now). Steps 3-0 to 3-7 follow the script. Nothing here ever fails.
    /// </summary>
    public class Ch3Director : StoryDirector
    {
        /// <summary>The string table (Ch3.tsv).</summary>
        const string k_Table = "Ch3";

        [Header("The road")]
        [SerializeField] RoadPath m_Road;
        [Tooltip("Where on the road the groan is first heard.")]
        [SerializeField] Transform m_GroanSpot;
        [Tooltip("The sunlit clearing where the Tin Woodman stands.")]
        [SerializeField] Transform m_Clearing;
        [SerializeField] Transform m_ForestExit;

        [Header("The Scarecrow")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] GameObject m_Basket;

        [Header("The Tin Woodman")]
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;
        [Tooltip("The neck pivot: turns the head.")]
        [SerializeField] Transform m_TinHead;
        [SerializeField] Transform m_TinJaw;
        [SerializeField] Transform m_TinShoulderL;
        [SerializeField] Transform m_TinShoulderR;
        [SerializeField] Transform m_TinHipL;
        [SerializeField] Transform m_TinHipR;
        [Tooltip("His right hand: the axe rides here while he chops.")]
        [SerializeField] Transform m_TinHand;
        [Tooltip("The pupils: they glance toward the cottage while he can't turn his head.")]
        [SerializeField] Transform[] m_TinPupils;
        [SerializeField] Transform m_Axe;
        [Tooltip("Where the axe leans against the half-chopped tree once he can lower his arms.")]
        [SerializeField] Transform m_AxeRest;
        [Tooltip("On his right shoulder, where he carries the axe when he walks.")]
        [SerializeField] Transform m_AxeShoulder;
        [SerializeField] Transform[] m_Tears;
        [SerializeField] GameObject[] m_NeckRust;
        [SerializeField] GameObject[] m_ArmRust;
        [SerializeField] GameObject[] m_LegRust;
        [SerializeField] GameObject[] m_JawRust;
        [SerializeField] Interactable m_LookAtTinMan;
        [SerializeField] Interactable m_OilNeck;
        [SerializeField] Interactable m_OilArms;
        [SerializeField] Interactable m_OilLegs;
        [SerializeField] Interactable m_OilJaw;
        [SerializeField] Interactable m_OilSpare;

        [Header("The cottage")]
        [SerializeField] Transform m_Cottage;
        [Tooltip("The oil-can on the bench by his (shut) door: F picks it up.")]
        [SerializeField] Interactable m_CanSpot;
        [SerializeField] Transform m_OilCan;

        [Header("The blocked road")]
        [SerializeField] GameObject m_Branch;
        [SerializeField] Transform[] m_BranchPieces;
        [SerializeField] Collider m_BranchCollider;
        [SerializeField] NavMeshObstacle m_BranchObstacle;
        [SerializeField] Interactable m_ChopBranch;
        [Tooltip("Where the Tin Woodman stands to chop.")]
        [SerializeField] Transform m_ChopStand;
        [Tooltip("One per leaning tree across the road: the player, steering the Tin Woodman, chops each with F.")]
        [SerializeField] Interactable[] m_ChopTrees;
        [Tooltip("His one downward chop (Mixamo, not looping), played over his controller for each tree; empty: the arms swing by pivots.")]
        [SerializeField] AnimationClip m_ChopClip;
        [Tooltip("Seconds into the chop clip when the axe bites (measured by the builder: the right hand at its lowest).")]
        [SerializeField] float m_ChopHit = 1f;
        [SerializeField] float m_TinWalkSpeed = 2.2f;

        [Header("The beetle")]
        [SerializeField] Transform m_Beetle;

        [Header("The forest's answer, and the oil")]
        [SerializeField] Ch3SunShafts m_Shafts;
        [SerializeField] ParticleSystem m_OilDrops;
        [SerializeField] ParticleSystem m_RustFlakes;
        [SerializeField] ParticleSystem m_Glints;
        [SerializeField] ParticleSystem m_WoodChips;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;
        [Tooltip("His story as six comic panels, one per page with its caption ch3_story_N; a missing panel shows the caption alone.")]
        [SerializeField] Texture2D[] m_StoryArt;

        bool m_OncedMore;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString TinMan => L("ch3_spk_tinman");
        static LocalizedString Scarecrow => L("ch3_spk_scarecrow");
        static LocalizedString Groan => L("ch3_spk_groan");

        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        float m_ForestFog;
        Quaternion m_TinHeadRest;
        bool m_OutOfForest;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow, m_TinMan };

        IEnumerator Start()
        {
            // This chapter's own things first: on the big map the tile loads long before its turn.
            m_TinHipRest = new[] { m_TinHipL.localRotation, m_TinHipR.localRotation };
            m_TinHeadRest = m_TinHead.localRotation;
            foreach (var spot in new[] { m_LookAtTinMan, m_OilNeck, m_OilArms, m_OilLegs, m_OilJaw, m_OilSpare, m_CanSpot, m_ChopBranch })
                if (spot != null)
                    spot.enabled = false;
            if (m_ChopTrees != null)
                foreach (var spot in m_ChopTrees)
                    if (spot != null)
                        spot.enabled = false;
            // Rusted stiff: no walking until his legs are oiled.
            m_TinAgent.enabled = false;
            m_TinFollower.enabled = false;
            ShowTinWear(0f);
            StartCoroutine(BeetleCrawls());

            // Then, its turn come (never waited for in the chapter's own scene), Dorothy, the HUD and the light.
            if (InWorld)
                yield return WaitForTurn();
            OpeningBlack();
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ForestFog = ChapterFog;
            m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);     // the same Oz as Chapter 2: at 0 the big map lost colour at the seam

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 3-0 Title and the opening pages.
            yield return OpeningTitle(L("ch3_title"), 3);
            yield return m_Hud.ShowNarration(null, new[] { L("ch3_intro_1"), L("ch3_intro_2") }, new[] { null, m_IntroArt });

            // 3-1 Into the forest: she walks, the friends follow, and a groan is heard.
            yield return OpeningFadeIn(1.5f);
            Sound?.PlayMusic("MUS-06", 3f);
            SetPlayerControl(true);
            m_Toto.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Hud.SetObjective(L("ch3_obj_road"));
            yield return Musing(4.5f, (Dorothy, L("ch3_dor_001")), (Scarecrow, L("ch3_sc_001")));
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_GroanSpot.position) < 6f, L("ch3_hint_road"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            m_Hud.Say(Groan, L("ch3_groan_line"), 3f);
            StartCoroutine(GroanCarries());
            yield return new WaitForSeconds(2.2f);
            yield return Conversation((null, L("ch3_narr_groan")), (Dorothy, L("ch3_dor_002")), (Scarecrow, L("ch3_sc_002")));
            SetPlayerControl(true);

            // The groan comes again and again until she finds its source.
            m_Hud.SetObjective(L("ch3_obj_groan"));
            var groaning = StartCoroutine(KeepGroaning());
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_TinMan.position) < 9f, L("ch3_hint_groan"));
            StopCoroutine(groaning);
            m_Hud.SetObjective(L("ch3_obj_look"));
            yield return WaitForInteract(m_LookAtTinMan, L("ch3_hint_look"));
            m_Hud.ClearObjective();
            yield return MeetTheTinMan();

            // 3-2 The oil-can on the bench by his cottage door.
            m_Hud.SetObjective(L("ch3_obj_cottage"));
            Mark(m_Cottage);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_Cottage.position) < 3.5f, L("ch3_hint_cottage"));
            Unmark(m_Cottage);
            yield return Musing(4.5f, (null, L("ch3_narr_cottage")), (Dorothy, L("ch3_dor_006")));
            m_Hud.SetObjective(L("ch3_obj_can"));
            yield return WaitForInteract(m_CanSpot, L("ch3_hint_can"));
            m_Hud.ClearObjective();
            yield return TakeTheCan();

            // 3-3 Neck, arms, legs: each oiling frees a little more of him.
            m_Hud.SetObjective(L("ch3_obj_oil_neck"));
            yield return WaitForInteract(m_OilNeck, L("ch3_hint_oil"));
            yield return OilTheNeck();
            m_Hud.SetObjective(L("ch3_obj_oil_arms"));
            yield return WaitForInteract(m_OilArms, L("ch3_hint_oil"));
            yield return OilTheArms();
            m_Hud.SetObjective(L("ch3_obj_oil_legs"));
            yield return WaitForInteract(m_OilLegs, L("ch3_hint_oil"));
            m_Hud.ClearObjective();
            yield return OilTheLegs();

            // 3-4 His story.
            yield return HisStory();

            // 3-5 On together, to the branches that block the road.
            m_Hud.SetObjective(L("ch3_obj_onward"));
            OnceMoreOpen(true);
            Mark(m_ChopStand);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ChopStand.position) < 6f, L("ch3_hint_onward"));
            Unmark(m_ChopStand);
            OnceMoreOpen(false);
            SetPlayerControl(false);
            yield return Conversation((null, L("ch3_narr_branch")), (Dorothy, L("ch3_dor_014")), (TinMan, L("ch3_tin_011")));
            yield return ChopTheBranches();

            // 3-6 The beetle, the tears, and the jaw that rusts: the theme, the second time.
            m_Hud.SetObjective(L("ch3_obj_onward"));
            OnceMoreOpen(true);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_Beetle.position) < 5f
                && PlanarDistance(m_TinMan.position, m_Beetle.position) < 9f, L("ch3_hint_onward"));
            m_Hud.ClearObjective();
            OnceMoreOpen(false);
            yield return TheBeetle();
            m_Hud.SetObjective(L("ch3_obj_oil_jaw"));
            yield return WaitForInteract(m_OilJaw, L("ch3_hint_jaw"));
            m_Hud.ClearObjective();
            yield return OilTheJaw();

            // 3-7 Out of the forest: the fog lifts as she goes north, and they look back at the trees.
            m_Hud.SetObjective(L("ch3_obj_exit"));
            OnceMoreOpen(true);
            Mark(m_ForestExit);
            StartCoroutine(FogLifts());
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ForestExit.position) < 5f, L("ch3_hint_exit"));
            Unmark(m_ForestExit);
            m_Hud.ClearObjective();
            m_OutOfForest = true;
            yield return OutOfTheForest();

            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch3_end_1"), L("ch3_end_2") }, m_EndArt);
            yield return EndChapter(3, L("ch3_end_card"));
            // On the big map the road goes on: the friends, held at the forest's edge, walk with her again.
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
        }

        /// <summary>On the big map: the Scarecrow (and his basket) are the ones walking with her since chapter 2.</summary>
        protected override void BindCast()
        {
            var scarecrow = WorldCast.Get(CastRole.Scarecrow);
            if (scarecrow != null)
            {
                m_Scarecrow = scarecrow;
                m_ScarecrowFollower = scarecrow.GetComponent<CompanionFollower>();
            }
            if (WorldRig.Instance != null && WorldRig.Instance.Basket != null)
                m_Basket = WorldRig.Instance.Basket;
        }

        /// <summary>
        /// On the big map, back in this tile after the chapter: the crooked trees felled, the road clear, the
        /// oil-can gone from the bench (it is in the basket), the beetle gone, no prompts. His own copy here is
        /// dropped by the World (he walks with her).
        /// </summary>
        protected override void ApplyDoneState()
        {
            if (m_ChopTrees != null)
                foreach (var spot in m_ChopTrees)
                    if (spot != null && FindTree(spot) is { } tree)
                        tree.gameObject.SetActive(false);
            if (m_BranchCollider != null)
                m_BranchCollider.enabled = false;
            if (m_BranchObstacle != null)
                m_BranchObstacle.enabled = false;
            if (m_OilCan != null)
                m_OilCan.gameObject.SetActive(false);
            if (m_Beetle != null)
                m_Beetle.gameObject.SetActive(false);
        }

        // ---- 3-1 ----

        /// <summary>A groan every few seconds while she looks for him (no sound clip yet: a line).</summary>
        IEnumerator KeepGroaning()
        {
            while (true)
            {
                yield return new WaitForSeconds(7f);
                if (!m_Hud.NarrationShowing)
                    m_Hud.Say(Groan, L("ch3_groan_line"), 3f);
                yield return GroanCarries();
            }
        }

        /// <summary>
        /// The chapter's secret: he is free, and she oils him once more anyway (the "oil_spare" achievement). Only while
        /// they walk on together, close up: nothing points to it. Once per play of the chapter.
        /// </summary>
        void OnceMoreOpen(bool open)
        {
            if (m_OilSpare == null)
                return;
            m_OilSpare.Interacted -= OnceMore;
            if (open && !m_OncedMore)
                m_OilSpare.Interacted += OnceMore;
            m_OilSpare.enabled = open && !m_OncedMore;
        }

        void OnceMore(Interactable _) => StartCoroutine(OnceMoreRuns());

        IEnumerator OnceMoreRuns()
        {
            m_OncedMore = true;
            OnceMoreOpen(false);
            AudioDirector.PlayAt("SFX-61", m_TinHead.position, 0.25f);
            if (m_Glints != null)
                m_Glints.Emit(new ParticleSystem.EmitParams { position = m_TinHead.position, applyShapeToPosition = true }, 12);
            m_Hud.Say(TinMan, L("ch3_tin_spare"), 4.5f);
            if (GameSettings.UnlockAchievement("oil_spare"))
                yield return m_Hud.ShowAchievement(UI("ach_oil_spare"));
        }

        /// <summary>His groan somewhere ahead, and the trees handing it on, fainter each time.</summary>
        IEnumerator GroanCarries()
        {
            AudioDirector.PlayAt("SFX-60", m_TinMan.position, 0.9f);
            yield return new WaitForSeconds(1.1f);
            AudioDirector.PlayAt("SFX-60", m_TinMan.position + Vector3.forward * 12f, 0.3f);
            yield return new WaitForSeconds(1.2f);
            AudioDirector.PlayAt("SFX-60", m_TinMan.position - Vector3.right * 14f, 0.12f);
        }

        /// <summary>
        /// He shines in his ray of sunshine; she is held still to look, the view stays hers. He can only
        /// hum, and his eyes flick toward the cottage.
        /// </summary>
        IEnumerator MeetTheTinMan()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.4f);
            yield return Face(m_Scarecrow, m_TinMan.position, 0.4f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_find"), L("ch3_narr_tinman"));
            m_TotoBark.Bark();
            var side = Vector3.ProjectOnPlane(m_Player.transform.position - m_TinMan.position, Vector3.up).normalized;
            m_Toto.MoveTo(m_TinMan.position + side * 0.75f, true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 2.5f);
            m_TotoBark.Bark();
            AudioDirector.PlayAt("SFX-35", m_TinMan.position, 0.5f);       // teeth on tin
            yield return new WaitForSeconds(0.3f);
            AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.7f);
            m_Toto.MoveTo(m_Player.transform.position + Vector3.Cross(Vector3.up, side) * 0.9f, false);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_toto"));
            yield return Conversation((Dorothy, L("ch3_dor_003")));
            AudioDirector.PlayAt("SFX-60", m_TinMan.position, 0.8f);
            yield return Conversation((TinMan, L("ch3_tin_hum_1")), (Dorothy, L("ch3_dor_004")));
            StartCoroutine(GlanceAt(m_Cottage.position, 6f));
            yield return Conversation((Scarecrow, L("ch3_sc_003")), (Dorothy, L("ch3_dor_005")));
            AudioDirector.PlayAt("SFX-60", m_TinMan.position, 1f);
            yield return Conversation((TinMan, L("ch3_tin_hum_2")));
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        /// <summary>His pupils slide toward a point for a while (he can't turn his head yet), then back.</summary>
        IEnumerator GlanceAt(Vector3 point, float seconds)
        {
            if (m_TinPupils == null || m_TinPupils.Length == 0)
                yield break;
            var local = m_TinHead.InverseTransformPoint(point);
            var shift = new Vector3(Mathf.Clamp(local.x, -1f, 1f) * 0.028f, Mathf.Clamp(local.y * 0.1f, -0.01f, 0.01f), 0f);
            var rests = new Vector3[m_TinPupils.Length];
            for (int i = 0; i < m_TinPupils.Length; i++)
                rests[i] = m_TinPupils[i].localPosition;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                // Over, held, and back; a little flick in the middle so it reads as looking, not drifting.
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.5f, 1f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min((seconds - t) / 0.5f, 1f));
                float flick = t > seconds * 0.5f && t < seconds * 0.5f + 0.4f ? 0.6f : 1f;
                for (int i = 0; i < m_TinPupils.Length; i++)
                    m_TinPupils[i].localPosition = rests[i] + shift * k * flick;
                yield return null;
            }
            for (int i = 0; i < m_TinPupils.Length; i++)
                m_TinPupils[i].localPosition = rests[i];
        }

        // ---- 3-2 ----

        /// <summary>She picks the oil-can up off the bench; it rides in her hand until the Tin Woodman asks for it to go in the basket.</summary>
        IEnumerator TakeTheCan()
        {
            SetPlayerControl(false);
            yield return Face(m_Player.transform, m_OilCan.position, 0.3f);
            AudioDirector.PlayAt("SFX-23", m_OilCan.position, 0.4f);
            HoldCan();
            yield return Conversation((Scarecrow, L("ch3_sc_004")), (Dorothy, L("ch3_dor_007")));
            SetPlayerControl(true);
        }

        /// <summary>The oil-can in Dorothy's hand.</summary>
        void HoldCan()
        {
            if (m_OilCan == null || m_Hand == null)
                return;
            m_OilCan.SetParent(m_Hand, false);
            m_OilCan.SetLocalPositionAndRotation(new Vector3(0f, -0.04f, 0.06f), Quaternion.Euler(0f, -40f, 0f));
        }

        /// <summary>The oil-can in the basket the Scarecrow carries.</summary>
        void StowCan()
        {
            if (m_OilCan == null || m_Basket == null)
                return;
            m_OilCan.SetParent(m_Basket.transform, false);
            m_OilCan.SetLocalPositionAndRotation(new Vector3(0.12f, 0.55f, 0f), Quaternion.Euler(0f, 30f, 0f));
        }

        // ---- 3-3 ----

        /// <summary>
        /// She lifts the can toward the joint (the prompt only comes up within arm's reach of him) and tips it: gold drops fly, the rust lets go in flakes, and the
        /// joint catches the light. Worth a held breath, each time; nothing moves until it has sunk in.
        /// </summary>
        IEnumerator Oil(Transform joint, GameObject[] rust)
        {
            var at = joint.position;
            var toHer = Vector3.ProjectOnPlane(m_Player.transform.position - m_TinMan.position, Vector3.up);
            toHer = toHer.sqrMagnitude > 0.01f ? toHer.normalized : m_TinMan.forward;
            yield return Face(m_Player.transform, m_TinMan.position, 0.25f);

            var animator = m_Player.GetComponentInChildren<Animator>();
            var pourFrom = at + toHer * 0.22f + Vector3.up * 0.06f;
            ArmReach reach = null;
            if (animator != null && animator.isHuman)
            {
                reach = ArmReach.On(animator, true);
                reach.Raise(pourFrom, 0.55f);
            }
            yield return new WaitForSeconds(0.6f);

            // The can tips over the joint. Its spout is its own +y (the Tripo can, ART-135, stands with it straight up).
            Quaternion canRest = Quaternion.identity;
            if (m_OilCan != null)
            {
                canRest = m_OilCan.localRotation;
                var from = m_OilCan.rotation;
                var spout = from * Vector3.up;
                var tipped = Quaternion.FromToRotation(spout, ((at - m_OilCan.position).normalized + Vector3.down * 0.6f).normalized) * from;
                for (float t = 0f; t < 0.35f; t += Time.deltaTime)
                {
                    m_OilCan.rotation = Quaternion.Slerp(from, tipped, Mathf.SmoothStep(0f, 1f, t / 0.35f));
                    yield return null;
                }
                m_OilCan.rotation = tipped;
            }
            for (int i = 0; i < 4; i++)
            {
                if (m_OilDrops != null)
                {
                    var start = m_OilCan != null ? m_OilCan.position + m_OilCan.rotation * Vector3.up * 0.27f : pourFrom;
                    m_OilDrops.Emit(new ParticleSystem.EmitParams { position = start, velocity = (at - start) * 1.2f, applyShapeToPosition = false }, 1);
                }
                AudioDirector.PlayAt("SFX-35", at, 0.28f);
                yield return new WaitForSeconds(0.34f);
            }
            if (m_OilCan != null)
                m_OilCan.localRotation = canRest;
            reach?.Lower(0.7f);
            yield return new WaitForSeconds(0.35f);

            // It takes: the rust comes off in flakes, and the joint glints.
            AudioDirector.PlayAt("SFX-61", at, 0.5f);
            if (m_RustFlakes != null)
                m_RustFlakes.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true }, 26);
            if (m_Glints != null)
                m_Glints.Emit(new ParticleSystem.EmitParams { position = at + toHer * 0.08f, applyShapeToPosition = false }, 2);
            StartCoroutine(RustLetsGo(rust));
        }

        /// <summary>The rust rings shrink away over a moment, instead of blinking out.</summary>
        static IEnumerator RustLetsGo(GameObject[] rust)
        {
            if (rust == null)
                yield break;
            var sizes = new Vector3[rust.Length];
            for (int i = 0; i < rust.Length; i++)
                if (rust[i] != null)
                    sizes[i] = rust[i].transform.localScale;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, t / 0.7f);
                for (int i = 0; i < rust.Length; i++)
                    if (rust[i] != null)
                        rust[i].transform.localScale = sizes[i] * k;
                yield return null;
            }
            for (int i = 0; i < rust.Length; i++)
                if (rust[i] != null)
                {
                    rust[i].SetActive(false);
                    rust[i].transform.localScale = sizes[i];
                }
        }

        Material m_TinSkin;
        float m_TinWearShown;

        /// <summary>How free of a year's weather he looks (0 rust-dull .. 1 bright tin): he comes up shining as he is freed.</summary>
        void ShowTinWear(float wear)
        {
            if (m_TinSkin == null)
            {
                var skin = m_TinMan.GetComponentInChildren<SkinnedMeshRenderer>();
                if (skin == null)
                    return;
                m_TinSkin = skin.material;
            }
            m_TinWearShown = wear;
            PaintTin(wear);
        }

        void PaintTin(float wear)
        {
            m_TinSkin.SetColor("_BaseColor", Color.Lerp(new Color(0.62f, 0.56f, 0.5f), new Color(0.9f, 0.94f, 1f), wear));
            m_TinSkin.SetFloat("_Smoothness", Mathf.Lerp(0.16f, 0.68f, wear));
            m_TinSkin.SetFloat("_Metallic", Mathf.Lerp(0.3f, 0.75f, wear));
        }

        /// <summary>He shines a little more, over a couple of seconds.</summary>
        IEnumerator TinBrightens(float wear)
        {
            if (m_TinSkin == null)
                yield break;
            float from = m_TinWearShown;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                m_TinWearShown = Mathf.Lerp(from, wear, Mathf.SmoothStep(0f, 1f, t / 2.2f));
                PaintTin(m_TinWearShown);
                yield return null;
            }
        }

        /// <summary>
        /// The forest answers: the rays open a little more, a stir of wind goes through the whole wood, and leaves come down
        /// round her.
        /// </summary>
        void ForestAnswers(float lift, float breath)
        {
            if (m_Shafts != null)
            {
                m_Shafts.Lift(lift);
                m_Shafts.Breath(breath, m_TinMan.position);
            }
        }

        /// <summary>
        /// The moment of the chapter: the oil goes in, the music stops, and nothing happens. Then his eyes move, to her. The head
        /// tries, sticks, tries again with a shriek of tin; the Scarecrow takes hold of it, and it turns, and comes round to her;
        /// his jaw opens, and a man who has groaned for a year says yes. The wood breathes out.
        /// </summary>
        IEnumerator OilTheNeck()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            yield return Conversation((Dorothy, L("ch3_dor_008")));
            AudioDirector.PlayAt("SFX-60", m_TinMan.position, 0.8f);
            yield return Conversation((TinMan, L("ch3_tin_hum_3")));
            // The Scarecrow comes to his other side, as the page has him take hold of the head.
            var toHer = Vector3.ProjectOnPlane(m_Player.transform.position - m_TinMan.position, Vector3.up).normalized;
            m_ScarecrowFollower.MoveTo(m_TinMan.position + Vector3.Cross(Vector3.up, toHer) * 0.85f + toHer * 0.2f, false);
            Sound?.PlayMusic(null, 2f);
            if (m_Look != null)
                StartCoroutine(m_Look.LookToward(m_Player.transform.position + Vector3.up * 1.2f, m_TinHead.position + Vector3.up * 0.2f, 1.2f));
            yield return Oil(m_TinHead, m_NeckRust);

            // The hush. Then only the eyes.
            yield return new WaitForSeconds(1.3f);
            yield return WaitUntilOrTimeout(() => m_ScarecrowFollower.HasArrived, 1.5f);
            m_ScarecrowFollower.Stay();
            StartCoroutine(Face(m_Scarecrow, m_TinHead.position, 0.3f));
            yield return GlanceAt(m_Player.transform.position + Vector3.up * 1.2f, 1.6f);

            // It sticks, twice, shaking rust loose.
            var rest = m_TinHead.localRotation;
            foreach (float tried in new[] { -4f, -7f })
            {
                AudioDirector.PlayAt("SFX-61", m_TinHead.position, 0.85f);
                if (m_RustFlakes != null)
                    m_RustFlakes.Emit(new ParticleSystem.EmitParams { position = m_TinHead.position, applyShapeToPosition = true }, 10);
                yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, tried, 0f), 0.14f);
                yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, tried * 0.35f, 0f), 0.2f);
                yield return new WaitForSeconds(0.55f);
            }
            // Gently from side to side until it works freely.
            AudioDirector.PlayAt("SFX-61", m_TinHead.position, 0.6f);
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, -35f, 0f), 1.2f);
            AudioDirector.PlayAt("SFX-61", m_TinHead.position, 0.35f);
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, 35f, 0f), 1.1f);
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, -20f, 0f), 0.7f);
            yield return RotateLocal(m_TinHead, rest, 0.5f);

            // Free. He brightens; the wood breathes; he looks at her.
            StartCoroutine(TinBrightens(0.4f));
            ForestAnswers(0.35f, 0.4f);
            AudioDirector.PlayFlat("SFX-25", 0.6f);
            Sound?.PlayMusic("MUS-02", 5f);
            yield return Face(m_TinHead, m_Player.transform.position, 0.6f);
            yield return new WaitForSeconds(0.5f);
            yield return RotateLocal(m_TinJaw, Quaternion.Euler(12f, 0f, 0f), 0.5f);
            yield return new WaitForSeconds(0.25f);
            yield return RotateLocal(m_TinJaw, Quaternion.identity, 0.3f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_neck"));
            yield return Talking((TinMan, L("ch3_tin_001")), (TinMan, L("ch3_tin_002")));
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        /// <summary>The arms: they bend, come down, and at last the axe is set against the tree.</summary>
        IEnumerator OilTheArms()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            yield return Oil(m_TinShoulderR, m_ArmRust);
            yield return new WaitForSeconds(0.5f);
            // Bent carefully a few times, then lowered.
            var restL = m_TinShoulderL.localRotation;
            var restR = m_TinShoulderR.localRotation;
            for (int i = 0; i < 2; i++)
            {
                yield return RotateBoth(restL * Quaternion.Euler(-15f, 0f, 0f), restR * Quaternion.Euler(-15f, 0f, 0f), 0.45f);
                yield return RotateBoth(restL, restR, 0.45f);
            }
            var downL = Quaternion.Euler(0f, 0f, 8f);
            var downR = Quaternion.Euler(0f, 0f, -8f);
            float seconds = 1.6f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_TinShoulderL.localRotation = Quaternion.Slerp(restL, downL, k);
                m_TinShoulderR.localRotation = Quaternion.Slerp(restR, downR, k);
                yield return null;
            }
            m_TinShoulderL.localRotation = downL;
            m_TinShoulderR.localRotation = downR;
            // The axe leans against the half-chopped tree.
            if (m_AxeRest != null)
            {
                m_Axe.SetParent(m_AxeRest, true);
                var from = m_Axe.position;
                var fromRot = m_Axe.rotation;
                for (float t = 0f; t < 0.7f; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                    m_Axe.SetPositionAndRotation(Vector3.Lerp(from, m_AxeRest.position, k), Quaternion.Slerp(fromRot, m_AxeRest.rotation, k));
                    yield return null;
                }
                m_Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            StartCoroutine(TinBrightens(0.7f));
            ForestAnswers(0.65f, 0.6f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_arms"));
            yield return Talking((TinMan, L("ch3_tin_003")), (TinMan, L("ch3_tin_004")));
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        /// <summary>
        /// The chop clip once, over his own controller (standing, so its idle): a graph mixing a copy of the
        /// controller and the clip, eased in and out over 0.2 s; `hit` runs when the axe bites. When it ends
        /// the graph goes and the Animator's controller carries on as before.
        /// </summary>
        IEnumerator ChopClip(Animator animator, System.Action hit)
        {
            const float ease = 0.2f;
            // Played by the animation system each frame (game time), after his own controller, so it wins; a graph
            // evaluated by hand from here was overwritten by the Animator later in the same frame (the user saw no chop).
            var graph = PlayableGraph.Create("TinChop");
            var output = AnimationPlayableOutput.Create(graph, "Chop", animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var controller = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            controller.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(graph, m_ChopClip);
            clip.SetApplyFootIK(true);
            clip.SetSpeed(0);
            graph.Connect(controller, 0, mixer, 0);
            graph.Connect(clip, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            graph.Play();
            bool bitten = false;
            float length = m_ChopClip.length;
            for (float t = 0f; t < length; )
            {
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / ease, (length - t) / ease));
                mixer.SetInputWeight(0, 1f - w);
                mixer.SetInputWeight(1, w);
                clip.SetTime(t);
                if (!bitten && t >= m_ChopHit)
                {
                    bitten = true;
                    hit();
                }
                yield return null;
                if (!GamePause.IsPaused)
                    t += Time.deltaTime;
            }
            if (!bitten)
                hit();
            graph.Destroy();
        }

        IEnumerator RotateBoth(Quaternion left, Quaternion right, float seconds)
        {
            var fromL = m_TinShoulderL.localRotation;
            var fromR = m_TinShoulderR.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_TinShoulderL.localRotation = Quaternion.Slerp(fromL, left, k);
                m_TinShoulderR.localRotation = Quaternion.Slerp(fromR, right, k);
                yield return null;
            }
            m_TinShoulderL.localRotation = left;
            m_TinShoulderR.localRotation = right;
        }

        /// <summary>The legs: he marches on the spot, bows, and from here on walks with them.</summary>
        IEnumerator OilTheLegs()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            yield return Oil(m_TinHipL, m_LegRust);
            yield return new WaitForSeconds(0.4f);
            var restL = m_TinHipL.localRotation;
            var restR = m_TinHipR.localRotation;
            for (int i = 0; i < 3; i++)
            {
                yield return RotateHips(restL * Quaternion.Euler(-28f, 0f, 0f), restR * Quaternion.Euler(12f, 0f, 0f), 0.4f);
                yield return RotateHips(restL * Quaternion.Euler(12f, 0f, 0f), restR * Quaternion.Euler(-28f, 0f, 0f), 0.4f);
            }
            yield return RotateHips(restL, restR, 0.3f);
            // All of him free: the whole wood goes up in wind and light, and the birds start.
            AudioDirector.PlayFlat("SFX-25", 0.9f);
            StartCoroutine(TinBrightens(1f));
            ForestAnswers(1f, 1f);
            AudioDirector.PlayAt("SFX-32", m_TinMan.position + Vector3.up * 6f + Vector3.forward * 5f, 0.5f);
            yield return new WaitForSeconds(0.6f);
            AudioDirector.PlayAt("SFX-32", m_TinMan.position + Vector3.up * 7f - Vector3.right * 6f, 0.4f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_legs"));
            // Free: onto the NavMesh, a bow of thanks, and the talk that makes him one of the party.
            m_TinAgent.enabled = true;
            if (NavMesh.SamplePosition(m_TinMan.position, out var hit, 2f, NavMesh.AllAreas))
                m_TinAgent.Warp(hit.position);
            StartCoroutine(RotateLocal(m_TinHead, m_TinHeadRest, 0.5f));
            yield return Face(m_TinMan, m_Player.transform.position, 0.5f);
            yield return Bow(m_TinMan, 18f, 1.1f);
            yield return Bow(m_TinMan, 14f, 0.9f);
            yield return Talking(
                (TinMan, L("ch3_tin_005")),
                (Dorothy, L("ch3_dor_009")),
                (TinMan, L("ch3_tin_006")),
                (Dorothy, L("ch3_dor_010")),
                (TinMan, L("ch3_tin_007")),
                (Dorothy, L("ch3_dor_011")),
                (TinMan, L("ch3_tin_008")),
                (Scarecrow, L("ch3_sc_006")),
                (Dorothy, L("ch3_dor_012")),
                (TinMan, L("ch3_tin_009")));
            StowCan();
            ShoulderAxe();
            m_TinFollower.enabled = true;
            m_TinFollower.Follow(m_Player.transform);
            // He walks with her from here on (on the big map: out of this tile, into the World).
            WorldCast.Adopt(CastRole.TinWoodman, m_TinMan);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        IEnumerator RotateHips(Quaternion left, Quaternion right, float seconds)
        {
            var fromL = m_TinHipL.localRotation;
            var fromR = m_TinHipR.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_TinHipL.localRotation = Quaternion.Slerp(fromL, left, k);
                m_TinHipR.localRotation = Quaternion.Slerp(fromR, right, k);
                yield return null;
            }
            m_TinHipL.localRotation = left;
            m_TinHipR.localRotation = right;
        }

        /// <summary>"So the Tin Woodman shouldered his axe": it floats behind his back when he walks (Ch3AxeOnBack).</summary>
        void ShoulderAxe()
        {
            if (m_Axe == null || m_AxeShoulder == null)
                return;
            m_Axe.SetParent(m_AxeShoulder, false);
            m_Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        /// <summary>Lines with the Tin Woodman's jaw working while he speaks.</summary>
        IEnumerator Talking(params (LocalizedString speaker, LocalizedString line)[] lines)
        {
            // Once he can walk he turns his whole self to her and his head comes back straight on his
            // shoulders (the user, 2026-10-28: he talked with his head turned aside, left over from the neck).
            if (m_TinAgent != null && m_TinAgent.enabled)
            {
                StartCoroutine(RotateLocal(m_TinHead, m_TinHeadRest, 0.4f));
                yield return Face(m_TinMan, m_Player.transform.position, 0.4f);
            }
            foreach (var (speaker, line) in lines)
            {
                Coroutine jaw = null;
                if (speaker != null && m_TinJaw != null && speaker.TableEntryReference.Key == "ch3_spk_tinman")
                    jaw = StartCoroutine(JawWorks());
                yield return m_Hud.Talk(speaker, line);
                if (jaw != null)
                {
                    StopCoroutine(jaw);
                    m_TinJaw.localRotation = Quaternion.identity;
                }
            }
        }

        IEnumerator JawWorks()
        {
            if (m_TinJaw == null)
                yield break;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                m_TinJaw.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(t * 14f)) * 9f, 0f, 0f);
                yield return null;
            }
            m_TinJaw.localRotation = Quaternion.identity;
        }

        // ---- 3-4 ----

        IEnumerator HisStory()
        {
            // Told right where he stood rusted, as six comic panels (the user, 2026-10-28: no shadow play,
            // the cottage stays shut). Each page is a panel and its caption, as the chapter's other narration
            // pages; Dorothy is held while they show.
            SetPlayerControl(false);
            yield return Conversation((TinMan, L("ch3_tin_story")));
            var pages = Enumerable.Range(1, 6).Select(i => L("ch3_story_" + i)).ToArray();
            var panels = Enumerable.Range(0, 6).Select(i => m_StoryArt != null && i < m_StoryArt.Length ? (Texture)m_StoryArt[i] : null).ToArray();
            yield return m_Hud.ShowNarration(null, pages, panels);
            yield return Face(m_TinMan, m_Player.transform.position, 0.4f);
            yield return Talking((Scarecrow, L("ch3_sc_007")), (TinMan, L("ch3_tin_010")), (Dorothy, L("ch3_dor_013")));
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            Sound?.PlayMusic("MUS-02", 4f);
            SetPlayerControl(true);
        }

        // ---- 3-5 ----

        /// <summary>
        /// 3-5: the player steers the Tin Woodman (the user, 2026-10-27). Dorothy stands; the camera follows
        /// him and stays the player's to turn. Walk him to each crooked tree across the road and press F:
        /// one swing and it falls and is gone. Then the view goes back to Dorothy and everyone walks on.
        /// </summary>
        IEnumerator ChopTheBranches()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            if (m_Axe != null && m_TinHand != null)
            {
                m_Axe.SetParent(m_TinHand, false);
                m_Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            var cameraTarget = new GameObject("TinCameraTarget").transform;
            cameraTarget.SetParent(m_TinMan, false);
            cameraTarget.localPosition = new Vector3(0f, 1.5f, 0f);
            var dorothyTarget = m_PlayerCamera.Follow;
            m_PlayerCamera.Follow = cameraTarget;
            m_PlayerCamera.LookAt = cameraTarget;
            m_Interactor.Origin = m_TinMan;

            var trees = new List<Interactable>();
            if (m_ChopTrees != null)
                foreach (var tree in m_ChopTrees)
                    if (tree != null)
                        trees.Add(tree);
            Interactable chosen = null;
            void OnChop(Interactable which) => chosen = which;
            foreach (var tree in trees)
            {
                tree.enabled = true;
                tree.Interacted += OnChop;
                Mark(tree.transform);
            }
            int left = trees.Count;
            m_Hud.SetObjective(L("ch3_obj_chop"));
            SteerTin(left > 0);
            while (left > 0)
            {
                yield return WaitWithHint(() => chosen != null, L("ch3_hint_chop"));
                var tree = chosen;
                chosen = null;
                tree.Interacted -= OnChop;
                tree.enabled = false;
                Unmark(tree.transform);
                SteerTin(false);
                yield return OneSwing(tree);
                SteerTin(--left > 0);
            }
            m_Hud.ClearObjective();

            // Back to Dorothy.
            m_Interactor.Origin = null;
            m_PlayerCamera.Follow = dorothyTarget;
            m_PlayerCamera.LookAt = dorothyTarget;
            Destroy(cameraTarget.gameObject);
            ShoulderAxe();
            if (m_BranchCollider != null)
                m_BranchCollider.enabled = false;
            if (m_BranchObstacle != null)
                m_BranchObstacle.enabled = false;
            yield return new WaitForSeconds(0.4f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_chop"));
            yield return Talking((Scarecrow, L("ch3_sc_008")));
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        bool m_SteeringTin;
        float m_TinStride;
        Quaternion[] m_TinHipRest;

        /// <summary>The player's stick and F move to the Tin Woodman (true) or nobody (false); Dorothy stays held.</summary>
        void SteerTin(bool on)
        {
            m_SteeringTin = on;
            m_Interactor.enabled = on;
            if (!on && m_TinHipRest != null)
            {
                m_TinHipL.localRotation = m_TinHipRest[0];
                m_TinHipR.localRotation = m_TinHipRest[1];
            }
        }

        /// <summary>While steered: he walks where the stick points (relative to the camera) on the NavMesh, stiff legs swinging.</summary>
        void Update()
        {
            if (!m_SteeringTin || GamePause.IsPaused || m_TinAgent == null || !m_TinAgent.enabled || !m_TinAgent.isOnNavMesh)
                return;
            var input = Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f);
            var view = Camera.main != null ? Camera.main.transform : m_TinMan;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 0.0001f)
            {
                m_TinAgent.Move(direction * (m_TinWalkSpeed * Time.deltaTime));
                m_TinMan.rotation = Quaternion.RotateTowards(m_TinMan.rotation, Quaternion.LookRotation(direction), 540f * Time.deltaTime);
                m_TinStride += Time.deltaTime * 7f * direction.magnitude;
            }
            else
                m_TinStride = Mathf.MoveTowards(m_TinStride, Mathf.Round(m_TinStride / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);
            // A plain swing from the hips until his Tripo model and its walk come (ART-134).
            float swing = 24f * Mathf.Sin(m_TinStride);
            m_TinHipL.localRotation = m_TinHipRest[0] * Quaternion.Euler(swing, 0f, 0f);
            m_TinHipR.localRotation = m_TinHipRest[1] * Quaternion.Euler(-swing, 0f, 0f);
        }

        /// <summary>He turns to the tree and swings once, over his head and down; the tree falls on over and is gone.</summary>
        IEnumerator OneSwing(Interactable spot)
        {
            var tree = FindTree(spot);
            yield return Face(m_TinMan, spot.transform.position, 0.25f);
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_ChopClip != null && animator != null && animator.runtimeAnimatorController != null)
            {
                yield return ChopClip(animator, () =>
                {
                    AudioDirector.PlayAt("SFX-56_chop", spot.transform.position, 0.9f);
                    ChipsFly(spot.transform.position);
                    if (tree != null)
                        StartCoroutine(TreeFalls(tree));
                });
                yield break;
            }
            var restL = m_TinShoulderL.localRotation;
            var restR = m_TinShoulderR.localRotation;
            yield return RotateBoth(Quaternion.Euler(-165f, 0f, 10f), Quaternion.Euler(-165f, 0f, -10f), 0.4f);
            yield return RotateBoth(Quaternion.Euler(-60f, 0f, 10f), Quaternion.Euler(-60f, 0f, -10f), 0.14f);
            AudioDirector.PlayAt("SFX-56_chop", spot.transform.position, 0.9f);
            ChipsFly(spot.transform.position);
            if (tree != null)
                StartCoroutine(TreeFalls(tree));
            yield return new WaitForSeconds(0.35f);
            yield return RotateBoth(restL, restR, 0.35f);
        }

        void ChipsFly(Vector3 at)
        {
            if (m_WoodChips != null)
                m_WoodChips.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true }, 24);
            if (m_Shafts != null)
                m_Shafts.Breath(0.3f, at);
        }

        /// <summary>The leaning tree a chop spot belongs to: the nearest one beside it under the same root.</summary>
        static Transform FindTree(Interactable spot)
        {
            if (spot.transform.parent == null)
                return null;
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform child in spot.transform.parent)
            {
                if (child.name != "LeaningTree" || !child.gameObject.activeSelf)
                    continue;
                float distance = (child.position - spot.transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = child;
                }
            }
            return best;
        }

        /// <summary>Cut through, the tree goes on over the way it leant, then sinks into the undergrowth and is gone.</summary>
        static IEnumerator TreeFalls(Transform tree)
        {
            var renderer = tree.GetComponentInChildren<Renderer>();
            var lean = renderer != null ? Vector3.ProjectOnPlane(renderer.bounds.center - tree.position, Vector3.up) : tree.forward;
            if (lean.sqrMagnitude < 0.0001f)
                lean = Vector3.forward;
            var from = tree.rotation;
            var down = Quaternion.AngleAxis(12f, Vector3.Cross(Vector3.up, lean.normalized)) * from;
            AudioDirector.PlayAt("SFX-56_fall", tree.position, 0.8f);   // its thud is 0.7 s in, as the tree lands
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                tree.rotation = Quaternion.Slerp(from, down, k * k);
                yield return null;
            }
            tree.rotation = down;
            var start = tree.position;
            var size = tree.localScale;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = t / 1.2f;
                tree.position = start + Vector3.down * (3f * k * k);
                tree.localScale = size * (1f - 0.4f * k);
                yield return null;
            }
            tree.gameObject.SetActive(false);
        }

        // ---- 3-6 ----

        /// <summary>The beetle crawls slowly back and forth across the bricks until he steps on it.</summary>
        IEnumerator BeetleCrawls()
        {
            if (m_Beetle == null)
                yield break;
            var home = m_Beetle.position;
            float t = 0f;
            while (m_Beetle.gameObject.activeSelf)
            {
                t += Time.deltaTime;
                var p = home + Vector3.right * (Mathf.Sin(t * 0.35f) * 0.9f);
                p.y = GroundAt(p) + 0.05f;
                var heading = Mathf.Cos(t * 0.35f) >= 0f ? Vector3.right : Vector3.left;
                m_Beetle.SetPositionAndRotation(p, Quaternion.LookRotation(heading));
                yield return null;
            }
        }

        /// <summary>
        /// He steps onto the beetle, stops, and weeps: two tears run down to the hinges of his jaw and
        /// rust there, so he can only hum again.
        /// </summary>
        IEnumerator TheBeetle()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.MoveTo(m_Beetle.position, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 7f);
            m_TinFollower.Stay();
            m_Beetle.gameObject.SetActive(false);
            yield return Face(m_Player.transform, m_TinMan.position, 0.4f);
            yield return Face(m_Scarecrow, m_TinMan.position, 0.4f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_beetle"));
            // The head bows; the tears fall.
            var rest = m_TinHead.localRotation;
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(22f, 0f, 0f), 0.9f);
            yield return Tears();
            foreach (var patch in m_JawRust)
                if (patch != null)
                    patch.SetActive(true);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_tears"));
            yield return RotateLocal(m_TinHead, rest, 0.6f);
            yield return Conversation((Dorothy, L("ch3_dor_015")));
            AudioDirector.PlayAt("SFX-60", m_TinMan.position, 0.8f);
            yield return Conversation((TinMan, L("ch3_tin_hum_4")), (Scarecrow, L("ch3_sc_009")));
            HoldCan();
            SetPlayerControl(true);
        }

        /// <summary>Two drops slide from the eyes down the face to the jaw hinges, where they stay.</summary>
        IEnumerator Tears()
        {
            if (m_Tears == null || m_Tears.Length == 0)
                yield break;
            var starts = new Vector3[m_Tears.Length];
            for (int i = 0; i < m_Tears.Length; i++)
            {
                m_Tears[i].gameObject.SetActive(true);
                starts[i] = m_Tears[i].localPosition;
            }
            const float seconds = 1.8f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                for (int i = 0; i < m_Tears.Length; i++)
                    m_Tears[i].localPosition = starts[i] + new Vector3(0f, -0.2f * k, 0.01f * Mathf.Sin(Mathf.PI * k));
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < m_Tears.Length; i++)
            {
                m_Tears[i].localPosition = starts[i];
                m_Tears[i].gameObject.SetActive(false);
            }
        }

        /// <summary>The jaw oiled: the lesson he draws, and the question Dorothy asks (the theme).</summary>
        IEnumerator OilTheJaw()
        {
            SetPlayerControl(false);
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            yield return Oil(m_TinJaw, m_JawRust);
            yield return new WaitForSeconds(0.5f);
            yield return RotateLocal(m_TinJaw, Quaternion.Euler(12f, 0f, 0f), 0.3f);
            yield return RotateLocal(m_TinJaw, Quaternion.identity, 0.3f);
            yield return Face(m_TinHead, m_Player.transform.position, 0.3f);
            yield return Talking((TinMan, L("ch3_tin_012")), (TinMan, L("ch3_tin_013")), (Dorothy, L("ch3_dor_016")), (TinMan, L("ch3_tin_014")));
            yield return m_Hud.ShowNarration(null, L("ch3_narr_careful"));
            StowCan();
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        // ---- 3-7 ----

        /// <summary>The forest's fog thins as she walks north out of the trees.</summary>
        IEnumerator FogLifts()
        {
            float open = m_ForestFog * 0.3f;
            float fromZ = m_ForestExit.position.z - 14f, toZ = m_ForestExit.position.z;
            while (!m_OutOfForest)
            {
                float k = Mathf.InverseLerp(fromZ, toZ, m_Player.transform.position.z);
                SetFog(Mathf.Lerp(m_ForestFog, open, Mathf.SmoothStep(0f, 1f, k)));
                yield return null;
            }
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                SetFog(Mathf.Lerp(RenderSettings.fogDensity, open, t / 2f));
                yield return null;
            }
            SetFog(open);
        }

        /// <summary>
        /// Out of the trees into the open: they stop and look back at the forest a moment, then on. (The far
        /// green glint of the Emerald City moved to the end of chapter 4, the user, 2026-10-28.)
        /// </summary>
        IEnumerator OutOfTheForest()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            var back = m_Player.transform.position - Vector3.forward * 20f;
            yield return Face(m_Player.transform, back, 0.6f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_exit"));
            yield return Talking((Dorothy, L("ch3_dor_017")), (TinMan, L("ch3_tin_015")), (Scarecrow, L("ch3_sc_010")), (Dorothy, L("ch3_dor_018")));
        }
    }
}
