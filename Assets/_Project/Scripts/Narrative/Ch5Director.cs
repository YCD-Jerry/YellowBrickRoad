using System.Collections;
using System.Collections.Generic;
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

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 5, "The Poppy Field" (docs/chapters/ch5_poppy_field.md; book chapters VIII and IX): on
    /// the south bank the Tin Woodman fells three trees (F each) and lashes a raft; everyone boards
    /// (F), the Scarecrow and the Tin Woodman pole, the current takes the raft and leaves the Scarecrow
    /// on his pole midstream, the Lion swims and tows them in (F to take his tail); walking back along
    /// the north bank a stork brings the Scarecrow, the poppies thicken till Toto sleeps, then Dorothy,
    /// then the Lion; she wakes on the green bank where the Tin Woodman saves the Queen of the Field
    /// Mice from a wildcat (F), and the mice haul the Lion out on the little truck; the Queen leaves a
    /// whistle, and the road runs on north. The player keeps the camera through all of it (she is only
    /// ever held still, never looked away from). Steps 5-0 to 5-7 follow the script. Nothing here fails.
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
        [SerializeField] Transform m_LionSleeps;
        [SerializeField] Transform m_WakeSpot;
        [SerializeField] Transform m_WakeToto;
        [SerializeField] Transform m_WakeScarecrow;
        [SerializeField] Transform m_WakeTin;
        [SerializeField] Transform m_QueenFrom;
        [SerializeField] Transform m_QueenTo;
        [SerializeField] Transform m_WildcatFlee;
        [SerializeField] Transform m_LionSetDown;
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
        [Tooltip("On his tail: take hold while he swims.")]
        [SerializeField] Interactable m_GrabTail;

        [Header("The raft")]
        [SerializeField] Transform[] m_RaftTrees;
        [SerializeField] Collider[] m_RaftTreeTrunks;
        [SerializeField] Interactable[] m_ChopTrees;
        [SerializeField] Transform[] m_ChopStands;
        [SerializeField] Transform m_Raft;
        [Tooltip("The logs, hidden until each tree is down.")]
        [SerializeField] GameObject[] m_RaftLogs;
        [Tooltip("Dorothy, Toto, the Scarecrow, the Tin Woodman, the Lion.")]
        [SerializeField] Transform[] m_RaftSeats;
        [SerializeField] Interactable m_BoardRaft;
        [SerializeField] Transform[] m_RaftRoute;
        [SerializeField] Transform[] m_RaftDrift;
        [SerializeField] Transform[] m_RaftTow;
        Transform m_PoleGrip;
        [SerializeField] Transform m_PoleStuck;
        [SerializeField] Transform m_PoleScarecrow;
        [SerializeField] Transform m_PoleTin;

        [Header("The river")]
        [SerializeField] GameObject m_RiverWallSouth;
        [SerializeField] GameObject m_RiverWallNorth;
        [SerializeField] Collider m_DeepWater;
        [SerializeField] Renderer m_Water;

        [Header("The creatures")]
        [SerializeField] Transform m_Stork;
        [SerializeField] Transform m_StorkGrip;
        [SerializeField] StorkFlight m_StorkFlight;
        [SerializeField] Transform m_Wildcat;
        [SerializeField] Interactable m_DriveWildcat;
        /// <summary>The big bloom by the bank: nothing asks her to smell it (hidden achievement).</summary>
        [SerializeField] Interactable m_SniffPoppy;
        [SerializeField] Transform m_MouseTemplate;
        [SerializeField] Transform m_Queen;
        [SerializeField] Transform m_Truck;
        [SerializeField] Transform m_TruckBed;
        [SerializeField] GameObject m_Whistle;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString Lion => L("ch5_spk_lion");
        static LocalizedString TinMan => L("ch5_spk_tinman");
        static LocalizedString Scarecrow => L("ch5_spk_scarecrow");
        static LocalizedString Stork => L("ch5_spk_stork");
        static LocalizedString Queen => L("ch5_spk_queen");

        readonly Dictionary<Transform, Transform> m_HomeParents = new();
        readonly List<Transform> m_Mice = new();
        Vector3 m_BankReturn;
        bool m_OnRaft;
        Transform m_DorothyBody;
        bool m_Asleep;
        Vignette m_Vignette;
        ColorAdjustments m_Adjustments;
        float m_RestExposure;
        Color m_RestVignette;
        float m_RestVignetteStrength;

        Transform Player => m_Player.transform;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, Player, m_Scarecrow, m_TinMan, m_Lion };

        IEnumerator Start()
        {
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            m_Toto.Stay();
            foreach (var spot in m_ChopTrees)
                if (spot != null)
                    spot.enabled = false;
            if (m_SniffPoppy != null)
                m_SniffPoppy.Interacted += SniffedPoppy;
            foreach (var spot in new[] { m_BoardRaft, m_GrabTail, m_DriveWildcat })
                if (spot != null)
                    spot.enabled = false;
            foreach (var log in m_RaftLogs)
                if (log != null)
                    log.SetActive(false);
            m_Raft.gameObject.SetActive(false);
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
            if (m_Adjustments != null)
                m_RestExposure = m_Adjustments.postExposure.value;
            if (m_Vignette != null)
            {
                m_RestVignette = m_Vignette.color.value;
                m_RestVignetteStrength = m_Vignette.intensity.value;
            }
            m_Grade.SetSaturation(0f);

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 5-0 Title and the opening pages.
            yield return m_Hud.ShowTitleCard(L("ch5_title"), 5);
            yield return m_Hud.ShowNarration(null, new[] { L("ch5_intro_1"), L("ch5_intro_2") }, new Texture[] { null, m_IntroArt });

            // 5-1 The south bank: the Tin Woodman fells three trees for the raft.
            yield return m_Hud.FadeTo(0f, 1.5f);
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
            m_Hud.SetObjective(L("ch5_obj_tail"));
            m_Interactor.enabled = true;            // she stands still on the raft, but can reach for his tail
            yield return WaitForInteract(m_GrabTail, L("ch5_hint_tail"));
            m_Interactor.enabled = false;
            m_Hud.ClearObjective();
            yield return TheTow();

            // 5-3 Back along the bank: the stork.
            m_Hud.SetObjective(L("ch5_obj_back"));
            Mark(m_StorkDrop);
            yield return Musing(5f, (Dorothy, L("ch5_dor_006")), (Lion, L("ch5_lion_005")), (null, L("ch5_narr_poppies_1")));
            yield return WaitWithHint(() => Player.position.x < m_StorkSpot.position.x, L("ch5_hint_back"));
            yield return TheStork();
            Unmark(m_StorkDrop);
            m_Hud.ClearObjective();

            // 5-4 The poppies: Toto sleeps, then she does.
            m_Hud.SetObjective(L("ch5_obj_road"));
            yield return Musing(5f, (null, L("ch5_narr_poppies_2")), (Dorothy, L("ch5_dor_009")), (Scarecrow, L("ch5_sc_006")));
            yield return ThePoppies();
            m_Hud.ClearObjective();

            // 5-5 The Queen of the Field Mice and the wildcat.
            yield return TheWildcat();

            // 5-6 The mice haul the Lion out.
            yield return TheMice();

            // 5-7 On north along the road.
            m_Hud.SetObjective(L("ch5_obj_onward"));
            Mark(m_ChapterEnd);
            yield return Musing(5f, (Lion, L("ch5_lion_010")), (Dorothy, L("ch5_dor_018")), (Scarecrow, L("ch5_sc_010")));
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_ChapterEnd.position) < 5f, L("ch5_hint_onward"));
            Unmark(m_ChapterEnd);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StayAll();

            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch5_end_1"), L("ch5_end_2") }, m_EndArt);
            // Straight on into Chapter 6's opening, no map in between (the user, via the big map session).
            yield return EndChapter(5, L("ch5_end_card"));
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

        /// <summary>A figure is set on a seat (parented), its agent off, with a little hop.</summary>
        IEnumerator Seat(Transform who, NavMeshAgent agent, Transform seat, float seconds = 0.6f)
        {
            if (agent != null)
                agent.enabled = false;
            var from = who.position;
            var fromRot = who.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                var p = Vector3.Lerp(from, seat.position, k);
                p.y += 0.5f * Mathf.Sin(Mathf.PI * k);
                who.SetPositionAndRotation(p, Quaternion.Slerp(fromRot, seat.rotation, k));
                yield return null;
            }
            who.SetParent(seat, true);
            who.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        /// <summary>A figure steps off onto the ground at <paramref name="to"/> and is back on the mesh.</summary>
        IEnumerator Unseat(Transform who, NavMeshAgent agent, Vector3 to, float seconds = 0.5f)
        {
            who.SetParent(m_HomeParents.TryGetValue(who, out var home) ? home : null, true);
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

        /// <summary>
        /// Her controller and walk off before she is moved by hand (an enabled CharacterController with
        /// gravity fights a scripted hop), and the deep-water net off while she is over the river.
        /// </summary>
        void HoldDorothy()
        {
            m_OnRaft = true;
            m_Player.enabled = false;
            m_Player.GetComponent<CharacterController>().enabled = false;
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var walkAnim))
                walkAnim.enabled = false;
            var animator = m_Player.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetFloat("Speed", 0f);
        }

        void SeatDorothy(Transform seat)
        {
            HoldDorothy();
            Player.SetParent(seat, true);
            Player.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void UnseatDorothy(Vector3 to, Quaternion facing)
        {
            Player.SetParent(m_HomeParents.TryGetValue(Player, out var home) ? home : null, true);
            m_Player.enabled = true;
            m_Player.Teleport(Grounded(to), facing);
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var walkAnim))
                walkAnim.enabled = true;
            m_OnRaft = false;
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
            var away = tree.position - new Vector3(0f, tree.position.y, tree.position.z);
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
            // He trims it and carries the logs down to the water (shown: the tree goes, logs appear on the raft).
            tree.gameObject.SetActive(false);
            if (!m_Raft.gameObject.activeSelf)
            {
                m_Raft.gameObject.SetActive(true);
                m_BoardRaft.enabled = false;
            }
            int perTree = Mathf.CeilToInt(m_RaftLogs.Length / (float)m_RaftTrees.Length);
            for (int i = index * perTree; i < Mathf.Min(m_RaftLogs.Length, (index + 1) * perTree); i++)
                if (m_RaftLogs[i] != null)
                    m_RaftLogs[i].SetActive(true);
            AudioDirector.PlayAt("SFX-25", m_Raft.position, 0.5f);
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
            m_DorothyBody = Player.Find("Body");
            if (m_DorothyBody != null)
            {
                if (m_DorothyBody.TryGetComponent<Animator>(out var dorothy))
                    dorothy.SetFloat("Speed", 0f);
                m_DorothyBody.SetParent(m_HomeParents[Player], true);
            }
            var stand = m_TinMan.position;
            var facing = m_TinMan.rotation;
            m_TinAgent.enabled = false;
            m_TinMan.gameObject.SetActive(false);
            m_Player.Teleport(stand, facing);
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
            yield return Face(Player, tree.position, 0.3f);
            if (index == 0)
                m_Hud.Say(TinMan, L("ch5_tin_002"), 3f);
            var animator = m_TinBody.GetComponent<Animator>();
            for (int i = 0; i < 3; i++)
                yield return Chop(animator, tree.position);
            yield return TreeComesDown(index);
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
            SetPlayerControl(false);
            StayAll();
            foreach (var log in m_RaftLogs)
                if (log != null)
                    log.SetActive(true);
            yield return Face(Player, m_Raft.position, 0.3f);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_raft"));
            yield return Conversation((TinMan, L("ch5_tin_003")), (Dorothy, L("ch5_dor_002")));
            SetPlayerControl(true);
        }

        // ---- 5-2 ----

        /// <summary>The raft moves through points, bobbing a little on the water.</summary>
        IEnumerator RaftAlong(IList<Transform> points, float speed, float turnDegrees = 60f)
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
                    m_Raft.position = next;
                    yield return null;
                }
            }
        }

        /// <summary>A pole in a hand: shown, held upright, dipping into the water with each push.</summary>
        IEnumerator Poling(Transform pole, Transform holder, float seconds)
        {
            pole.gameObject.SetActive(true);
            pole.SetParent(holder, true);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                pole.position = holder.position + holder.right * 0.45f + Vector3.up * Mathf.Lerp(-1.4f, -0.7f, k);
                pole.rotation = holder.rotation * Quaternion.Euler(Mathf.Lerp(-18f, 12f, k), 0f, 0f);
                yield return null;
            }
        }

        /// <summary>
        /// Everyone boards (the player's camera rides with Dorothy, free to look), the Scarecrow and the
        /// Tin Woodman pole north; midstream the current takes the raft, the Scarecrow's pole sticks in
        /// the mud and he is left hanging on it (book VIII), the raft drifts east; the Lion offers to swim.
        /// </summary>
        IEnumerator TheCrossing()
        {
            SetPlayerControl(false);
            StayAll();
            m_RiverWallSouth.SetActive(false);
            m_RiverWallNorth.SetActive(false);
            yield return Face(Player, m_Raft.position, 0.3f);
            yield return Conversation((Scarecrow, L("ch5_sc_003")), (Lion, L("ch5_lion_001")));
            yield return Seat(m_Scarecrow, m_ScarecrowAgent, m_RaftSeats[2]);
            yield return Seat(m_TinMan, m_TinAgent, m_RaftSeats[3]);
            yield return Seat(m_Lion, m_LionAgent, m_RaftSeats[4], 0.8f);
            m_LionFollower.enabled = false;
            m_Toto.Stay();
            yield return Seat(m_Toto.transform, m_Toto.Agent, m_RaftSeats[1]);
            // Dorothy steps aboard: her controller is off, she rides the seat; the look driver stays hers.
            HoldDorothy();
            var from = Player.position;
            var fromRot = Player.rotation;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                var p = Vector3.Lerp(from, m_RaftSeats[0].position, k);
                p.y += 0.4f * Mathf.Sin(Mathf.PI * k);
                Player.SetPositionAndRotation(p, Quaternion.Slerp(fromRot, m_RaftSeats[0].rotation, k));
                yield return null;
            }
            SeatDorothy(m_RaftSeats[0]);

            // Poling across: both poles dip, the raft slides north.
            var polingScarecrow = StartCoroutine(Poling(m_PoleScarecrow, m_Scarecrow, 7.5f));
            var polingTin = StartCoroutine(Poling(m_PoleTin, m_TinMan, 60f));
            yield return RaftAlong(m_RaftRoute, 1.2f);
            yield return polingScarecrow;
            // The pole sticks fast in the mud; he hangs on it while the raft goes on without him.
            m_PoleScarecrow.SetParent(m_HomeParents[m_Scarecrow], true);
            m_PoleScarecrow.SetPositionAndRotation(m_PoleStuck.position, Quaternion.Euler(-8f, 0f, 6f));
            // He clings to its top by one arm (book VIII), looking after the raft, his legs loose over the water.
            m_Scarecrow.SetParent(m_HomeParents[m_Scarecrow], true);
            m_PoleGrip = new GameObject("PoleGrip").transform;
            m_PoleGrip.SetParent(m_PoleScarecrow, false);
            m_PoleGrip.localPosition = new Vector3(0f, 3.8f, -0.05f);
            m_Scarecrow.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(m_Raft.position - m_Scarecrow.position, Vector3.up));
            m_Scarecrow.GetComponent<HangFromGrip>().Begin(m_PoleGrip);
            AudioDirector.PlayAt("SFX-23", m_PoleStuck.position, 0.5f);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_current"), L("ch5_narr_pole"));
            var drifting = StartCoroutine(RaftAlong(m_RaftDrift, 2.6f));
            yield return Conversation((Scarecrow, L("ch5_sc_004")), (Dorothy, L("ch5_dor_003")));
            yield return m_Hud.ShowNarration(null, L("ch5_narr_drift"));
            yield return Conversation((TinMan, L("ch5_tin_004")), (Dorothy, L("ch5_dor_004")), (Lion, L("ch5_lion_002")), (Lion, L("ch5_lion_003")));
            StopCoroutine(polingTin);
            m_PoleTin.gameObject.SetActive(false);
            yield return drifting;
            // He springs off the stern and swims; his tail streams behind him, within her reach.
            m_Lion.SetParent(m_HomeParents[m_Lion], true);
            var splash = m_Raft.position + m_Raft.forward * -1.9f;
            splash.y = m_Raft.position.y - 0.75f;
            yield return Glide(m_Lion, new[] { splash }, 3f, ground: false);
            AudioDirector.PlayAt("SFX-23", splash, 0.9f);
            yield return Face(m_Lion, m_RaftTow[0].position, 0.3f);
            yield return Conversation((Lion, L("ch5_lion_004")));
        }

        /// <summary>
        /// The Tin Woodman takes his tail (the player's F; book VIII), the Lion swims hard for the north
        /// bank, towing the raft, and everyone steps ashore far downstream; the Scarecrow is left midstream.
        /// </summary>
        IEnumerator TheTow()
        {
            yield return Face(Player, m_Lion.position, 0.25f);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_tow"));
            // The Lion leads; the raft follows a length behind, both on the water.
            var lead = new List<Vector3>();
            foreach (var p in m_RaftTow)
            {
                var ahead = p.position;
                ahead.y = m_Raft.position.y - 0.75f;
                lead.Add(ahead);
            }
            lead[lead.Count - 1] = new Vector3(m_Landing.position.x - 1.5f, m_Raft.position.y - 0.4f, m_Landing.position.z - 1.4f);
            var swim = StartCoroutine(Glide(m_Lion, lead, 1.9f, ground: false));
            yield return RaftAlong(m_RaftTow, 1.7f);
            yield return swim;
            AudioDirector.PlayAt("SFX-23", m_Raft.position, 0.5f);
            // Ashore: the walls back, everyone onto the bank and the mesh there.
            var landing = m_Landing.position;
            var facing = Quaternion.Euler(0f, -90f, 0f);     // west, back toward the road
            m_Toto.Stay();
            yield return Unseat(m_Toto.transform, m_Toto.Agent, landing + new Vector3(1.0f, 0f, 0.5f));
            yield return Unseat(m_TinMan, m_TinAgent, landing + new Vector3(2.2f, 0f, 1.6f));
            UnseatDorothy(landing, facing);
            m_BankReturn = Grounded(landing);
            m_RiverWallSouth.SetActive(true);
            m_RiverWallNorth.SetActive(true);
            // The Lion climbs out and shakes the water off.
            yield return Glide(m_Lion, new[] { Grounded(landing + new Vector3(-2.4f, 0f, 1.2f)) }, 2.5f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                m_LionVisual.localRotation = Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(t * 40f));
                yield return null;
            }
            m_LionVisual.localRotation = Quaternion.identity;
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            yield return Conversation((Dorothy, L("ch5_dor_005")), (TinMan, L("ch5_tin_005")));
            FollowAll();
            SetPlayerControl(true);
        }

        // ---- 5-3 ----

        /// <summary>
        /// A stork flies down to the bank, hears who is on the pole, lifts the Scarecrow off it and sets
        /// him down beside them (book VIII), and flies on. Dorothy stands still to watch; the view is hers.
        /// </summary>
        IEnumerator TheStork()
        {
            SetPlayerControl(false);
            StayAll();
            var bank = m_StorkDrop.position;
            m_Stork.gameObject.SetActive(true);
            var perch = Player.position + Player.forward * 2.5f + Player.right * 1.5f;
            perch.z = Mathf.Max(perch.z, m_Landing.position.z);      // on the bank, never out on the water's slope
            perch = Grounded(perch);
            var comeFrom = new Vector3(bank.x + 30f, bank.y + 22f, bank.z + 30f);
            m_Stork.SetPositionAndRotation(comeFrom, Quaternion.LookRotation(Vector3.ProjectOnPlane(perch - comeFrom, Vector3.up)));
            // In over the field in a long descending curve, a few beats and a glide, rearing up to land.
            yield return m_StorkFlight.Fly(perch, 2.5f, 7.5f, false, true);
            yield return Face(m_Stork, Player.position, 0.3f);
            yield return Face(Player, m_Stork.position, 0.3f);
            yield return Conversation((Stork, L("ch5_stork_001")), (Dorothy, L("ch5_dor_007")), (Stork, L("ch5_stork_002")), (Dorothy, L("ch5_dor_008")),
                (Stork, L("ch5_stork_003")), (Dorothy, L("ch5_dor_008b")), (Stork, L("ch5_stork_004")));
            // Up off the bank and out to the pole; she hangs over him, takes him by the arm (book VIII) and labours
            // back, legs down, beating hard with no glide, his legs trailing, and lets him down on the bank.
            var pole = m_PoleGrip.position;
            yield return m_StorkFlight.Fly(pole + (m_Stork.position - m_StorkGrip.position), 2.2f, 7f, true, false);
            yield return m_StorkFlight.Hover(0.5f);
            var hang = m_Scarecrow.GetComponent<HangFromGrip>();
            hang.Regrip(m_StorkGrip);
            AudioDirector.PlayAt("SFX-23", pole, 0.4f);
            yield return m_StorkFlight.Hover(0.45f);
            yield return m_StorkFlight.Fly(Grounded(bank) + Vector3.up * 1.8f, 3.2f, 5.5f, false, false, true);
            yield return m_StorkFlight.Hover(0.4f);
            hang.End();
            yield return Unseat(m_Scarecrow, m_ScarecrowAgent, bank, 0.6f);
            // Then she comes down beside them for her word.
            yield return m_StorkFlight.Fly(Grounded(bank + new Vector3(2.4f, 0f, 1.4f)), 0.6f, 3.5f, false, true);
            yield return Face(m_Stork, m_Scarecrow.position, 0.3f);
            yield return Conversation((Scarecrow, L("ch5_sc_005")), (Stork, L("ch5_stork_005")));
            StartCoroutine(StorkLeaves(bank));
            yield return Musing(4f, (Scarecrow, L("ch5_sc_005b")));
            FollowAll();
            SetPlayerControl(true);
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
                m_Adjustments.postExposure.value = Mathf.Lerp(m_RestExposure, m_RestExposure - 0.75f, k);
            if (m_Vignette != null)
            {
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

        /// <summary>
        /// The scarlet poppies: as she walks west the picture darkens and reddens and her steps slow;
        /// Toto drops first, then she falls (the player keeps control until she does). A short dark, one
        /// line, and she wakes on the green bank; the Lion stays asleep in the flowers.
        /// </summary>
        IEnumerator ThePoppies()
        {
            float fromX = m_DrowsyFrom.position.x, toX = m_DrowsyTo.position.x;
            bool totoDown = false;
            Coroutine totoSleeping = null;
            float deep = 0f;
            float k = 0f;
            while (true)
            {
                k = Mathf.Max(k, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fromX, toX, Player.position.x)));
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
            SetPlayerControl(false);
            m_Asleep = true;
            StayAll();
            m_Hud.Say(Dorothy, L("ch5_dor_010"), 3f);
            yield return new WaitForSeconds(1.2f);
            var lionBed = Grounded(m_LionSleeps.position);
            m_LionFollower.Stay();
            m_LionFollower.enabled = false;
            m_LionAgent.enabled = false;
            StartCoroutine(Glide(m_Lion, new[] { lionBed }, 2.2f));
            yield return m_Hud.FadeTo(1f, 2.2f);
            // The fade runs on unscaled time, so the menu may be open now: wait for it before time comes back.
            yield return new WaitUntil(() => !GamePause.IsPaused);
            SetDrowsy(0f);
            // Toto may still be on his way to his bed: he wakes beside her, not there.
            if (totoSleeping != null)
                StopCoroutine(totoSleeping);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_sleep"), L("ch5_narr_carry"));
            // Awake on the green bank by the river, friends round her; the Lion lies in the poppies.
            UnseatDorothy(m_WakeSpot.position, Quaternion.Euler(0f, 90f, 0f));
            m_Player.enabled = true;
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
            m_Lion.SetPositionAndRotation(lionBed, Quaternion.Euler(0f, 20f, 0f));
            m_LionVisual.localRotation = Quaternion.Euler(0f, 0f, 78f);
            m_Asleep = false;
            yield return m_Hud.FadeTo(0f, 1.8f);
            yield return Conversation((Dorothy, L("ch5_dor_011")), (Scarecrow, L("ch5_sc_007")), (TinMan, L("ch5_tin_006")), (Dorothy, L("ch5_dor_012")));
            yield return m_Hud.ShowNarration(null, L("ch5_narr_lion_asleep"));
        }

        IEnumerator TotoSleeps()
        {
            m_Toto.Stay();
            m_Toto.Agent.enabled = false;       // the glide moves him, not his agent
            var bed = Grounded(m_TotoSleeps.position);
            yield return Glide(m_Toto.transform, new[] { bed }, 2f);
            m_TotoAnim?.SetSitting(true);
            yield return LieDown(m_Toto.transform, m_Toto.Agent, 80f, 0.8f);
            m_Hud.Say(null, L("ch5_narr_toto_sleeps"), 4f);
        }

        // ---- 5-5 ----

        /// <summary>
        /// A wildcat chases a tiny grey mouse across the grass; the Tin Woodman stands in its way (the
        /// player's F) and swings his axe, and it flees (the book has him cut its head off; here it runs).
        /// The mouse is the Queen of all the field mice, and she promises to repay him.
        /// </summary>
        IEnumerator TheWildcat()
        {
            SetPlayerControl(false);
            StayAll();
            m_Queen.gameObject.SetActive(true);
            m_Queen.position = Grounded(m_QueenFrom.position);
            m_Wildcat.gameObject.SetActive(true);
            var stop = Grounded(m_QueenTo.position);
            var queenRun = StartCoroutine(Glide(m_Queen, new[] { stop }, 2.6f));
            var catChase = StartCoroutine(Glide(m_Wildcat, new[] { Grounded(stop + new Vector3(2.6f, 0f, 1.2f)) }, 3.3f));
            yield return Face(Player, m_Wildcat.position, 0.3f);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_wildcat"));
            yield return queenRun;
            // The Tin Woodman steps between them.
            m_TinFollower.MoveTo(Grounded(stop + new Vector3(1.2f, 0f, 0.4f)), true);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 4f);
            m_TinFollower.Stay();
            yield return catChase;
            yield return Face(m_TinMan, m_Wildcat.position, 0.25f);
            yield return Face(m_Wildcat, m_TinMan.position, 0.25f);
            yield return Conversation((TinMan, L("ch5_tin_007")));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch5_obj_wildcat"));
            yield return WaitForInteract(m_DriveWildcat, L("ch5_hint_wildcat"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return Face(Player, m_Wildcat.position, 0.25f);
            yield return Chops(m_Wildcat.position, 2);
            AudioDirector.PlayAt("SFX-23", m_Wildcat.position, 0.6f);
            yield return Glide(m_Wildcat, new[] { Grounded(m_Wildcat.position + new Vector3(3f, 0f, 2f)), Grounded(m_WildcatFlee.position) }, 7f);
            m_Wildcat.gameObject.SetActive(false);
            yield return m_Hud.ShowNarration(null, L("ch5_narr_fled"));
            // The Queen comes out and speaks.
            yield return Face(m_TinMan, m_Queen.position, 0.3f);
            yield return Face(Player, m_Queen.position, 0.3f);
            yield return Face(m_Queen, m_TinMan.position, 0.3f);
            yield return Conversation((Queen, L("ch5_queen_001")), (TinMan, L("ch5_tin_008")), (Queen, L("ch5_queen_002")), (TinMan, L("ch5_tin_009")),
                (Queen, L("ch5_queen_003")), (TinMan, L("ch5_tin_010")));
            // Toto sees the mouse and would chase it; she holds him.
            m_TotoBark.Bark();
            yield return Conversation((Dorothy, L("ch5_dor_013")), (Queen, L("ch5_queen_004")));
        }

        // ---- 5-6 ----

        /// <summary>
        /// The Queen's call brings the field mice running; the Scarecrow's idea, the Tin Woodman's
        /// truck; the mice are harnessed and haul the sleeping Lion out of the poppies to the green bank.
        /// She can walk about and watch; the camera is hers. The Lion wakes, the Queen gives the whistle.
        /// </summary>
        IEnumerator TheMice()
        {
            yield return Conversation((Queen, L("ch5_queen_005")));
            // Mice from every side.
            var gather = Grounded(m_QueenTo.position);
            const int count = 40;
            var runs = new List<Coroutine>();
            for (int i = 0; i < count; i++)
            {
                var mouse = Instantiate(m_MouseTemplate, m_MouseTemplate.parent);
                mouse.name = "SM_FieldMouse";
                mouse.gameObject.SetActive(true);
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float radius = 7f + 6f * ((i * 7919) % 100) / 100f;
                mouse.position = Grounded(gather + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Abs(Mathf.Sin(angle)) * radius + 0.5f));
                var ring = gather + new Vector3(Mathf.Cos(angle) * (1.2f + 0.6f * (i % 3)), 0f, Mathf.Abs(Mathf.Sin(angle)) * (1.2f + 0.6f * (i % 3)) + 0.3f);
                runs.Add(StartCoroutine(Glide(mouse, new[] { Grounded(ring) }, 2.2f + 0.3f * (i % 4))));
                m_Mice.Add(mouse);
            }
            yield return m_Hud.ShowNarration(null, L("ch5_narr_mice_come"));
            foreach (var run in runs)
                yield return run;
            yield return Conversation((Queen, L("ch5_queen_006")), (Scarecrow, L("ch5_sc_008")), (Queen, L("ch5_queen_007")), (Scarecrow, L("ch5_sc_009")), (TinMan, L("ch5_tin_011")));
            // The truck: he chops at the trees' leavings, and the little truck stands ready.
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch5_obj_watch"));
            m_TinFollower.MoveTo(Grounded(m_Truck.position + new Vector3(-1.6f, 0f, 0f)), false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 6f);
            m_TinFollower.Stay();
            yield return Face(m_TinMan, m_Truck.position, 0.3f);
            yield return Chops(m_Truck.position, 4);
            m_Truck.gameObject.SetActive(true);
            m_Truck.rotation = Quaternion.Euler(0f, 90f, 0f);     // its shaft toward the poppies (east)
            AudioDirector.PlayAt("SFX-25", m_Truck.position, 0.6f);
            m_Hud.Say(null, L("ch5_narr_truck"), 4.5f);
            // Harnessed in ranks before the shaft: the mice take their places and the truck rolls to the Lion.
            // Pulled up alongside him on the river side, the team past him, so no mouse runs through the Lion.
            var lionBed = m_Lion.position;
            var toLion = new Vector3(lionBed.x, 0f, lionBed.z - 2.0f);
            yield return MiceHaul(Grounded(toLion), Quaternion.Euler(0f, 90f, 0f), 1.4f);
            // The Lion is rolled onto the truck.
            m_Lion.SetParent(m_TruckBed, true);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                m_Lion.localPosition = Vector3.Lerp(m_Lion.localPosition, Vector3.zero, k);
                m_Lion.localRotation = Quaternion.Slerp(m_Lion.localRotation, Quaternion.Euler(0f, 90f, 0f), k);
                yield return null;
            }
            m_Lion.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            yield return m_Hud.ShowNarration(null, L("ch5_narr_haul"));
            // Back west to the grass, the truck turned round, the mice pulling.
            var setDown = Grounded(m_LionSetDown.position);
            yield return MiceHaul(new Vector3(setDown.x + 1.2f, setDown.y, setDown.z), Quaternion.Euler(0f, -90f, 0f), 1.0f);
            m_Lion.SetParent(m_HomeParents[m_Lion], true);
            m_Lion.SetPositionAndRotation(setDown, Quaternion.Euler(0f, -40f, 0f));
            m_Lion.position = Grounded(m_Lion.position);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StayAll();
            yield return Face(Player, m_Lion.position, 0.3f);
            // The mice scatter home; the Queen stays a moment.
            foreach (var mouse in m_Mice)
            {
                float angle = (mouse.GetInstanceID() % 360) * Mathf.Deg2Rad;
                StartCoroutine(MouseLeaves(mouse, Grounded(mouse.position + new Vector3(Mathf.Cos(angle) * 14f, 0f, 6f + Mathf.Abs(Mathf.Sin(angle)) * 14f))));
            }
            yield return Conversation((Queen, L("ch5_queen_008")), (Dorothy, L("ch5_dor_014")), (Queen, L("ch5_queen_009")));
            m_Whistle.SetActive(true);
            yield return Conversation((Dorothy, L("ch5_dor_015")));
            yield return MouseLeaves(m_Queen, Grounded(m_Queen.position + new Vector3(6f, 0f, 9f)));
            // The Lion wakes, after a while.
            m_Hud.Say(null, L("ch5_narr_lion_wakes"), 3.5f);
            yield return new WaitForSeconds(2f);
            for (float t = 0f; t < 1.0f; t += Time.deltaTime)
            {
                m_LionVisual.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, 78f), Quaternion.identity, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            m_LionVisual.localRotation = Quaternion.identity;
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            yield return Face(m_Lion, Player.position, 0.3f);
            yield return Conversation((Lion, L("ch5_lion_006")), (Dorothy, L("ch5_dor_016")), (Lion, L("ch5_lion_007")), (Scarecrow, L("ch5_sc_009b")),
                (TinMan, L("ch5_tin_012")), (Lion, L("ch5_lion_009")), (Dorothy, L("ch5_dor_017")));
            m_Whistle.SetActive(false);        // into her pocket; it comes out again in a later chapter
            m_TotoAnim?.SetSitting(false);
            FollowAll();
            SetPlayerControl(true);
        }

        /// <summary>The mice form ranks before the truck's shaft and the whole team moves to <paramref name="to"/>, the truck facing <paramref name="facing"/>.</summary>
        IEnumerator MiceHaul(Vector3 to, Quaternion facing, float speed)
        {
            var forward = facing * Vector3.forward;
            var right = facing * Vector3.right;
            // Ranks: 8 across, 5 deep, ahead of the shaft.
            var runs = new List<Coroutine>();
            for (int i = 0; i < m_Mice.Count; i++)
            {
                int rank = i / 8, file = i % 8;
                var slot = m_Truck.position + forward * (1.9f + rank * 0.35f) + right * (-0.7f + file * 0.2f);
                // Round the truck's near side, not through it (or the Lion lying on it).
                var beside = m_Truck.position + right * (file < 4 ? -1.2f : 1.2f) + forward * (0.4f + rank * 0.35f);
                runs.Add(StartCoroutine(Glide(m_Mice[i], new[] { Grounded(beside), Grounded(slot) }, 3f)));
            }
            var truckTurn = m_Truck.rotation;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                m_Truck.rotation = Quaternion.Slerp(truckTurn, facing, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                yield return null;
            }
            m_Truck.rotation = facing;
            foreach (var run in runs)
                yield return run;
            // All together: the truck and every mouse keep their offsets while the team moves.
            var offsets = new List<Vector3>();
            foreach (var mouse in m_Mice)
                offsets.Add(mouse.position - m_Truck.position);
            while (true)
            {
                var offset = to - m_Truck.position;
                offset.y = 0f;
                float step = speed * Time.deltaTime;
                bool last = offset.magnitude <= step;
                var next = last ? to : m_Truck.position + offset.normalized * step;
                next = Grounded(next);
                var delta = next - m_Truck.position;
                m_Truck.position = next;
                for (int i = 0; i < m_Mice.Count; i++)
                    m_Mice[i].position = Grounded(m_Mice[i].position + delta);
                if (last)
                    break;
                yield return null;
            }
        }

        IEnumerator MouseLeaves(Transform mouse, Vector3 to)
        {
            yield return Glide(mouse, new[] { to }, 3.5f);
            mouse.gameObject.SetActive(false);
        }
    }
}
