using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>Chapter 8 in the Emerald City: back through the gate, the empty Throne Room and the screen, the three gifts, the balloon, the Scarecrow's throne.</summary>
    public partial class Ch8Director
    {
        [Header("The gate and the street (Chapter 6's)")]
        [SerializeField] Transform m_ReturnStart;
        [SerializeField] Interactable m_RingBell;
        [SerializeField] Transform m_BellSwing;
        [SerializeField] Transform m_BellStand;
        [SerializeField] Transform m_GateStand;
        [SerializeField] Transform[] m_GateWaits;
        [SerializeField] Transform[] m_GateLeaves;
        [SerializeField] Transform[] m_InnerLeaves;
        [SerializeField] Transform[] m_CurtainHalves;
        [SerializeField] GameObject m_CurtainBar;
        [SerializeField] Transform m_CurtainAt;
        [SerializeField] Transform m_GuardianGate;
        [SerializeField] Transform m_GuardianPost;
        [SerializeField] Transform m_StreetStart;

        [Header("The palace (Chapter 6's)")]
        [SerializeField] Transform m_PalaceGateSpot;
        [SerializeField] Transform[] m_PalaceLeaves;
        [SerializeField] Transform m_SoldierPost;
        [SerializeField] Transform[] m_HallWaits;
        [SerializeField] Transform m_RoomSpot;
        [SerializeField] Interactable m_GoToBed;
        [SerializeField] Transform m_ThroneDoor;
        [SerializeField] Transform m_ThroneStand;
        [SerializeField] Transform m_ThroneFront;
        [SerializeField] Transform[] m_ThroneLeaves;
        [SerializeField] GameObject m_ThroneBar;
        [SerializeField] Interactable m_AskThrone;
        [SerializeField] Interactable m_LeaveThrone;

        [Header("The screen")]
        [SerializeField] GameObject m_ScreenWall;
        [Tooltip("The screen and its two wings: each falls forward about its own foot.")]
        [SerializeField] Transform[] m_ScreenParts;
        [SerializeField] Transform m_Tricks;
        [SerializeField] Transform m_TrickHead;

        [Header("The balloon")]
        [SerializeField] Interactable m_SewSpot;
        [SerializeField] GameObject[] m_SilkOnTable;
        [SerializeField] Transform m_SewTableSide;
        [SerializeField] Transform m_Balloon;
        [SerializeField] Transform m_BalloonBag;
        [Tooltip("建模's SM_Balloon: its blend shapes take the silk from the ground to full. Empty with the graybox, which is squashed instead.")]
        [SerializeField] BalloonFill m_BalloonFill;
        [SerializeField] GameObject m_BalloonTether;
        [SerializeField] GameObject m_Fire;
        [SerializeField] Transform m_BasketFloor;
        [SerializeField] GameObject m_Kitten;
        [SerializeField] Transform m_KittenSpot;
        [SerializeField] Interactable m_PickToto;

        [Header("The Tin Woodman's tears")]
        [SerializeField] Interactable m_WipeTin;

        void HookTheScreen()
        {
            foreach (var leaf in m_ThroneLeaves.Concat(m_PalaceLeaves))
                leaf.localRotation = Quaternion.identity;
        }

        void CrowdTo(Stage stage)
        {
            bool city = stage < Stage.Home;
            for (int i = 0; i < m_Crowd.Length; i++)
            {
                var one = m_Crowd[i];
                one.gameObject.SetActive(city && stage is Stage.Return or Stage.Balloon);
                if (!one.gameObject.activeSelf)
                    continue;
                var at = stage == Stage.Return ? m_CrowdHomes[i].position : m_CrowdOnSquare[i].position;
                if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
                    at = hit.position;
                one.enabled = true;
                one.Agent.Warp(at);
                one.Stay();
            }
        }

        // ---- 0: back at the gate ----

        IEnumerator TheReturn()
        {
            Music("MUS-06", "MUS-06");
            StartCoroutine(TheMonkeysLeave());
            yield return m_Hud.FadeTo(0f, 1.5f);
            // Over the live picture, as she sets off: into a chapter there is only its title (N-91). Waited out (N-202): the narration's page right after it used to cover it.
            yield return m_Hud.ShowTitleBanner(L("ch8_title"), 8);
            yield return Told("ch8_narr_set_down");
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_bell"));
            yield return WaitForInteract(m_RingBell, L("ch8_hint_bell"));
            m_Hud.ClearObjective();

            // She rings as she did before; her friends stand with her (N-108).
            SetPlayerControl(false);
            m_Toto.Stay();
            var party = new[] { m_ScarecrowFollower, m_TinFollower, m_LionFollower };
            for (int i = 0; i < party.Length; i++)
                party[i].MoveTo(m_GateWaits[i].position, false);
            yield return WalkHerTo(m_BellStand.position);
            yield return Face(Player, m_BellSwing.position, 0.3f);
            AudioDirector.PlayAt("SFX-70", m_RingBell.transform.position, 1f);
            // He hears it and comes straight out: the gate opens while the bell still swings (N-176).
            m_Guardian.position = m_GuardianGate.position;
            StartCoroutine(OpenDoors(m_GateLeaves, true, m_GuardianGate.position, 90f, 1f));
            var bellTurn = m_BellSwing.localRotation;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                m_BellSwing.localRotation = bellTurn * Quaternion.Euler(20f * Mathf.Exp(-2.2f * t) * Mathf.Sin(7.5f * t), 0f, 0f);
                yield return null;
            }
            m_BellSwing.localRotation = bellTurn;
            yield return WalkHerTo(m_GateStand.position);
            yield return WaitUntilOrTimeout(() => party.All(f => f.HasArrived), 2.5f);
            foreach (var one in party)
                one.Stay();
            yield return Face(m_Guardian, Player.position, 0.3f);
            yield return Face(Player, m_Guardian.position, 0.3f);
            yield return Conversation((GuardianName, L("ch8_guard_001")), (ScarecrowName, L("ch8_sc_001")), (GuardianName, L("ch8_guard_002")), (ScarecrowName, L("ch8_sc_002")),
                (GuardianName, L("ch8_guard_003")), (ScarecrowName, L("ch8_sc_003")), (GuardianName, L("ch8_guard_004")), (LionName, L("ch8_lion_001")), (GuardianName, L("ch8_guard_005")));
            // He bows to her: turned to her first, so his head and eyes go with him (N-239: he bowed to whoever spoke last).
            yield return Face(m_Guardian, Player.position, 0.3f);
            yield return Bow(m_Guardian, 38f, 0.9f);

            // He leads the way in and draws the curtain himself at once, while the words are still up: she doesn't ask this time.
            StartCoroutine(GuardianDrawsTheCurtain());
            yield return Told("ch8_narr_guard_bows");
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_palace"));
            Mark(m_PalaceGateSpot);
            float curtain = m_CurtainAt.position.z + 1.2f;
            yield return new WaitUntil(() => Player.position.z > curtain);
            StartCoroutine(Tint(true, 2f));
            yield return Musing(3f, (Dorothy, L("ch8_dor_green")));
            StartCoroutine(GateShutsBehindThem(curtain));

            // The street: this time they come out to her (book XV).
            StartCoroutine(TheCrowdFollows());
            yield return new WaitUntil(() => Player.position.z > m_StreetStart.position.z + 8f);
            yield return Told("ch8_narr_crowd");
            yield return Musing(3.5f, (ScarecrowName, L("ch8_sc_crowd")), (LionName, L("ch8_lion_crowd")));
            yield return new WaitUntil(() => PlanarDistance(Player.position, m_PalaceGateSpot.position) < 3.5f);
            Unmark(m_PalaceGateSpot);
            m_Hud.ClearObjective();

            // The soldier knows them at once; the green girl takes her to her room; Oz sends no word.
            SetPlayerControl(false);
            StandAll();
            yield return Face(m_Soldier, Player.position, 0.3f);
            yield return Conversation((SoldierName, L("ch8_soldier_001")));
            StartCoroutine(OpenDoors(m_PalaceLeaves, true, m_PalaceGateSpot.position));
            var maidAgent = m_MaidFollower.Agent;
            m_MaidFollower.enabled = true;
            maidAgent.Warp(m_PalaceGateSpot.position + Vector3.forward * 5.5f);
            yield return new WaitForSeconds(1.6f);
            yield return Face(m_Maid, Player.position, 0.3f);
            yield return Conversation((MaidName, L("ch8_maid_001")));
            m_MaidFollower.Lead(m_RoomSpot.position, Player, 5f);
            m_Hud.SetObjective(L("ch8_obj_room"));
            Mark(m_RoomSpot);
            m_Toto.Follow(Player);
            for (int i = 0; i < party.Length; i++)
                party[i].MoveTo(m_HallWaits[i].position, false);
            SetPlayerControl(true);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_RoomSpot.position) < 2.5f, L("ch8_hint_room"));
            Unmark(m_RoomSpot);
            m_MaidFollower.Stay();
            m_Hud.SetObjective(L("ch8_obj_bed"));
            yield return WaitForInteract(m_GoToBed, L("ch8_hint_bed"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            m_Toto.Stay();
            yield return GetIntoBed();
            yield return Pages(("ch8_page_wait_1", null), ("ch8_page_wait_2", null), ("ch8_page_dream", "N8_Waiting"));
            m_Player.Teleport(Bedside, FromTheBed);     // the morning: up and standing by the bed (N-256)
            GreenAtOnce();
        }

        /// <summary>They come down out of the fade, a bow from the King, and away into the sky.</summary>
        IEnumerator TheMonkeysLeave()
        {
            var flock = m_Monkeys.Append(m_King).ToArray();
            var start = m_ReturnStart.position;
            for (int i = 0; i < flock.Length; i++)
            {
                flock[i].gameObject.SetActive(true);
                flock[i].position = start + new Vector3((i - 2) * 3.4f, 2.2f + i % 2, 9f - i % 2);
                flock[i].rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            AudioDirector.PlayFlat("SFX-95", 0.7f);
            yield return new WaitForSeconds(2.4f);
            yield return Bow(m_King, 30f, 1.2f);
            AudioDirector.PlayFlat("SFX-95", 0.5f);
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                foreach (var monkey in flock)
                    monkey.position += (Vector3.up * 5f + Vector3.back * 7f) * Time.deltaTime * Mathf.Clamp01(t);
                yield return null;
            }
            foreach (var monkey in flock)
                monkey.gameObject.SetActive(false);
        }

        IEnumerator GuardianDrawsTheCurtain()
        {
            // He runs on ahead to the curtain, beside the way through, and draws it once he is there (N-220: it used to open before he got to it).
            var pull = CurtainPullSpot;
            yield return WalkFigure(m_GuardianFollower, pull, true, 10f);
            yield return Face(m_Guardian, m_CurtainAt.position, 0.25f);
            m_CurtainBar.SetActive(false);
            StartCoroutine(OpenDoors(m_InnerLeaves, true, m_StreetStart.position, 105f, 1f));
            var hang = m_CurtainHalves.Select(h => h.localScale.x).ToArray();
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                for (int i = 0; i < hang.Length; i++)
                {
                    var scale = m_CurtainHalves[i].localScale;
                    scale.x = hang[i] * Mathf.Lerp(1f, 0.2f, k);
                    m_CurtainHalves[i].localScale = scale;
                }
                yield return null;
            }
            // A step back out of the way through, to the wall.
            m_GuardianFollower.enabled = true;
            m_GuardianFollower.MoveTo(pull + Vector3.right * 0.9f + Vector3.back * 0.6f, false);
        }

        /// <summary>Where the Guardian stands to draw the curtain: just before it, to the east of the way through.</summary>
        Vector3 CurtainPullSpot => new(m_CurtainAt.position.x + 1.5f, m_GuardianPost.position.y, m_CurtainAt.position.z - 1.2f);

        IEnumerator GateShutsBehindThem(float curtain)
        {
            var party = new[] { Player, m_Toto.transform, m_Scarecrow, m_TinMan, m_Lion };
            yield return new WaitUntil(() => party.All(one => one.position.z > curtain));
            yield return OpenDoors(m_GateLeaves, false, m_GuardianGate.position, 90f);
        }

        /// <summary>
        /// "They all gathered around the travelers and followed them in a great crowd to the Palace" (book XV): each comes away from their door as she passes and keeps some way behind; at the palace they stand about the square, and are still there for the balloon.
        /// </summary>
        IEnumerator TheCrowdFollows()
        {
            var joined = new bool[m_Crowd.Length];
            // They come as far as the square and no further: none of them goes into the palace (N-177).
            float square = m_PalaceGateSpot.position.z - 10f;
            while (Player.position.z < square)
            {
                for (int i = 0; i < m_Crowd.Length; i++)
                    if (!joined[i] && Player.position.z > m_Crowd[i].transform.position.z - 4f)
                    {
                        joined[i] = true;
                        m_Crowd[i].Spread = 1f + i * 0.25f;
                        m_Crowd[i].Follow(Player);
                    }
                yield return null;
            }
            for (int i = 0; i < m_Crowd.Length; i++)
                if (joined[i])
                    m_Crowd[i].MoveTo(m_CrowdOnSquare[i].position, false);
                else
                    m_Crowd[i].Stay();
        }

        // ---- 1: the empty room, the screen, the humbug ----

        IEnumerator TheHumbug()
        {
            GreenAtOnce();
            Music("MUS-06", "MUS-06");
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Face(m_Soldier, Player.position, 0.3f);
            yield return Conversation((SoldierName, L("ch8_soldier_002")));
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_throne"));
            yield return WaitForInteract(m_AskThrone, L("ch8_hint_throne"));
            m_Hud.ClearObjective();

            // All of them this time, and the door shut behind them (N-113, N-117).
            SetPlayerControl(false);
            AudioDirector.PlayAt("UI-01", m_ThroneDoor.position, 0.6f);
            yield return Face(Player, m_ThroneDoor.position, 0.3f);
            yield return OpenThrone();
            m_ThroneBar.SetActive(false);
            m_Toto.MoveTo(m_ThroneDoor.position + new Vector3(1f, 0f, 5.5f), false);
            m_ScarecrowFollower.MoveTo(m_ThroneDoor.position + new Vector3(-1.6f, 0f, 5.5f), false);
            m_TinFollower.MoveTo(m_ThroneDoor.position + new Vector3(1.8f, 0f, 4.2f), false);
            m_LionFollower.MoveTo(m_ThroneDoor.position + new Vector3(-2.2f, 0f, 3.6f), false);
            yield return WalkHerTo(m_ThroneDoor.position + Vector3.forward * 6f);
            // The door shuts behind them on its own once they are in; the story goes on meanwhile (N-240: up to 7 s held here).
            StartCoroutine(ShutWhenIn());
            Sound?.PlayMusic(null, 3f);

            yield return Told("ch8_narr_empty");
            yield return Monologue((Voice, L("ch8_voice_001")));
            yield return ConversationFacing(m_ThroneFront, (Dorothy, L("ch8_dor_where")));
            yield return Monologue((Voice, L("ch8_voice_002")));
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_stand"));
            Mark(m_ThroneStand);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_ThroneStand.position) < 2.2f, L("ch8_hint_stand"));
            Unmark(m_ThroneStand);
            m_Hud.ClearObjective();

            // In a row before the throne, Toto at her heel.
            SetPlayerControl(false);
            m_ScarecrowFollower.MoveTo(m_ThroneStand.position + new Vector3(-1.7f, 0f, 0.2f), false);
            m_TinFollower.MoveTo(m_ThroneStand.position + new Vector3(1.7f, 0f, 0.2f), false);
            m_LionFollower.MoveTo(m_ThroneStand.position + new Vector3(3.6f, 0f, -0.6f), false);
            m_Toto.MoveTo(m_ThroneStand.position + new Vector3(0.9f, 0f, -1.1f), false);
            yield return WaitUntilOrTimeout(() => new[] { m_ScarecrowFollower, m_TinFollower, m_LionFollower }.All(f => f.HasArrived), 1.5f);     // they finish their steps as she speaks (N-240)
            StandAll();
            yield return Face(Player, m_ThroneFront.position + Vector3.forward, 0.3f);
            yield return ConversationFacing(m_ThroneFront, (Dorothy, L("ch8_dor_promise")));
            yield return Monologue((Voice, L("ch8_voice_003")));
            yield return ConversationFacing(m_ThroneFront, (Dorothy, L("ch8_dor_kansas")), (ScarecrowName, L("ch8_sc_promise")), (TinName, L("ch8_tin_promise")), (LionName, L("ch8_lion_promise")));
            yield return Monologue((Voice, L("ch8_voice_004")));
            yield return ConversationFacing(m_ThroneFront, (Dorothy, L("ch8_dor_melted")));
            yield return Monologue((Voice, L("ch8_voice_005")));
            yield return ConversationFacing(m_ThroneFront, (TinName, L("ch8_tin_angry")), (ScarecrowName, L("ch8_sc_angry")), (Dorothy, L("ch8_dor_keep")));

            // The roar; Toto jumps away and the screen goes over (book XV).
            yield return Told("ch8_narr_roar");
            AudioDirector.PlayAt("SFX-40", m_Lion.position, 1f);
            m_TotoBark.Bark();
            m_ScreenWall.SetActive(false);
            var screen = m_ScreenParts[0];
            m_Toto.MoveTo(screen.position + screen.forward * 0.8f, true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 1.2f);
            m_Toto.Stay();
            yield return KnockTheScreen();
            Music("MUS-82", "MUS-72");
            yield return Told("ch8_narr_screen");
            yield return Told("ch8_narr_little_man");
            yield return Face(Player, m_Oz.position, 0.3f);
            foreach (var one in new[] { m_Scarecrow, m_Lion })
                StartCoroutine(Face(one, m_Oz.position, 0.4f));

            // The Tin Woodman goes at him with his axe.
            var toOz = Vector3.ProjectOnPlane(m_ThroneStand.position - m_Oz.position, Vector3.up).normalized;
            m_TinFollower.MoveTo(m_Oz.position + toOz * 1.6f, true);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 1.5f);
            m_TinFollower.Stay();
            yield return Conversation((TinName, L("ch8_tin_who")), (OzName, L("ch8_oz_001")),
                (Dorothy, L("ch8_dor_head")), (ScarecrowName, L("ch8_sc_lady")), (TinName, L("ch8_tin_beast")), (LionName, L("ch8_lion_fire")),
                (OzName, L("ch8_oz_002")), (Dorothy, L("ch8_dor_believe")), (OzName, L("ch8_oz_003")), (Dorothy, L("ch8_dor_arent")), (OzName, L("ch8_oz_004")),
                (ScarecrowName, L("ch8_sc_humbug")), (OzName, L("ch8_oz_005")), (TinName, L("ch8_tin_how")), (LionName, L("ch8_lion_how")), (ScarecrowName, L("ch8_sc_how")),
                (OzName, L("ch8_oz_006")), (Dorothy, L("ch8_dor_tricks")), (OzName, L("ch8_oz_007")));

            // Behind where the screen stood: the Head of paper, the dress and mask, the skins, the ball of cotton.
            StartCoroutine(WalkFigure(m_OzFollower, m_Tricks.position + toOz * 1.3f, false, 8f));
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_tricks"));
            Mark(m_Tricks);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_Tricks.position) < 4f, L("ch8_hint_tricks"));
            Unmark(m_Tricks);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StandAll();
            yield return ConversationFacing(m_TrickHead, (OzName, L("ch8_oz_008")), (Dorothy, L("ch8_dor_voice")), (OzName, L("ch8_oz_009")), (OzName, L("ch8_oz_010")));
            yield return Conversation((ScarecrowName, L("ch8_sc_ashamed")), (OzName, L("ch8_oz_011")), (OzName, L("ch8_oz_012")), (Dorothy, L("ch8_dor_omaha")), (OzName, L("ch8_oz_013")));
            Effect("SFX-114_cat_mew_a", "UI-01", m_Oz.position, 0.6f);     // his; _d is the kitten's
            yield return Told("ch8_narr_mew");
            StartCoroutine(Face(m_Toto.transform, m_Toto.transform.position + Vector3.left * 2f, 0.35f));
            yield return Conversation((OzName, L("ch8_oz_014")), (OzName, L("ch8_oz_015")), (OzName, L("ch8_oz_016")), (OzName, L("ch8_oz_017")),
                (Dorothy, L("ch8_dor_bad")), (OzName, L("ch8_oz_018")),
                (ScarecrowName, L("ch8_sc_give")), (OzName, L("ch8_oz_019")), (ScarecrowName, L("ch8_sc_unhappy")), (OzName, L("ch8_oz_020")),
                (LionName, L("ch8_lion_give")), (OzName, L("ch8_oz_021")), (LionName, L("ch8_lion_unhappy")), (OzName, L("ch8_oz_022")),
                (TinName, L("ch8_tin_give")), (OzName, L("ch8_oz_023")), (TinName, L("ch8_tin_bear")), (OzName, L("ch8_oz_024")),
                (Dorothy, L("ch8_dor_home")), (OzName, L("ch8_oz_025")));

            // She is hers again, and his chair is there with what lies on it; nothing says so (N-90, N-167).
            FollowHer();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_leave_throne"));
            yield return WaitForInteract(m_LeaveThrone, L("ch8_hint_leave_throne"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StandAll();
            yield return OpenThrone();
            m_ThroneBar.SetActive(false);
            StartCoroutine(m_Hud.FadeTo(1f, 2f));
            yield return WalkHerTo(m_ThroneDoor.position + Vector3.back * 2f, 0.2f, 2f);
            yield return WaitUntilOrTimeout(() => m_Hud.FadeAlpha >= 1f, 2.5f);
            yield return Swing(m_ThroneLeaves, 0f, 0.01f);
            m_ThroneBar.SetActive(true);
            m_Oz.gameObject.SetActive(false);
        }

        IEnumerator OpenThrone(float seconds = 1.6f)
        {
            AudioDirector.PlayAt(AudioDirector.Prefer("SFX-130", "SFX-24"), m_ThroneDoor.position, 0.5f);
            yield return Swing(m_ThroneLeaves, 100f, seconds);
        }

        IEnumerator ShutWhenIn()
        {
            yield return WaitUntilOrTimeout(() => new[] { m_ScarecrowFollower, m_TinFollower, m_LionFollower }.All(f => f.HasArrived), 6f);
            yield return CloseThrone();
            m_ThroneBar.SetActive(true);
        }

        IEnumerator CloseThrone()
        {
            AudioDirector.PlayAt(AudioDirector.Prefer("SFX-131", "SFX-24"), m_ThroneDoor.position, 0.4f);
            yield return Swing(m_ThroneLeaves, 0f, 2f);
        }

        bool m_ScreenDown;

        /// <summary>Over they go together (they stand as a U), and once flat they don't stop anybody.</summary>
        IEnumerator KnockTheScreen()
        {
            m_Oz.gameObject.SetActive(true);
            var from = m_ScreenParts.Select(p => (p.position, p.rotation)).ToArray();
            Effect("SFX-111", "SFX-24", m_ScreenParts[0].position, 0.9f);
            const float seconds = 0.75f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                k *= k;     // gathering speed as it goes
                for (int i = 0; i < m_ScreenParts.Length; i++)
                {
                    m_ScreenParts[i].SetPositionAndRotation(from[i].position, from[i].rotation);
                    m_ScreenParts[i].RotateAround(from[i].position, m_ScreenParts[i].right, 86f * k);
                }
                yield return null;
            }
            KnockTheScreenDown(false, from.Select(f => f.rotation).ToArray());
        }

        /// <summary>Flat on the floor, for a stage that comes after: at once, whichever way it was reached.</summary>
        void KnockTheScreenDown(bool fromStanding, Quaternion[] from = null)
        {
            if (m_ScreenDown)
                return;
            m_ScreenDown = true;
            m_ScreenWall.SetActive(false);
            for (int i = 0; i < m_ScreenParts.Length; i++)
            {
                var part = m_ScreenParts[i];
                if (from != null)
                    part.rotation = from[i];
                if (fromStanding || from != null)
                    part.RotateAround(part.position, part.right, 86f);
                foreach (var solid in part.GetComponentsInChildren<Collider>())
                    solid.enabled = false;
            }
        }

        // ---- 2: three mornings ----

        IEnumerator TheGifts()
        {
            GreenAtOnce();
            // Out of Oz's room in the dark; the next day the Scarecrow goes in (N-268: the card belongs here, not after the balloon).
            m_Hud.SetFadeInstant(1f);
            yield return NextDayCard();
            Music("MUS-06", "MUS-06");
            var door = m_ThroneDoor.position + Vector3.back * 2.2f;
            // Each morning as in Chapter 6 (N-146): he sets off, the dark, a picture, and he is back with something to show for it.
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Conversation((ScarecrowName, L("ch8_sc_congrats")), (Dorothy, L("ch8_dor_liked")), (ScarecrowName, L("ch8_sc_liked")));
            yield return GoInToOz(m_ScarecrowFollower, door, ("ch8_page_brains", "N8_Brains"));
            m_Pins.SetActive(true);
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Conversation((Dorothy, L("ch8_dor_feel")), (ScarecrowName, L("ch8_sc_wise")), (TinName, L("ch8_tin_needles")), (LionName, L("ch8_lion_sharp")), (TinName, L("ch8_tin_go")));
            yield return GoInToOz(m_TinFollower, door, ("ch8_page_heart", "N8_Heart"));
            m_Patch.SetActive(true);
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Conversation((TinName, L("ch8_tin_back")), (Dorothy, L("ch8_dor_tin")), (LionName, L("ch8_lion_go")));
            yield return GoInToOz(m_LionFollower, door, ("ch8_page_courage", "N8_Courage"));
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Conversation((LionName, L("ch8_lion_back")));
            yield return m_Hud.FadeTo(1f, 1.4f);
            yield return Pages(("ch8_page_oz_alone", null));
        }

        IEnumerator GoInToOz(CompanionFollower who, Vector3 door, (string key, string art) page)
        {
            var wasAt = who.transform.position;
            var wasTurned = who.transform.rotation;
            StartCoroutine(WalkFigure(who, door, false, 5f));
            yield return new WaitForSeconds(1.6f);
            yield return m_Hud.FadeTo(1f, 1.4f);
            who.Stay();
            yield return Pages(page);
            who.Agent.Warp(wasAt);
            who.transform.rotation = wasTurned;
        }

        // ---- 3: the balloon ----

        IEnumerator TheBalloon()
        {
            GreenAtOnce();
            yield return Pages(("ch8_narr_three_days", null));
            Music("MUS-83", "MUS-06");
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Face(Player, m_Oz.position, 0.3f);
            yield return Conversation((OzName, L("ch8_oz_030")), (Dorothy, L("ch8_dor_back")), (OzName, L("ch8_oz_031")), (Dorothy, L("ch8_dor_we")), (OzName, L("ch8_oz_032")), (Dorothy, L("ch8_dor_company")), (OzName, L("ch8_oz_033")));

            // Three strips, one to a press: light green, dark green, emerald green (book XVII).
            SetPlayerControl(true);
            for (int i = 0; i < m_SilkOnTable.Length; i++)
            {
                int sewn = i;
                m_Hud.SetObjective(L("ch8_obj_sew"), s => string.Format(s, sewn));
                yield return WaitForInteract(m_SewSpot, L("ch8_hint_sew"));
                m_SilkOnTable[i].SetActive(true);
                AudioDirector.PlayFlat("SFX-18", 0.5f);
                yield return Told($"ch8_narr_sew_{i + 1}");
            }
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return m_Hud.FadeTo(1f, 1.2f);
            yield return Pages(("ch8_page_balloon", null));

            // ---- The square, all the city there ----
            var at = Ch8Layout.BalloonAt;
            Put(Player, at + new Vector3(7f, 0f, -6f), 310f);
            Put(m_Toto.transform, at + new Vector3(8f, 0f, -7f), 310f);
            Put(m_Scarecrow, at + new Vector3(4.8f, 0f, -3.2f), 300f);
            Put(m_TinMan, at + new Vector3(-3f, 0f, -3.5f), 40f);
            Put(m_Lion, at + new Vector3(5f, 0f, 1.8f), 260f);
            m_Oz.gameObject.SetActive(true);
            m_OzFollower.enabled = false;
            m_OzFollower.Agent.enabled = false;
            m_Oz.position = at + new Vector3(0f, 0f, -1.9f);
            m_Oz.rotation = Quaternion.identity;
            m_Balloon.gameObject.SetActive(true);
            FillTheBag(0f);
            m_Fire.SetActive(true);
            CrowdTo(Stage.Balloon);
            yield return m_Hud.FadeTo(0f, 1.4f);
            // Hers to walk about in while it fills (N-240: it used to hold her through the words and then 6 s more).
            SetPlayerControl(true);
            Effect("SFX-113", "SFX-18", at, 0.6f);
            StartCoroutine(FillUp(4.5f));
            yield return Told("ch8_narr_fire");
            yield return Musing(3f, (OzName, L("ch8_oz_034")));

            // He runs for the basket, and that very moment Toto is off into the crowd after a kitten (N-243, book XVII): she goes and finds him herself.
            m_Kitten.SetActive(true);
            m_Toto.MoveTo(m_KittenSpot.position, true);
            m_TotoBark.AutoBark = true;
            Effect("SFX-114_cat_mew_d", "UI-01", m_KittenSpot.position, 0.5f);
            StartCoroutine(OzRunsForTheBasket());
            StartCoroutine(Musing(3f, (OzName, L("ch8_oz_035")), (Dorothy, L("ch8_dor_toto"))));
            m_Hud.SetObjective(L("ch8_obj_toto"));
            yield return WaitForInteract(m_PickToto, L("ch8_hint_toto"));
            m_TotoBark.AutoBark = false;
            HoldToto(true);
            m_Kitten.SetActive(false);
            m_Hud.SetObjective(L("ch8_obj_balloon"));
            Mark(m_BasketFloor);

            // "She was within a few steps of it": whatever she does, the ropes go before she gets there; the view goes up with it (N-244: the user's exception to the free camera).
            yield return new WaitUntil(() => PlanarDistance(Player.position, at) < 6f);
            Unmark(m_BasketFloor);
            m_Hud.ClearObjective();
            Effect("SFX-112", "SFX-99", at, 1f);
            m_BalloonTether.SetActive(false);
            StartCoroutine(TheBalloonGoes());
            yield return Told("ch8_narr_crack");
            yield return Musing(3f, (Dorothy, L("ch8_dor_come_back")), (OzName, L("ch8_oz_036")), (CrowdName, L("ch8_crowd_bye")));
            Effect("SFX-110", "UI-01", at, 0.7f);
            SetPlayerControl(false);
            yield return WatchTheBalloon(9f);
            yield return m_Hud.FadeTo(1f, 2.4f);
            m_BalloonView.gameObject.SetActive(false);
            m_Look.LookEnabled = true;
            HoldToto(false);
            m_Oz.SetParent(m_Balloon.parent, true);
            m_Oz.gameObject.SetActive(false);
            m_Balloon.gameObject.SetActive(false);
            yield return Pages(("ch8_page_last", null));
        }

        IEnumerator FillUp(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                FillTheBag(Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            FillTheBag(1f);
            m_Fire.SetActive(false);
        }

        /// <summary>
        /// From where he stands by it, up and over the rim into the basket. His from the first step: on the balloon's own transform, so whenever the ropes go he goes with it,
        /// and with his foot grounder off (N-271, the user: 「他的脚还在地上，两秒后才恢复」): it looks straight down for the ground and the basket is on the layer it ignores, so as the
        /// balloon rose it kept pulling his hips and feet down to the square, 0.55 m at most, then let go when the ground went out of its reach.
        /// </summary>
        IEnumerator OzRunsForTheBasket()
        {
            foreach (var grounder in m_Oz.GetComponentsInChildren<FootGrounder>(true))
                grounder.enabled = false;
            var heading = Vector3.ProjectOnPlane(m_BasketFloor.position - m_Oz.position, Vector3.up);
            if (heading.sqrMagnitude > 0.01f)
                m_Oz.rotation = Quaternion.LookRotation(heading);
            m_Oz.SetParent(m_Balloon, true);
            var from = m_Oz.localPosition;
            const float seconds = 0.7f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                // Read each frame: the floor is the balloon's own child, wherever it has got to.
                m_Oz.localPosition = Vector3.Lerp(from, OnTheBasketFloor(), Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            m_Oz.localPosition = OnTheBasketFloor();
            m_Oz.localRotation = Quaternion.Euler(0f, 130f, 0f);
        }

        CinemachineCamera m_BalloonView;

        /// <summary>
        /// The camera held on the balloon as it goes up and away (N-244), from where the player's view stood. A camera of the director's own (as Chapter 5's stork):
        /// the player's orbit can't look higher than it may climb under (N-269, the balloon went out of the top of the picture), this one has no such cap; it turns
        /// up to the balloon over the first second and a half and follows it. Put away by the caller once the picture is dark.
        /// </summary>
        IEnumerator WatchTheBalloon(float seconds)
        {
            m_Look.LookEnabled = false;
            if (m_BalloonView == null)
                m_BalloonView = new GameObject("BalloonView").AddComponent<CinemachineCamera>();
            var view = m_BalloonView.transform;
            var from = Camera.main.transform;
            view.SetPositionAndRotation(from.position, from.rotation);
            m_BalloonView.Lens = m_PlayerCamera.Lens;
            m_BalloonView.Priority = (int)m_PlayerCamera.Priority + 10;
            m_BalloonView.gameObject.SetActive(true);
            var startTurn = view.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                var look = Quaternion.LookRotation(m_Balloon.position + Vector3.up * 4f - view.position);
                view.rotation = Quaternion.Slerp(startTurn, look, Mathf.SmoothStep(0f, 1f, t / 1.5f));
                yield return null;
            }
        }

        /// <summary>0 the silk laid out on the ground, 1 full (建模's blend shapes; the graybox bag is squashed instead).</summary>
        void FillTheBag(float k)
        {
            if (m_BalloonFill != null)
            {
                m_BalloonFill.Fill = k;
                return;
            }
            m_BalloonBag.localScale = new Vector3(1f, Mathf.Lerp(0.08f, 1f, k), 1f);
            m_BalloonBag.localPosition = new Vector3(0f, Mathf.Lerp(0.3f, 6.2f, k), 0f);
        }

        IEnumerator TheBalloonGoes()
        {
            var from = m_Balloon.position;
            for (float t = 0f; t < 90f && m_Balloon.gameObject.activeSelf; t += Time.deltaTime)
            {
                PoseTheBalloon(m_Balloon, from, t);
                yield return null;
            }
        }

        /// <summary>His root on the basket's floor, in the balloon's space; a little up, his soles reach 1.1 cm under his root at their lowest (measured, ch8_balloon_feet).</summary>
        Vector3 OnTheBasketFloor() => m_Balloon.InverseTransformPoint(m_BasketFloor.position) + Vector3.up * k_OzOverFloor;
        public const float k_OzOverFloor = 0.012f;

        /// <summary>Where the balloon is <paramref name="t"/> seconds after the ropes go. Public for the edit-mode measure (ch8_balloon_feet).</summary>
        public static void PoseTheBalloon(Transform balloon, Vector3 from, float t)
        {
            float climb = 0.5f * Mathf.Min(t, 12f) * Mathf.Min(t, 12f) * 0.14f + Mathf.Max(0f, t - 12f) * 2.4f;
            balloon.position = from + Vector3.up * climb + new Vector3(0.6f, 0f, 0.35f) * (t * t * 0.02f);
            balloon.rotation = Quaternion.Euler(1.6f * Mathf.Sin(t * 0.8f), 0f, 1.2f * Mathf.Sin(t * 0.6f));
        }

        // ---- 4: the Scarecrow's throne ----

        IEnumerator TheThrone()
        {
            GreenAtOnce();
            Music("MUS-82", "MUS-72");
            yield return m_Hud.FadeTo(0f, 1.4f);
            yield return Told("ch8_narr_wept");
            // Tears first. He is by her; she wipes them herself.
            yield return Conversation((TinName, L("ch8_tin_cry")), (Dorothy, L("ch8_dor_towel")));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_towel"));
            yield return WaitForInteract(m_WipeTin, L("ch8_hint_towel"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            AudioDirector.PlayFlat("SFX-18", 0.5f);
            yield return Told("ch8_narr_oiled");
            yield return Conversation((ScarecrowName, L("ch8_sc_ruler")), (TinName, L("ch8_tin_content")), (LionName, L("ch8_lion_content")), (ScarecrowName, L("ch8_sc_stay")),
                (Dorothy, L("ch8_dor_no")), (TinName, L("ch8_tin_what")));
            // No road south (N-201, the user: keep it tight): Glinda comes to them here, in a light that fills the room.
            Sound?.PlayMusic(null, 2f);
            AudioDirector.PlayFlat("SFX-98", 0.8f);
            yield return WhiteOut(true, 1.6f);
            yield return Swing(m_ThroneLeaves, 0f, 0.01f);
            m_ThroneBar.SetActive(true);
        }

        /// <summary>Through the air on his wings, in a straight line with a little ease at each end.</summary>
        static IEnumerator Glide(Transform who, Vector3 from, Vector3 to, float seconds)
        {
            var heading = Vector3.ProjectOnPlane(to - from, Vector3.up);
            if (heading.sqrMagnitude > 0.01f)
                who.rotation = Quaternion.LookRotation(heading);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.position = to;
        }
    }
}
