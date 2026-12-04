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
using YBR.WorldMap;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 2, "The Scarecrow" (docs/chapters/ch2_scarecrow.md, book chapter III and the start of IV):
    /// Dorothy and Toto walk the yellow brick road through the Munchkin farms, find the Scarecrow on
    /// his pole in a cornfield, lift him down (hold F), and at a fork whose signpost has blown over he
    /// "can't help, having no brains", yet every idle remark of his points to the right road. Steps
    /// 2-0 to 2-6 follow the script. Nothing here ever fails: the wrong road just turns them round.
    /// </summary>
    public class Ch2Director : StoryDirector
    {
        /// <summary>The string table (Ch2.tsv).</summary>
        const string k_Table = "Ch2";

        [Header("The road")]
        [SerializeField] RoadPath m_Road;
        [Tooltip("The road that goes on past the fork to the forest (the same RoadPath as m_Road: one unbroken road).")]
        [SerializeField] RoadPath m_RightRoad;
        [Tooltip("Centre line (x, z) of the faded old road past the fork: the wrong one.")]
        [SerializeField] Vector2[] m_WrongRoadLine;
        [SerializeField] float m_RoadHalfWidth = 1.6f;
        [Tooltip("Things by the road Dorothy remarks on when she passes: Well, Hay, House.")]
        [SerializeField] Transform[] m_RoadSpots;
        [Tooltip("F on the Munchkin at his gate: he turns to her, nods and says his few lines (Ch2.tsv ch2_far_n).")]
        [SerializeField] Interactable m_FarmerTalk;
        [Tooltip("The roadside by the cornfield, where she first sees the Scarecrow.")]
        [SerializeField] Transform m_Cornfield;
        [SerializeField] Transform m_Fork;
        [SerializeField] Transform m_ForestEdge;

        [Header("The Scarecrow")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] NavMeshAgent m_ScarecrowAgent;
        [Tooltip("Where he is set down beside the pole.")]
        [SerializeField] Transform m_Landing;
        [SerializeField] Transform m_ScarecrowHead;
        [Tooltip("The eye that winks.")]
        [SerializeField] Transform m_ScarecrowEye;
        [Tooltip("His painted face on the Tripo model (FaceExpression, ART-132F); empty with the box stand-in.")]
        [SerializeField] FaceExpression m_ScarecrowFace;
        [Tooltip("Bends him at the waist for his bows (BodyLean on the Tripo model); empty with the box stand-in.")]
        [SerializeField] BodyLean m_ScarecrowLean;
        [SerializeField] Transform m_ScarecrowHand;
        [Tooltip("His first steps: off the pole, a heap on the ground, up, and walking (the chapter's moment to remember).")]
        [SerializeField] ScarecrowFirstSteps m_FirstSteps;
        [SerializeField] CornField m_CornField;
        [SerializeField] Interactable m_LookAtScarecrow;
        [SerializeField] Interactable m_LiftFromPole;
        [SerializeField] GameObject m_Basket;

        [Header("The crows")]
        [SerializeField] Transform[] m_Crows;
        [Tooltip("Where the crows fly off to (toward the wrong road: 'the crows never fly that way').")]
        [SerializeField] Transform m_CrowFlight;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;

        /// <summary>How far along the road the fork is; distances past it are measured from here.</summary>
        float m_ForkAlong;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString Scarecrow => L("ch2_spk_scarecrow");

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "munchkin" => m_FarmerTalk != null ? m_FarmerTalk.transform.parent : null,
            _ => base.TalkBodyOf(role),
        };

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform, m_Scarecrow };

        IEnumerator Start()
        {
            // This chapter's own things first (on the big map the tile wakes long before its turn).
            m_LookAtScarecrow.enabled = false;
            m_LiftFromPole.enabled = false;
            if (m_FarmerTalk != null)
                m_FarmerTalk.enabled = false;
            // He hangs on his pole: no walking until Dorothy lifts him down. Not the one already walking with her: if this
            // tile wakes after he joined (the map started further on, or she walked back), BindCast has these fields on him, and
            // switching him off left a hollow man nobody ever switched on again (N-32).
            if (WorldCast.Get(CastRole.Scarecrow) != m_Scarecrow)
            {
                m_ScarecrowAgent.enabled = false;
                m_ScarecrowFollower.enabled = false;
            }

            if (InWorld)
                yield return WaitForTurn();
            OpeningBlack();
            SetPlayerControl(false);
            m_Toto.Stay();
            m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);     // Oz is as rich as when the door opened on it
            if (m_RightRoad != null && m_Fork != null)
                m_ForkAlong = m_RightRoad.Locate(m_Fork.position, out _);

            yield return LocalizationSettings.InitializationOperation;
            yield return null;                  // her Animator has posed the hand by now
            HangBasket(m_Hand, m_Player.transform);
            Sound?.SetAmbience(AudioDirector.Ambience.Corn);      // the cornfield (AMB-20); Kansas's breeze where the scene has no such clip
            Sound?.SetIndoors(false);

            // 2-0 Title and the opening pages.
            yield return OpeningTitle(L("ch2_title"), 2);
            yield return m_Hud.ShowNarration(null, new[] { L("ch2_intro_1") }, new[] { m_IntroArt });

            // 2-1 The Munchkin farms: she walks and looks; the lines move on by themselves.
            yield return OpeningFadeIn(1.5f);
            Sound?.PlayMusic("MUS-02", 3f);
            SetPlayerControl(true);
            m_Toto.Follow(m_Player.transform);
            m_Hud.SetObjective(L("ch2_obj_road"));
            GuideAlong(m_Road, m_Cornfield);
            StartCoroutine(FarmerChat());
            yield return Musing(4.5f, (Dorothy, L("ch2_dor_001")), (Dorothy, L("ch2_dor_kansas")), (null, L("ch2_narr_blue")));
            yield return WalkTheFarms();
            m_Hud.ClearObjective();

            // 2-2 The cornfield: the crows, and a Scarecrow who winks.
            m_Hud.SetObjective(L("ch2_obj_scarecrow"));
            StartCoroutine(CrowsTakeFright());
            yield return WaitForInteract(m_LookAtScarecrow, L("ch2_hint_scarecrow"));
            m_Hud.ClearObjective();
            yield return MeetTheScarecrow();

            // 2-3 Hold F: lift him off the pole.
            m_Hud.SetObjective(L("ch2_obj_free"));
            yield return WaitForInteract(m_LiftFromPole, L("ch2_hint_free"));
            m_Hud.ClearObjective();
            yield return LiftHimDown();

            // 2-4 On to the fork together.
            m_Hud.SetObjective(L("ch2_obj_fork"));
            GuideAlong(m_Road, m_Fork);
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_Fork.position) < 5f, L("ch2_hint_fork"));
            m_Hud.ClearObjective();

            // 2-5 The fallen signpost: two roads, and two "useless" remarks.
            yield return TheFork();

            // 2-6 The edge of the forest, and the end of the chapter.
            yield return WaitWithHint(() => PlanarDistance(m_Player.transform.position, m_ForestEdge.position) < 7f
                || (m_RightRoad != null && RightAlong(m_Player.transform.position) > m_RightRoad.Length - m_ForkAlong - 7f), L("ch2_hint_forest"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return FaceEachOther();
            yield return Conversation(
                (Scarecrow, L("ch2_sc_016")),
                (Dorothy, L("ch2_dor_018")),
                (Scarecrow, L("ch2_sc_017")));
            if (!InWorld)
                yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch2_end_1"), L("ch2_end_2"), L("ch2_end_3") }, m_EndArt);
            yield return EndChapter(2, L("ch2_end_card"));
            StrollAgain();          // on the big map the road goes on
        }

        // ---- The big map (docs/BIGMAP_C_STEP.md) ----

        /// <summary>On the big map: the one basket of bread is the World's (this tile's went with its Dorothy); the Scarecrow is whoever walks with her.</summary>
        protected override void BindCast()
        {
            if (WorldRig.Instance != null && WorldRig.Instance.Basket != null)
                m_Basket = WorldRig.Instance.Basket;
            var walking = WorldCast.Get(CastRole.Scarecrow);
            if (walking != null && walking != m_Scarecrow)
            {
                m_Scarecrow = walking;
                m_ScarecrowFollower = walking.GetComponent<CompanionFollower>();
                m_ScarecrowAgent = walking.GetComponent<NavMeshAgent>();
                m_ScarecrowLean = walking.GetComponent<BodyLean>();
                m_FirstSteps = walking.GetComponent<ScarecrowFirstSteps>();
                m_ScarecrowFace = walking.GetComponentInChildren<FaceExpression>(true);
            }
        }

        /// <summary>The chapter is done and its tile came back: the pole stands empty, the crows have flown, nothing to press.</summary>
        protected override void ApplyDoneState()
        {
            m_LookAtScarecrow.enabled = false;
            m_LiftFromPole.enabled = false;
            StartCoroutine(FarmerChat());       // he stays at his gate on the big map, as chatty as before
            if (m_Crows != null)
                foreach (var crow in m_Crows)
                    if (crow != null)
                        crow.gameObject.SetActive(false);
            // This tile's own Scarecrow, if he is still here (the one walking with her lives in the World scene).
            if (m_Scarecrow != null && ChunkRoot.Of(m_Scarecrow) == ChunkRoot.Of(this) && WorldCast.Get(CastRole.Scarecrow) != m_Scarecrow)
                m_Scarecrow.gameObject.SetActive(false);
        }

        // ---- 2-1 ----

        /// <summary>Which line Dorothy says at a roadside spot, by the spot's name.</summary>
        static readonly Dictionary<string, string> k_SpotLines = new()
        {
            ["Well"] = "ch2_dor_002",
            ["Hay"] = "ch2_dor_003",
            ["House"] = "ch2_dor_004",
        };

        /// <summary>
        /// Until she reaches the cornfield: whenever she comes near one of the roadside spots for the
        /// first time, a line about it (one at a time, so lines never talk over each other).
        /// </summary>
        IEnumerator WalkTheFarms()
        {
            var pending = new List<Transform>();
            foreach (var spot in m_RoadSpots)
                if (spot != null && k_SpotLines.ContainsKey(spot.name))
                    pending.Add(spot);
            float waited = 0f;
            bool hinted = false;
            while (PlanarDistance(m_Player.transform.position, m_Cornfield.position) > 7f)
            {
                Transform near = null;
                foreach (var spot in pending)
                    if (PlanarDistance(m_Player.transform.position, spot.position) < 7f)
                    {
                        near = spot;
                        break;
                    }
                if (near != null)
                {
                    pending.Remove(near);
                    yield return Musing(4.5f, (Dorothy, L(k_SpotLines[near.name])));
                    continue;
                }
                waited += Time.deltaTime;
                if (!hinted && waited > m_HintDelay)
                {
                    hinted = true;
                    m_Hud.Say(UI("spk_hint"), L("ch2_hint_road"));
                }
                yield return null;
            }
        }

        /// <summary>How many lines the Munchkin at his gate says (ch2_far_1..n).</summary>
        const int k_FarmerLines = 3;

        bool m_FarmerOut;

        /// <summary>
        /// The Munchkin at his gate (the user, 2026-10-31, as Chapter 1's Munchkins at home): from when she sets off,
        /// F on him and he turns to her, nods and says his few lines, which move on by themselves while she walks
        /// (Musing), then looks back the way he was; as often as she likes. A line already showing comes first.
        /// </summary>
        IEnumerator FarmerChat()
        {
            if (m_FarmerOut || m_FarmerTalk == null)
                yield break;
            m_FarmerOut = true;
            var figure = m_FarmerTalk.transform.parent;
            var facing = figure.forward;
            bool asked = false;
            m_FarmerTalk.Interacted += _ => asked = true;
            m_FarmerTalk.enabled = true;
            while (true)
            {
                asked = false;
                yield return new WaitUntil(() => asked);
                if (m_Hud.Talking)
                    continue;
                m_FarmerTalk.enabled = false;
                yield return Face(figure, m_Player.transform.position);
                StartCoroutine(Bow(figure, 12f, 0.7f));
                var lines = new (LocalizedString, LocalizedString)[k_FarmerLines];
                for (int n = 0; n < k_FarmerLines; n++)
                    lines[n] = (UI("spk_munchkin"), L($"ch2_far_{n + 1}"));
                yield return Musing(4f, lines);
                yield return Face(figure, figure.position + facing, 0.6f);
                m_FarmerTalk.enabled = true;
            }
        }

        // ---- 2-2 ----

        /// <summary>
        /// The crows peck at the corn until Dorothy and Toto come close; then Toto barks and they flap
        /// off toward the old road to the north-west (the Scarecrow remembers which way they go).
        /// </summary>
        IEnumerator CrowsTakeFright()
        {
            if (m_Crows == null || m_Crows.Length == 0)
                yield break;
            yield return WaitUntilOrTimeout(() => PlanarDistance(m_Player.transform.position, m_Scarecrow.position) < k_CrowsFlyAt, 600f);
            m_TotoBark.Bark();
            var flights = new List<Coroutine>();
            for (int i = 0; i < m_Crows.Length; i++)
                if (m_Crows[i] != null)
                    flights.Add(StartCoroutine(FlyAway(m_Crows[i], i)));
            yield return new WaitForSeconds(0.6f);
            if (!m_Hud.NarrationShowing)
                yield return Musing(4f, (Dorothy, L("ch2_dor_005")));
        }

        /// <summary>She is this near the Scarecrow (m) when the crows go: the road passes 8 m from him, so she is still walking up and can watch them.</summary>
        const float k_CrowsFlyAt = 11f;
        /// <summary>The crows go this much farther than the flight marker, up and away, to be small before they vanish.</summary>
        const float k_CrowFlightOn = 1.7f;

        /// <summary>Off its stalk and away, wings beating (N-80; CrowFlight). In turn, not together, each bowing its own way.</summary>
        IEnumerator FlyAway(Transform crow, int which)
        {
            yield return new WaitForSeconds(0.35f * which);
            if (crow.TryGetComponent<StalkBird>(out var perched))
                perched.enabled = false;
            // The stalk's lean carried it till now.
            crow.SetParent(m_CrowFlight != null ? m_CrowFlight.parent : crow.parent.parent, true);
            var size = crow.localScale;
            var from = crow.position;
            var mark = m_CrowFlight != null ? m_CrowFlight.position : from + new Vector3(-20f, 14f, 20f);
            var flight = crow.GetComponent<CrowFlight>();
            var plan = flight.PlanTo(from + (mark - from) * k_CrowFlightOn, 1f - which, which * 0.9f);
            for (float t = 0f; t < plan.Seconds; t += Time.deltaTime)
            {
                flight.Apply(CrowFlight.Sample(plan, t));
                // Far off by now: gone without a pop.
                crow.localScale = size * Mathf.Clamp01((plan.Seconds - t) / 1.2f);
                yield return null;
            }
            crow.gameObject.SetActive(false);
        }

        /// <summary>He winks, nods, and speaks; she is held still to talk, the view stays hers.</summary>
        IEnumerator MeetTheScarecrow()
        {
            SetPlayerControl(false);
            yield return Face(m_Player.transform, m_Scarecrow.position, 0.4f);
            yield return Wink();
            yield return new WaitForSeconds(0.3f);
            yield return Bow(m_ScarecrowHead, 18f, 0.9f);
            m_TotoBark.Bark();
            yield return Conversation(
                (Dorothy, L("ch2_dor_006")),
                (Scarecrow, L("ch2_sc_001")),
                (Dorothy, L("ch2_dor_007")),
                (Scarecrow, L("ch2_sc_002")),
                (Dorothy, L("ch2_dor_008")));
            ShowFace(FaceExpression.Face.Worried);           // bored stiff on his pole
            yield return Conversation(
                (Scarecrow, L("ch2_sc_003")),
                (Dorothy, L("ch2_dor_009")),
                (Scarecrow, L("ch2_sc_004")));
            ShowFace(FaceExpression.Face.Smile);
            SetPlayerControl(true);
        }

        /// <summary>His face for the lines that follow (the user, 2026-10-28: the face changes with what he says).</summary>
        void ShowFace(FaceExpression.Face face)
        {
            if (m_ScarecrowFace != null)
                m_ScarecrowFace.Set(face);
        }

        /// <summary>One painted eye closes and opens again (on the Tripo model: the closed-eye smile, a moment).</summary>
        IEnumerator Wink()
        {
            if (m_ScarecrowFace != null)
            {
                m_ScarecrowFace.Set(FaceExpression.Face.Happy);
                yield return new WaitForSeconds(0.55f);
                m_ScarecrowFace.Set(FaceExpression.Face.Smile);
                yield break;
            }
            if (m_ScarecrowEye == null)
                yield break;
            var open = m_ScarecrowEye.localScale;
            const float seconds = 0.55f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = 1f - 0.92f * Mathf.Sin(Mathf.PI * t / seconds);
                m_ScarecrowEye.localScale = new Vector3(open.x, open.y * k, open.z);
                yield return null;
            }
            m_ScarecrowEye.localScale = open;
        }

        // ---- 2-3 ----

        /// <summary>The clearing round his pole: how far from it he walks (m). The corn starts at 4.</summary>
        const float k_ClearingWalk = 3.4f;

        /// <summary>
        /// His first walk, from where he lands: round her at a little distance, in the clearing, ending beside her, so he
        /// is in front of her all the way and never walks through her or the pole.
        /// </summary>
        Vector3[] FirstWalk(Vector3 start)
        {
            var her = Flat(m_Player.transform.position);
            var pole = Flat(m_LiftFromPole.transform.position);
            var out_ = Flat(start) - her;
            if (out_.sqrMagnitude < 0.01f)
                out_ = Vector3.forward;
            out_ = out_.normalized;
            Vector3 Keep(Vector3 p)
            {
                var fromPole = p - pole;
                float d = fromPole.magnitude;
                if (d > k_ClearingWalk)
                    p = pole + fromPole / d * k_ClearingWalk;
                else if (d < 0.8f && d > 0.01f)
                    p = pole + fromPole / d * 0.8f;
                var fromHer = p - her;
                if (fromHer.magnitude < 1.5f && fromHer.sqrMagnitude > 0.01f)
                    p = her + fromHer.normalized * 1.5f;
                return p;
            }
            // Whichever way round her gives the longer walk.
            Vector3[] Round(float turn)
            {
                var points = new Vector3[8];
                float reach = Flat(start - m_Player.transform.position).magnitude;
                for (int i = 0; i < points.Length; i++)
                {
                    float k = i / (points.Length - 1f);
                    float radius = Mathf.Lerp(Mathf.Max(reach, 1.5f), 1.7f, k) + 0.5f * Mathf.Sin(Mathf.PI * k);
                    points[i] = i == 0 ? Flat(start) : Keep(her + Quaternion.Euler(0f, turn * k, 0f) * out_ * radius);
                }
                return points;
            }
            float Length(Vector3[] points)
            {
                float sum = 0f;
                for (int i = 1; i < points.Length; i++)
                    sum += Vector3.Distance(points[i - 1], points[i]);
                return sum;
            }
            var a = Round(120f);
            var b = Round(-120f);
            var path = Length(a) >= Length(b) ? a : b;
            // On his own agent's NavMesh, so that nothing moves him when the agent comes on at the end of it (D-7).
            var filter = new NavMeshQueryFilter { agentTypeID = m_ScarecrowAgent.agentTypeID, areaMask = NavMesh.AllAreas };
            for (int i = 0; i < path.Length; i++)
            {
                var above = path[i] + Vector3.up * start.y;
                path[i] = NavMesh.SamplePosition(above, out var ground, 2.5f, filter) ? ground.position : above;
            }
            return path;
        }

        /// <summary>
        /// Where he comes down: beside the pole across the player's view, on the side away from her. She stands between the
        /// view and the pole, and the fixed spot (m_Landing) had him heap himself up right behind her.
        /// </summary>
        Vector3 LandingInView()
        {
            var view = Camera.main;
            var pole = m_LiftFromPole.transform.position;
            var line = view != null ? Flat(pole - view.transform.position) : Vector3.zero;
            if (line.sqrMagnitude < 0.01f)
                return m_Landing.position;
            var across = Vector3.Cross(Vector3.up, line.normalized) * 1.7f;
            var her = Flat(m_Player.transform.position);
            var spot = Flat(pole + across - her).sqrMagnitude >= Flat(pole - across - her).sqrMagnitude ? pole + across : pole - across;
            return NavMesh.SamplePosition(new Vector3(spot.x, m_Landing.position.y, spot.z), out var ground, 2f, NavMesh.AllAreas) ? ground.position : m_Landing.position;
        }

        /// <summary>
        /// Off the pole and onto the ground: he comes down in a heap and learns to walk in front of her (the chapter's
        /// moment; no line over it, no page, the music holds its breath until he has it), and from here on he walks with
        /// them (his NavMesh agent and follower come alive). The view stays the player's.
        /// </summary>
        IEnumerator LiftHimDown()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            AudioDirector.PlayAt("SFX-23", m_Scarecrow.position, 0.6f);
            Sound?.PlayMusic(null, 0.8f);
            var to = LandingInView();
            if (m_FirstSteps != null)
            {
                m_FirstSteps.Landed += () => AudioDirector.PlayAt("SFX-22", m_Scarecrow.position, 0.7f);
                m_FirstSteps.SureStep += () =>
                {
                    AudioDirector.PlayAt("SFX-25", m_Scarecrow.position, 0.6f);
                    Sound?.PlayMusic("MUS-02", 2.5f);
                    if (m_CornField != null)
                        m_CornField.Wave(m_Scarecrow.position);
                };
                var path = FirstWalk(to);
                m_FirstSteps.Begin(path, m_ScarecrowFace);
                while (!m_FirstSteps.Done)
                {
                    if (YBR.UI.Hud.SceneSkipping)
                        m_FirstSteps.Finish();
                    // She watches him all the way.
                    var look = Flat(m_Scarecrow.position - m_Player.transform.position);
                    if (look.sqrMagnitude > 0.01f)
                        m_Player.transform.rotation = Quaternion.RotateTowards(m_Player.transform.rotation, Quaternion.LookRotation(look), 150f * Time.deltaTime);
                    yield return null;
                }
                to = m_Scarecrow.position;
            }
            else
            {
                m_Scarecrow.SetPositionAndRotation(to, Quaternion.LookRotation(Flat(m_Player.transform.position - to)));
                Sound?.PlayMusic("MUS-02", 2.5f);
            }
            m_ScarecrowAgent.enabled = true;
            if (NavMesh.SamplePosition(to, out var hit, 2f, new NavMeshQueryFilter { agentTypeID = m_ScarecrowAgent.agentTypeID, areaMask = NavMesh.AllAreas }))
                m_ScarecrowAgent.Warp(hit.position);
            StartCoroutine(Face(m_Player.transform, m_Scarecrow.position, 0.4f));
            yield return Face(m_Scarecrow, m_Player.transform.position, 0.5f);
            // A bow to her: he can, now.
            yield return Lean(22f, 1.1f);
            // Down, and glad of it; puzzled by the Emerald City; sad that he has no brains; thinking about
            // whether Oz could give him some; and glad again when she says come along.
            ShowFace(FaceExpression.Face.Happy);
            yield return Conversation((Scarecrow, L("ch2_sc_005")));
            ShowFace(FaceExpression.Face.Smile);
            yield return Conversation(
                (Scarecrow, L("ch2_sc_006")),
                (Dorothy, L("ch2_dor_010")));
            ShowFace(FaceExpression.Face.Puzzled);
            yield return Conversation(
                (Scarecrow, L("ch2_sc_007")),
                (Dorothy, L("ch2_dor_011")));
            ShowFace(FaceExpression.Face.Sad);
            yield return Conversation(
                (Scarecrow, L("ch2_sc_008")),
                (Dorothy, L("ch2_dor_012")));
            ShowFace(FaceExpression.Face.Thinking);
            yield return Conversation(
                (Scarecrow, L("ch2_sc_009")),
                (Dorothy, L("ch2_dor_013")));
            ShowFace(FaceExpression.Face.Happy);
            yield return Conversation((Scarecrow, L("ch2_sc_010")));
            ShowFace(FaceExpression.Face.Smile);
            // Toto smells round the stuffed man and growls.
            m_TotoBark.Bark();
            yield return new WaitForSeconds(0.5f);
            m_TotoBark.Bark();
            yield return Conversation((Dorothy, L("ch2_dor_014")), (Scarecrow, L("ch2_sc_011")));
            yield return HandOverBasket();
            // He joins her for the rest of the road (on the big map he moves to the World scene, basket and all).
            WorldCast.Adopt(CastRole.Scarecrow, m_Scarecrow);
            m_ScarecrowFollower.enabled = true;
            m_ScarecrowFollower.Follow(m_Player.transform);
            m_Toto.Follow(m_Player.transform);
            SetPlayerControl(true);
        }

        // ---- 2-5 ----

        /// <summary>How far past the fork a point is along the road to the forest (metres), or -1 off it or before the fork.</summary>
        float RightAlong(Vector3 point)
        {
            if (m_RightRoad == null)
                return -1f;
            float along = m_RightRoad.Locate(point, out float across) - m_ForkAlong;
            return across <= m_RoadHalfWidth && along > -0.5f ? along : -1f;
        }

        /// <summary>Length of the old road's centre line from the fork (m).</summary>
        float WrongLength()
        {
            float length = 0f;
            for (int i = 1; i < (m_WrongRoadLine?.Length ?? 0); i++)
                length += Vector2.Distance(m_WrongRoadLine[i - 1], m_WrongRoadLine[i]);
            return length;
        }

        /// <summary>
        /// The achievement is by the first bush; the gate still has its own line at the end of the road.
        /// </summary>
        IEnumerator WatchTheOldRoad()
        {
            // The first farm bush at (-15.93, 17.46) projects 11.68 m along this road in both chapter scenes.
            const float firstBush = 11.68f;
            if (!GameSettings.HasAchievement("area_ahead"))
                StartCoroutine(WatchTheFirstBush(firstBush));
            float end = WrongLength() - 5f;
            if (end < 6f)
                yield break;
            yield return WaitUntilOrTimeout(() => WrongAlong(m_Player.transform.position) > end, 3600f);
            if (WrongAlong(m_Player.transform.position) <= end)
                yield break;
            yield return Musing(5f, (Scarecrow, L("ch2_sc_dead_end")));
        }

        IEnumerator WatchTheFirstBush(float along)
        {
            bool AtBush() => Mathf.Abs(WrongAlong(m_Player.transform.position) - along) <= 2f;
            yield return WaitUntilOrTimeout(AtBush, 3600f);
            if (AtBush() && GameSettings.UnlockAchievement("area_ahead"))
                StartCoroutine(m_Hud.ShowAchievement(UI("ach_area_ahead")));
        }

        /// <summary>He stands this far from her to take the basket (m).</summary>
        const float k_HandOverGap = 0.85f;
        /// <summary>The hands meet this high above her feet (m), and this far to the side their two hands are on (m).</summary>
        const float k_HandOverHeight = 1.0f, k_HandOverSide = 0.14f;
        /// <summary>How long the hands take to meet, and to go back down (s).</summary>
        const float k_HandOverReach = 0.55f, k_HandOverBack = 0.6f;

        /// <summary>
        /// "Let me carry the basket": he steps up, she holds it out in her right hand, he bows a little and takes it by the
        /// handle in his left. It used to jump across the gap between them.
        /// </summary>
        IEnumerator HandOverBasket()
        {
            var hers = m_Hand != null ? m_Hand.GetComponentInParent<Animator>() : null;
            var his = m_ScarecrowHand != null ? m_ScarecrowHand.GetComponentInParent<Animator>() : null;
            if (YBR.UI.Hud.SceneSkipping || m_Basket == null || hers == null || his == null || !m_ScarecrowAgent.isOnNavMesh)
            {
                HangBasket(m_ScarecrowHand, m_Scarecrow);
                yield break;
            }
            var away = Flat(m_Scarecrow.position - m_Player.transform.position);
            if (away.magnitude > k_HandOverGap + 0.1f)
            {
                var spot = m_Player.transform.position + away.normalized * k_HandOverGap;
                float stops = m_ScarecrowAgent.stoppingDistance;
                m_ScarecrowAgent.stoppingDistance = 0.05f;
                m_ScarecrowAgent.SetDestination(spot);
                yield return WaitUntilOrTimeout(() => PlanarDistance(m_Scarecrow.position, spot) < 0.15f, 3.5f);
                m_ScarecrowAgent.ResetPath();
                m_ScarecrowAgent.stoppingDistance = stops;
            }
            StartCoroutine(Face(m_Player.transform, m_Scarecrow.position, 0.3f));
            yield return Face(m_Scarecrow, m_Player.transform.position, 0.3f);

            var feet = m_Player.transform.position;
            var between = Flat(m_Scarecrow.position - feet) * 0.5f;
            var meet = feet + between + Vector3.up * k_HandOverHeight + m_Player.transform.right * k_HandOverSide;
            if (m_Basket.TryGetComponent<CarriedBasket>(out var carried))
                carried.enabled = false;
            var her = ArmReach.On(hers, true);
            her.Hold(m_Basket.transform, m_Hand, 0.25f);
            her.Raise(meet, k_HandOverReach);
            var him = ArmReach.On(his, false);
            him.Raise(meet, k_HandOverReach);
            StartCoroutine(Lean(14f, k_HandOverReach * 2f));
            yield return new WaitForSeconds(k_HandOverReach + 0.1f);
            her.LetGo();
            HangBasket(m_ScarecrowHand, m_Scarecrow);
            her.Lower(k_HandOverBack);
            him.Lower(k_HandOverBack);
            yield return new WaitForSeconds(k_HandOverBack);
        }

        /// <summary>
        /// Hangs the basket by its handle from `hand` (the basket's origin is its base, 25 cm below the handle top since it was scaled to 0.8),
        /// its long side along the holder's shoulders, as Chapter 1 does; it then swings with the hand.
        /// </summary>
        void HangBasket(Transform hand, Transform holder)
        {
            if (m_Basket == null || hand == null)
                return;
            // Dorothy carries it with a steady arm, clear of her skirt (CarriedBasket, Chapter 1's; the user, 2026-10-28).
            bool dorothy = holder == m_Player.transform;
            if (!m_Basket.TryGetComponent<CarriedBasket>(out var carried) && dorothy)
                carried = m_Basket.AddComponent<CarriedBasket>();
            if (dorothy)
            {
                carried.Hold(hand, holder);
                return;
            }
            if (carried != null)
                carried.enabled = false;
            var across = holder.right;
            across.y = 0f;
            m_Basket.transform.SetParent(null, true);
            m_Basket.transform.SetPositionAndRotation(hand.position - Vector3.up * 0.25f, Quaternion.LookRotation(across.normalized));
            m_Basket.transform.SetParent(hand, true);
        }

        /// <summary>Dorothy and the Scarecrow turn to face each other before they talk (never to a back).</summary>
        IEnumerator FaceEachOther()
        {
            // Walking with her he roams 2-9 m round her (PartyStroll); to talk he comes in close first.
            if (m_ScarecrowFollower != null && m_ScarecrowFollower.enabled)
            {
                m_ScarecrowFollower.Spread = 0f;
                yield return WaitUntilOrTimeout(() => PlanarDistance(m_Scarecrow.position, m_Player.transform.position) < 3.5f, 6f);
            }
            StartCoroutine(Face(m_Player.transform, m_Scarecrow.position, 0.4f));
            yield return Face(m_Scarecrow, m_Player.transform.position, 0.4f);
        }

        /// <summary>
        /// A bow (positive) or a stretch back (negative) at the waist: BodyLean folds the model's spine, chest
        /// and head, feet planted. The box stand-in only nods its head.
        /// </summary>
        IEnumerator Lean(float degrees, float seconds)
        {
            if (m_ScarecrowLean == null)
            {
                yield return Bow(m_ScarecrowHead, degrees, seconds);
                yield break;
            }
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                m_ScarecrowLean.Forward = degrees * Mathf.Sin(Mathf.PI * t / seconds);
                yield return null;
            }
            m_ScarecrowLean.Forward = 0f;
        }

        /// <summary>How far along the wrong road a point is (metres from the fork), or -1 off it.</summary>
        float WrongAlong(Vector3 point)
        {
            if (m_WrongRoadLine == null || m_WrongRoadLine.Length < 2)
                return -1f;
            // The line is in this chapter's own coordinates; on the big map the point is a world one.
            if (ChunkRoot.Of(this) is { } tile)
                point = tile.ToLand(point);
            float distance = OzLand.DistanceToPolyline(new Vector2(point.x, point.z), m_WrongRoadLine, out float along);
            return distance <= m_RoadHalfWidth + 0.6f ? along : -1f;
        }

        /// <summary>How far down the old road (m) Toto barks and the Scarecrow wonders about it.</summary>
        const float k_WrongRemarkAt = 28f;

        /// <summary>How far up the right road he wanders while he "can't help" (m past the fork).</summary>
        const float k_UpTheRoad = 6f;

        /// <summary>
        /// Nothing stops her at the fork (D-6): the talk moves on by itself and she can walk off down either road while it does.
        /// She can see the two roads for herself, and he wanders a few steps up the right one saying he has no idea.
        /// </summary>
        IEnumerator TheFork()
        {
            StartCoroutine(WatchTheOldRoad());
            m_Hud.SetObjective(L("ch2_obj_choose"));
            // Walking with her he roams 2-9 m round her (PartyStroll); to talk he keeps close.
            m_ScarecrowFollower.Spread = 0f;
            yield return Musing(4.5f, (Dorothy, L("ch2_dor_015")));
            ShowFace(FaceExpression.Face.Sad);                // "I have no brains, so I can't help."
            yield return Musing(4.5f, (Scarecrow, L("ch2_sc_012")));
            ShowFace(FaceExpression.Face.Thinking);
            if (m_RightRoad != null)
                m_ScarecrowFollower.MoveTo(m_RightRoad.PointAt(Mathf.Min(m_ForkAlong + k_UpTheRoad, m_RightRoad.Length)), false);
            yield return Musing(4.5f, (Scarecrow, L("ch2_sc_013")), (Scarecrow, L("ch2_sc_014")));
            ShowFace(FaceExpression.Face.Smile);
            yield return Musing(4.5f, (Dorothy, L("ch2_dor_016")));
            m_ScarecrowFollower.Follow(m_Player.transform);
            StrollAgain();

            while (true)
            {
                // The old road looks like the way on for a good while before anyone remarks on it (the user, 2026-11-02).
                yield return WaitWithHint(() => RightAlong(m_Player.transform.position) > 8f || WrongAlong(m_Player.transform.position) > k_WrongRemarkAt, L("ch2_hint_choose"));
                if (RightAlong(m_Player.transform.position) > 8f)
                    break;
                // The old road: Toto barks, the Scarecrow wonders aloud, and they come back to try again.
                m_TotoBark.Bark();
                yield return Musing(6f, (Scarecrow, L("ch2_hint_wrong")));
                yield return WaitUntilOrTimeout(() => WrongAlong(m_Player.transform.position) < 5f || RightAlong(m_Player.transform.position) > 8f, 600f);
            }

            // The theme, the first time: he worked it out, and thinks it was luck. They say it walking; she has chosen and is on her way.
            m_Hud.SetObjective(L("ch2_obj_forest"));
            GuideAlong(m_Road, m_ForestEdge);
            AudioDirector.PlayAt("SFX-25", m_Scarecrow.position, 0.5f);
            ShowFace(FaceExpression.Face.Happy);              // "What luck! If only I had brains."
            yield return Musing(4f, (Scarecrow, L("ch2_sc_015")), (Dorothy, L("ch2_dor_017")));
            ShowFace(FaceExpression.Face.Smile);
        }

        /// <summary>After a talk he goes back to roaming round her.</summary>
        void StrollAgain()
        {
            if (m_ScarecrowFollower != null)
                m_ScarecrowFollower.Spread = 1f;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
