using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 3, "The Tin Woodman" (docs/chapters/ch3_tin_woodman.md; book chapter V, the start of IV
    /// and VI): Dorothy, Toto and the Scarecrow walk the yellow brick road through a dark forest, follow
    /// a groan to a man of tin rusted stiff with his axe in the air, fetch the oil-can from the high shelf
    /// in his cottage (Dorothy lifts the Scarecrow up to it), oil his neck, arms and legs in turn, hear
    /// his story, and go on together: he chops the branches that block the road, steps on a beetle and
    /// weeps till his jaw rusts, is oiled once more, and they walk out of the trees to a green glint on
    /// the horizon. Steps 3-0 to 3-7 follow the script. Nothing here ever fails.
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
        [SerializeField] NavMeshAgent m_ScarecrowAgent;
        [SerializeField] Transform m_ScarecrowHand;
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

        [Header("The cottage")]
        [SerializeField] Transform m_Cottage;
        [SerializeField] Interactable m_Shelf;
        [Tooltip("Where the Scarecrow stands to be lifted.")]
        [SerializeField] Transform m_ShelfStand;
        [SerializeField] Transform m_OilCan;

        [Header("The blocked road")]
        [SerializeField] GameObject m_Branch;
        [SerializeField] Transform[] m_BranchPieces;
        [SerializeField] Collider m_BranchCollider;
        [SerializeField] NavMeshObstacle m_BranchObstacle;
        [SerializeField] Interactable m_ChopBranch;
        [Tooltip("Where the Tin Woodman stands to chop.")]
        [SerializeField] Transform m_ChopStand;

        [Header("The beetle")]
        [SerializeField] Transform m_Beetle;

        [Header("The Emerald City, far off")]
        [SerializeField] Renderer[] m_Glint;
        [SerializeField] Light m_GlintLight;
        [SerializeField] Color m_GlintColor = new(0.3f, 1f, 0.5f);

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_StoryArt;
        [SerializeField] Texture2D[] m_EndArt;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString TinMan => L("ch3_spk_tinman");
        static LocalizedString Scarecrow => L("ch3_spk_scarecrow");
        static LocalizedString Groan => L("ch3_spk_groan");

        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        float m_ForestFog;
        bool m_OutOfForest;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow, m_TinMan };

        IEnumerator Start()
        {
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            m_Toto.Stay();
            foreach (var spot in new[] { m_LookAtTinMan, m_OilNeck, m_OilArms, m_OilLegs, m_OilJaw, m_Shelf, m_ChopBranch })
                if (spot != null)
                    spot.enabled = false;
            // Rusted stiff: no walking until his legs are oiled.
            m_TinAgent.enabled = false;
            m_TinFollower.enabled = false;
            SetGlint(0.25f);
            m_ForestFog = RenderSettings.fogDensity;
            m_Grade.SetSaturation(0f);
            StartCoroutine(BeetleCrawls());

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 3-0 Title and the opening pages.
            yield return m_Hud.ShowTitleCard(L("ch3_title"), 3);
            yield return m_Hud.ShowNarration(null, new[] { L("ch3_intro_1"), L("ch3_intro_2") }, new[] { null, m_IntroArt });

            // 3-1 Into the forest: she walks, the friends follow, and a groan is heard.
            yield return m_Hud.FadeTo(0f, 1.5f);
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

            // 3-2 The oil-can on the high shelf of his cottage.
            m_Hud.SetObjective(L("ch3_obj_cottage"));
            Mark(m_Cottage);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_Cottage.position) < 3.5f, L("ch3_hint_cottage"));
            Unmark(m_Cottage);
            yield return Musing(4.5f, (null, L("ch3_narr_cottage")), (Dorothy, L("ch3_dor_006")), (Scarecrow, L("ch3_sc_004")));
            m_Hud.SetObjective(L("ch3_obj_lift"));
            yield return WaitForInteract(m_Shelf, L("ch3_hint_lift"));
            m_Hud.ClearObjective();
            yield return LiftTheScarecrow();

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
            Mark(m_ChopStand);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ChopStand.position) < 6f, L("ch3_hint_onward"));
            Unmark(m_ChopStand);
            SetPlayerControl(false);
            yield return Conversation((null, L("ch3_narr_branch")), (Dorothy, L("ch3_dor_014")), (TinMan, L("ch3_tin_011")));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch3_obj_branch"));
            yield return WaitForInteract(m_ChopBranch, L("ch3_hint_branch"));
            m_Hud.ClearObjective();
            yield return ChopTheBranches();

            // 3-6 The beetle, the tears, and the jaw that rusts: the theme, the second time.
            m_Hud.SetObjective(L("ch3_obj_onward"));
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_Beetle.position) < 5f
                && PlanarDistance(m_TinMan.position, m_Beetle.position) < 9f, L("ch3_hint_onward"));
            m_Hud.ClearObjective();
            yield return TheBeetle();
            m_Hud.SetObjective(L("ch3_obj_oil_jaw"));
            yield return WaitForInteract(m_OilJaw, L("ch3_hint_jaw"));
            m_Hud.ClearObjective();
            yield return OilTheJaw();

            // 3-7 Out of the forest: the fog lifts as she goes north, and far off, a green glint.
            m_Hud.SetObjective(L("ch3_obj_exit"));
            Mark(m_ForestExit);
            StartCoroutine(FogLifts());
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ForestExit.position) < 5f, L("ch3_hint_exit"));
            Unmark(m_ForestExit);
            m_Hud.ClearObjective();
            m_OutOfForest = true;
            yield return TheGlint();

            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch3_end_1"), L("ch3_end_2") }, m_EndArt);
            GameSettings.CompleteChapter(3);
            bool hasMap = Application.CanStreamedLevelBeLoaded("MainMenu");
            m_Hud.SetContinueText(UI(hasMap ? "ui_to_map" : "ui_restart"));
            yield return m_Hud.ShowNarration(L("ch3_end_card"));
            SceneManager.LoadScene(hasMap ? "MainMenu" : SceneManager.GetActiveScene().name);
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
            }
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
            yield return new WaitForSeconds(0.4f);
            m_TotoBark.Bark();
            yield return m_Hud.ShowNarration(null, L("ch3_narr_toto"));
            yield return Conversation((Dorothy, L("ch3_dor_003")), (TinMan, L("ch3_tin_hum_1")), (Dorothy, L("ch3_dor_004")));
            StartCoroutine(GlanceAt(m_Cottage.position, 6f));
            yield return Conversation((Scarecrow, L("ch3_sc_003")), (Dorothy, L("ch3_dor_005")), (TinMan, L("ch3_tin_hum_2")));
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

        /// <summary>
        /// She lifts the Scarecrow (he is light) up to the shelf: he floats up, takes the can, comes down
        /// and hands it to her; it rides in her hand until the Tin Woodman asks for it to go in the basket.
        /// </summary>
        IEnumerator LiftTheScarecrow()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.MoveTo(m_ShelfStand.position, false);
            yield return WaitUntilOrTimeout(() => m_ScarecrowFollower.HasArrived, 8f);
            m_ScarecrowFollower.Stay();
            yield return Face(m_Scarecrow, m_Shelf.FocusPoint, 0.3f);
            yield return Face(m_Player.transform, m_Scarecrow.position, 0.3f);
            // Off the NavMesh while he is in the air, or the agent drags him back down.
            m_ScarecrowAgent.enabled = false;
            var foot = m_Scarecrow.position;
            float lift = Mathf.Clamp(m_Shelf.FocusPoint.y - foot.y - 0.9f, 0.6f, 1.1f);
            AudioDirector.PlayAt("SFX-23", foot, 0.6f);
            yield return Hover(m_Scarecrow, foot, foot + Vector3.up * lift, 0.9f);
            m_OilCan.SetParent(m_ScarecrowHand, false);
            m_OilCan.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            yield return Hover(m_Scarecrow, foot + Vector3.up * lift, foot, 0.8f);
            m_ScarecrowAgent.enabled = true;
            if (NavMesh.SamplePosition(foot, out var hit, 2f, NavMesh.AllAreas))
                m_ScarecrowAgent.Warp(hit.position);
            yield return Conversation((Scarecrow, L("ch3_sc_005")));
            HoldCan();
            yield return Conversation((Dorothy, L("ch3_dor_007")));
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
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

        static IEnumerator Hover(Transform who, Vector3 from, Vector3 to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.position = to;
        }

        // ---- 3-3 ----

        static void Shed(GameObject[] rust)
        {
            if (rust == null)
                return;
            foreach (var patch in rust)
                if (patch != null)
                    patch.SetActive(false);
        }

        IEnumerator Oiled(Vector3 at)
        {
            AudioDirector.PlayAt("SFX-35", at, 0.7f);
            yield return new WaitForSeconds(0.35f);
            AudioDirector.PlayAt("SFX-35", at, 0.5f);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>The neck: the Scarecrow steadies the head, it turns side to side, and he can speak.</summary>
        IEnumerator OilTheNeck()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            yield return Conversation((Dorothy, L("ch3_dor_008")), (TinMan, L("ch3_tin_hum_3")));
            yield return Oiled(m_TinHead.position);
            Shed(m_NeckRust);
            yield return Face(m_Scarecrow, m_TinMan.position, 0.3f);
            // Gently from side to side until it works freely.
            var rest = m_TinHead.localRotation;
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, -35f, 0f), 0.9f);
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, 35f, 0f), 1.1f);
            yield return RotateLocal(m_TinHead, rest * Quaternion.Euler(0f, -20f, 0f), 0.7f);
            yield return RotateLocal(m_TinHead, rest, 0.5f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_neck"));
            yield return Face(m_TinHead, m_Player.transform.position, 0.4f);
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
            yield return Oiled(m_TinShoulderR.position);
            Shed(m_ArmRust);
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
            yield return m_Hud.ShowNarration(null, L("ch3_narr_arms"));
            yield return Talking((TinMan, L("ch3_tin_003")), (TinMan, L("ch3_tin_004")));
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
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
            yield return Oiled(m_TinHipL.position);
            Shed(m_LegRust);
            var restL = m_TinHipL.localRotation;
            var restR = m_TinHipR.localRotation;
            for (int i = 0; i < 3; i++)
            {
                yield return RotateHips(restL * Quaternion.Euler(-28f, 0f, 0f), restR * Quaternion.Euler(12f, 0f, 0f), 0.4f);
                yield return RotateHips(restL * Quaternion.Euler(12f, 0f, 0f), restR * Quaternion.Euler(-28f, 0f, 0f), 0.4f);
            }
            yield return RotateHips(restL, restR, 0.3f);
            AudioDirector.PlayAt("SFX-25", m_TinMan.position, 0.6f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_legs"));
            // Free: onto the NavMesh, a bow of thanks, and the talk that makes him one of the party.
            m_TinAgent.enabled = true;
            if (NavMesh.SamplePosition(m_TinMan.position, out var hit, 2f, NavMesh.AllAreas))
                m_TinAgent.Warp(hit.position);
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

        /// <summary>"So the Tin Woodman shouldered his axe": it rides on his right shoulder when he walks.</summary>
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
            SetPlayerControl(false);
            yield return Face(m_TinMan, m_Player.transform.position, 0.4f);
            yield return Face(m_Scarecrow, m_TinMan.position, 0.4f);
            var pages = new[] { L("ch3_story_1"), L("ch3_story_2"), L("ch3_story_3"), L("ch3_story_4"), L("ch3_story_5") };
            var art = new Texture[pages.Length];
            for (int i = 0; i < art.Length; i++)
                art[i] = m_StoryArt != null && i < m_StoryArt.Length ? m_StoryArt[i] : null;
            yield return m_Hud.ShowNarration(L("ch3_story_title"), pages, art);
            yield return Talking((Scarecrow, L("ch3_sc_007")), (TinMan, L("ch3_tin_010")), (Dorothy, L("ch3_dor_013")));
            Sound?.PlayMusic("MUS-02", 4f);
            SetPlayerControl(true);
        }

        // ---- 3-5 ----

        /// <summary>
        /// He walks up to the branches, swings three times, and they fall aside: the collider and the
        /// NavMesh obstacle go with them, so everyone can pass.
        /// </summary>
        IEnumerator ChopTheBranches()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.MoveTo(m_ChopStand.position, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 8f);
            m_TinFollower.Stay();
            yield return Face(m_TinMan, m_Branch.transform.position, 0.4f);
            yield return Face(m_Player.transform, m_TinMan.position, 0.3f);
            // Axe in both hands, up over the head, and down: three times.
            var restL = m_TinShoulderL.localRotation;
            var restR = m_TinShoulderR.localRotation;
            var raisedL = Quaternion.Euler(-165f, 0f, 10f);
            var raisedR = Quaternion.Euler(-165f, 0f, -10f);
            var swungL = Quaternion.Euler(-60f, 0f, 10f);
            var swungR = Quaternion.Euler(-60f, 0f, -10f);
            // Into his hands for the work: the haft runs on down the arm's line.
            if (m_Axe != null && m_TinHand != null)
            {
                m_Axe.SetParent(m_TinHand, false);
                m_Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            for (int swing = 0; swing < 3; swing++)
            {
                yield return RotateBoth(raisedL, raisedR, 0.55f);
                yield return RotateBoth(swungL, swungR, 0.16f);
                AudioDirector.PlayAt("SFX-23", m_Branch.transform.position, 0.8f);
                if (swing >= 1)
                    StartCoroutine(BranchesFall(swing - 1));
                yield return new WaitForSeconds(0.3f);
            }
            yield return RotateBoth(restL, restR, 0.5f);
            ShoulderAxe();
            if (m_BranchCollider != null)
                m_BranchCollider.enabled = false;
            if (m_BranchObstacle != null)
                m_BranchObstacle.enabled = false;
            yield return new WaitForSeconds(0.6f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_chop"));
            yield return Talking((Scarecrow, L("ch3_sc_008")));
            m_TinFollower.Follow(m_Player.transform);
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        /// <summary>Half the pieces (odd or even) tumble off to the sides of the road.</summary>
        IEnumerator BranchesFall(int half)
        {
            if (m_BranchPieces == null)
                yield break;
            var froms = new List<(Transform piece, Vector3 from, Vector3 to, Quaternion fromRot, Quaternion toRot)>();
            for (int i = 0; i < m_BranchPieces.Length; i++)
            {
                var piece = m_BranchPieces[i];
                if (piece == null || i % 2 != half)
                    continue;
                float side = i % 4 < 2 ? -1f : 1f;
                var to = piece.position + m_Branch.transform.right * side * 3.2f;
                to.y = OzLand.GroundHeight(to.x, to.z) + 0.12f;
                froms.Add((piece, piece.position, to, piece.rotation, Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-6f, 6f))));
            }
            const float seconds = 0.8f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                foreach (var (piece, from, to, fromRot, toRot) in froms)
                {
                    var p = Vector3.Lerp(from, to, k);
                    p.y += 0.6f * Mathf.Sin(Mathf.PI * k);
                    piece.SetPositionAndRotation(p, Quaternion.Slerp(fromRot, toRot, k));
                }
                yield return null;
            }
            foreach (var (piece, _, to, _, toRot) in froms)
                piece.SetPositionAndRotation(to, toRot);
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
                p.y = OzLand.GroundHeight(p.x, p.z) + 0.05f;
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
            yield return Conversation((Dorothy, L("ch3_dor_015")), (TinMan, L("ch3_tin_hum_4")), (Scarecrow, L("ch3_sc_009")));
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
            yield return Oiled(m_TinJaw.position);
            Shed(m_JawRust);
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
                RenderSettings.fogDensity = Mathf.Lerp(m_ForestFog, open, Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, open, t / 2f);
                yield return null;
            }
            RenderSettings.fogDensity = open;
        }

        void SetGlint(float strength)
        {
            if (m_Glint != null)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor(k_EmissionColor, m_GlintColor * strength);
                foreach (var renderer in m_Glint)
                    if (renderer != null)
                        renderer.SetPropertyBlock(block);
            }
            if (m_GlintLight != null)
                m_GlintLight.intensity = strength * 2f;
        }

        /// <summary>She turns north, and far off on the horizon the Emerald City flashes green, twice.</summary>
        IEnumerator TheGlint()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            var north = m_Player.transform.position + Vector3.forward * 20f;
            yield return Face(m_Player.transform, north, 0.5f);
            yield return Face(m_Scarecrow, north, 0.5f);
            yield return Face(m_TinMan, north, 0.5f);
            yield return m_Hud.ShowNarration(null, L("ch3_narr_exit"));
            StartCoroutine(GlintPulses());
            yield return new WaitForSeconds(1.2f);
            yield return Talking((Dorothy, L("ch3_dor_017")), (Scarecrow, L("ch3_sc_010")), (TinMan, L("ch3_tin_015")), (Dorothy, L("ch3_dor_018")));
        }

        IEnumerator GlintPulses()
        {
            for (int pulse = 0; pulse < 2; pulse++)
            {
                const float seconds = 1.6f;
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    float k = Mathf.Sin(Mathf.PI * t / seconds);
                    SetGlint(Mathf.Lerp(0.6f, 6f, k * k));
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
            }
            SetGlint(1.4f);
        }
    }
}
