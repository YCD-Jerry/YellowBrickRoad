using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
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
            m_PatToto.Interacted += _ => { if (!m_Talking) { m_TotoBark.Bark(); m_Hud.Say(null, L("ch8_narr_toto_pat"), 3f); } };
        }

        bool m_Talking;

        IEnumerator SmallTalk((UnityEngine.Localization.LocalizedString who, string key) said)
        {
            m_Talking = true;
            yield return Musing(3f, (said.who, L(said.key)));
            m_Talking = false;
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
            yield return Pages(("ch8_page_epi_sc", "N8_Scarecrow"), ("ch8_page_epi_tin", "N8_Tin"), ("ch8_page_epi_lion", "N8_Lion"), ("ch8_page_epi_free", "N8_Free"), ("ch8_page_epi_shoes", "N8_Shoes"));
            // The last picture, and the view going slowly up it into the stars, where the thanks come (N-249, N-250).
            yield return Ch8Ending.Run(m_Hud, m_LastPageTall != null ? m_LastPageTall : PageArt("N8_Shoes"), m_TheEndZh, m_TheEndEn);
            GameSettings.CompleteChapter(8);
            Sound?.PlayMusic(null, 1.5f);
            MainMenu.ShowTitleNext();
            ChapterFlow.Load(ChapterFlow.MenuScene);
        }
    }

    /// <summary>
    /// The very end (N-249, N-250; the user: 「顺着从那个鞋子的镜头往上移，然后上面会写致谢和感谢游玩之类的话」): the last picture climbed from the silver shoe in the sand
    /// up into the stars, slow and even with a soft start and stop; held on the night; the credits come in there line by line and go; then the thanks and the emeralds;
    /// any key (or a click) back to the title page. Its own canvases so Hud stays as it is; the font is Hud's, so the language setting holds; every word is Ch8.tsv's.
    /// <see cref="Build"/> lays it all out and <see cref="Ending.At"/> poses it from the time alone, so the edit-mode shots sample it at fixed times.
    /// </summary>
    public static class Ch8Ending
    {
        /// <summary>
        /// The credits, a few to a page so each page has room round it (Apple HIG: centred, air, slow): (heading or null, line). Who and what from
        /// docs/licenses/music.md and SourceArt's source lists (never the README). The first page opens with the end's lettering.
        /// </summary>
        static readonly (string heading, string line)[][] k_Credits =
        {
            new[] { ("ch8_credit_story_h", "ch8_end_book"), ("ch8_credit_made_h", "ch8_end_made"), (null, "ch8_end_with"), ("ch8_credit_art_h", "ch8_credit_art") },
            new[] { ("ch8_credit_music_h", "ch8_credit_music_macleod"), (null, "ch8_credit_music_tracks1"), (null, "ch8_credit_music_tracks2"), (null, "ch8_credit_music_more"), (null, "ch8_credit_music_cc0") },
            new[] { ("ch8_credit_sound_h", "ch8_credit_sound"), (null, "ch8_credit_sound_oga"), (null, "ch8_credit_lion"), (null, "ch8_credit_sound_cc0") },
        };

        /// <summary>
        /// Seconds: the stars held before the words; one line after another; each coming in; a page held (by how much it says); going; between pages;
        /// before the thanks; the thanks coming in; the key's hint after them.
        /// </summary>
        const float k_Settle = 1.6f, k_LineGap = 0.45f, k_LineIn = 1.4f, k_PageOut = 1.4f, k_PageGap = 0.6f, k_ThanksGap = 0.8f, k_ThanksIn = 2.2f, k_PressAfter = 3.5f, k_PressIn = 1.5f;
        static float PageHeld(int characters) => Mathf.Clamp(3f + characters * 0.035f, 5f, 10f);
        const float k_TextWidth = 1320f;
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

        /// <summary>A screen-filling canvas of its own over everything, Hud's font kept for the words.</summary>
        static GameObject Canvas(string name, int order)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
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

        /// <summary>
        /// The stand-in for the tall picture: the last page across the width at the bottom, a night sky two screens high over it (its colour from the dusk at the picture's top
        /// to the night), and stars in it. Returns the strip; <paramref name="rise"/> is how far it moves down to bring its top into view.
        /// </summary>
        static RectTransform StandInSky(Transform under, Texture picture, Rect frame, out float rise)
        {
            float picHigh = frame.width * picture.height / picture.width, skyHigh = frame.height * 2f;
            var strip = new GameObject("Strip", typeof(RectTransform)).GetComponent<RectTransform>();
            strip.SetParent(under, false);
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.sizeDelta = new Vector2(0f, picHigh + skyHigh);
            RectTransform Band(Graphic g, float bottom, float high)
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
            var page = new GameObject("Page").AddComponent<RawImage>();
            page.texture = picture;
            Band(page, 0f, picHigh);
            // Dusk to night: a soft ramp, overlapping the picture's top a little so there is no seam.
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
            Band(night, picHigh - 360f, skyHigh + 360f);
            var random = new System.Random(1900);
            for (int i = 0; i < 90; i++)
            {
                var star = new GameObject("Star").AddComponent<Image>();
                float y = picHigh + 80f + (float)random.NextDouble() * (skyHigh - 80f);
                float size = 2f + (float)random.NextDouble() * 3f;
                star.color = new Color(1f, 0.97f, 0.88f, Mathf.Lerp(0.25f, 1f, (y - picHigh) / skyHigh) * (0.5f + 0.5f * (float)random.NextDouble()));
                var r = Band(star, y, size);
                r.anchorMin = r.anchorMax = new Vector2((float)random.NextDouble(), 0f);
                r.sizeDelta = new Vector2(size, size);
            }
            rise = Mathf.Max(0f, picHigh + skyHigh - frame.height);
            return strip;
        }

        /// <summary>"The next day": black, the lettering (or the words in Hud's font until it comes) in the middle, held, gone (N-241).</summary>
        public static IEnumerator Card(Hud hud, UnityEngine.Localization.LocalizedString words, Texture2D zh, Texture2D en)
        {
            var canvasGo = Canvas("Ch8Card", 4990);
            var group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Fill<Image>("Black", canvasGo.transform).color = Color.black;
            bool chinese = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("zh") ?? true;
            var lettering = chinese ? zh : en;
            if (lettering != null)
            {
                var word = new GameObject("Lettering").AddComponent<RawImage>();
                word.transform.SetParent(canvasGo.transform, false);
                word.texture = lettering;
                word.rectTransform.sizeDelta = new Vector2(lettering.width * 0.6f, lettering.height * 0.6f);
            }
            else
            {
                var label = new GameObject("Words").AddComponent<TMPro.TextMeshProUGUI>();
                label.transform.SetParent(canvasGo.transform, false);
                label.font = hud.ObjectiveLabel.GetComponentInChildren<TMPro.TMP_Text>(true).font;
                label.text = words.GetLocalizedString();
                label.fontSize = 84f;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.color = new Color(0.95f, 0.93f, 0.86f);
                label.rectTransform.sizeDelta = new Vector2(1400f, 200f);
            }
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                group.alpha = t / 0.6f;
                yield return null;
            }
            group.alpha = 1f;
            yield return new WaitForSeconds(2.2f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                group.alpha = 1f - t / 0.6f;
                yield return null;
            }
            Object.Destroy(canvasGo);
        }

        /// <summary>Everything the ending shows, laid out once; <see cref="At"/> poses it at a time.</summary>
        public sealed class Ending
        {
            public GameObject SkyCanvas, WordCanvas;
            public RawImage Picture;         // the tall picture, climbed by its uvRect
            public RectTransform Strip;      // or the stand-in, moved down
            public float Shown, Rise, ClimbFor;
            public CanvasGroup Thanks;
            public readonly List<(CanvasGroup page, float outAt)> Pages = new();
            public readonly List<(Graphic graphic, float y, float from)> Lines = new();
            public TMPro.TMP_Text Press;
            public float ThanksAt, PressAt;

            public void At(float t)
            {
                float climbed = Climb(t / ClimbFor);
                if (Picture != null)
                    Picture.uvRect = new Rect(0f, (1f - Shown) * climbed, 1f, Shown);
                if (Strip != null)
                    Strip.anchoredPosition = new Vector2(0f, -Rise * climbed);
                foreach (var (graphic, y, from) in Lines)
                {
                    float k = Mathf.SmoothStep(0f, 1f, (t - from) / k_LineIn);
                    var c = graphic.color;
                    c.a = k;
                    graphic.color = c;
                    graphic.rectTransform.anchoredPosition = new Vector2(0f, y - 14f * (1f - k));
                }
                foreach (var (page, outAt) in Pages)
                    page.alpha = 1f - Mathf.SmoothStep(0f, 1f, (t - outAt) / k_PageOut);
                Thanks.alpha = Mathf.SmoothStep(0f, 1f, (t - ThanksAt) / k_ThanksIn);
                var p = Press.color;
                p.a = 0.6f * Mathf.SmoothStep(0f, 1f, (t - PressAt) / k_PressIn);
                Press.color = p;
            }

            public void Destroy()
            {
                Object.Destroy(WordCanvas);
                Object.Destroy(SkyCanvas);
            }
        }

        static bool Chinese => UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("zh") ?? true;

        static string Text(string key) => Loc.Get("Ch8", key).GetLocalizedString() ?? key;

        /// <summary>
        /// Lays the ending out for a screen of <paramref name="aspect"/> (width over height; the canvases scale with the width, 1920 across): the picture at its foot,
        /// the credits (the end's lettering over them) and the thanks, all clear, posed by <see cref="Ending.At"/>.
        /// </summary>
        public static Ending Build(Hud hud, Texture sky, Texture2D endZh, Texture2D endEn, float aspect)
        {
            var e = new Ending();
            var frame = new Rect(0f, 0f, 1920f, 1920f / aspect);
            e.SkyCanvas = Canvas("Ch8Sky", 4995);
            Fill<Image>("Night", e.SkyCanvas.transform).color = k_Night;
            if (sky.height > sky.width * 1.2f)
            {
                // GPT's tall picture (N8_Shoes_Tall), climbed as it is.
                e.Picture = Fill<RawImage>("Sky", e.SkyCanvas.transform);
                e.Picture.texture = sky;
                float high = frame.width * sky.height / sky.width;
                e.Shown = Mathf.Min(1f, frame.height / high);
                e.Rise = Mathf.Max(0f, high - frame.height);
            }
            else
                e.Strip = StandInSky(e.SkyCanvas.transform, sky, frame, out e.Rise);     // until it comes: the last page with a night put over it
            e.ClimbFor = ClimbSeconds(e.Rise, frame.height);

            e.WordCanvas = Canvas("Ch8Ending", 5000);
            var font = hud.ObjectiveLabel.GetComponentInChildren<TMPro.TMP_Text>(true).font;
            TMPro.TMP_Text Label(Transform under, string text, float size, Color colour, float width = k_TextWidth)
            {
                var label = new GameObject("Line").AddComponent<TMPro.TextMeshProUGUI>();
                label.transform.SetParent(under, false);
                label.font = font;
                label.text = text;
                label.fontSize = size;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.color = new Color(colour.r, colour.g, colour.b, 0f);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(width, label.GetPreferredValues(text, width, 0f).y);
                return label;
            }
            CanvasGroup Group(string name)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(e.WordCanvas.transform, false);
                ((RectTransform)go.transform).anchorMin = Vector2.zero;
                ((RectTransform)go.transform).anchorMax = Vector2.one;
                ((RectTransform)go.transform).offsetMin = ((RectTransform)go.transform).offsetMax = Vector2.zero;
                return go.AddComponent<CanvasGroup>();
            }
            RawImage Lettering(Transform under, Texture2D art, float widest, float highest)
            {
                var image = new GameObject("Lettering").AddComponent<RawImage>();
                image.transform.SetParent(under, false);
                image.texture = art;
                float scale = Mathf.Min(widest / art.width, highest / art.height, 0.75f);
                image.rectTransform.sizeDelta = new Vector2(art.width * scale, art.height * scale);
                image.color = new Color(1f, 1f, 1f, 0f);
                return image;
            }

            // The credits, page by page: heading and lines, each page's block centred, its lines one after another in, held, gone.
            float from = e.ClimbFor + k_Settle;
            for (int n = 0; n < k_Credits.Length; n++)
            {
                var page = Group("Credits" + n);
                var stack = new List<(Graphic graphic, float high, float gapBefore)>();
                void Stack(Graphic graphic, float gapBefore) => stack.Add((graphic, graphic.rectTransform.sizeDelta.y, stack.Count == 0 ? 0f : gapBefore));
                int characters = 0;
                if (n == 0)
                {
                    var end = Chinese ? endZh : endEn;
                    Stack(end != null ? Lettering(page.transform, end, 700f, 130f) : Label(page.transform, Text("ch8_end_title"), 72f, k_Words), 0f);
                }
                foreach (var (heading, line) in k_Credits[n])
                {
                    if (heading != null)
                        Stack(Label(page.transform, Text(heading), 22f, k_Heading), n == 0 && stack.Count == 1 ? 64f : 48f);
                    var words = Text(line);
                    characters += words.Length;
                    Stack(Label(page.transform, words, 28f, k_Words), heading != null ? 10f : 12f);
                }
                float total = 0f;
                foreach (var (_, high, gap) in stack)
                    total += high + gap;
                float top = total * 0.5f;
                for (int i = 0; i < stack.Count; i++)
                {
                    top -= stack[i].gapBefore;
                    e.Lines.Add((stack[i].graphic, top - stack[i].high * 0.5f, from + i * k_LineGap));
                    top -= stack[i].high;
                }
                float outAt = from + (stack.Count - 1) * k_LineGap + k_LineIn + PageHeld(characters);
                e.Pages.Add((page, outAt));
                from = outAt + k_PageOut + k_PageGap;
            }

            // The thanks, typed (N-251, the user: 「我这些字直接用打字打出来就 OK 了」), a line under it, the emeralds; then the key.
            e.Thanks = Group("Thanks");
            e.ThanksAt = from - k_PageGap + k_ThanksGap;
            var word = Label(e.Thanks.transform, Text("ch8_end_thanks_play"), 76f, k_Words);
            word.color = k_Words;
            word.rectTransform.anchoredPosition = new Vector2(0f, 46f);
            var under = Label(e.Thanks.transform, Text("ch8_end_thanks"), 32f, k_Words);
            under.color = k_Words;
            under.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            int found = 0;
            foreach (var id in Emeralds.Hidden)
                if (Emeralds.IsFound(id))
                    found++;
            var emeralds = Label(e.Thanks.transform, string.Format(Text("ch8_end_emeralds"), found, Emeralds.Hidden.Length, Emeralds.Count), 26f, k_Heading);
            emeralds.color = new Color(k_Heading.r, k_Heading.g, k_Heading.b, 0.85f);
            emeralds.rectTransform.anchoredPosition = new Vector2(0f, -92f);
            e.Press = Label(e.WordCanvas.transform, Text("ch8_end_press"), 24f, k_Words);
            e.Press.rectTransform.anchoredPosition = new Vector2(0f, -frame.height * 0.5f + 70f);
            e.PressAt = e.ThanksAt + k_ThanksIn + k_PressAfter;
            e.At(0f);
            return e;
        }

        public static IEnumerator Run(Hud hud, Texture sky, Texture2D endZh, Texture2D endEn)
        {
            var e = Build(hud, sky, endZh, endEn, (float)Screen.width / Screen.height);
            float t = 0f;
            for (; t < e.PressAt; t += Time.deltaTime)
            {
                e.At(t);
                yield return null;
            }
            // Held on the stars and the thanks until a key, or a click.
            while (!PressedOn())
            {
                e.At(t);
                t += Time.deltaTime;
                yield return null;
            }
            var black = Fill<Image>("ToBlack", e.WordCanvas.transform);
            for (float f = 0f; f < 1.6f; f += Time.deltaTime)
            {
                black.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, f / 1.6f));
                yield return null;
            }
            black.color = Color.black;
            yield return null;
            e.Destroy();
        }

        static bool PressedOn()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return (keys != null && keys.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }
    }
}
