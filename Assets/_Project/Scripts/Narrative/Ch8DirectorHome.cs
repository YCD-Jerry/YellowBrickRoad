using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>Chapter 8 away from the city: Glinda on the edge of the desert, the good-byes one by one in the order she chooses, three knocks of the heels, and Kansas at evening.</summary>
    public partial class Ch8Director
    {
        [Header("Glinda's castle")]
        [SerializeField] Transform m_CastleDoor;
        [SerializeField] Transform m_GlindaStand;
        [Tooltip("建模's castle doors, DoorL then DoorR, pivots on their hinges: they open into the hall, L at a negative turn, R positive. Empty with the graybox (an open doorway).")]
        [SerializeField] Transform[] m_CastleDoors;

        Quaternion[] m_CastleDoorsShut;

        /// <summary>Open (85 degrees each way, against the doorway's sides) or shut, over <paramref name="seconds"/>; at once with 0.</summary>
        IEnumerator CastleDoors(bool open, float seconds)
        {
            if (m_CastleDoors == null || m_CastleDoors.Length == 0)
                yield break;
            // Turned about the upright from however each came in shut (its parent stands square).
            m_CastleDoorsShut ??= System.Array.ConvertAll(m_CastleDoors, d => d.localRotation);
            for (int i = 0; i < m_CastleDoors.Length; i++)
            {
                var to = Quaternion.Euler(0f, open ? (i == 0 ? -85f : 85f) : 0f, 0f) * m_CastleDoorsShut[i];
                if (seconds <= 0f)
                    m_CastleDoors[i].localRotation = to;
                else
                    StartCoroutine(RotateLocal(m_CastleDoors[i], to, seconds));
            }
            if (seconds > 0f)
                yield return new WaitForSeconds(seconds);
        }

        [Tooltip("Glinda's Animator (Ch8_Glinda.controller: SitIdle on the throne, Locomotion on the terrace); none = she stands.")]
        [SerializeField] Animator m_GlindaAnimator;

        /// <summary>On her throne for the talk, on her feet for the good-byes (a fade between).</summary>
        void SeatGlindaFor(Stage stage)
        {
            if (m_GlindaAnimator == null)
                return;
            // She stands in the city (N-201); the sitting clip stays for her own throne, unused now.
            m_GlindaAnimator.Play("Locomotion", 0, 0f);
            m_GlindasCap.transform.localPosition = new Vector3(0.28f, 1f, 0.2f);
        }

        [Header("The good-byes")]
        [Tooltip("The Lion, the Tin Woodman, the Scarecrow, Glinda.")]
        [SerializeField] Interactable[] m_Byes;
        [SerializeField] Interactable m_LiftToto;
        [SerializeField] Interactable m_Heels;

        [Header("Kansas")]
        [Tooltip("Henry's Animator on the milking stool (Ch0_Henry.controller: SitIdle, StandUp, Locomotion); none = he stands.")]
        [SerializeField] Animator m_HenryAnimator;
        [SerializeField] float m_HenryStandUp;
        [SerializeField] float m_HenryRise;
        [SerializeField] Transform m_EmDoor;
        [SerializeField] Transform m_EmCabbages;
        [Tooltip("Where the hug is, before the house (the picture's place): her mark across the grass (N-249).")]
        [SerializeField] Transform m_HugSpot;
        [Tooltip("The last page painted on upward into the stars (N-250, 美术流水线): the view climbs it into the thanks. Empty: the last page's own picture.")]
        [SerializeField] Texture2D m_LastPageTall;
        [SerializeField] Transform m_BarnSpot;
        [SerializeField] Transform m_HomeDoor;
        [SerializeField] GameObject m_WindowLight;
        [SerializeField] Interactable m_TalkEm;
        [SerializeField] Interactable m_TalkHenry;
        [SerializeField] Interactable m_PatToto;
        [SerializeField] Interactable m_GoIn;
        [Tooltip("建模's farmhouse door leaf, its pivot on the hinge: it opens inward at a negative turn about y. Empty with the graybox.")]
        [SerializeField] Transform m_HomeDoorLeaf;
        [SerializeField] Renderer m_WindowGlass;
        [SerializeField] Material m_GlassLit;
        [Tooltip("GPT's lettering for the last page (ART-292); empty until it is in Art/UI/Lettering, and the word is set in type.")]
        [SerializeField] Texture2D m_TheEndZh;
        [SerializeField] Texture2D m_TheEndEn;

        void HookHome()
        {
            m_TalkEm.Interacted += _ => { if (!m_Talking) StartCoroutine(SmallTalk((EmName, "ch8_em_002"))); };
            m_TalkHenry.Interacted += _ => { if (!m_Talking) StartCoroutine(SmallTalk((HenryName, "ch8_henry_002"))); };
            m_PatToto.Interacted += _ => { if (!m_Talking) StartCoroutine(WhileSaid(PatTheDog())); };
        }

        bool m_Talking;

        IEnumerator SmallTalk((UnityEngine.Localization.LocalizedString who, string key) said)
        {
            yield return WhileSaid(Musing(3f, (said.who, L(said.key))));
        }

        /// <summary>No F prompt over a line being said (N-260, the user saw 「F 和艾姆婶婶说话」 while Em spoke): the three spots off for the line, back after.</summary>
        IEnumerator WhileSaid(IEnumerator line)
        {
            m_Talking = true;
            var spots = new[] { m_TalkEm, m_TalkHenry, m_PatToto };
            var were = spots.Select(one => one.enabled).ToArray();
            foreach (var one in spots)
                one.enabled = false;
            yield return line;
            for (int i = 0; i < spots.Length; i++)
                spots[i].enabled = were[i];
            m_Talking = false;
        }

        IEnumerator PatTheDog()
        {
            m_TotoBark.Bark();
            m_Hud.Say(null, L("ch8_narr_toto_pat"), 3f);
            yield return new WaitForSeconds(3f);
        }

        /// <summary>As in the prologue: the stand-up where he sat, then his root steps forward under his hips as it hands over to his standing clips; his capsule grows to standing height.</summary>
        IEnumerator HenryStandsUp()
        {
            m_HenryAnimator.Play("StandUp", 0, 0f);
            yield return new WaitForSeconds(m_HenryStandUp);
            const float blend = 0.4f;
            var from = m_Henry.position;
            var to = from + m_Henry.forward * m_HenryRise;
            m_HenryAnimator.CrossFadeInFixedTime("Locomotion", blend);
            for (float t = 0f; t < blend; t += Time.deltaTime)
            {
                m_Henry.position = Vector3.Lerp(from, to, t / blend);
                yield return null;
            }
            m_Henry.position = to;
            float height = 2f * m_Henry.position.y;
            if (m_Henry.TryGetComponent<CapsuleCollider>(out var capsule))
            {
                capsule.center = Vector3.zero;
                capsule.height = height;
            }
            if (m_Henry.TryGetComponent<UnityEngine.AI.NavMeshObstacle>(out var obstacle))
            {
                obstacle.center = Vector3.zero;
                obstacle.height = height;
            }
        }

        // ---- 5: Glinda ----

        IEnumerator TheCastle()
        {
            // The pages of the road south are behind them: out of the dark they already stand before the ruby throne (N-180, the user: "旁白后直接到她面前"). No red road to walk; she doesn't go to the city for them, which is the film's way.
            Music("MUS-82", "MUS-72");
            SetPlayerControl(false);
            StandAll();
            m_Hud.SetFadeInstant(0f);
            if (m_Adjustments != null && m_Adjustments.postExposure.value < m_BaseExposure + 1f)
                m_Adjustments.postExposure.value = m_BaseExposure + 11f;     // out of the white, however the stage was reached
            yield return WhiteOut(false, 2.2f);
            yield return Face(Player, m_Glinda.position, 0.3f);
            yield return Told("ch8_narr_glinda_comes");
            yield return Conversation((GlindaName, L("ch8_glinda_001")), (Dorothy, L("ch8_dor_wish")), (GlindaName, L("ch8_glinda_002")), (Dorothy, L("ch8_dor_cap")));
            m_Cap.SetActive(false);
            BareHead(false);     // the sunbonnet back on (N-175)
            m_GlindasCap.SetActive(true);
            AudioDirector.PlayFlat("UI-02", 0.5f);
            yield return Conversation((GlindaName, L("ch8_glinda_003")),
                (GlindaName, L("ch8_glinda_sc")), (ScarecrowName, L("ch8_sc_stay_city")), (GlindaName, L("ch8_glinda_sc2_city")), (ScarecrowName, L("ch8_sc_really")), (GlindaName, L("ch8_glinda_sc3")),
                (GlindaName, L("ch8_glinda_tin")), (TinName, L("ch8_tin_winkies")), (GlindaName, L("ch8_glinda_tin2_city")),
                (GlindaName, L("ch8_glinda_lion")), (LionName, L("ch8_lion_forest")), (GlindaName, L("ch8_glinda_lion2_city")),
                (Dorothy, L("ch8_dor_but")), (GlindaName, L("ch8_glinda_shoes")),
                (ScarecrowName, L("ch8_sc_brains")), (TinName, L("ch8_tin_heart")), (LionName, L("ch8_lion_coward")),
                (Dorothy, L("ch8_dor_true")), (GlindaName, L("ch8_glinda_how")), (Dorothy, L("ch8_dor_at_once")));
            yield return m_Hud.FadeTo(1f, 1.4f);
        }

        // ---- 6: the good-byes ----

        IEnumerator TheGoodbyes()
        {
            Music("MUS-82", "MUS-72");
            yield return m_Hud.FadeTo(0f, 1.8f);
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_bye"));
            yield return WaitForAll(m_Byes, SayGoodbye, null, L("ch8_hint_bye_city"));

            // Toto last, up in her arms; then straight to the page of the heels, never back to the room (N-246), and the white out of it.
            m_Hud.SetObjective(L("ch8_obj_toto_up"));
            yield return WaitForInteract(m_LiftToto, L("ch8_hint_toto_up_city"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            m_Hud.SetFadeInstant(1f);     // under the pages: when they go, black, not the room
            HoldToto(true);
            yield return Pages(("ch8_page_toto_up", "N8_TotoUp"));
            StartCoroutine(HeelClicks());
            yield return Pages(("ch8_page_heels", "N8_Heels"));
            Effect("SFX-116", "SFX-14", Player.position, 0.9f);
            // The same light she came into Oz by (Ch1DoorLight), the other way about: out of the black into white, and it stays white into the farm (N-247).
            WhiteAtOnce();
            m_Hud.SetFadeInstant(1f);
            yield return m_Hud.FadeTo(0f, 1.6f);
            Sound?.PlayMusic(null, 1.5f);
            HoldToto(false);
        }

        IEnumerator SayGoodbye(Interactable which)
        {
            int who = System.Array.IndexOf(m_Byes, which);
            var body = who switch { 0 => m_Lion, 1 => m_TinMan, 2 => m_Scarecrow, _ => m_Glinda };
            // Up to them, and stopping short of where they would step aside for her (N-222: one turned and gave way before the page came). The hug itself is the page.
            var away = Vector3.ProjectOnPlane(Player.position - body.position, Vector3.up).normalized;
            yield return WalkHerTo(body.position + away * (who == 0 ? 1.9f : 1.2f), 0.1f, 3f);
            yield return Face(Player, body.position, 0.25f);
            // The hug itself is a page (N-187): the book's words over the picture.
            switch (who)
            {
                case 0:
                    yield return Pages(("ch8_narr_bye_lion", "N8_ByeLion"));
                    yield return Conversation((LionName, L("ch8_lion_bye")), (Dorothy, L("ch8_dor_bye_lion")));
                    break;
                case 1:
                    yield return Pages(("ch8_narr_bye_tin", "N8_ByeTin"));
                    yield return Conversation((Dorothy, L("ch8_dor_bye_tin")), (TinName, L("ch8_tin_bye")));
                    break;
                case 2:
                    yield return Pages(("ch8_narr_bye_sc", "N8_ByeScarecrow"));
                    yield return Conversation((ScarecrowName, L("ch8_sc_bye")), (Dorothy, L("ch8_dor_bye_sc")));
                    break;
                default:
                    yield return Pages(("ch8_narr_bye_glinda_city", "N8_ByeGlinda"));
                    break;
            }
        }

        /// <summary>Three knocks under the heels' page: low, middle, high (音效).</summary>
        IEnumerator HeelClicks()
        {
            yield return new WaitForSeconds(1.2f);
            for (int knock = 0; knock < 3; knock++)
            {
                Effect("SFX-115_heel_click_" + "abc"[knock], "UI-02", Player.position, 0.65f + knock * 0.15f);
                yield return new WaitForSeconds(0.55f);
            }
        }

        /// <summary>Exposure up until the picture is pure white, or down from it.</summary>
        IEnumerator WhiteOut(bool up, float seconds)
        {
            const float peak = 11f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (m_Adjustments != null)
                    m_Adjustments.postExposure.value = m_BaseExposure + peak * (up ? k * k : 1f - k);
                yield return null;
            }
            if (m_Adjustments != null)
                m_Adjustments.postExposure.value = m_BaseExposure + (up ? peak : 0f);
            // The lens dirt back once the white has gone (it showed as a stain in the white, N-247).
            if (!up && m_Bloom != null)
                m_Bloom.dirtIntensity.value = m_BaseDirt;
            else if (up && m_Bloom != null)
                m_Bloom.dirtIntensity.value = 0f;
        }

        // ---- 7: home ----

        IEnumerator TheHome()
        {
            // Lying in the grass where she rolled, the white still over everything.
            if (m_Adjustments != null)
                m_Adjustments.postExposure.value = m_BaseExposure + 11f;
            m_Hud.SetFadeInstant(0f);
            var lyingAt = m_WakeSpot.position + Vector3.up * (0.05f - k_GrassLower);     // the clip lies at bed height
            var facing = m_WakeSpot.rotation;
            Put(m_Toto.transform, m_WakeSpot.position + m_WakeSpot.rotation * new Vector3(-1f, 0f, 1.5f), m_WakeSpot.eulerAngles.y);
            m_Player.Teleport(lyingAt, facing);
            StartLying(false);
            Player.SetPositionAndRotation(lyingAt, facing);
            Effect("SFX-117", "SFX-99", lyingAt, 0.8f);
            m_Milking = true;
            StartCoroutine(Milking());
            yield return WhiteOut(false, 3.6f);
            yield return new WaitForSeconds(0.6f);

            // "Good gracious!" She sits up and gets to her feet, and is free at once (N-248): the book's words come while she looks about her.
            yield return GetUp(m_WakeSpot.position);
            StopLying(m_WakeSpot.position, facing);
            InStockings();
            SetPlayerControl(true);
            Music("MUS-80", "MUS-02", 6f);
            StartCoroutine(Musing(2f, (Dorothy, L("ch8_dor_gracious"))));
            StartCoroutine(KansasWords());
            m_Hud.SetObjective(L("ch8_obj_home"));
            Mark(m_HugSpot);
            yield return new WaitUntil(() => PlanarDistance(Player.position, m_HugSpot.position) < 1.6f);
            Unmark(m_HugSpot);
            m_Hud.ClearObjective();

            // At the spot (N-249): the view turns to the door, it opens, Em comes out to her, the hug, and Henry running from the cow.
            SetPlayerControl(false);
            m_Look.LookEnabled = false;
            var door = m_HomeDoor.position;
            StartCoroutine(Face(Player, door, 0.6f));
            yield return m_Look.LookToward(Player.position + Vector3.up * 1.4f, door + Vector3.up * 1.2f, 1.1f);
            yield return EmComesOut();
            m_Look.LookEnabled = true;
            yield return Face(Player, m_Em.position, 0.2f);
            yield return Pages(("ch8_page_em_hug", "N8_HugEm"));

            // The last words in the book; Henry is up and running meanwhile.
            var toEm = Vector3.ProjectOnPlane(m_Em.position - Player.position, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, toEm);
            if (Vector3.Dot(m_Henry.position - Player.position, side) < 0f)
                side = -side;
            var byHer = Player.position + side * 1.3f + toEm * 0.4f;
            // Not against the house or the barrel: the other side of her then.
            if (Physics.CheckSphere(byHer + Vector3.up * 1.1f, 0.75f, ~0, QueryTriggerInteraction.Ignore))
                byHer = Player.position - side * 1.3f + toEm * 0.4f;
            var henryComes = StartCoroutine(HenryComes(byHer));
            yield return Conversation((EmName, L("ch8_em_001")), (Dorothy, L("ch8_dor_oz")));
            yield return henryComes;
            yield return Face(m_Henry, Player.position, 0.3f);
            // Toto back from the barn to her, at her heel and clear of all three (N-98: no one through anyone).
            m_Toto.MoveTo(ClearOfThem(Player.position - toEm * 0.9f - side * 0.4f, 0.8f), true);
            yield return Conversation((HenryName, L("ch8_henry_001")));
            m_Toto.Follow(Player);

            // After that it is hers. She may stay as long as she wants; the house is there when she is ready.
            foreach (var one in new[] { m_TalkEm, m_TalkHenry, m_PatToto })
                one.enabled = true;
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch8_obj_home"));
            // One mark at the door: the F spot's own (N-225).
            m_GoIn.enabled = true;
            yield return WaitForInteract(m_GoIn);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            foreach (var one in new[] { m_TalkEm, m_TalkHenry, m_PatToto })
                one.enabled = false;
            m_Toto.Stay();
            // In at the door: the door opens and the picture goes dark quickly; the rest is pages (N-249).
            AudioDirector.PlayAt("SFX-11_door_open", m_HomeDoor.position, 0.4f);     // the farmhouse door, the prologue's (音效)
            if (m_HomeDoorLeaf != null)
                StartCoroutine(RotateLocal(m_HomeDoorLeaf, Quaternion.Euler(0f, -75f, 0f) * m_HomeDoorShut, 1.2f));
            m_WindowLight.SetActive(true);
            if (m_WindowGlass != null && m_GlassLit != null)
                m_WindowGlass.sharedMaterial = m_GlassLit;
            yield return m_Hud.FadeTo(1f, 0.6f);
        }

        /// <summary>The book's words over the farm while she can walk: where she is, then the shoes.</summary>
        IEnumerator KansasWords()
        {
            yield return new WaitForSeconds(1.2f);
            yield return Told("ch8_narr_kansas");
            m_TotoBark.Bark();
            m_Toto.MoveTo(m_BarnSpot.position, true);
            yield return Told("ch8_narr_stockings");
        }

        /// <summary>Out of the front door, which opens for her and shuts behind her, and over to the little girl.</summary>
        IEnumerator EmComesOut()
        {
            m_HomeDoorShut = m_HomeDoorLeaf != null ? m_HomeDoorLeaf.localRotation : Quaternion.identity;
            AudioDirector.PlayAt("SFX-11_door_open", m_HomeDoor.position, 0.4f);
            if (m_HomeDoorLeaf != null)
                yield return RotateLocal(m_HomeDoorLeaf, Quaternion.Euler(0f, -75f, 0f) * m_HomeDoorShut, 0.8f);
            var door = m_EmDoor.position;
            door.y = m_Em.position.y;
            m_Em.position = door;     // out of the house (her pivot is at her middle)
            m_Em.rotation = Quaternion.LookRotation(Vector3.back);
            if (m_HomeDoorLeaf != null)
                StartCoroutine(ShutTheDoorAfter(2.2f));
            StartCoroutine(Told("ch8_narr_em_out"));
            var toHer = Vector3.ProjectOnPlane(Player.position - m_Em.position, Vector3.up);
            yield return WalkTo(m_Em, m_Em.position + toHer.normalized * Mathf.Max(0f, toHer.magnitude - 0.95f), Ch0Director.k_WalkSpeed * 1.3f);
            yield return Face(m_Em, Player.position, 0.2f);
        }

        /// <summary>The nearest of a ring of places round her, starting at <paramref name="want"/>, at least <paramref name="clear"/> from her, Em and Henry.</summary>
        Vector3 ClearOfThem(Vector3 want, float clear)
        {
            var her = Player.position;
            var from = want - her;
            for (int i = 0; i < 12; i++)
            {
                var at = her + Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * 30f * ((i + 1) / 2), 0f) * from;
                if (new[] { Player, m_Em, m_Henry }.All(one => Vector3.ProjectOnPlane(one.position - at, Vector3.up).magnitude >= clear))
                    return at;
            }
            return want;
        }

        Quaternion m_HomeDoorShut = Quaternion.identity;
        bool m_Milking;

        IEnumerator ShutTheDoorAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            AudioDirector.PlayAt("SFX-11_door_close", m_HomeDoor.position, 0.3f);
            yield return RotateLocal(m_HomeDoorLeaf, m_HomeDoorShut, 0.7f);
        }

        /// <summary>The milk in the pail, now and then, while he sits at the cow (音效's SFX-118); silent without it.</summary>
        IEnumerator Milking()
        {
            var at = m_Henry.position;
            while (m_Milking)
            {
                if (AudioDirector.Has("SFX-118"))
                    AudioDirector.PlayAt("SFX-118", at, 0.35f);
                yield return new WaitForSeconds(2.8f);
            }
        }

        /// <summary>He gets up off the stool and comes running from the cow, the pail left by her (N-185), a walk for the last two metres.</summary>
        IEnumerator HenryComes(Vector3 byHer)
        {
            m_Milking = false;
            if (m_HenryAnimator != null && m_HenryStandUp > 0f)
                yield return HenryStandsUp();
            var run = Vector3.ProjectOnPlane(m_Henry.position - byHer, Vector3.up);
            if (run.magnitude > 2.2f)
                yield return WalkTo(m_Henry, byHer + run.normalized * 2.2f, Ch0Director.k_RunSpeed);
            yield return WalkTo(m_Henry, byHer, Ch0Director.k_WalkSpeed);
        }

        // ---- The end ----

        IEnumerator TheEnd()
        {
            Music("MUS-81", "MUS-74", 2f);
            m_Hud.SetFadeInstant(1f);
            // The last page is the tall picture's foot: the ending waits under it and, when it is read, the view climbs on from there, no black between (N-261).
            var ending = Ch8Ending.Prepare(m_Hud, m_LastPageTall != null ? m_LastPageTall : PageArt("N8_Shoes"), m_TheEndZh, m_TheEndEn);
            m_Hud.LiftLastPageOnto = push =>
            {
                ending.Reveal(m_Hud, push);
                StartCoroutine(Ch8Ending.Run(m_Hud, ending));
            };
            yield return Pages(("ch8_page_epi_sc", "N8_Scarecrow"), ("ch8_page_epi_tin", "N8_Tin"), ("ch8_page_epi_lion", "N8_Lion"), ("ch8_page_epi_free", "N8_Free"), ("ch8_page_epi_shoes", "N8_Shoes"));
            while (!ending.Done)
                yield return null;
            GameSettings.CompleteChapter(8);
            Sound?.PlayMusic(null, 1.5f);
            MainMenu.ShowTitleNext();
            ChapterFlow.Load(ChapterFlow.MenuScene);
        }
    }

    /// <summary>One line of the ending's words, where it sits on the tall picture (EndingCredits.json, N-261: the words placed there with Sonnet's editor).</summary>
    [System.Serializable]
    public class EndingItem
    {
        public string key = "";
        public float x, y, size, width;
        public string style = "body", lettering = "", format = "", appear = "rise";
        /// <summary>"" = always; "ending" = only at the end of the game; "credits" = only on the credits screen opened from Settings (the sources of the sounds and music, N-270), not at the end of the game.</summary>
        public string only = "";
    }

    /// <summary>EndingCredits.json: the picture the words sit on, how long the climb takes (0: by its height), and the words.</summary>
    [System.Serializable]
    public class EndingCreditsData
    {
        public int version = 1;
        public string picture = "N8_Shoes_Tall";
        public float pictureWidth = 1536f, pictureHeight = 4280f, climbSeconds;
        public EndingItem[] items;
    }

    /// <summary>
    /// The very end (N-249, N-250, N-261; the user: 「顺着从那个鞋子的镜头往上移，然后上面会写致谢和感谢游玩之类的话」): the last page is the bottom of the tall picture,
    /// and when it is read the picture does not go: the view climbs it from the silver shoe in the sand into the stars, slow and even with a soft start and stop,
    /// and the words painted on it come in as they rise into view (where they sit, EndingCredits.json); held on the stars at the top with the thanks;
    /// any key (or a click) back to the title page. The sound and music credits are the menu's, not here. Its own canvas under Hud (so the last page lifts off it);
    /// the font is Hud's, so the language setting holds; every word is Ch8.tsv's. <see cref="Build"/> lays it out and <see cref="Ending.At"/> poses it from the time
    /// alone, so the edit-mode shots sample it at fixed times.
    /// </summary>
    public static class Ch8Ending
    {
        public const string LiveName = "EndingCredits", DefaultName = "EndingCreditsDefault";
        const string k_LiveFile = "_Project/Resources/EndingCredits.json";

        /// <summary>Hud's canvas is 10: this one under it, so the narration page lies over the picture until it lifts.</summary>
        public const int k_Order = 9;

        /// <summary>Seconds: the key's hint after the climb stops; its fade; the going to black.</summary>
        const float k_PressAfter = 2.5f, k_PressIn = 1.5f;
        /// <summary>The climb's clock: the longest frame it counts in full, seconds, and how much of each new frame goes into its even pace.</summary>
        const float k_LongestFrame = 0.05f, k_FrameEvening = 0.15f;
        /// <summary>Where a line comes in, as shares of the screen's height from its foot: it starts there and is whole a little higher.</summary>
        const float k_AppearFrom = 0.22f, k_AppearOver = 0.14f;
        static readonly Color k_Words = new(0.95f, 0.93f, 0.86f), k_Heading = new(0.86f, 0.74f, 0.46f);

        /// <summary>How long the climb takes: about eight seconds a screen, never under 25 or over 40 (the commander: slow).</summary>
        public static float ClimbSeconds(float rise, float screen) => Mathf.Clamp(6f + rise / screen * 8f, 25f, 40f);

        /// <summary>The climb's progress, 0 to 1: speeding up over the first fifth, even, slowing over the last fifth (its speed a trapezoid, so it never hurries).</summary>
        public static float Climb(float t)
        {
            const float a = 0.2f, top = 1f / (1f - a);
            t = Mathf.Clamp01(t);
            if (t < a)
                return 0.5f * top * t * t / a;
            if (t > 1f - a)
                return 1f - 0.5f * top * (1f - t) * (1f - t) / a;
            return top * (t - 0.5f * a);
        }

        /// <summary>The words' places now (the live file in the editor, so Sonnet's tool shows at once; the packed copy in a build), else the default, else none.</summary>
        public static EndingCreditsData Load()
        {
            string json = null;
#if UNITY_EDITOR
            try
            {
                string path = System.IO.Path.Combine(Application.dataPath, k_LiveFile);
                if (System.IO.File.Exists(path))
                    json = System.IO.File.ReadAllText(path);
            }
            catch (System.Exception) { }
#endif
            return Parse(json) ?? Parse(Resources.Load<TextAsset>(LiveName)?.text) ?? Parse(Resources.Load<TextAsset>(DefaultName)?.text)
                ?? new EndingCreditsData { items = new EndingItem[0] };
        }

        static EndingCreditsData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                var data = JsonUtility.FromJson<EndingCreditsData>(json);
                return data != null && data.items != null && data.pictureWidth > 0f && data.pictureHeight > 0f ? data : null;
            }
            catch (System.Exception)
            {
                return null;
            }
        }

        /// <summary>A screen-filling canvas of its own, Hud's font kept for the words.</summary>
        static GameObject Canvas(string name, int order)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.pixelPerfect = false;       // or a slow climb moves a whole pixel at a time
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            return canvasGo;
        }

        static T Fill<T>(string name, Transform under) where T : Graphic
        {
            var fill = new GameObject(name).AddComponent<T>();
            fill.transform.SetParent(under, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        static readonly Color k_Night = new(0.02f, 0.03f, 0.09f);

        /// <summary>A band of the strip, from <paramref name="bottom"/> up <paramref name="high"/>, across its width.</summary>
        static RectTransform Band(Graphic g, RectTransform strip, float bottom, float high)
        {
            g.transform.SetParent(strip, false);
            var r = g.rectTransform;
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0f, bottom);
            r.sizeDelta = new Vector2(0f, high);
            return r;
        }

        /// <summary>
        /// When the tall picture is missing: the last page at the foot of a strip as high as the tall one would be, a night above it (from the dusk at the
        /// picture's top); no stars of its own (square dots read as dead pixels next to the painted ones, the commander 2026-11-08).
        /// </summary>
        static void StandInSky(RectTransform strip, Texture picture, float width, float high)
        {
            float picHigh = width * picture.height / picture.width, skyHigh = high - picHigh;
            var page = new GameObject("Page").AddComponent<RawImage>();
            page.texture = picture;
            Band(page, strip, 0f, picHigh);
            var ramp = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var dusk = new Color(0.22f, 0.27f, 0.54f, 0f);
            for (int y = 0; y < 64; y++)
            {
                float k = y / 63f;
                var c = Color.Lerp(dusk, k_Night, Mathf.SmoothStep(0f, 1f, k));
                c.a = Mathf.Clamp01(k * (skyHigh + 360f) / 360f);     // clear low over the picture, whole by its top edge
                ramp.SetPixel(0, y, c);
            }
            ramp.Apply();
            var night = new GameObject("Night").AddComponent<RawImage>();
            night.texture = ramp;
            Band(night, strip, picHigh - 360f, skyHigh + 360f);
        }

        /// <summary>"The next day": black, the words in the UI font in the middle, held, gone (N-241, N-268: typed, never a picture of the words).</summary>
        public static IEnumerator Card(Hud hud, UnityEngine.Localization.LocalizedString words)
        {
            var canvasGo = Canvas("Ch8Card", 4990);
            var group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Fill<Image>("Black", canvasGo.transform).color = Color.black;
            var label = new GameObject("Words").AddComponent<TMPro.TextMeshProUGUI>();
            label.transform.SetParent(canvasGo.transform, false);
            label.font = hud.ObjectiveLabel.GetComponentInChildren<TMPro.TMP_Text>(true).font;
            var wordsOp = words.GetLocalizedStringAsync();
            if (!wordsOp.IsDone)
                yield return wordsOp;
            label.text = wordsOp.Result;
            label.fontSize = 72f;
            label.characterSpacing = 8f;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.color = k_Words;
            label.rectTransform.sizeDelta = new Vector2(1400f, 200f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                group.alpha = Mathf.SmoothStep(0f, 1f, t / 0.8f);
                yield return null;
            }
            group.alpha = 1f;
            yield return new WaitForSeconds(2.2f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                group.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 0.8f);
                yield return null;
            }
            Object.Destroy(canvasGo);
        }

        /// <summary>Everything the ending shows, laid out once; <see cref="At"/> poses it at a time.</summary>
        public sealed class Ending
        {
            public GameObject SkyCanvas;
            public CanvasGroup Group;
            public RectTransform Strip;        // moved down to climb: under it the picture and the words, each on a canvas of its own (N-274), so moving it rebuilds neither
            public float StartAt, EndAt, ClimbFor, FrameHigh, PressAt, StartScale = 1f;
            public readonly List<(Graphic graphic, float y, string appear)> Lines = new();
            public TMPro.TMP_Text Press;
            /// <summary>How each line was last posed (-1: not yet): only a line on its way in is written again, a whole or an unseen one leaves its canvas alone (N-274).</summary>
            float[] m_Posed;
            float m_PressPosed = -1f, m_ScalePosed = -1f;
            /// <summary>Lines written by the last <see cref="At"/>, for the edit-mode check.</summary>
            public int LinesWritten { get; private set; }

            float m_FrameEven;
            /// <summary>The climb's own clock, seconds.</summary>
            public float Clock { get; private set; }

            public void RestartClock()
            {
                Clock = 0f;
                m_FrameEven = 0f;
            }

            /// <summary>
            /// One frame's seconds onto the climb's clock (N-274, 「不太顺滑」): unscaled, so nothing that plays with game time reaches it; a long frame cut short, so the picture
            /// never jumps after a hitch, it only falls that little behind; and evened over a few frames, since the measured time of frames that show evenly still jitters.
            /// </summary>
            public float Step(float frame)
            {
                frame = Mathf.Min(frame, k_LongestFrame);
                m_FrameEven = m_FrameEven <= 0f ? frame : Mathf.Lerp(m_FrameEven, frame, k_FrameEvening);
                Clock += m_FrameEven;
                return Clock;
            }

            public float Rise => StartAt - EndAt;

            public void At(float t)
            {
                float climbed = Climb(t / ClimbFor);
                float y = Mathf.Lerp(StartAt, EndAt, climbed);
                // The last page was a little drawn in (Hud's slow push, about the screen's middle): eased back to the picture's own size as the climb starts.
                float scale = Mathf.Lerp(StartScale, 1f, Mathf.SmoothStep(0f, 1f, t / 2.5f));
                float middle = FrameHigh * 0.5f;
                Strip.anchoredPosition = new Vector2(0f, middle + scale * (y - middle));
                if (scale != m_ScalePosed)
                {
                    Strip.localScale = new Vector3(scale, scale, 1f);
                    m_ScalePosed = scale;
                }
                m_Posed ??= System.Linq.Enumerable.Repeat(-1f, Lines.Count).ToArray();
                LinesWritten = 0;
                for (int i = 0; i < Lines.Count; i++)
                {
                    var (graphic, at, appear) = Lines[i];
                    float k = 1f;
                    if (appear != "none")
                        k = Mathf.SmoothStep(0f, 1f, ((y + at) / FrameHigh - k_AppearFrom) / k_AppearOver);
                    if (k == m_Posed[i])
                        continue;
                    m_Posed[i] = k;
                    LinesWritten++;
                    var c = graphic.color;
                    c.a = k;
                    graphic.color = c;
                    graphic.rectTransform.anchoredPosition = new Vector2(graphic.rectTransform.anchoredPosition.x, at - (appear == "rise" ? 18f * (1f - k) : 0f));
                }
                float press = 0.6f * Mathf.SmoothStep(0f, 1f, (t - PressAt) / k_PressIn);
                if (press != m_PressPosed)
                {
                    m_PressPosed = press;
                    var p = Press.color;
                    p.a = press;
                    Press.color = p;
                }
            }

            System.Action m_WorldBack;

            /// <summary>
            /// For the climb: the picture covers the screen, so the world behind it stops being drawn (N-274: the whole farm, grass, shadows and post, for nothing), each camera
            /// kept alive and looking at nothing, so nothing that asks for a camera goes without and the Game view doesn't say no camera is rendering; and frames
            /// in step with the screen. <see cref="WorldBack"/>, or this canvas going for any reason, puts it all back.
            /// </summary>
            public void QuietWorld()
            {
                if (m_WorldBack != null)
                    return;
                m_WorldBack = () => { };
                foreach (var camera in Camera.allCameras)
                {
                    var one = camera;
                    int mask = one.cullingMask;
                    var clear = one.clearFlags;
                    var ground = one.backgroundColor;
                    one.cullingMask = 0;
                    one.clearFlags = CameraClearFlags.SolidColor;
                    one.backgroundColor = Color.black;
                    bool post = false, shadows = false;
                    bool urp = one.TryGetComponent<UniversalAdditionalCameraData>(out var data);
                    if (urp)
                    {
                        post = data.renderPostProcessing;
                        shadows = data.renderShadows;
                        data.renderPostProcessing = false;
                        data.renderShadows = false;
                    }
                    m_WorldBack += () =>
                    {
                        if (one == null)
                            return;
                        one.cullingMask = mask;
                        one.clearFlags = clear;
                        one.backgroundColor = ground;
                        if (urp && data != null)
                        {
                            data.renderPostProcessing = post;
                            data.renderShadows = shadows;
                        }
                    };
                }
                int sync = QualitySettings.vSyncCount;
                QualitySettings.vSyncCount = 1;     // the browser keeps its own time; this is for the editor and a desktop build
                m_WorldBack += () => QualitySettings.vSyncCount = sync;
#if UNITY_EDITOR
                // The Game view only heeds vSync with its own tick on: paced to the screen here too, or the frames come as they will. Never in the web build, where it would replace the browser's own timing.
                int rate = Application.targetFrameRate;
                Application.targetFrameRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
                m_WorldBack += () => Application.targetFrameRate = rate;
#endif
                SkyCanvas.AddComponent<Ch8EndingGuard>().Gone = WorldBack;
            }

            public void WorldBack()
            {
                var back = m_WorldBack;
                m_WorldBack = null;
                back?.Invoke();
            }

            /// <summary>Under the last page as it is clicked past: the black off, this showing, at the size the page's picture had reached.</summary>
            public void Reveal(Hud hud, float push)
            {
                StartScale = push;
                At(0f);
                Group.alpha = 1f;
                hud.SetFadeInstant(0f);
            }

            public bool Done { get; set; }

            public void Destroy()
            {
                WorldBack();
                Object.Destroy(SkyCanvas);
            }
        }

        static bool Chinese => !YBR.Core.GameSettings.IsEnglish;

        static string Text(string key) => Loc.TextNow(Loc.Get("Ch8", key)) ?? key;

        /// <summary>
        /// Lays the ending out for a screen of <paramref name="aspect"/> (width over height; the canvas scales with the width, 1920 across): the picture across the
        /// width, its foot framed as the last page framed it (cover, centred), and the words where EndingCredits.json puts them, clear until they rise into view.
        /// </summary>
        public static Ending Build(Hud hud, Texture sky, Texture2D endZh, Texture2D endEn, float aspect, EndingCreditsData data = null)
            => Build(hud.ObjectiveLabel.GetComponentInChildren<TMPro.TMP_Text>(true).font, sky, endZh, endEn, aspect, data, "ending");

        /// <summary>The same with just the font (the credits screen has no Hud), and <paramref name="only"/> naming the screen: lines marked for another one are left out.</summary>
        public static Ending Build(TMPro.TMP_FontAsset font, Texture sky, Texture2D endZh, Texture2D endEn, float aspect, EndingCreditsData data, string only)
        {
            data ??= Load();
            var e = new Ending();
            float frameW = 1920f, frameH = frameW / aspect, s = frameW / data.pictureWidth, high = data.pictureHeight * s;
            e.FrameHigh = frameH;
            e.SkyCanvas = Canvas("Ch8Ending", k_Order);
            e.Group = e.SkyCanvas.AddComponent<CanvasGroup>();
            Fill<Image>("Night", e.SkyCanvas.transform).color = k_Night;
            e.Strip = new GameObject("Strip", typeof(RectTransform)).GetComponent<RectTransform>();
            e.Strip.SetParent(e.SkyCanvas.transform, false);
            e.Strip.anchorMin = new Vector2(0f, 0f);
            e.Strip.anchorMax = new Vector2(1f, 0f);
            e.Strip.pivot = new Vector2(0.5f, 0f);
            e.Strip.sizeDelta = new Vector2(0f, high);
            // Two canvases under the strip (N-274): the words change as they come in, and that must not rebuild the great picture with them.
            RectTransform Layer(string name)
            {
                var layer = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
                layer.SetParent(e.Strip, false);
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.offsetMin = layer.offsetMax = Vector2.zero;
                layer.GetComponent<Canvas>().pixelPerfect = false;
                return layer;
            }
            var pictureLayer = Layer("PictureLayer");
            var wordsLayer = Layer("WordsLayer");
            if (sky.height > sky.width * 1.2f)
                Band(new GameObject("Picture").AddComponent<RawImage>(), pictureLayer, 0f, high).GetComponent<RawImage>().texture = sky;
            else
                StandInSky(pictureLayer, sky, frameW, high);
            // The last page showed the picture's bottom 1536 x 1024 covering the screen, centred: start there, end with the top of the picture at the top.
            float pageHigh = frameW / 1.5f;
            e.StartAt = -Mathf.Max(0f, (pageHigh - frameH) * 0.5f);
            e.EndAt = -(high - frameH);
            e.ClimbFor = data.climbSeconds > 0f ? data.climbSeconds : ClimbSeconds(e.Rise, frameH);

            int found = 0;
            foreach (var id in Emeralds.Hidden)
                if (Emeralds.IsFound(id))
                    found++;
            foreach (var item in data.items)
            {
                if (!string.IsNullOrEmpty(item.only) && item.only != only)
                    continue;
                Graphic graphic;
                var end = Chinese ? endZh : endEn;
                if (item.lettering == "the_end" && end != null)
                {
                    var image = new GameObject("Lettering " + item.key).AddComponent<RawImage>();
                    image.texture = end;
                    float h = Mathf.Max(1f, item.size) * s;
                    image.rectTransform.sizeDelta = new Vector2(h * end.width / end.height, h);
                    image.color = new Color(1f, 1f, 1f, 0f);
                    graphic = image;
                }
                else
                {
                    var label = new GameObject("Line " + item.key).AddComponent<TMPro.TextMeshProUGUI>();
                    string text = Text(item.key);
                    if (item.format == "emeralds")
                        text = string.Format(text, found, Emeralds.Hidden.Length, Emeralds.Count);
                    label.font = font;
                    label.text = text;
                    label.fontSize = item.size * s;
                    label.alignment = TMPro.TextAlignmentOptions.Center;
                    var colour = item.style == "heading" ? k_Heading : k_Words;
                    label.color = new Color(colour.r, colour.g, colour.b, 0f);
                    float width = (item.width > 0f ? item.width : data.pictureWidth * 0.8f) * s;
                    label.rectTransform.sizeDelta = new Vector2(width, label.GetPreferredValues(text, width, 0f).y);
                    graphic = label;
                }
                graphic.raycastTarget = false;
                graphic.transform.SetParent(wordsLayer, false);
                var r = graphic.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
                r.pivot = new Vector2(0.5f, 0.5f);
                float at = (data.pictureHeight - item.y) * s;
                r.anchoredPosition = new Vector2((item.x - data.pictureWidth * 0.5f) * s, at);
                e.Lines.Add((graphic, at, string.IsNullOrEmpty(item.appear) ? "rise" : item.appear));
            }

            e.Press = new GameObject("Press").AddComponent<TMPro.TextMeshProUGUI>();
            e.Press.transform.SetParent(e.SkyCanvas.transform, false);
            e.Press.font = font;
            e.Press.text = Text("ch8_end_press");
            e.Press.fontSize = 24f;
            e.Press.alignment = TMPro.TextAlignmentOptions.Center;
            e.Press.color = new Color(k_Words.r, k_Words.g, k_Words.b, 0f);
            e.Press.raycastTarget = false;
            var pr = e.Press.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
            pr.sizeDelta = new Vector2(1400f, 60f);
            pr.anchoredPosition = new Vector2(0f, 64f);
            e.PressAt = e.ClimbFor + k_PressAfter;
            e.At(0f);
            return e;
        }

        /// <summary>Laid out under the pages at once and unseen (Hud's black is over it, and it is clear itself) until the last page is clicked past: <see cref="Ending.Reveal"/>.</summary>
        public static Ending Prepare(Hud hud, Texture sky, Texture2D endZh, Texture2D endEn)
        {
            var e = Build(hud, sky, endZh, endEn, (float)Screen.width / Screen.height);
            e.Group.alpha = 0f;
            return e;
        }

        public static IEnumerator Run(Hud hud, Ending e)
        {
            e.QuietWorld();
            e.RestartClock();
            float t = 0f;
#if UNITY_EDITOR
            var frames = new List<float>(4096);
#endif
            while (t < e.PressAt)
            {
                e.At(t);
                yield return null;
                if (GamePause.IsPaused)
                    continue;
#if UNITY_EDITOR
                if (t < e.ClimbFor)
                    frames.Add(Time.unscaledDeltaTime);
#endif
                t = e.Step(Time.unscaledDeltaTime);
            }
#if UNITY_EDITOR
            LogFrames(frames, e.ClimbFor);
#endif
            // Held on the stars and the thanks until a key, or a click.
            while (!PressedOn())
                yield return null;
            yield return hud.FadeTo(1f, 1.6f);
            e.Destroy();
            e.Done = true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// How the climb's frames really went, for the console after a playtest (N-274; we don't enter Play ourselves): an even 16.7 ms that still looks rough is the Game view's
        /// scale or the screen, a long p95 or many dropped frames is the machine, a good average with a long p95 is unevenness. Dropped: over 1.5 times the median frame.
        /// </summary>
        static void LogFrames(List<float> frames, float climb)
        {
            if (frames.Count == 0)
                return;
            float total = 0f;
            foreach (var f in frames)
                total += f;
            frames.Sort();
            float median = frames[frames.Count / 2];
            int dropped = 0;
            foreach (var f in frames)
                if (f > median * 1.5f)
                    dropped++;
            Debug.Log($"[YBR] Ending climb: {frames.Count} frames over {total:F1} s (planned {climb:F1} s), mean {total / frames.Count * 1000f:F1} ms, median {median * 1000f:F1} ms, p95 {frames[(int)(frames.Count * 0.95f)] * 1000f:F1} ms, longest {frames[frames.Count - 1] * 1000f:F1} ms, dropped {dropped}; " +
                $"screen {Screen.width}x{Screen.height} at {Screen.currentResolution.refreshRateRatio.value:F0} Hz, vSync {QualitySettings.vSyncCount}, target {Application.targetFrameRate}");
        }
#endif

        static bool PressedOn()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return (keys != null && keys.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }
    }

    /// <summary>Tells the ending its canvas is going, however that came about (a load from the pause menu too), so the world and the frame pacing are put back.</summary>
    public class Ch8EndingGuard : MonoBehaviour
    {
        public System.Action Gone;

        void OnDestroy() => Gone?.Invoke();
    }
}
