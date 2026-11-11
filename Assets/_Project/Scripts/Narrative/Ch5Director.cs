using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 5, "The Poppy Field" (docs/chapters/ch5_poppy_field.md; book chapters VIII and IX): on
    /// the south bank the Tin Woodman fells three trees (F each) and lashes a raft; everyone runs aboard
    /// (F) and may walk about on it, the Scarecrow and the Tin Woodman pole, the current takes the raft and leaves the Scarecrow
    /// on his pole midstream, the Lion swims and tows them in (F to take his tail); walking back along
    /// the north bank a stork brings the Scarecrow, the poppies thicken till Toto sleeps, then Dorothy,
    /// then the Lion; she wakes on the green bank where the Tin Woodman saves the Queen of the Field
    /// Mice from a wildcat (F), and the mice haul the Lion out on the little truck; the Queen leaves a
    /// whistle, and the road runs on north. The player keeps the camera through all of it (she is only
    /// ever held still, never looked away from), but for the stork's coming and her talk (the user, N-103).
    /// Steps 5-0 to 5-7 follow the script. Nothing here fails.
    /// </summary>
    public class Ch5Director : StoryDirector
    {
        const string k_Table = "Ch5";

        [Header("Spots")]
        [Tooltip("Where the party steps off the raft on the north bank.")]
        [SerializeField] Transform m_Landing;
        [Tooltip("Walking back west along the bank past here, the stork is seen.")]
        [SerializeField] Transform m_StorkSpot;
        [SerializeField] Transform m_StorkDrop;
        [Tooltip("The drowsiness grows between these two (by x along the bank) and she falls at the second.")]
        [SerializeField] Transform m_DrowsyFrom;
        [SerializeField] Transform m_DrowsyTo;
        [SerializeField] Transform m_TotoSleeps;
        [SerializeField] Transform m_WakeSpot;
        [SerializeField] Transform m_WakeToto;
        [SerializeField] Transform m_WakeScarecrow;
        [SerializeField] Transform m_WakeTin;
        [SerializeField] Transform m_WakeLion;
        [Tooltip("On the raft, behind its stern, under water: the Lion's feet while he pushes.")]
        [SerializeField] Transform m_LionPush;
        [SerializeField] Transform m_ChapterEnd;

        [Header("The Scarecrow")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] NavMeshAgent m_ScarecrowAgent;
        [SerializeField] Transform m_ScarecrowHand;

        [Header("The Tin Woodman")]
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;
        [Tooltip("His model under Dorothy's controller (BodyTin): the player is the Tin Woodman while the raft's trees come down. Empty with the box stand-in.")]
        [SerializeField] GameObject m_TinBody;
        [Tooltip("His downward chop (A_TinWoodman_Chop, Mixamo, in place).")]
        [SerializeField] AnimationClip m_ChopClip;

        [Header("The Lion")]
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] NavMeshAgent m_LionAgent;
        [SerializeField] Transform m_LionVisual;

        [Header("The raft")]
        [SerializeField] Transform[] m_RaftTrees;
        [SerializeField] Collider[] m_RaftTreeTrunks;
        [SerializeField] Interactable[] m_ChopTrees;
        [SerializeField] Transform[] m_ChopStands;
        [SerializeField] Transform m_Raft;
        [Tooltip("Dorothy, Toto, the Scarecrow, the Tin Woodman, the Lion.")]
        [SerializeField] Transform[] m_RaftSeats;
        [SerializeField] Interactable m_BoardRaft;
        [Tooltip("The low invisible wall round the deck: on while she walks about aboard.")]
        [SerializeField] Collider[] m_RaftRails;
        [SerializeField] Transform[] m_RaftRoute;
        [SerializeField] Transform[] m_RaftDrift;
        [SerializeField] Transform[] m_RaftTow;
        Transform m_PoleGrip;
        [SerializeField] Transform m_PoleStuck;
        [SerializeField] Transform m_PoleScarecrow;
        [SerializeField] Transform m_PoleTin;
        /// <summary>A little smoke where a felled tree goes, and where the raft comes (the user: a sudden vanishing is against physics).</summary>
        [SerializeField] ParticleSystem m_Smoke;

        [Header("The river")]
        [SerializeField] GameObject m_RiverWallSouth;
        [SerializeField] GameObject m_RiverWallNorth;
        [SerializeField] Collider m_DeepWater;
        [SerializeField] Renderer m_Water;

        [Header("The creatures")]
        [SerializeField] Transform m_Stork;
        [SerializeField] Transform m_StorkGrip;
        [SerializeField] StorkFlight m_StorkFlight;
        /// <summary>The big bloom by the bank: nothing asks her to smell it (hidden achievement).</summary>
        [SerializeField] Interactable m_SniffPoppy;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString Lion => L("ch5_spk_lion");
        static LocalizedString TinMan => L("ch5_spk_tinman");
        static LocalizedString Scarecrow => L("ch5_spk_scarecrow");
        static LocalizedString Stork => L("ch5_spk_stork");

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "tinman" => m_TinMan,
            "lion" => m_Lion,
            "stork" => m_Stork,
            _ => base.TalkBodyOf(role),
        };

        readonly Dictionary<Transform, Transform> m_HomeParents = new();
        Vector3 m_BankReturn;
        bool m_OnRaft;
        Transform m_DorothyBody;
        bool m_Asleep;
        bool m_WatchingDeck;
        int m_BoardingTurn;
        Vignette m_Vignette;
        ColorAdjustments m_Adjustments;
        float m_RestExposure;
        Color m_RestVignette;
        float m_RestVignetteStrength;
        bool m_RestExposureOwned, m_RestVignetteOwned;
        bool m_LionPushing, m_LookingBack;

        Transform Player => m_Player.transform;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, Player, m_Scarecrow, m_TinMan, m_Lion };

        IEnumerator Start()
        {
            foreach (var spot in m_ChopTrees)
                if (spot != null)
                    spot.enabled = false;
            if (m_SniffPoppy != null)
                m_SniffPoppy.Interacted += SniffedPoppy;
            if (m_BoardRaft != null)
                m_BoardRaft.enabled = false;
            m_Raft.gameObject.SetActive(false);

            // On the big map she is still in Chapter 4 until she crosses the seam; nothing here touches her before that.
            if (InWorld)
                yield return WaitForTurn();
            OpeningBlack();
            SetPlayerControl(false);
            m_Toto.Stay();
            // Where each goes back to after the raft (on the big map: the World scene's root, null).
            foreach (var who in new[] { Player, m_Toto.transform, m_Scarecrow, m_TinMan, m_Lion })
                m_HomeParents[who] = who.parent;
            m_BankReturn = Player.position;
            // The post volume's own copy (ColorGrade already clones it): the poppies dim and redden it.
            var volume = m_Grade.GetComponent<Volume>();
            if (volume != null)
            {
                volume.profile.TryGet(out m_Vignette);
                volume.profile.TryGet(out m_Adjustments);
            }
            // The resting look is what the camera sees now: on the big map this volume owns neither (WorldBuilder turns them off, N-137), and takes them only while she is drowsy.
            var seen = VolumeManager.instance.stack;
            if (m_Adjustments != null)
            {
                m_RestExposure = seen.GetComponent<ColorAdjustments>().postExposure.value;
                m_RestExposureOwned = m_Adjustments.postExposure.overrideState;
            }
            if (m_Vignette != null)
            {
                var vignette = seen.GetComponent<Vignette>();
                m_RestVignette = vignette.color.value;
                m_RestVignetteStrength = vignette.intensity.value;
                m_RestVignetteOwned = m_Vignette.active;
            }
            m_Grade.SetSaturation(InWorld ? Ch1DoorLight.k_OzSaturation : 0f);     // at 0 the big map loses its colour (Chapter 4)

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 5-0 Title and the opening pages.
            yield return OpeningTitle(L("ch5_title"), 5);
            yield return m_Hud.ShowNarration(null, new[] { L("ch5_intro_1"), L("ch5_intro_2") }, new Texture[] { null, m_IntroArt });

            // 5-1 The south bank: the Tin Woodman fells three trees for the raft.
            yield return OpeningFadeIn(1.5f);
            Sound?.PlayMusic("MUS-06", 3f);
            SetPlayerControl(true);
            FollowAll();
            yield return Musing(4.5f, (Dorothy, L("ch5_dor_001")), (Scarecrow, L("ch5_sc_001")), (TinMan, L("ch5_tin_001")));
            // The player is the Tin Woodman for the felling (the user, 2026-10-28), when his model is in.
            bool asTin = m_TinBody != null && m_ChopClip != null;
            if (asTin)
                yield return BecomeTin();
            m_Hud.SetObjective(L("ch5_obj_chop"), s => string.Format(s, 0, m_ChopTrees.Length));
            int felled = 0;
            yield return WaitForAll(m_ChopTrees, asTin ? ChopAsTin : FellTree, done => { felled = done; m_Hud.SetObjective(L("ch5_obj_chop"), s => string.Format(s, done, m_ChopTrees.Length)); }, L("ch5_hint_chop"));
            m_Hud.ClearObjective();
            if (asTin)
                yield return BecomeDorothy();
            yield return RaftIsReady();

            // 5-2 Aboard, across, and down the river.
            m_Hud.SetObjective(L("ch5_obj_board"));
            yield return WaitForInteract(m_BoardRaft, L("ch5_hint_board"));
            m_Hud.ClearObjective();
            yield return TheCrossing();
            yield return ThePush();

            // 5-3 Back along the bank: the stork.
            m_Hud.SetObjective(L("ch5_obj_back"));
            Mark(m_StorkDrop);
            // Said over her walk, and cut short the moment the stork comes, so talk can never carry her past it toward the road.
            bool storkComes() => Player.position.x < m_StorkSpot.position.x;
            StartCoroutine(Murmurs(storkComes, (Dorothy, L("ch5_dor_006")), (Lion, L("ch5_lion_005"))));
            yield return WaitWithHint(storkComes, L("ch5_hint_back"));
            yield return TheStork();
            Unmark(m_StorkDrop);
            m_Hud.ClearObjective();

            // 5-4 The poppies: Toto sleeps, then she does.
            m_Hud.SetObjective(L("ch5_obj_road"));
            // The white marker on the green by the road, west across the flowers, from the stork's goodbye till she sinks
            // down (the user, 2026-11-11). Not the road guide: this walk is through the field, not along the road (N-279).
            Mark(m_WakeSpot);
            yield return ThePoppies();
            m_Hud.ClearObjective();

            // 5-5 On north along the road. (The Lion's sleep, the wildcat and the mice are set aside: docs/chapters/ch5_poppy_field.md.)
            m_Hud.SetObjective(L("ch5_obj_onward"));
            GuideAlong(null, m_ChapterEnd);
            yield return Musing(5f, (Lion, L("ch5_lion_010")), (Dorothy, L("ch5_dor_018")), (Scarecrow, L("ch5_sc_010")));
            // Anywhere across this line, not just near the road: the road runs on north out of sight (N-105).
            yield return WaitWithHint(() => Player.position.z > m_ChapterEnd.position.z - 5f, L("ch5_hint_onward"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StayAll();

            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch5_end_1"), L("ch5_end_2") }, m_EndArt);
            // Straight on into Chapter 6's opening, no map in between (the user, via the big map session).
            yield return EndChapter(5, L("ch5_end_card"));
        }

        /// <summary>On the big map the Scarecrow came from an earlier tile, without the part that lets him hang.</summary>
        static HangFromGrip HangOf(Transform who) => who.TryGetComponent<HangFromGrip>(out var hang) ? hang : who.gameObject.AddComponent<HangFromGrip>();

        /// <summary>On the big map the three are the ones already walking with her (WorldCast).</summary>
        protected override void BindCast()
        {
            var scarecrow = WorldCast.Get(CastRole.Scarecrow);
            if (scarecrow != null)
            {
                m_Scarecrow = scarecrow;
                m_ScarecrowFollower = scarecrow.GetComponent<CompanionFollower>();
                m_ScarecrowAgent = scarecrow.GetComponent<NavMeshAgent>();
            }
            var tinMan = WorldCast.Get(CastRole.TinWoodman);
            if (tinMan != null)
            {
                m_TinMan = tinMan;
                m_TinFollower = tinMan.GetComponent<CompanionFollower>();
                m_TinAgent = tinMan.GetComponent<NavMeshAgent>();
            }
            var lion = WorldCast.Get(CastRole.Lion);
            if (lion != null)
            {
                m_Lion = lion;
                m_LionFollower = lion.GetComponent<CompanionFollower>();
                m_LionAgent = lion.GetComponent<NavMeshAgent>();
                var visual = lion.Find("SM_CowardlyLion");
                if (visual != null)
                    m_LionVisual = visual;
            }
            m_Footprints = null;
        }

        void OnDestroy()
        {
            // Left mid-poppies (the map, a reload): never carry the drowsy slow-down into the next scene.
            if (!GamePause.IsPaused)
                Time.timeScale = 1f;
            Shader.SetGlobalVector(k_PoppySleeper, Vector4.zero);
        }

        static readonly int k_PoppySleeper = Shader.PropertyToID("_PoppySleeper");

        /// <summary>Smelling the big bloom (the player's own idea): Toto sneezes.</summary>
        void SniffedPoppy(Interactable spot)
        {
            spot.Interacted -= SniffedPoppy;
            spot.enabled = false;
            StartCoroutine(Sniff());
        }

        IEnumerator Sniff()
        {
            m_Hud.Say(Dorothy, L("ch5_dor_sniff"), 3f);
            yield return new WaitForSeconds(3f);
            m_TotoBark.Bark();
            m_Hud.Say(null, L("ch5_narr_sniff"), 4f);
            if (GameSettings.UnlockAchievement("poppy_sniff"))
                yield return m_Hud.ShowAchievement(UI("ach_poppy_sniff"));
        }

        /// <summary>The poppies' slow-down, never while the pause menu holds time at 0 (it puts back what it found).</summary>
        static void SetTimeScale(float scale)
        {
            if (!GamePause.IsPaused)
                Time.timeScale = scale;
        }

        void Update()
        {
            // Fallen into deep water: back to the bank she came from (the walls keep her out; this is the net).
            if (m_OnRaft || m_Asleep || m_DeepWater == null || !m_Player.enabled)
                return;
            if (m_DeepWater.bounds.Contains(Player.position + Vector3.up * 0.3f))
            {
                m_Player.Teleport(m_BankReturn, Player.rotation);
                AudioDirector.PlayAt("SFX-23", m_BankReturn, 0.4f);
            }
        }

        // ---- The party ----

        void FollowAll()
        {
            m_Toto.Follow(Player);
            if (m_ScarecrowFollower.enabled && m_ScarecrowAgent.enabled)
                m_ScarecrowFollower.Follow(Player);
            m_TinFollower.Follow(Player);
            if (m_LionFollower.enabled && m_LionAgent.enabled)
                m_LionFollower.Follow(Player);
        }

        void StayAll()
        {
            m_Toto.Stay();
            if (m_ScarecrowAgent.enabled)
                m_ScarecrowFollower.Stay();
            if (m_TinAgent.enabled)
                m_TinFollower.Stay();
            if (m_LionAgent.enabled)
                m_LionFollower.Stay();
        }

        static Vector3 Grounded(Vector3 p)
        {
            if (GroundBelow(p, out var height))
                p.y = height;
            return p;
        }

        static void OntoNavMesh(NavMeshAgent agent, Vector3 near)
        {
            agent.enabled = true;
            if (NavMesh.SamplePosition(near, out var hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        /// <summary>Moves a figure straight through points at <paramref name="speed"/>, turning into each leg; feet on the ground if <paramref name="ground"/>.</summary>
        static IEnumerator Glide(Transform who, IList<Vector3> points, float speed, bool ground = true)
        {
            foreach (var target in points)
            {
                while (true)
                {
                    var offset = target - who.position;
                    if (ground)
                        offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    if (offset.magnitude <= step)
                    {
                        who.position = ground ? Grounded(new Vector3(target.x, who.position.y, target.z)) : target;
                        break;
                    }
                    var next = who.position + offset.normalized * step;
                    if (ground)
                        next = Grounded(next);
                    var flat = next - who.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.000001f)
                        who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(flat), 540f * Time.deltaTime);
                    who.position = next;
                    yield return null;
                }
            }
        }

        /// <summary>A figure steps off onto the ground at <paramref name="to"/> and is back on the mesh.</summary>
        IEnumerator Unseat(Transform who, NavMeshAgent agent, Vector3 to, float seconds = 0.5f)
        {
            who.SetParent(m_HomeParents.TryGetValue(who, out var home) ? home : null, true);
            CarriedBy(who, null);
            var from = who.position;
            var fromRot = who.rotation;
            var target = Grounded(to);
            var toRot = Quaternion.Euler(0f, who.eulerAngles.y, 0f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                var p = Vector3.Lerp(from, target, k);
                p.y += 0.3f * Mathf.Sin(Mathf.PI * k);
                who.SetPositionAndRotation(p, Quaternion.Slerp(fromRot, toRot, k));
                yield return null;
            }
            who.SetPositionAndRotation(target, toRot);
            if (agent != null)
                OntoNavMesh(agent, target);
        }

        /// <summary>The Tin Woodman swings his axe: a bow and a chop sound, <paramref name="swings"/> times.</summary>
        IEnumerator Chops(Vector3 at, int swings)
        {
            // The Tripo Tin Woodman swings his axe (his downward chop), so what the pages say he does
            // (raising his axe at the wildcat, chopping branches for the truck) is what is seen; the box bows.
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_ChopClip != null && animator != null && animator.avatar != null)
            {
                yield return Face(m_TinMan, at, 0.25f);
                for (int i = 0; i < swings; i++)
                    yield return Chop(animator, at);
                yield break;
            }
            for (int i = 0; i < swings; i++)
            {
                yield return Bow(m_TinMan, 34f, 0.5f);
                AudioDirector.PlayAt("SFX-23", at, 0.8f);
                yield return new WaitForSeconds(0.15f);
            }
        }

        // ---- 5-1 ----

        /// <summary>He walks to the tree she chose, chops, it tips and falls away from the road, and a log is added to the raft.</summary>
        IEnumerator FellTree(Interactable which)
        {
            int index = System.Array.IndexOf(m_ChopTrees, which);
            if (index < 0)
                yield break;
            var tree = m_RaftTrees[index];
            StayAll();
            m_TinFollower.MoveTo(m_ChopStands[index].position, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 8f);
            m_TinFollower.Stay();
            yield return Face(m_TinMan, tree.position, 0.3f);
            yield return Face(Player, tree.position, 0.3f);
            if (index == 0)
                yield return Conversation((TinMan, L("ch5_tin_002")));
            yield return Chops(tree.position, 3);
            yield return TreeComesDown(index);
            FollowAll();
        }

        /// <summary>The tree tips over away from the road and the river, and its logs appear on the raft.</summary>
        IEnumerator TreeComesDown(int index)
        {
            var tree = m_RaftTrees[index];
            // Away from the road and the river: it tips over the far side and crashes down.
            var away = tree.position - new Vector3(m_Raft.position.x, tree.position.y, tree.position.z);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
            var axis = Vector3.Cross(Vector3.up, away);
            var baseRot = tree.rotation;
            const float seconds = 1.3f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float e = (t / seconds) * (t / seconds);
                tree.rotation = Quaternion.AngleAxis(-88f * e, axis) * baseRot;
                yield return null;
            }
            tree.rotation = Quaternion.AngleAxis(-88f, axis) * baseRot;
            AudioDirector.PlayAt("SFX-23", tree.position + away * 3f, 1f);
            if (m_RaftTreeTrunks[index] != null)
                m_RaftTreeTrunks[index].enabled = false;
            yield return new WaitForSeconds(0.5f);
            // He trims it and carries it down to the water: it goes in a little smoke; the raft comes when all three are down.
            PuffOfSmoke(tree.position + away * 3f);
            yield return new WaitForSeconds(0.25f);
            tree.gameObject.SetActive(false);
            if (index == 1)
                yield return Musing(4f, (Scarecrow, L("ch5_sc_002")));
        }

        // ---- 5-1, played as the Tin Woodman ----

        Transform CameraTarget => Player.Find("CameraTarget");

        /// <summary>
        /// The player becomes the Tin Woodman (the user, 2026-10-28: "we are the Tin Woodman, let us chop"):
        /// under a short dark, Dorothy's body is left standing where she was (Toto stays by her), her
        /// controller goes to where the Tin Woodman stood and wears his model, axe in hand; the walking
        /// figure of him is put away. The camera stays the player's and rises to his eye height.
        /// </summary>
        IEnumerator BecomeTin()
        {
            SetPlayerControl(false);
            StayAll();
            yield return m_Hud.FadeTo(1f, 0.45f);
            // Whichever body she is wearing: on the big map Oz's dress is "BodyOz" and "Body" is the hidden Kansas one (N-134, N-135).
            var inOz = Player.Find("BodyOz");
            m_DorothyBody = inOz != null && inOz.gameObject.activeSelf ? inOz : Player.Find("Body");
            if (m_DorothyBody != null)
            {
                if (m_DorothyBody.TryGetComponent<Animator>(out var dorothy))
                    dorothy.SetFloat("Speed", 0f);
                m_DorothyBody.SetParent(m_HomeParents[Player], true);
                LeaveBodyStanding(m_DorothyBody);
            }
            // He starts clear of her, and can't walk through her afterwards (the iron rule, N-134).
            var stand = m_DorothyBody != null ? ClearOf(m_TinMan.position, m_DorothyBody.position, 1f) : m_TinMan.position;
            var facing = m_TinMan.rotation;
            m_TinAgent.enabled = false;
            m_TinMan.gameObject.SetActive(false);
            m_Player.Teleport(stand, facing);
            m_TinBody.transform.SetParent(Player, false);
            m_TinBody.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            m_TinBody.SetActive(true);
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var walk))
                walk.Configure(m_TinBody.GetComponent<Animator>());
            if (CameraTarget != null)
                CameraTarget.localPosition = new Vector3(0f, 1.65f, 0f);
            if (m_DorothyBody != null)
                m_Toto.Follow(m_DorothyBody);
            yield return m_Hud.FadeTo(0f, 0.45f);
            m_Hud.Say(null, L("ch5_narr_be_tin"), 4f);
            SetPlayerControl(true);
        }

        /// <summary>The trees are down: under a short dark he is himself again beside the raft and she is back in her own body.</summary>
        IEnumerator BecomeDorothy()
        {
            SetPlayerControl(false);
            yield return m_Hud.FadeTo(1f, 0.45f);
            var stand = Player.position;
            var facing = Player.rotation;
            m_TinBody.SetActive(false);
            if (m_DorothyBody != null)
            {
                PickBodyUp(m_DorothyBody);
                stand = ClearOf(stand, m_DorothyBody.position, 1f);
                m_Player.Teleport(Grounded(m_DorothyBody.position), Quaternion.Euler(0f, m_DorothyBody.eulerAngles.y, 0f));
                m_DorothyBody.SetParent(Player, false);
                m_DorothyBody.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (m_Player.TryGetComponent<HumanoidAnimator>(out var walk))
                    walk.Configure(m_DorothyBody.GetComponent<Animator>());
            }
            if (CameraTarget != null)
                CameraTarget.localPosition = new Vector3(0f, 1.35f, 0f);
            m_TinMan.SetPositionAndRotation(stand, facing);
            m_TinMan.gameObject.SetActive(true);
            OntoNavMesh(m_TinAgent, stand);
            yield return m_Hud.FadeTo(0f, 0.45f);
        }

        /// <summary>The player, as the Tin Woodman, fells the tree they chose: three chops, and down it comes.</summary>
        IEnumerator ChopAsTin(Interactable which)
        {
            int index = System.Array.IndexOf(m_ChopTrees, which);
            if (index < 0)
                yield break;
            var tree = m_RaftTrees[index];
            // F reaches 3.2 m, his axe 1.13 m: he walks up to the trunk first, so the blade lands on it (N-56). Held only for the chopping.
            SetPlayerControl(false);
            yield return WalkUpToTree(index);
            yield return Face(Player, tree.position, 0.3f);
            if (index == 0)
                m_Hud.Say(TinMan, L("ch5_tin_002"), 3f);
            var animator = m_TinBody.GetComponent<Animator>();
            for (int i = 0; i < 3; i++)
                yield return Chop(animator, tree.position);
            SetPlayerControl(true);
            yield return TreeComesDown(index);
        }

        /// <summary>On his own feet to the trunk's radius plus 0.9 m from the tree's middle, from wherever she pressed F.</summary>
        IEnumerator WalkUpToTree(int index)
        {
            var tree = m_RaftTrees[index].position;
            float radius = m_RaftTreeTrunks[index] is CapsuleCollider trunk ? trunk.radius * trunk.transform.lossyScale.x : 0.25f;
            var away = Vector3.ProjectOnPlane(Player.position - tree, Vector3.up);
            if (away.magnitude <= radius + 0.9f)
                yield break;
            m_Player.enabled = false;
            var body = m_Player.GetComponent<CharacterController>();
            body.enabled = false;
            yield return Glide(Player, new[] { Grounded(tree + away.normalized * (radius + 0.9f)) }, 1.6f);
            body.enabled = true;
            m_Player.enabled = true;
        }

        /// <summary>Where in the clip the blade lands (as Chapter 4 sampled it) and how fast it plays.</summary>
        const float k_ChopHit = 0.40f, k_ChopSpeed = 1.25f;

        /// <summary>
        /// One downward chop: the clip mixed over his own controller in a graph of its own (faded in and out
        /// over 0.15 s), as in Chapter 4; the chop sound lands with the blade.
        /// </summary>
        IEnumerator Chop(Animator animator, Vector3 at)
        {
            var graph = PlayableGraph.Create("TinChop");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Chop", animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var own = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            own.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(graph, m_ChopClip);
            clip.SetApplyFootIK(true);
            clip.SetSpeed(k_ChopSpeed);
            graph.Connect(own, 0, mixer, 0);
            graph.Connect(clip, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
            float length = m_ChopClip.length / k_ChopSpeed;
            const float fade = 0.15f;
            bool hit = false;
            for (float t = 0f; t < length; t += Time.deltaTime)
            {
                float w = Mathf.Clamp01(Mathf.Min(t, length - t) / fade);
                mixer.SetInputWeight(0, 1f - w);
                mixer.SetInputWeight(1, w);
                if (!hit && t >= length * k_ChopHit)
                {
                    hit = true;
                    AudioDirector.PlayAt("SFX-23", at, 0.8f);
                }
                yield return null;
            }
            graph.Destroy();
        }

        /// <summary>The raft lies ready at the water's edge (book VIII: "lashed together with wooden pins").</summary>
        IEnumerator RaftIsReady()
        {
            // She is herself again and walks where she likes, and they all come with her (the user, N-59, D-6).
            SetPlayerControl(true);
            FollowAll();
            // All of it at once, when all three trees are down (the user, N-42).
            PuffOfSmoke(m_Raft.position + Vector3.up * 0.3f);
            AudioDirector.PlayAt("SFX-25", m_Raft.position, 0.5f);
            yield return new WaitForSeconds(0.25f);
            m_Raft.gameObject.SetActive(true);
            yield return Musing(4.5f, (TinMan, L("ch5_tin_003")), (Dorothy, L("ch5_dor_002")));
        }

        // ---- 5-2 ----

        void PuffOfSmoke(Vector3 at)
        {
            if (m_Smoke == null)
                return;
            m_Smoke.transform.position = at;
            m_Smoke.Play();
            AudioDirector.PlayAt("SFX-34_vanish_a", at, 0.45f);
        }

        /// <summary>The raft moves through points, bobbing a little on the water and slowly turning its bow the way it is going.</summary>
        IEnumerator RaftAlong(IList<Transform> points, float speed, float turnDegrees = 25f)
        {
            float bob = 0f;
            foreach (var point in points)
            {
                var target = point.position;
                while (true)
                {
                    var offset = target - m_Raft.position;
                    offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    bob += Time.deltaTime;
                    float y = target.y + 0.04f * Mathf.Sin(bob * 2.2f);
                    if (offset.magnitude <= step)
                    {
                        m_Raft.position = new Vector3(target.x, y, target.z);
                        break;
                    }
                    var next = m_Raft.position + offset.normalized * step;
                    next.y = y;
                    m_Raft.SetPositionAndRotation(next, Quaternion.RotateTowards(m_Raft.rotation, Quaternion.LookRotation(offset), turnDegrees * Time.deltaTime));
                    // Her controller walks on the deck's collider, which must be where the raft is.
                    Physics.SyncTransforms();
                    yield return null;
                }
            }
        }

        /// <summary>A pole in a hand: shown, held upright, dipping into the water with each push.</summary>
        IEnumerator Poling(Transform pole, Transform holder, float side, float seconds)
        {
            pole.gameObject.SetActive(true);
            pole.SetParent(holder, true);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                pole.position = holder.position + holder.right * side * 0.65f + Vector3.up * Mathf.Lerp(-1.4f, -0.7f, k);
                pole.rotation = holder.rotation * Quaternion.Euler(Mathf.Lerp(-18f, 12f, k), 0f, 0f);
                yield return null;
            }
        }

        /// <summary>What a figure stands on while it moves: his legs answer to how he moves on it (N-60).</summary>
        static void CarriedBy(Transform who, Transform carrier)
        {
            // On the figure or on its model under it, whichever drives its legs (N-172: the Lion's BeastGait walked all the way down the river).
            foreach (var dog in who.GetComponentsInChildren<CompanionAnimator>())
                dog.Carrier = carrier;
            foreach (var person in who.GetComponentsInChildren<HumanoidAnimator>())
                person.Carrier = carrier;
            foreach (var beast in who.GetComponentsInChildren<BeastGait>())
                beast.Carrier = carrier;
        }

        /// <summary>
        /// A companion comes to the raft: on his own feet to the bank behind it, however far off he was (the user, D-7: no
        /// flying over), then up over the stern to his place. If the mesh fails him he still goes the rest of the way at a run.
        /// </summary>
        IEnumerator RunAboard(Transform who, CompanionFollower follower, NavMeshAgent agent, Transform seat, int turn, float waitBack)
        {
            var stern = m_Raft.TransformPoint(seat.localPosition.x * 0.6f, 0.4f, -3f);
            var bank = Grounded(stern + m_Raft.forward * -waitBack);
            follower.MoveTo(bank, true);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, 25f);
            follower.Stay();
            // One at a time up over the stern (N-101).
            yield return new WaitUntil(() => m_BoardingTurn == turn);
            agent.enabled = false;
            yield return GlideClear(who, new[] { stern, seat.position }, 3.4f);
            who.SetParent(seat, true);
            who.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            CarriedBy(who, m_Raft);
            m_BoardingTurn++;
        }

        /// <summary>
        /// She runs up onto the deck to her place and waits there till the others are in theirs; then it is hers to walk about on
        /// (the user, N-60: smaller steps, the low walls round it keep her out of the water; TheCrossing lets her go). The raft
        /// carries her with it. The deep-water net is off while she is aboard.
        /// </summary>
        IEnumerator StepAboard(Transform seat)
        {
            m_OnRaft = true;
            SetPlayerControl(false);
            m_Player.enabled = false;
            var body = m_Player.GetComponent<CharacterController>();
            body.enabled = false;
            yield return GlideClear(Player, new[] { seat.position }, 3.4f);
            Player.SetParent(m_Raft, true);
            foreach (var rail in m_RaftRails)
                rail.enabled = true;
            body.enabled = true;
            m_Player.enabled = true;
        }

        // ---- Nobody goes through anybody (the user's iron rule, N-101) ----

        /// <summary>A figure's place on the ground: round, or for the Lion long, along his body.</summary>
        readonly struct Footprint
        {
            public readonly Transform Who;
            public readonly float Radius, HalfLength, Ahead;

            public Footprint(Transform who, float radius, float halfLength = 0f, float ahead = 0f)
            {
                Who = who;
                Radius = radius;
                HalfLength = halfLength;
                Ahead = ahead;
            }

            public void Ends(Vector3 at, Quaternion turn, out Vector3 a, out Vector3 b)
            {
                var along = turn * Vector3.forward;
                along.y = 0f;
                at.y = 0f;
                a = at + along * (Ahead - HalfLength);
                b = at + along * (Ahead + HalfLength);
            }
        }

        Footprint[] m_Footprints;

        Footprint[] Footprints => m_Footprints ??= new[]
        {
            new Footprint(Player, 0.3f),
            new Footprint(m_Toto.transform, 0.24f),
            new Footprint(m_Scarecrow, 0.3f),
            new Footprint(m_TinMan, 0.32f),
            new Footprint(m_Lion, 0.55f, 0.75f, 0.1f),
        };

        Footprint FootprintOf(Transform who)
        {
            foreach (var one in Footprints)
                if (one.Who == who)
                    return one;
            return new Footprint(who, 0.3f);
        }

        static float SegmentToPoint(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a;
            float k = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(a + ab * k, p);
        }

        /// <summary>The clear ground between two figures; below 0 they overlap. The Lion is the only long one, so one end of the pair is always a point.</summary>
        static float Gap(Footprint one, Vector3 oneAt, Quaternion oneTurn, Footprint other, Vector3 otherAt, Quaternion otherTurn)
        {
            one.Ends(oneAt, oneTurn, out var a1, out var b1);
            other.Ends(otherAt, otherTurn, out var a2, out var b2);
            float between = one.HalfLength > 0f ? SegmentToPoint(a1, b1, a2) : SegmentToPoint(a2, b2, a1);
            return between - one.Radius - other.Radius;
        }

        /// <summary>Would this figure, standing here, stand in anyone? Someone far above or below (the Scarecrow on his pole) is not in the way.</summary>
        bool Blocked(Footprint self, Vector3 at, Quaternion turn, out Footprint by)
        {
            foreach (var other in Footprints)
            {
                if (other.Who == self.Who || !other.Who.gameObject.activeInHierarchy || Mathf.Abs(other.Who.position.y - at.y) > 1.2f)
                    continue;
                if (Gap(self, at, turn, other, other.Who.position, other.Who.rotation) < 0.04f)
                {
                    by = other;
                    return true;
                }
            }
            by = default;
            return false;
        }

        /// <summary>The way from here to there, with a step aside round anyone standing on the straight line.</summary>
        List<Vector3> RouteAround(Footprint self, Vector3 from, Vector3 to)
        {
            var route = new List<Vector3> { to };
            for (int tries = 0; tries < 4; tries++)
            {
                var next = route[0];
                var flat = Vector3.ProjectOnPlane(next - from, Vector3.up);
                float length = flat.magnitude;
                if (length < 0.05f)
                    break;
                bool hit = false;
                for (float d = 0.2f; d < length + 0.01f && !hit; d += 0.2f)
                {
                    var at = Vector3.Lerp(from, next, Mathf.Clamp01(d / length));
                    if (!Blocked(self, at, Quaternion.LookRotation(flat), out var by))
                        continue;
                    hit = true;
                    var side = Vector3.Cross(Vector3.up, flat / length);
                    if (Vector3.Dot(side, at - by.Who.position) < 0f)
                        side = -side;
                    var round = by.Who.position + side * (self.Radius + self.HalfLength + by.Radius + by.HalfLength + 0.25f);
                    round.y = at.y;
                    route.Insert(0, round);
                }
                if (!hit)
                    break;
            }
            return route;
        }

        /// <summary>
        /// Moves a figure through points as <see cref="Glide"/> does, but never into anyone: round whoever stands in the way, and if
        /// someone steps into it he waits for them. After a long wait he stops where he is; he still never walks through.
        /// </summary>
        IEnumerator GlideClear(Transform who, IList<Vector3> points, float speed, bool ground = false)
        {
            var self = FootprintOf(who);
            float waited = 0f;
            foreach (var point in points)
            {
                var route = RouteAround(self, who.position, point);
                while (route.Count > 0)
                {
                    var target = route[0];
                    var offset = target - who.position;
                    if (ground)
                        offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    bool last = offset.magnitude <= step;
                    var next = last ? target : who.position + offset.normalized * step;
                    if (ground)
                        next = Grounded(next);
                    var flat = Vector3.ProjectOnPlane(next - who.position, Vector3.up);
                    var turn = flat.sqrMagnitude > 1e-6f ? Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(flat), 360f * Time.deltaTime) : who.rotation;
                    if (Blocked(self, next, turn, out _))
                    {
                        if ((waited += Time.deltaTime) > 12f)
                            yield break;
                        // Stood still for a moment: look for a way round from here.
                        if (Mathf.Repeat(waited, 0.6f) < Time.deltaTime)
                            route = RouteAround(self, who.position, route[route.Count - 1]);
                        yield return null;
                        continue;
                    }
                    who.SetPositionAndRotation(next, turn);
                    if (last)
                        route.RemoveAt(0);
                    yield return null;
                }
            }
        }

        /// <summary>Her CharacterController stops at them aboard: on land she walks through and they step aside (CompanionFollower.ClipHerStep), on a deck no one can.</summary>
        void SetHerSolid(bool solid)
        {
            if (!m_Player.TryGetComponent<Collider>(out var her))
                return;
            foreach (var one in Footprints)
            {
                if (one.Who == Player)
                    continue;
                foreach (var collider in one.Who.GetComponentsInChildren<Collider>(true))
                    if (!collider.isTrigger)
                        Physics.IgnoreCollision(her, collider, !solid);
            }
        }

        /// <summary>
        /// The hard check while anyone is aboard: should any two ever overlap, she is put out of it the same frame and anyone else is reported, so it can never pass unseen.
        /// </summary>
        IEnumerator NoOneThroughAnyone()
        {
            var reported = new HashSet<(Transform, Transform)>();
            var body = m_Player.GetComponent<CharacterController>();
            while (m_WatchingDeck)
            {
                var all = Footprints;
                for (int i = 0; i < all.Length; i++)
                    for (int j = i + 1; j < all.Length; j++)
                    {
                        var a = all[i].Who;
                        var b = all[j].Who;
                        if (!a.gameObject.activeInHierarchy || !b.gameObject.activeInHierarchy || Mathf.Abs(a.position.y - b.position.y) > 1.2f)
                            continue;
                        float gap = Gap(all[i], a.position, a.rotation, all[j], b.position, b.rotation);
                        if (gap >= -0.02f)
                            continue;
                        if (a == Player && body.enabled)
                        {
                            all[j].Ends(b.position, b.rotation, out var e1, out var e2);
                            var ab = e2 - e1;
                            var her = new Vector3(a.position.x, 0f, a.position.z);
                            float k = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(her - e1, ab) / ab.sqrMagnitude) : 0f;
                            var push = her - (e1 + ab * k);
                            body.Move((push.sqrMagnitude > 1e-6f ? push.normalized : -a.forward) * -gap);
                        }
                        else if (reported.Add((a, b)))
                            Debug.LogError($"[YBR] N-101: {a.name} and {b.name} overlap by {-gap:F2} m on the crossing");
                    }
                yield return null;
            }
        }

        /// <summary>She is walked out of a circle the system needs (the Lion turning to go over the stern): a few steps, and it is only ever when she stands in it.</summary>
        IEnumerator StepHerClear(Vector3 centre, float radius)
        {
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                var out_ = Vector3.ProjectOnPlane(Player.position - centre, Vector3.up);
                if (out_.magnitude >= radius)
                    break;
                // Forward along the deck, the way there is room.
                m_Player.StoryDirection = (out_.normalized + m_Raft.forward).normalized;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
        }

        /// <summary>
        /// She steps aboard and is held till all are in their places (one at a time, over the stern, so no one meets anyone), then walks about
        /// as she likes (the camera always hers); no one else moves on the deck again. The Scarecrow and the Tin Woodman pole north; midstream
        /// the current takes the raft, the Scarecrow's pole sticks in the mud and he is left hanging on it (book VIII), the raft drifts east;
        /// the Lion offers to swim.
        /// </summary>
        IEnumerator TheCrossing()
        {
            StayAll();
            m_RiverWallSouth.SetActive(false);
            m_RiverWallNorth.SetActive(false);
            m_WatchingDeck = true;
            StartCoroutine(NoOneThroughAnyone());
            yield return StepAboard(m_RaftSeats[0]);
            m_BoardingTurn = 0;
            var coming = new[]
            {
                StartCoroutine(RunAboard(m_Toto.transform, m_Toto, m_Toto.Agent, m_RaftSeats[1], 0, 1.6f)),
                StartCoroutine(RunAboard(m_Scarecrow, m_ScarecrowFollower, m_ScarecrowAgent, m_RaftSeats[2], 1, 1.6f)),
                StartCoroutine(RunAboard(m_TinMan, m_TinFollower, m_TinAgent, m_RaftSeats[3], 2, 1.6f)),
                StartCoroutine(RunAboard(m_Lion, m_LionFollower, m_LionAgent, m_RaftSeats[4], 3, 3.2f)),
            };
            yield return Musing(4f, (Scarecrow, L("ch5_sc_003")), (Lion, L("ch5_lion_001")));
            foreach (var one in coming)
                yield return one;
            m_LionFollower.enabled = false;
            SetHerSolid(true);
            m_Player.SpeedMultiplier = 0.6f;
            SetPlayerControl(true);

            // Poling across: both poles dip, the raft slides north.
            var polingScarecrow = StartCoroutine(Poling(m_PoleScarecrow, m_Scarecrow, -1f, 7.5f));
            var polingTin = StartCoroutine(Poling(m_PoleTin, m_TinMan, 1f, 60f));
            yield return RaftAlong(m_RaftRoute, 1.2f);
            yield return polingScarecrow;
            // The pole sticks fast in the mud; he hangs on it while the raft goes on without him.
            m_PoleScarecrow.SetParent(m_HomeParents[m_Scarecrow], true);
            m_PoleScarecrow.SetPositionAndRotation(m_PoleStuck.position, Quaternion.Euler(-8f, 0f, 6f));
            // He clings to its top by one arm (book VIII), looking after the raft, his legs loose over the water.
            m_Scarecrow.SetParent(m_HomeParents[m_Scarecrow], true);
            CarriedBy(m_Scarecrow, null);
            m_PoleGrip = new GameObject("PoleGrip").transform;
            m_PoleGrip.SetParent(m_PoleScarecrow, false);
            m_PoleGrip.localPosition = new Vector3(0f, 3.8f, -0.05f);
            m_Scarecrow.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(m_Raft.position - m_Scarecrow.position, Vector3.up));
            HangOf(m_Scarecrow).Begin(m_PoleGrip);
            AudioDirector.PlayAt("SFX-23", m_PoleStuck.position, 0.5f);
            var drifting = StartCoroutine(RaftAlong(m_RaftDrift, 2.6f));
            // Everyone aboard looks back at him, and the view goes to him for a second (N-173).
            m_LookingBack = true;
            var lookingBack = StartCoroutine(LookBackAtHim());
            StartCoroutine(ViewToHim());
            yield return Musing(4.5f, (Scarecrow, L("ch5_sc_004")), (Dorothy, L("ch5_dor_003")));
            m_LookingBack = false;
            yield return lookingBack;
            SetPlayerControl(false);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_drift"));
            SetPlayerControl(true);
            yield return Musing(4.5f, (TinMan, L("ch5_tin_004")), (Dorothy, L("ch5_dor_004")), (Lion, L("ch5_lion_002")), (Lion, L("ch5_lion_003")));
            StopCoroutine(polingTin);
            m_PoleTin.gameObject.SetActive(false);
            yield return drifting;
            // Over the stern and into the water behind it, facing the way it must go.
            // He turns where he stands, so she is held a moment and out of the way of it.
            SetPlayerControl(false);
            yield return StepHerClear(m_Lion.position, 1.75f);
            CarriedBy(m_Lion, null);
            m_Lion.SetParent(m_HomeParents[m_Lion], true);
            yield return GlideClear(m_Lion, new[] { m_Raft.TransformPoint(0f, 0.4f, -3.9f), m_LionPush.position }, 3f);
            m_Lion.SetParent(m_LionPush, true);
            CarriedBy(m_Lion, m_LionPush);      // He stands and is carried; it was the raft's speed that made his legs run (N-160).
            StartCoroutine(LionSwaysWithTheWater());
            m_Lion.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            AudioDirector.PlayAt("SFX-23", m_LionPush.position, 0.9f);
            SetPlayerControl(true);
            yield return Musing(4f, (Lion, L("ch5_lion_012")));
        }

        /// <summary>
        /// The Scarecrow is left on his pole (N-173, the user, 2026-11-06): Toto, the Tin Woodman and the Lion turn where they are on the raft
        /// to look back at him, and Dorothy's head goes to him, while he and she speak; then they turn to the bow again. The deck's
        /// watcher keeps her out of the Lion as he comes round (his footprint stays inside the rails at any heading from his seat).
        /// </summary>
        IEnumerator LookBackAtHim()
        {
            var aboard = new[] { m_Toto.transform, m_TinMan, m_Lion };
            var him = TalkFacing.Of(m_Scarecrow).EyePoint;
            while (m_LookingBack)
            {
                foreach (var who in aboard)
                {
                    var to = Vector3.ProjectOnPlane(him - who.position, Vector3.up);
                    if (to.sqrMagnitude > 0.01f)
                        who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(to), k_LookBackTurn * Time.deltaTime);
                    TalkFacing.Of(who).Attend(him);
                }
                TalkFacing.Of(Player).Attend(him);
                yield return null;
            }
            foreach (var who in aboard)
                TalkFacing.Of(who).EndAttend();
            TalkFacing.Of(Player).EndAttend();
            // Each back to facing the bow on his place (their seats face it).
            for (bool turning = true; turning; )
            {
                turning = false;
                foreach (var who in aboard)
                {
                    who.localRotation = Quaternion.RotateTowards(who.localRotation, Quaternion.identity, k_LookBackTurn * Time.deltaTime);
                    turning |= Quaternion.Angle(who.localRotation, Quaternion.identity) > 0.5f;
                }
                yield return null;
            }
        }

        const float k_LookBackTurn = 120f;      // degrees a second: a turn on the spot, not a spin

        /// <summary>
        /// The one place the view is turned for the player (N-173, the user's own exception): a smooth second round to the Scarecrow, then
        /// it is theirs again at once. Nothing holds it after.
        /// </summary>
        IEnumerator ViewToHim()
        {
            bool could = m_Look.LookEnabled;
            m_Look.LookEnabled = false;
            yield return m_Look.LookToward(Player.position + Vector3.up * 1.4f, TalkFacing.Of(m_Scarecrow).EyePoint, 1f);
            m_Look.LookEnabled = could;
        }

        /// <summary>While he pushes he only leans a little with the river, and rocks.</summary>
        IEnumerator LionSwaysWithTheWater()
        {
            m_LionPushing = true;
            for (float t = 0f; m_LionPushing; t += Time.deltaTime)
            {
                m_LionVisual.localRotation = Quaternion.Euler(1.4f * Mathf.Sin(t * 0.9f), 0f, 1.8f * Mathf.Sin(t * 0.7f + 1f));
                yield return null;
            }
            m_LionVisual.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// The Lion swims behind the raft and pushes it with his head and chest (the user, N-46; the book has them hold his
        /// tail) for the north bank. She stands aboard and looks where she likes; everyone steps ashore far downstream, and
        /// the Scarecrow is left midstream.
        /// </summary>
        IEnumerator ThePush()
        {
            yield return RaftAlong(m_RaftTow, 1.7f, 40f);
            AudioDirector.PlayAt("SFX-23", m_Raft.position, 0.5f);
            // Ashore: one at a time over the bow and up the bank, she held till it is her turn, the walls back.
            var landing = m_Landing.position;
            SetPlayerControl(false);
            yield return new WaitForSeconds(0.2f);       // her last step on the deck
            SetHerSolid(false);
            yield return ComeAshore(m_Toto.transform, m_Toto.Agent, landing + new Vector3(1.0f, 0f, 0.5f));
            yield return ComeAshore(m_TinMan, m_TinAgent, landing + new Vector3(2.4f, 0f, 1.6f));
            yield return StepAshore(landing);
            m_RiverWallSouth.SetActive(true);
            m_RiverWallNorth.SetActive(true);
            m_LionPushing = false;
            CarriedBy(m_Lion, null);
            // The Lion swims round the raft, climbs out and shakes the water off.
            m_Lion.SetParent(m_HomeParents[m_Lion], true);
            var round = m_Raft.position + m_Raft.right * 3.6f;
            round.y = m_Lion.position.y;
            yield return GlideClear(m_Lion, new[] { round, round + m_Raft.forward * 4f }, 2.5f);
            yield return GlideClear(m_Lion, new[] { Grounded(landing + new Vector3(5.2f, 0f, 1.2f)) }, 2.5f);
            m_WatchingDeck = false;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                m_LionVisual.localRotation = Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(t * 40f));
                yield return null;
            }
            m_LionVisual.localRotation = Quaternion.identity;
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            FollowAll();
            yield return Musing(4.5f, (Dorothy, L("ch5_dor_005")), (TinMan, L("ch5_tin_005")));
        }

        /// <summary>A companion off the deck by the bow to his place on the bank, and on the mesh again.</summary>
        IEnumerator ComeAshore(Transform who, NavMeshAgent agent, Vector3 to)
        {
            who.SetParent(m_HomeParents.TryGetValue(who, out var home) ? home : null, true);
            CarriedBy(who, null);
            var bow = m_Raft.TransformPoint(Mathf.Clamp(m_Raft.InverseTransformPoint(who.position).x, -1.8f, 1.8f), 0.4f, 3.5f);
            yield return GlideClear(who, new[] { bow, Grounded(to) }, 4f);
            who.rotation = Quaternion.Euler(0f, who.eulerAngles.y, 0f);
            if (agent != null)
                OntoNavMesh(agent, who.position);
        }

        /// <summary>She runs off the bow and up the bank, wherever on the deck she was; hers again the moment she lands.</summary>
        IEnumerator StepAshore(Vector3 landing)
        {
            SetPlayerControl(false);
            m_Player.enabled = false;
            var body = m_Player.GetComponent<CharacterController>();
            body.enabled = false;
            foreach (var rail in m_RaftRails)
                rail.enabled = false;
            Player.SetParent(m_HomeParents.TryGetValue(Player, out var home) ? home : null, true);
            var ashore = Grounded(landing);
            yield return GlideClear(Player, new[] { ashore }, 4f);
            body.enabled = true;
            m_Player.enabled = true;
            m_Player.SpeedMultiplier = 1f;
            m_OnRaft = false;
            m_BankReturn = ashore;
            SetPlayerControl(true);
        }

        // ---- 5-3 ----

        /// <summary>
        /// A stork flies down to the bank, hears who is on the pole, lifts the Scarecrow off it and sets him down beside them
        /// (book VIII), and flies on. The one place the player's view is taken (the user, N-103, N-104; everywhere else it is
        /// theirs): from the moment she is seen it follows her down the sky till she lands, and stays on her while they talk.
        /// The keys are held from then till the Scarecrow is back, and she is run over to them by the story, so the walk toward
        /// the road starts only when it should.
        /// </summary>
        IEnumerator TheStork()
        {
            SetPlayerControl(false);
            StayAll();
            var bank = m_StorkDrop.position;
            m_Stork.gameObject.SetActive(true);
            // Down in front of her, along the bank to the west, and never out on the water's slope.
            var perch = Player.position + Vector3.left * 5.5f;
            perch.z = Mathf.Max(perch.z, m_Landing.position.z);
            perch = Grounded(perch);
            var comeFrom = new Vector3(perch.x - 12f, perch.y + 26f, perch.z + 34f);
            m_Stork.SetPositionAndRotation(comeFrom, Quaternion.LookRotation(Vector3.ProjectOnPlane(perch - comeFrom, Vector3.up)));
            LockView(m_Stork);
            var watching = StartCoroutine(KeepFacing(Player, m_Stork));
            // In over the field in a long descending curve, a few beats and a glide, rearing up to land.
            yield return m_StorkFlight.Fly(perch, 2.5f, 7.5f, false, true);
            StopCoroutine(watching);
            yield return Face(m_Stork, Player.position, 0.3f);
            yield return RunHerTo(perch + Vector3.ProjectOnPlane(Player.position - perch, Vector3.up).normalized * 2.2f);
            yield return Face(Player, m_Stork.position, 0.25f);
            yield return Conversation((Stork, L("ch5_stork_001")), (Dorothy, L("ch5_dor_007")), (Stork, L("ch5_stork_002")), (Dorothy, L("ch5_dor_008")),
                (Stork, L("ch5_stork_003")), (Dorothy, L("ch5_dor_008b")), (Stork, L("ch5_stork_004")));
            yield return ReleaseView();
            // Up off the bank and out to the pole; she hangs over him, takes him by the arm (book VIII) and labours
            // back, legs down, beating hard with no glide, his legs trailing, and lets him down on the bank.
            var pole = m_PoleGrip.position;
            yield return m_StorkFlight.Fly(pole + (m_Stork.position - m_StorkGrip.position), 2.2f, 7f, true, false);
            yield return m_StorkFlight.Hover(0.5f);
            var hang = HangOf(m_Scarecrow);
            hang.Regrip(m_StorkGrip);
            AudioDirector.PlayAt("SFX-23", pole, 0.4f);
            yield return m_StorkFlight.Hover(0.45f);
            yield return m_StorkFlight.Fly(Grounded(bank) + Vector3.up * 1.8f, 3.2f, 5.5f, false, false, true);
            yield return m_StorkFlight.Hover(0.4f);
            hang.End();
            yield return Unseat(m_Scarecrow, m_ScarecrowAgent, bank, 0.6f);
            // Then she comes down beside them for her word, and Dorothy runs over to them.
            yield return m_StorkFlight.Fly(Grounded(bank + new Vector3(2.4f, 0f, 1.4f)), 0.6f, 3.5f, false, true);
            yield return Face(m_Stork, m_Scarecrow.position, 0.3f);
            yield return RunHerTo(bank + new Vector3(1.6f, 0f, -0.5f));
            LockView(m_Stork);
            yield return Conversation((Scarecrow, L("ch5_sc_005")), (Stork, L("ch5_stork_005")));
            yield return ReleaseView();
            StartCoroutine(StorkLeaves(bank));
            yield return Conversation((Scarecrow, L("ch5_sc_005b")));
            FollowAll();
            m_Player.SpeedMultiplier = 1f;
            SetPlayerControl(true);
        }

        /// <summary>The story runs her to a spot (held, her own legs and collider); a little short of it if someone stands there.</summary>
        IEnumerator RunHerTo(Vector3 spot, float within = 0.25f, float giveUpAfter = 9f)
        {
            float speed = m_Player.SpeedMultiplier;
            m_Player.SpeedMultiplier = 1.6f;
            float closest = float.MaxValue, stuck = 0f;
            for (float t = 0f; t < giveUpAfter; t += Time.deltaTime)
            {
                var to = Vector3.ProjectOnPlane(spot - Player.position, Vector3.up);
                float distance = to.magnitude;
                if (distance <= within)
                    break;
                if (distance < closest - 0.02f)
                {
                    closest = distance;
                    stuck = 0f;
                }
                else if ((stuck += Time.deltaTime) > 0.8f)
                    break;
                m_Player.StoryDirection = to / distance;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
            m_Player.SpeedMultiplier = speed;
        }

        /// <summary>She turns to keep a thing in front of her as it moves (her head goes with her body; the view rises with it).</summary>
        static IEnumerator KeepFacing(Transform who, Transform thing)
        {
            while (true)
            {
                var flat = Vector3.ProjectOnPlane(thing.position - who.position, Vector3.up);
                if (flat.sqrMagnitude > 0.01f)
                    who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(flat), 180f * Time.deltaTime);
                yield return null;
            }
        }

        // ---- The stork's view (N-103): a camera of the director's own, driven here, which starts from wherever the player's view was and goes back to it ----

        CinemachineCamera m_StoryCam;
        Transform m_ViewOn;
        Vector3 m_ViewVelocity;

        void LockView(Transform on)
        {
            if (m_StoryCam == null)
                m_StoryCam = new GameObject("StorkView").AddComponent<CinemachineCamera>();
            var from = Camera.main.transform;
            m_StoryCam.transform.SetPositionAndRotation(from.position, from.rotation);
            m_ViewVelocity = Vector3.zero;
            m_ViewOn = on;
            m_StoryCam.Priority = (int)m_PlayerCamera.Priority + 10;
            m_StoryCam.gameObject.SetActive(true);
        }

        /// <summary>Back to the player's own view, turned the way this one faces and eased over to where theirs stands, so nothing jumps.</summary>
        IEnumerator ReleaseView(float seconds = 0.8f)
        {
            if (m_StoryCam == null || m_ViewOn == null)
                yield break;
            m_ViewOn = null;
            var view = m_StoryCam.transform;
            m_Look.SetYaw(Quaternion.LookRotation(Vector3.ProjectOnPlane(view.forward, Vector3.up)).eulerAngles.y);
            m_Look.LookEnabled = false;
            yield return null;
            var fromAt = view.position;
            var fromTurn = view.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                view.SetPositionAndRotation(Vector3.Lerp(fromAt, m_PlayerCamera.State.GetFinalPosition(), k), Quaternion.Slerp(fromTurn, m_PlayerCamera.State.GetFinalOrientation(), k));
                yield return null;
            }
            m_StoryCam.gameObject.SetActive(false);
            m_Look.LookEnabled = true;
        }

        void LateUpdate()
        {
            if (m_ViewOn == null)
                return;
            // Low, just behind her shoulder, so she stands in the corner of the picture looking up with us. No mouse: the view is the story's here.
            m_Look.LookEnabled = false;
            var view = m_StoryCam.transform;
            var thing = m_ViewOn.position + Vector3.up * 0.5f;
            var eye = Player.position + Vector3.up * 1.2f;
            var flat = Vector3.ProjectOnPlane(thing - eye, Vector3.up);
            flat = flat.sqrMagnitude > 0.01f ? flat.normalized : Player.forward;
            var wanted = eye - flat * 3f + Vector3.Cross(Vector3.up, flat) * 0.9f;
            if (GroundBelow(wanted + Vector3.up * 2f, out var ground))
                wanted.y = Mathf.Max(wanted.y, ground + 0.35f);
            view.position = Vector3.SmoothDamp(view.position, wanted, ref m_ViewVelocity, 0.35f);
            view.rotation = Quaternion.Slerp(view.rotation, Quaternion.LookRotation(thing - view.position), 1f - Mathf.Exp(-Time.deltaTime * 7f));
        }

        IEnumerator StorkLeaves(Vector3 from)
        {
            yield return m_StorkFlight.Fly(from + new Vector3(-50f, 30f, 50f), 10f, 8.5f, true, false);
            m_Stork.gameObject.SetActive(false);
        }

        // ---- 5-4 ----

        void SetDrowsy(float k)
        {
            if (m_Adjustments != null)
            {
                m_Adjustments.postExposure.overrideState = k > 0f || m_RestExposureOwned;
                m_Adjustments.postExposure.value = Mathf.Lerp(m_RestExposure, m_RestExposure - 0.75f, k);
            }
            if (m_Vignette != null)
            {
                m_Vignette.active = k > 0f || m_RestVignetteOwned;
                m_Vignette.color.overrideState = m_Vignette.intensity.overrideState = true;
                m_Vignette.color.value = Color.Lerp(m_RestVignette, new Color(0.5f, 0.08f, 0.06f), k);
                m_Vignette.intensity.value = Mathf.Lerp(m_RestVignetteStrength, 0.5f, k);
            }
            m_Player.SpeedMultiplier = Mathf.Lerp(1f, 0.38f, k);
            Shader.SetGlobalVector(k_PoppySleeper, new Vector4(Player.position.x, Player.position.y, Player.position.z, k));
            SetTimeScale(Mathf.Lerp(1f, 0.82f, k));
        }

        /// <summary>A figure lies down where it stands: tipped over on its side, agent off.</summary>
        IEnumerator LieDown(Transform who, NavMeshAgent agent, float roll, float seconds)
        {
            if (agent != null)
                agent.enabled = false;
            var from = who.rotation;
            var to = Quaternion.Euler(0f, who.eulerAngles.y, 0f) * Quaternion.Euler(0f, 0f, roll);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.rotation = to;
        }

        /// <summary>Lines said over her walk that end at once when the story moves on: a look at the words, not a wait.</summary>
        IEnumerator Murmurs(System.Func<bool> stop, params (LocalizedString speaker, LocalizedString line)[] lines)
        {
            foreach (var (speaker, line) in lines)
            {
                float seconds = 1.6f + (Loc.TextNow(line) ?? Loc.Unread).Length * 0.1f;
                m_Hud.Say(speaker, line, seconds);
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    if (stop())
                        yield break;
                    yield return null;
                }
            }
        }

        /// <summary>How far she walks in the field, whichever way, before she falls: well short of the road from the bank, and no wall anywhere to find a way round (the user, N-104).</summary>
        const float k_WalkBeforeSleep = 21f;

        /// <summary>
        /// The scarlet poppies: as she walks the picture darkens and reddens and her steps slow; Toto drops first, then she falls
        /// (the player keeps control until she does). West brings it on soonest, but any walk or any wait ends the same way,
        /// a long way from the road. A short dark, one line, and she wakes on the green bank.
        /// </summary>
        IEnumerator ThePoppies()
        {
            float fromX = m_DrowsyFrom.position.x, toX = m_DrowsyTo.position.x;
            bool totoDown = false;
            Coroutine totoSleeping = null;
            float deep = 0f;
            float k = 0f;
            float inField = 0f;
            float walked = 0f;
            var last = Player.position;
            bool fallen = false;
            StartCoroutine(Murmurs(() => fallen, (null, L("ch5_narr_poppies_2")), (Dorothy, L("ch5_dor_009")), (Scarecrow, L("ch5_sc_006"))));
            while (true)
            {
                if (!GamePause.IsPaused)
                    inField += Time.unscaledDeltaTime;
                walked += Vector3.ProjectOnPlane(Player.position - last, Vector3.up).magnitude;
                last = Player.position;
                k = Mathf.Max(k, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fromX, toX, Player.position.x)), Mathf.SmoothStep(0f, 1f, walked / k_WalkBeforeSleep), Mathf.Clamp01(inField / 80f));
                SetDrowsy(k);
                if (k > 0.3f && !GamePause.IsPaused)
                    deep += Time.unscaledDeltaTime;
                if (!totoDown && k > 0.45f)
                {
                    totoDown = true;
                    totoSleeping = StartCoroutine(TotoSleeps());
                }
                if (k >= 0.98f || deep > 28f)
                    break;
                yield return null;
            }
            // She sinks down among the flowers.
            fallen = true;
            Unmark(m_WakeSpot);
            SetPlayerControl(false);
            m_Asleep = true;
            StayAll();
            m_Hud.Say(Dorothy, L("ch5_dor_010"), 3f);
            yield return new WaitForSeconds(1.2f);
            // The Lion, told to run for it (book VIII), bounds away for the road.
            m_LionFollower.Stay();
            m_LionFollower.enabled = false;
            m_LionAgent.enabled = false;
            var lionRuns = StartCoroutine(GlideClear(m_Lion, new[] { Grounded(m_WakeLion.position) }, 6f, ground: true));
            yield return m_Hud.FadeTo(1f, 2.2f);
            // The fade runs on unscaled time, so the menu may be open now: wait for it before time comes back.
            yield return new WaitUntil(() => !GamePause.IsPaused);
            SetDrowsy(0f);
            StopCoroutine(lionRuns);
            // Toto may still be on his way to his bed: he wakes beside her, not there.
            if (totoSleeping != null)
                StopCoroutine(totoSleeping);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_sleep"), L("ch5_narr_carry"));
            // Awake on the green bank by the river, friends round her; the Lion lies in the poppies.
            m_Player.Teleport(Grounded(m_WakeSpot.position), Quaternion.Euler(0f, 90f, 0f));
            m_BankReturn = Grounded(m_WakeSpot.position);
            var toto = m_Toto.transform;
            toto.SetPositionAndRotation(Grounded(m_WakeToto.position), Quaternion.Euler(0f, 60f, 0f));
            OntoNavMesh(m_Toto.Agent, toto.position);
            m_Toto.Stay();
            m_Scarecrow.SetPositionAndRotation(Grounded(m_WakeScarecrow.position), Quaternion.LookRotation(Vector3.ProjectOnPlane(Player.position - m_WakeScarecrow.position, Vector3.up)));
            OntoNavMesh(m_ScarecrowAgent, m_Scarecrow.position);
            m_TinMan.SetPositionAndRotation(Grounded(m_WakeTin.position), Quaternion.LookRotation(Vector3.ProjectOnPlane(Player.position - m_WakeTin.position, Vector3.up)));
            OntoNavMesh(m_TinAgent, m_TinMan.position);
            m_Lion.SetPositionAndRotation(Grounded(m_WakeLion.position), Quaternion.LookRotation(Vector3.ProjectOnPlane(Player.position - m_WakeLion.position, Vector3.up)));
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_Asleep = false;
            yield return m_Hud.FadeTo(0f, 1.8f);
            yield return Conversation((Dorothy, L("ch5_dor_011")), (Scarecrow, L("ch5_sc_007")), (TinMan, L("ch5_tin_006")), (Dorothy, L("ch5_dor_012")), (Lion, L("ch5_lion_011")), (Dorothy, L("ch5_dor_017")));
            m_LionFollower.enabled = true;
            m_TotoAnim?.SetSitting(false);
            FollowAll();
            SetPlayerControl(true);
        }

        IEnumerator TotoSleeps()
        {
            m_Toto.Stay();
            m_Toto.Agent.enabled = false;       // the glide moves him, not his agent
            // He lies down near where he is, not on a spot across the field.
            var way = Vector3.ProjectOnPlane(m_TotoSleeps.position - m_Toto.transform.position, Vector3.up);
            yield return GlideClear(m_Toto.transform, new[] { Grounded(m_Toto.transform.position + Vector3.ClampMagnitude(way, 2.5f)) }, 2f, ground: true);
            m_TotoAnim?.SetSitting(true);
            yield return LieDown(m_Toto.transform, m_Toto.Agent, 80f, 0.8f);
        }
    }
}
