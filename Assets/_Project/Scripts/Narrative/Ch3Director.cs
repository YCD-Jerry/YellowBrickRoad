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
    /// his story, and go on together: he chops the trees that block the road, and they walk out of the wood
    /// into the next chapter, with no closing pages (the beetle and the closing lines are gone: the user, 2026-11-03).
    /// Nothing here ever fails.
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
        [SerializeField] GameObject[] m_NeckRust;
        [SerializeField] GameObject[] m_ArmRust;
        [SerializeField] GameObject[] m_LegRust;
        [SerializeField] Interactable m_LookAtTinMan;
        [SerializeField] Interactable m_OilNeck;
        [SerializeField] Interactable m_OilArms;
        [SerializeField] Interactable m_OilLegs;
        [SerializeField] Interactable m_OilSpare;

        [Header("The cottage")]
        [SerializeField] Transform m_Cottage;
        [Tooltip("The oil-can on the bench by his (shut) door: F picks it up.")]
        [SerializeField] Interactable m_CanSpot;
        [SerializeField] Transform m_OilCan;

        [Header("The blocked road")]
        [Tooltip("Just south of the trees: walking this near (or past it) starts the chopping.")]
        [SerializeField] Transform m_ChopStand;
        [Tooltip("One per leaning tree across the road: the player, steering the Tin Woodman, chops each with F.")]
        [SerializeField] Interactable[] m_ChopTrees;
        [Tooltip("Each tree's solid trunk, in the same order: they go as it is cut.")]
        [SerializeField] GameObject[] m_TreeBlocks;
        [Tooltip("His one downward chop (Mixamo, not looping), played over his controller for each tree; empty: the arms swing by pivots.")]
        [SerializeField] AnimationClip m_ChopClip;
        [Tooltip("Seconds into the chop clip when the axe bites (measured by the builder: the right hand at its lowest).")]
        [SerializeField] float m_ChopHit = 1f;
        [SerializeField] float m_TinWalkSpeed = 2.2f;

        [Header("The forest's answer, and the oil")]
        [SerializeField] Ch3SunShafts m_Shafts;
        [SerializeField] ParticleSystem m_OilDrops;
        [SerializeField] ParticleSystem m_RustFlakes;
        [SerializeField] ParticleSystem m_Glints;
        [SerializeField] ParticleSystem m_WoodChips;
        [Tooltip("The Witch's smoke, a little less of it: a felled tree goes in it (the user, N-40).")]
        [SerializeField] ParticleSystem m_TreeSmoke;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [Tooltip("His story as six comic panels, one per page with its caption ch3_story_N; a missing panel shows the caption alone.")]
        [SerializeField] Texture2D[] m_StoryArt;

        bool m_OncedMore;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString TinMan => L("ch3_spk_tinman");
        static LocalizedString Scarecrow => L("ch3_spk_scarecrow");
        static LocalizedString Groan => L("ch3_spk_groan");

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "tinman" => m_TinMan,
            _ => base.TalkBodyOf(role),
        };

        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        float m_ForestFog;
        Quaternion m_TinHeadRest;
        bool m_OutOfForest;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow, m_TinMan };

        IEnumerator Start()
        {
            // This chapter's own things first: on the big map the tile loads long before its turn.
            // (This tile's Tin Woodman is gone if he already walks with her: N-32. The chapter still has to reach its done state.)
            if (m_TinMan != null)
            {
                m_TinHeadRest = m_TinHead.localRotation;
            }
            foreach (var spot in new[] { m_LookAtTinMan, m_OilNeck, m_OilArms, m_OilLegs, m_OilSpare, m_CanSpot })
                if (spot != null)
                    spot.enabled = false;
            if (m_ChopTrees != null)
                foreach (var spot in m_ChopTrees)
                    if (spot != null)
                        spot.enabled = false;
            // Rusted stiff: no walking until his legs are oiled.
            if (m_TinMan != null)
            {
                m_TinAgent.enabled = false;
                m_TinFollower.enabled = false;
                ShowTinWear(0f);
            }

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
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_GroanSpot.position) < 6f, L("ch3_hint_road"));
            // She keeps walking through it: nothing here stops the keyboard for a line or two (the user, 2026-11-03).
            m_Hud.ClearObjective();
            StartCoroutine(GroanCarries());
            yield return Musing(3f, (Groan, L("ch3_groan_line")), (Dorothy, L("ch3_dor_002")), (Scarecrow, L("ch3_sc_002")));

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
            StartCoroutine(Musing(3.5f, (Dorothy, L("ch3_dor_006"))));
            m_Hud.SetObjective(L("ch3_obj_can"));
            yield return WaitForInteract(m_CanSpot, L("ch3_hint_can"));
            m_Hud.ClearObjective();
            AudioDirector.PlayAt("SFX-23", m_OilCan.position, 0.4f);
            HoldCan();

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

            // 3-5 On together, to the trees that block the road. Near them, or past them through the wood.
            m_Hud.SetObjective(L("ch3_obj_onward"));
            OnceMoreOpen(true);
            Mark(m_ChopStand);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ChopStand.position) < 6f
                || Vector3.Dot(m_Player.transform.position - m_ChopStand.position, m_ChopStand.forward) > 0f, L("ch3_hint_onward"));
            Unmark(m_ChopStand);
            OnceMoreOpen(false);
            SetPlayerControl(false);
            yield return Conversation((TinMan, L("ch3_tin_011")));
            yield return ChopTheBranches();

            // 3-6 Out of the forest: the fog lifts as she goes north, and the next chapter takes over from there.
            m_Hud.SetObjective(L("ch3_obj_exit"));
            OnceMoreOpen(true);
            Mark(m_ForestExit);
            StartCoroutine(FogLifts());
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ForestExit.position) < 5f, L("ch3_hint_exit"));
            Unmark(m_ForestExit);
            m_Hud.ClearObjective();
            OnceMoreOpen(false);
            m_OutOfForest = true;
            Sound?.PlayMusic(null, 3f);
            if (!InWorld)
                yield return m_Hud.FadeTo(1f, 1.2f);
            yield return EndChapter(3, L("ch3_end_card"));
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
        /// oil-can gone from the bench (it is in the basket), no prompts. His own copy here is
        /// dropped by the World (he walks with her).
        /// </summary>
        protected override void ApplyDoneState()
        {
            if (m_ChopTrees != null)
                foreach (var spot in m_ChopTrees)
                    if (spot != null && FindTree(spot) is { } tree)
                        tree.gameObject.SetActive(false);
            if (m_TreeBlocks != null)
                foreach (var block in m_TreeBlocks)
                    if (block != null)
                        block.SetActive(false);
            if (m_OilCan != null)
                m_OilCan.gameObject.SetActive(false);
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
            // Her own F, her own short scene, so she can do it properly: can out, one more pour, can back.
            SetPlayerControl(false);
            m_Toto.Stay();
            m_TinFollower.Stay();
            yield return CanFromBasket();
            yield return Oil(m_TinHead, null);
            yield return new WaitForSeconds(0.8f);
            if (m_Glints != null)
                m_Glints.Emit(new ParticleSystem.EmitParams { position = m_TinHead.position, applyShapeToPosition = true }, 12);
            yield return Talking((TinMan, L("ch3_tin_spare")));
            if (GameSettings.UnlockAchievement("oil_spare"))
                yield return m_Hud.ShowAchievement(UI("ach_oil_spare"));
            yield return CanToBasket();
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_TinFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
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
            // Talk turns heads (N-61), and his must not move before the oil: that first move is the chapter's whole moment.
            // After the neck he still looks with the head pivot only, until his legs are free; the two together would turn it twice over.
            TalkFacing.Of(m_TinMan).enabled = false;
            SetPlayerControl(false);
            m_Toto.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.4f);
            yield return Face(m_Scarecrow, m_TinMan.position, 0.4f);
            m_TotoBark.Bark();
            var side = Vector3.ProjectOnPlane(m_Player.transform.position - m_TinMan.position, Vector3.up).normalized;
            m_Toto.MoveTo(m_TinMan.position + side * 0.75f, true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 2.5f);
            m_TotoBark.Bark();
            AudioDirector.PlayAt("SFX-35", m_TinMan.position, 0.5f);       // teeth on tin
            yield return new WaitForSeconds(0.3f);
            AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.7f);
            m_Toto.MoveTo(m_Player.transform.position + Vector3.Cross(Vector3.up, side) * 0.9f, false);
            yield return new WaitForSeconds(0.5f);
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

        CarriedBasket m_CanCarry;
        Transform m_CanGrip;
        ArmReach m_CanReach;
        float m_CanSize;
        bool m_CanInHand;

        /// <summary>The animator of the body she is wearing: the hand's on the big map, where she has two; in this chapter's own scene m_Hand is only a marker on her root.</summary>
        Animator DorothyBody => m_Hand != null && m_Hand.GetComponentInParent<Animator>() is { } worn ? worn : m_Player.GetComponentInChildren<Animator>();

        /// <summary>
        /// A point in her palm, at real size. A Tripo + Mixamo hand bone's lossy scale is 0.0145, and on the big map m_Hand
        /// is a grip with no correction, so a can parented to it shrank to nothing (the user, 2026-11-03; TEAM 6 rule 10).
        /// </summary>
        Transform CanGrip()
        {
            if (m_CanGrip != null)
                return m_CanGrip;
            var body = DorothyBody;
            var hand = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.RightHand) : m_Hand;
            m_CanGrip = new GameObject("CanGrip").transform;
            m_CanGrip.SetParent(hand, false);
            var knuckle = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.RightIndexProximal) : null;
            m_CanGrip.position = knuckle != null ? Vector3.Lerp(hand.position, knuckle.position, 0.6f) : hand.position;
            var scale = hand.lossyScale;
            m_CanGrip.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            return m_CanGrip;
        }

        /// <summary>The oil-can in Dorothy's hand, hanging by its handle, kept off her skirt as her basket is (CarriedBasket).</summary>
        void HoldCan()
        {
            if (m_OilCan == null || m_Hand == null)
                return;
            if (m_CanSize <= 0f)
                m_CanSize = m_OilCan.lossyScale.y;
            if (m_CanCarry == null)
                m_CanCarry = m_OilCan.GetComponent<CarriedBasket>();
            m_CanInHand = true;
            m_OilCan.SetParent(m_Player.transform, true);
            m_OilCan.localScale = Vector3.one * (m_CanSize / m_Player.transform.lossyScale.y);
            if (m_CanCarry != null)
                m_CanCarry.Hold(CanGrip(), m_Player.transform);
        }

        /// <summary>The Scarecrow, who carries the basket, comes to her side, and she turns to it.</summary>
        IEnumerator ScarecrowComesOver()
        {
            var her = m_Player.transform.position;
            var away = Vector3.ProjectOnPlane(m_Scarecrow.position - her, Vector3.up);
            away = away.sqrMagnitude > 0.01f ? away.normalized : m_Player.transform.right;
            m_ScarecrowFollower.MoveTo(her + away * 0.9f, false);
            yield return WaitUntilOrTimeout(() => PlanarDistance(m_Scarecrow.position, her) <= 1.2f, 3f);
            m_ScarecrowFollower.Stay();
            yield return Face(m_Player.transform, m_Basket.transform.position, 0.3f);
        }

        /// <summary>Over `seconds`, the can from where it is to `place`, ending at that local pose and size.</summary>
        IEnumerator CanTo(Transform place, Vector3 at, Quaternion turn, Vector3 size, float seconds)
        {
            m_OilCan.SetParent(place, true);
            var fromAt = m_OilCan.localPosition;
            var fromTurn = m_OilCan.localRotation;
            var fromSize = m_OilCan.localScale;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_OilCan.SetLocalPositionAndRotation(Vector3.Lerp(fromAt, at, k), Quaternion.Slerp(fromTurn, turn, k));
                m_OilCan.localScale = Vector3.Lerp(fromSize, size, k);
                yield return null;
            }
            m_OilCan.SetLocalPositionAndRotation(at, turn);
            m_OilCan.localScale = size;
        }

        /// <summary>"Please put the oil-can in your basket": her arm goes over it and the can settles in; it does not jump across the clearing.</summary>
        IEnumerator CanToBasket()
        {
            if (m_OilCan == null || m_Basket == null)
                yield break;
            yield return ScarecrowComesOver();
            m_CanInHand = false;
            var size = m_OilCan.localScale;
            var animator = DorothyBody;
            bool arm = m_CanCarry != null && animator != null && animator.isHuman;
            if (arm)
            {
                m_CanReach = ArmReach.On(animator, true);
                m_CanCarry.enabled = false;
                m_CanReach.Hold(m_OilCan, CanGrip(), Vector3.Distance(m_OilCan.position, CanGrip().position));
                m_CanReach.Raise(m_Basket.transform.position + Vector3.up * 0.35f, 0.5f);
                yield return new WaitForSeconds(0.55f);
                m_CanReach.LetGo();
            }
            yield return CanTo(m_Basket.transform, new Vector3(0.12f, 0.55f, 0f), Quaternion.Euler(0f, 30f, 0f), size, 0.4f);
            if (arm)
                m_CanReach.Lower(0.5f);
        }

        /// <summary>The can out of the basket and into her hand, the Scarecrow beside her.</summary>
        IEnumerator CanFromBasket()
        {
            if (m_OilCan == null || m_Hand == null)
                yield break;
            yield return ScarecrowComesOver();
            var body = m_Player.transform;
            yield return CanTo(body, body.InverseTransformPoint(CanGrip().position + Vector3.down * 0.12f), Quaternion.identity, Vector3.one * (m_CanSize / body.lossyScale.y), 0.4f);
            HoldCan();
        }

        /// <summary>Once the arm has come down, the can goes back to hanging at her side.</summary>
        IEnumerator CanBackToHanging(float after)
        {
            yield return new WaitForSeconds(after);
            if (!m_CanInHand)
                yield break;
            m_CanReach?.LetGo();
            if (m_CanCarry != null)
                m_CanCarry.Hold(CanGrip(), m_Player.transform);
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

            // Her fist stops a can's spout-length off him, on her side (the can never goes through him), as high as she
            // can reach: arm's length is all the two-bone lift will give, and his neck is above her head.
            var animator = DorothyBody;
            var pourFrom = at + toHer * 0.38f + Vector3.up * 0.06f;
            var tip = m_OilCan != null ? m_OilCan.Find("SpoutTip") : null;
            bool holds = m_OilCan != null && m_CanCarry != null && animator != null && animator.isHuman;
            if (holds)
            {
                m_CanReach = ArmReach.On(animator, true);
                m_CanCarry.enabled = false;
                m_CanReach.Hold(m_OilCan, CanGrip(), Vector3.Distance(m_OilCan.position, CanGrip().position));
                m_CanReach.Raise(pourFrom, 0.55f);
            }
            yield return new WaitForSeconds(0.6f);

            // The can tips about her fist until the spout points at the joint.
            var upright = m_OilCan != null ? m_OilCan.rotation : Quaternion.identity;
            if (holds && tip != null)
            {
                var palm = CanGrip().position;
                m_CanReach.Turn(Quaternion.FromToRotation(tip.position - palm, at - palm) * upright, 220f);
            }
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 4; i++)
            {
                if (m_OilDrops != null)
                {
                    var start = tip != null ? tip.position : pourFrom;
                    m_OilDrops.Emit(new ParticleSystem.EmitParams { position = start, velocity = (at - start) * 1.2f, applyShapeToPosition = false }, 1);
                }
                AudioDirector.PlayAt("SFX-35", at, 0.28f);
                yield return new WaitForSeconds(0.34f);
            }
            if (holds)
            {
                m_CanReach.Turn(upright, 200f);
                m_CanReach.Lower(0.7f);
                StartCoroutine(CanBackToHanging(0.75f));
            }
            yield return new WaitForSeconds(0.35f);

            // It takes: the rust comes off in flakes, and the joint glints.
            AudioDirector.PlayAt("SFX-61", at, 0.5f);
            if (m_RustFlakes != null && rust != null)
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
            yield return AxeTo(m_AxeRest, 0.7f);
            StartCoroutine(TinBrightens(0.7f));
            ForestAnswers(0.65f, 0.6f);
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
            // Free: onto the NavMesh, a bow of thanks, and the talk that makes him one of the party.
            if (NavMesh.SamplePosition(m_TinMan.position, out var hit, 2f, NavMesh.AllAreas))
            {
                // The step onto the mesh, not a jump to it (D-7).
                var stoodAt = m_TinMan.position;
                float step = Vector3.Distance(stoodAt, hit.position) / 0.8f;
                for (float t = 0f; t < step; t += Time.deltaTime)
                {
                    m_TinMan.position = Vector3.Lerp(stoodAt, hit.position, Mathf.SmoothStep(0f, 1f, t / step));
                    yield return null;
                }
                m_TinMan.position = hit.position;
            }
            m_TinAgent.enabled = true;
            TalkFacing.Of(m_TinMan).enabled = true;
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
            m_TinFollower.enabled = true;
            m_TinFollower.Stay();
            yield return CanToBasket();
            StartCoroutine(AxeTo(m_AxeShoulder, 0.7f));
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

        /// <summary>
        /// The axe goes to a new place over a moment, never in one frame (D-7). "So the Tin Woodman shouldered his axe": AxeShoulder
        /// is where it floats behind his back when he walks (Ch3AxeOnBack).
        /// </summary>
        IEnumerator AxeTo(Transform place, float seconds)
        {
            if (m_Axe == null || place == null)
                yield break;
            var size = m_Axe.localScale;
            m_Axe.SetParent(place, true);
            var fromAt = m_Axe.localPosition;
            var fromTurn = m_Axe.localRotation;
            var fromSize = m_Axe.localScale;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_Axe.SetLocalPositionAndRotation(Vector3.Lerp(fromAt, Vector3.zero, k), Quaternion.Slerp(fromTurn, Quaternion.identity, k));
                m_Axe.localScale = Vector3.Lerp(fromSize, size, k);
                yield return null;
            }
            m_Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            m_Axe.localScale = size;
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
            // Conversation with his jaw on top: Spoken has no hook for one, so the stage is set up here as it does (N-61).
            var bodies = lines.Select(l =>
            {
                var key = l.speaker?.TableEntryReference.Key;
                int at = key == null ? -1 : key.IndexOf("spk_", System.StringComparison.Ordinal);
                return at < 0 ? null : TalkBodyOf(key.Substring(at + 4));
            }).ToArray();
            m_Hud.BeginTalkRun();
            var stage = new TalkStage(bodies, m_Player.transform, who => !m_Player.InputEnabled || (who != m_Player.transform && who != m_Interactor.Origin), !m_Player.InputEnabled);
            try
            {
                for (int i = 0; i < lines.Length && !m_Hud.TalkSkipped; i++)
                {
                    stage.Line(i);
                    var jaw = bodies[i] == m_TinMan && m_TinJaw != null ? StartCoroutine(JawWorks()) : null;
                    yield return m_Hud.Talk(lines[i].speaker, lines[i].line);
                    if (jaw != null)
                    {
                        StopCoroutine(jaw);
                        m_TinJaw.localRotation = Quaternion.identity;
                    }
                }
            }
            finally
            {
                stage.End();
                m_Hud.EndTalkRun();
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
            yield return AxeTo(m_TinHand, 0.35f);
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
            // Nearest first, one at a time (N-56): the far trunk lies 0.6 m behind the near one, too narrow to stand in.
            m_Hud.SetObjective(L("ch3_obj_chop"));
            foreach (var tree in trees)
            {
                bool chosen = false;
                void OnChop(Interactable _) => chosen = true;
                tree.enabled = true;
                tree.Interacted += OnChop;
                Mark(tree.transform);
                SteerTin(true);
                yield return WaitWithHint(() => chosen, L("ch3_hint_chop"));
                tree.Interacted -= OnChop;
                tree.enabled = false;
                Unmark(tree.transform);
                SteerTin(false);
                yield return OneSwing(tree);
            }
            m_Hud.ClearObjective();

            // Back to Dorothy.
            m_Interactor.Origin = null;
            m_PlayerCamera.Follow = dorothyTarget;
            m_PlayerCamera.LookAt = dorothyTarget;
            Destroy(cameraTarget.gameObject);
            StartCoroutine(AxeTo(m_AxeShoulder, 0.5f));
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
            StartCoroutine(Musing(3.5f, (Scarecrow, L("ch3_sc_008"))));
        }

        const float k_RoadHalf = 2.6f;
        /// <summary>From the trunk's skin to his feet when he chops (N-56); `docs/reviews/axe-reach` reads it.</summary>
        public const float k_ChopStandOff = 0.9f;

        bool m_SteeringTin;
        Animator m_TinAnimator;
        HumanoidAnimator m_TinWalk;

        /// <summary>The player's stick and F move to the Tin Woodman (true) or nobody (false); Dorothy stays held.</summary>
        void SteerTin(bool on)
        {
            m_SteeringTin = on;
            m_Interactor.enabled = on;
            if (m_TinAnimator == null)
                m_TinAnimator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_TinWalk != null || m_TinMan.TryGetComponent(out m_TinWalk))
                m_TinWalk.enabled = !on;
        }

        /// <summary>While steered: he walks where the stick points (relative to the camera) on the NavMesh, with his real walk.</summary>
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
            }
            // His walk reads the agent's speed, and Move leaves that at nothing: tell the legs here, as Chapter 4 does. Until now he slid on his idle.
            if (m_TinAnimator != null && m_TinAnimator.runtimeAnimatorController != null)
                m_TinAnimator.SetFloat("Speed", direction.magnitude * m_TinWalkSpeed, 0.12f, Time.deltaTime);
        }

        /// <summary>He turns to the tree and swings once, over his head and down; the tree falls on over and is gone.</summary>
        IEnumerator OneSwing(Interactable spot)
        {
            var tree = FindTree(spot);
            int index = System.Array.IndexOf(m_ChopTrees, spot);
            var block = m_TreeBlocks != null && index >= 0 && index < m_TreeBlocks.Length ? m_TreeBlocks[index] : null;
            var bite = spot.transform.position;
            if (block != null && block.GetComponentInChildren<CapsuleCollider>() is { } trunk)
            {
                // F reaches 2.8 m, his axe little over 1 m: he walks up to the trunk first, so the blade lands on it (N-56).
                bite = BitePoint(spot, trunk, out var stand);
                if (PlanarDistance(m_TinMan.position, stand) > 0.25f
                    && PlanarDistance(m_TinMan.position, bite) > PlanarDistance(stand, bite))
                {
                    m_TinFollower.MoveTo(stand, false);
                    yield return WaitUntilOrTimeout(() => PlanarDistance(m_TinMan.position, stand) <= 0.25f, 6f);
                    m_TinFollower.Stay();
                }
            }
            yield return Face(m_TinMan, bite, 0.25f);
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_ChopClip != null && animator != null && animator.runtimeAnimatorController != null)
            {
                yield return ChopClip(animator, () =>
                {
                    AudioDirector.PlayAt("SFX-56_chop", bite, 0.9f);
                    ChipsFly(bite);
                    if (block != null)
                        block.SetActive(false);
                    if (tree != null)
                        StartCoroutine(TreeFalls(tree));
                });
                yield break;
            }
            var restL = m_TinShoulderL.localRotation;
            var restR = m_TinShoulderR.localRotation;
            yield return RotateBoth(Quaternion.Euler(-165f, 0f, 10f), Quaternion.Euler(-165f, 0f, -10f), 0.4f);
            yield return RotateBoth(Quaternion.Euler(-60f, 0f, 10f), Quaternion.Euler(-60f, 0f, -10f), 0.14f);
            AudioDirector.PlayAt("SFX-56_chop", bite, 0.9f);
            ChipsFly(bite);
            if (block != null)
                block.SetActive(false);
            if (tree != null)
                StartCoroutine(TreeFalls(tree));
            yield return new WaitForSeconds(0.35f);
            yield return RotateBoth(restL, restR, 0.35f);
        }

        /// <summary>
        /// Where on the trunk the axe lands, from where he is: the point of its centre line abreast of him, between the
        /// road's edge (the spot) and the road's middle, the trunk's height there suiting the swing; and where he stands
        /// for it, the trunk's radius plus 0.9 m out on his own side.
        /// </summary>
        Vector3 BitePoint(Interactable spot, CapsuleCollider trunk, out Vector3 stand)
        {
            var foot = trunk.transform.TransformPoint(trunk.center - Vector3.forward * (trunk.height / 2f - trunk.radius));
            var along = trunk.transform.forward;
            var flat = Vector3.ProjectOnPlane(along, Vector3.up);
            float slope = along.y / flat.magnitude;
            flat.Normalize();
            float edge = Vector3.Dot(spot.transform.position - foot, flat);
            float across = Mathf.Clamp(Vector3.Dot(m_TinMan.position - foot, flat), edge, edge + k_RoadHalf);
            var bite = foot + flat * across + Vector3.up * (slope * across);
            var side = Vector3.ProjectOnPlane(m_TinMan.position - bite, Vector3.up);
            side -= flat * Vector3.Dot(side, flat);
            side = side.sqrMagnitude > 0.0001f ? side.normalized : -m_TinMan.forward;
            stand = bite + side * (trunk.radius + k_ChopStandOff);
            stand.y = m_TinMan.position.y;
            return bite;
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

        /// <summary>Cut through, the tree goes on over the way it leant, then sinks away in a puff of smoke and is gone.</summary>
        IEnumerator TreeFalls(Transform tree)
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
            // It goes in a puff of smoke, from where it lies across the road: gone at once it looked against all physics.
            if (m_TreeSmoke != null && renderer != null)
            {
                var middle = renderer.bounds.center;
                middle.y = GroundAt(middle) + 0.3f;
                m_TreeSmoke.transform.position = middle;
                m_TreeSmoke.Play();
                AudioDirector.PlayAt("SFX-34_vanish_a", middle, 0.45f);
            }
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
    }
}
