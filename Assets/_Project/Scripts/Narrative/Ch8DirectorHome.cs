using System.Collections;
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
            yield return Ch8Ending.Run(this, m_Hud, m_TheEndZh, m_TheEndEn, m_LastPageTall != null ? m_LastPageTall : PageArt("N8_Shoes"));
            GameSettings.CompleteChapter(8);
            Sound?.PlayMusic(null, 1.5f);
            MainMenu.ShowTitleNext();
            ChapterFlow.Load(ChapterFlow.MenuScene);
        }
    }

    /// <summary>
    /// The very end: on a black page of its own, the word, how many emeralds she found along the way, who made it and a thank-you; Space (or a click) goes back to the title page.
    /// Its own small canvas so Hud stays as it is; the font is Hud's, so the language setting holds. "The End" is words until GPT's lettering comes (docs/chapters/ch8_assets.md).
    /// </summary>
    public static class Ch8Ending
    {
        static readonly string[] k_Lines = { "ch8_end_thanks", "ch8_end_book", "ch8_end_made", "ch8_end_with", "ch8_end_music" };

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
            var dusk = new Color(0.2f, 0.22f, 0.44f, 0f);
            for (int y = 0; y < 64; y++)
            {
                float k = y / 63f;
                var c = Color.Lerp(dusk, k_Night, Mathf.SmoothStep(0f, 1f, k));
                c.a = Mathf.Clamp01(k * 6f);
                ramp.SetPixel(0, y, c);
            }
            ramp.Apply();
            var night = new GameObject("Night").AddComponent<RawImage>();
            night.texture = ramp;
            Band(night, picHigh - 120f, skyHigh + 120f);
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

        public static IEnumerator Run(MonoBehaviour host, Hud hud, Texture2D theEndZh, Texture2D theEndEn, Texture sky = null)
        {
            // The last picture first, at the bottom of itself, the view climbing it into the stars (N-249); the words come in over the sky.
            // GPT's tall picture (N8_Shoes_Tall) is climbed as it is; until it comes, N8_Shoes with a night sky put above it (the commander's stand-in).
            GameObject skyGo = null;
            if (sky != null)
            {
                skyGo = Canvas("Ch8Sky", 4995);
                Fill<Image>("Night", skyGo.transform).color = k_Night;
                yield return null;     // laid out, so the canvas has its size
                var frame = ((RectTransform)skyGo.transform).rect;
                const float climb = 14f;
                if (sky.height > sky.width * 1.2f)
                {
                    var picture = Fill<RawImage>("Sky", skyGo.transform);
                    picture.texture = sky;
                    float shown = Mathf.Min(1f, (float)sky.width / sky.height / (frame.width / frame.height));
                    for (float t = 0f; t < climb; t += Time.deltaTime)
                    {
                        picture.uvRect = new Rect(0f, (1f - shown) * Mathf.SmoothStep(0f, 1f, t / climb), 1f, shown);
                        yield return null;
                    }
                    picture.uvRect = new Rect(0f, 1f - shown, 1f, shown);
                }
                else
                {
                    var strip = StandInSky(skyGo.transform, sky, frame, out float rise);
                    for (float t = 0f; t < climb; t += Time.deltaTime)
                    {
                        strip.anchoredPosition = new Vector2(0f, -rise * Mathf.SmoothStep(0f, 1f, t / climb));
                        yield return null;
                    }
                    strip.anchoredPosition = new Vector2(0f, -rise);
                }
            }
            var canvasGo = Canvas("Ch8Ending", 5000);
            var page = canvasGo.AddComponent<CanvasGroup>();
            page.alpha = 0f;
            // Black on its own; over the stars only a veil, so the words read and the sky stays.
            Fill<Image>("Black", canvasGo.transform).color = sky != null ? new Color(0f, 0f, 0f, 0.35f) : Color.black;

            var font = hud.ObjectiveLabel.GetComponentInChildren<TMPro.TMP_Text>(true).font;
            TMPro.TMP_Text Line(string text, float at, float size, float a)
            {
                var label = new GameObject("Line").AddComponent<TMPro.TextMeshProUGUI>();
                label.transform.SetParent(canvasGo.transform, false);
                label.font = font;
                label.text = text;
                label.fontSize = size;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.color = new Color(0.95f, 0.93f, 0.86f, a);
                var box = label.rectTransform;
                box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
                box.sizeDelta = new Vector2(1500f, size * 2f);
                box.anchoredPosition = new Vector2(0f, at);
                return label;
            }

            static string Text(string key) => Loc.Get("Ch8", key).GetLocalizedString();

            int found = 0;
            foreach (var id in Emeralds.Hidden)
                if (Emeralds.IsFound(id))
                    found++;
            bool chinese = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("zh") ?? true;
            var lettering = chinese ? theEndZh : theEndEn;
            if (lettering != null)
            {
                var word = new GameObject("TheEnd").AddComponent<RawImage>();
                word.transform.SetParent(canvasGo.transform, false);
                word.texture = lettering;
                word.rectTransform.sizeDelta = new Vector2(lettering.width * 0.75f, lettering.height * 0.75f);
                word.rectTransform.anchoredPosition = new Vector2(0f, 300f);
            }
            else
                Line(Text("ch8_end_title"), 300f, 96f, 1f);
            Line(string.Format(Text("ch8_end_emeralds"), found, Emeralds.Hidden.Length, Emeralds.Count), 150f, 38f, 1f);
            float y = 40f;
            foreach (var key in k_Lines)
            {
                Line(Text(key), y, 30f, 0.82f);
                y -= 62f;
            }
            var press = Line(Text("ch8_end_press"), -420f, 26f, 0f);

            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                page.alpha = t / 2.4f;
                yield return null;
            }
            page.alpha = 1f;
            yield return new WaitForSeconds(5f);        // 4 s and one more (N-174: every title a second longer)
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                var c = press.color;
                c.a = 0.7f * t / 1.5f;
                press.color = c;
                yield return null;
            }
            while (!PressedOn())
                yield return null;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                page.alpha = 1f - t / 1.4f;
                yield return null;
            }
            Object.Destroy(canvasGo);
            if (skyGo != null)
                Object.Destroy(skyGo);
        }

        static bool PressedOn()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            return (keys != null && keys.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }
    }
}
