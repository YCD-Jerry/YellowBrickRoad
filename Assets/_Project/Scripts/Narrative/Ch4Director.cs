using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Playables;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 4, "The Cowardly Lion" (docs/chapters/ch4_cowardly_lion.md; book chapters VI and VII):
    /// Dorothy, Toto, the Scarecrow and the Tin Woodman walk a dark road under dead branches; a Lion
    /// bounds out, knocks the Scarecrow spinning and the Tin Woodman over, and goes for Toto, till
    /// Dorothy slaps his nose; he weeps that he is a coward, and joins them to ask Oz for courage. He
    /// leaps a great gulf three times with each of them on his back (the player rides the second leap,
    /// the view stays theirs), the Tin Woodman fells a tree across a wider gulf, two Kalidahs follow them
    /// onto it and go down with it when he chops the root end, and the thinning trees open on a broad
    /// river and a far green glint. Steps 4-0 to 4-6 follow the script. Nothing here ever fails.
    /// </summary>
    public class Ch4Director : StoryDirector
    {
#if UNITY_EDITOR
        // ch4_flow_sim.cs runs this chapter's real coroutines by fixed steps without play mode, where deltaTime is 0 and nothing ticks a coroutine.
        // These hide UnityEngine.Time and the StoryDirector calls that wait on keys or on the clock; with t_Spawn null they change nothing.
        public static System.Action<IEnumerator> t_Spawn;
        public static float t_Dt, t_Time;
        static class Time
        {
            public static float deltaTime => t_Spawn != null ? t_Dt : UnityEngine.Time.deltaTime;
            public static float time => t_Spawn != null ? t_Time : UnityEngine.Time.time;
        }
        new Coroutine StartCoroutine(IEnumerator routine)
        {
            if (t_Spawn == null)
                return base.StartCoroutine(routine);
            t_Spawn(routine);
            return null;
        }
        new IEnumerator Conversation(params (LocalizedString speaker, LocalizedString line)[] lines)
        {
            if (t_Spawn == null)
                yield return base.Conversation(lines);
        }
        new IEnumerator Musing(float seconds, params (LocalizedString speaker, LocalizedString line)[] lines)
        {
            if (t_Spawn == null)
                yield return base.Musing(seconds, lines);
        }
        new static IEnumerator Face(Transform who, Vector3 point, float seconds = 0.35f)
        {
            if (t_Spawn == null)
                yield return StoryDirector.Face(who, point, seconds);
            else
            {
                var flat = point - who.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                    who.rotation = Quaternion.LookRotation(flat);
            }
        }
        new static IEnumerator RotateLocal(Transform target, Quaternion to, float seconds)
        {
            if (t_Spawn == null)
                yield return StoryDirector.RotateLocal(target, to, seconds);
            else
                target.localRotation = to;
        }
        new static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
        {
            if (t_Spawn == null)
            {
                yield return StoryDirector.WaitUntilOrTimeout(condition, timeout);
                yield break;
            }
            for (float t = 0f; t < timeout && !condition(); t += t_Dt)
                yield return null;
        }
        new IEnumerator WaitWithHint(System.Func<bool> done, LocalizedString hint)
        {
            while (!done())
                yield return null;
        }
#endif

        /// <summary>The string table (Ch4.tsv).</summary>
        const string k_Table = "Ch4";

        [Header("Spots on the road")]
        [Tooltip("Past here the roar is heard.")]
        [SerializeField] Transform m_RoarSpot;
        [Tooltip("Where the Lion lands on the road, ahead of her.")]
        [SerializeField] Transform m_AmbushLanding;
        [SerializeField] Transform m_DitchEdge1;
        [Tooltip("Where the Lion jumps from, on the first gulf's south bank.")]
        [SerializeField] Transform m_LionStand1;
        [Tooltip("Where he lands on its north bank.")]
        [SerializeField] Transform m_LionLand1;
        [SerializeField] Transform m_WaitScarecrow1;
        [SerializeField] Transform m_WaitTin1;
        [SerializeField] Transform m_DismountScarecrow;
        [SerializeField] Transform m_DismountTin;
        [Tooltip("Past here the Kalidahs are heard.")]
        [SerializeField] Transform m_GrowlSpot;
        [SerializeField] Transform m_DitchEdge2;
        [SerializeField] Transform m_ForestExit;

        [Header("The Scarecrow")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] NavMeshAgent m_ScarecrowAgent;

        [Header("The Tin Woodman")]
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;
        [Tooltip("His downward chop (A_TinWoodman_Chop, Mixamo, in place); empty with the box stand-in, who bows instead.")]
        [SerializeField] AnimationClip m_ChopClip;
        [Tooltip("Sitting astride the Lion (A_RideLion); any humanoid wears it.")]
        [SerializeField] AnimationClip m_RideClip;

        [Header("The Lion")]
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] NavMeshAgent m_LionAgent;
        [Tooltip("His body, head and mane: squashed for a crouch, stretched in a leap.")]
        [SerializeField] Transform m_LionVisual;
        [SerializeField] Transform m_LionHead;
        [Tooltip("On his back, where riders sit.")]
        [SerializeField] Transform m_LionSaddle;
        [SerializeField] Interactable m_SlapLion;
        [SerializeField] Interactable m_RideScarecrow;
        [SerializeField] Interactable m_RideDorothy;
        [Tooltip("On the north bank: call him back for the Tin Woodman.")]
        [SerializeField] Interactable m_CallLion;

        [Header("The bridge tree")]
        [SerializeField] Transform m_BridgeTree;
        [SerializeField] Collider m_TrunkCollider;
        [SerializeField] Transform m_TreeLandsAt;
        [Tooltip("The walkway on the lying trunk, with its ramps and rails; off until the tree is down.")]
        [SerializeField] GameObject m_BridgeDeck;
        [Tooltip("The tree's near model, and its mesh with a lane through the crown for the walkway once it lies across.")]
        [SerializeField] MeshFilter m_TreeNear;
        [SerializeField] Mesh m_TreeLying;
        [Tooltip("The pieces of bank wall where the bridge meets them; off while the bridge stands.")]
        [SerializeField] GameObject[] m_Gates;
        [SerializeField] Transform m_BridgeSouth;
        [SerializeField] Transform m_BridgeNorth;
        [SerializeField] Transform m_ChopStand;
        [SerializeField] Transform m_PushStand;
        [SerializeField] Transform m_RootStand;
        [SerializeField] Interactable m_ChopTree;
        [SerializeField] Interactable m_ChopRoot;
        [Tooltip("At the tree, for the player being the Tin Woodman.")]
        [SerializeField] Interactable m_TinChopTree;
        [Tooltip("Flies from the bite at each blow.")]
        [SerializeField] ParticleSystem m_WoodChips;

        [Header("The Kalidahs")]
        [Tooltip("Two pairs of eyes back among the trunks, hidden till the first growl.")]
        [SerializeField] Transform m_EyesInTheDark;
        [SerializeField] Transform[] m_Kalidahs;

        [Header("The Emerald City, far off")]
        [SerializeField] Renderer[] m_Glint;
        [SerializeField] Color m_GlintColor = new(0.3f, 1f, 0.5f);

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;
        [Tooltip("A Kalidah has caught Dorothy (ART-239). Words on black until it is painted.")]
        [SerializeField] Texture2D m_CaughtArt;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString Lion => L("ch4_spk_lion");
        static LocalizedString TinMan => L("ch4_spk_tinman");
        static LocalizedString Scarecrow => L("ch4_spk_scarecrow");
        static LocalizedString Growl => L("ch4_spk_growl");

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "tinman" => m_TinMan,
            "lion" => m_Lion,
            _ => base.TalkBodyOf(role),
        };

        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        readonly Dictionary<Transform, Transform> m_HomeParents = new();
        float m_ForestFog;
        bool m_OutOfForest;
        bool m_PastRoarSpot;
        Light m_PartyLight;
        Light m_LionRim;

        Transform Player => m_Player.transform;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, Player, m_Scarecrow, m_TinMan, m_Lion };

        IEnumerator Start()
        {
            // Only this chapter's own things before its turn (on the big map the tile loads well ahead of her).
            foreach (var spot in new[] { m_SlapLion, m_RideScarecrow, m_RideDorothy, m_CallLion, m_ChopTree, m_ChopRoot, m_TinChopTree })
                if (spot != null)
                    spot.enabled = false;
            // The Lion waits in the trees; he is nobody's companion yet.
            // (This tile's Lion is gone if he already walks with her: N-32. The chapter still has to reach its done state.)
            if (m_Lion != null)
            {
                m_LionAgent.enabled = false;
                m_LionFollower.enabled = false;
            }
            if (m_BridgeDeck != null)
                m_BridgeDeck.SetActive(false);
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null)
                    kalidah.gameObject.SetActive(false);
            SetGlint(0.25f);

            if (InWorld)
                yield return WaitForTurn();
            OpeningBlack();
            SetPlayerControl(false);
            m_Toto.Stay();
            // Where each goes back to after riding or crossing (on the big map: the World scene's root, null).
            foreach (var who in new[] { Player, m_Toto.transform, m_Scarecrow, m_TinMan })
                m_HomeParents[who] = who.parent;
            m_ForestFog = ChapterFog;
            m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);     // the same Oz as Chapter 2: at 0 the big map lost colour at the seam

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 4-0 Title and the opening pages.
            yield return OpeningTitle(L("ch4_title"), 4);
            yield return m_Hud.ShowNarration(null, new[] { L("ch4_intro_1"), L("ch4_intro_2") }, new Texture[] { null, m_IntroArt });

            // 4-1 The dark road: she walks, the three follow, and the talk moves on by itself.
            yield return OpeningFadeIn(1.5f);
            Sound?.PlayMusic("MUS-06", 3f);
            SetPlayerControl(true);
            FollowAll();
            m_Hud.SetObjective(L("ch4_obj_road"));
            m_PartyLight = PartyLight();
            // The talk runs while she walks; past the roar spot it stops after the line being said, so the roar
            // comes where it was set and not wherever the talk happened to end (the user met it at the gulf, 2026-10-30).
            var roadTalk = StartCoroutine(RoadTalk());
            yield return WaitWithHint(() => Player.position.z > m_RoarSpot.position.z, L("ch4_hint_road"));
            m_PastRoarSpot = true;
            yield return roadTalk;
            m_Hud.ClearObjective();

            // 4-2 The Lion bounds into the road; she slaps his nose.
            yield return TheLionBounds();
            m_Hud.SetObjective(L("ch4_obj_slap"));
            yield return WaitForInteract(m_SlapLion, L("ch4_hint_slap"));
            m_Hud.ClearObjective();
            yield return TheSlap();

            // 4-4 The first gulf: three leaps.
            m_Hud.SetObjective(L("ch4_obj_ditch"));
            Mark(m_DitchEdge1);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_DitchEdge1.position) < 4f, L("ch4_hint_ditch"));
            Unmark(m_DitchEdge1);
            m_Hud.ClearObjective();
            yield return TheFirstGulf();

            // 4-5 The Kalidahs' woods and the second gulf.
            m_Hud.SetObjective(L("ch4_obj_onward"));
            yield return Musing(6f, (null, L("ch4_narr_gloom")));
            yield return WaitWithHint(() => Player.position.z > m_GrowlSpot.position.z, L("ch4_hint_onward"));
            yield return TheGrowl();
            m_Hud.SetObjective(L("ch4_obj_ditch"));
            Mark(m_DitchEdge2);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_DitchEdge2.position) < 4f, L("ch4_hint_ditch"));
            Unmark(m_DitchEdge2);
            m_Hud.ClearObjective();
            yield return TheSecondGulf();

            // 4-6 Out of the forest to the river: the fog lifts as she goes north.
            m_Hud.SetObjective(L("ch4_obj_river"));
            Mark(m_ForestExit);
            StartCoroutine(FogLifts());
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_ForestExit.position) < 5f, L("ch4_hint_river"));
            Unmark(m_ForestExit);
            m_Hud.ClearObjective();
            m_OutOfForest = true;
            if (m_PartyLight != null)
                Destroy(m_PartyLight.gameObject);
            yield return TheRiver();

            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch4_end_1"), L("ch4_end_2") }, m_EndArt);
            yield return EndChapter(4, L("ch4_end_card"));
        }

        /// <summary>On the big map the Scarecrow and the Tin Woodman are the ones already walking with her (WorldCast).</summary>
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
        }

        // ---- The party ----

        IEnumerator RoadTalk()
        {
            m_Hud.BeginTalkRun();
            try
            {
                foreach (var (speaker, line) in new[] { (Dorothy, L("ch4_dor_001")), (TinMan, L("ch4_tin_001")), (TinMan, L("ch4_tin_002")), (Scarecrow, L("ch4_sc_001")) })
                {
                    if (m_Hud.TalkSkipped || m_PastRoarSpot)
                        break;
                    yield return m_Hud.Talk(speaker, line, 4.5f);
                }
            }
            finally
            {
                m_Hud.EndTalkRun();
            }
        }

        /// <summary>
        /// The dark woods left Toto a black blot in the shade (the user, 2026-10-30): a soft light over her head picks
        /// out whoever walks with her, the Lion too. No shadows; it goes when they come out of the forest.
        /// </summary>
        Light PartyLight()
        {
            var go = new GameObject("PartyFill");
            go.transform.SetParent(Player, false);
            go.transform.localPosition = new Vector3(0f, 2.4f, -0.6f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6.5f;
            light.intensity = 1.6f;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>
        /// In the dark trees he was small and dim at the roar (the commander, 2026-10-30): a warm light above and in front
        /// of him (he faces her as he comes) lights his face and mane, so he is known at a glance (one behind him lit only
        /// his far side). Off once he is one of the party.
        /// </summary>
        static Light RimLight(Transform who)
        {
            var go = new GameObject("RimLight");
            go.transform.SetParent(who, false);
            go.transform.localPosition = new Vector3(0f, 2.4f, 1.6f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 6f;
            light.color = new Color(1f, 0.85f, 0.6f);
            light.shadows = LightShadows.None;
            return light;
        }

        void FollowAll()
        {
            m_Toto.Follow(Player);
            m_ScarecrowFollower.Follow(Player);
            m_TinFollower.Follow(Player);
            if (m_LionFollower.enabled)
                m_LionFollower.Follow(Player);
        }

        void StayAll()
        {
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            if (m_LionFollower.enabled)
                m_LionFollower.Stay();
        }

        /// <summary>The point on whatever solid ground is under <paramref name="p"/> (figures and props are never ground).</summary>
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

        /// <summary>
        /// Moves a figure straight through a list of points at <paramref name="speed"/>, feet on whatever
        /// is under them (the ground, or the bridge deck), turning into each leg. No crowd avoidance: on a
        /// bridge a sidestep would be a fall.
        /// </summary>
        static IEnumerator Glide(Transform who, IList<Vector3> points, float speed)
        {
            foreach (var target in points)
            {
                while (true)
                {
                    var offset = target - who.position;
                    offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    if (offset.magnitude <= step)
                    {
                        who.position = Grounded(new Vector3(target.x, who.position.y, target.z));
                        break;
                    }
                    var next = Grounded(who.position + offset.normalized * step);
                    var flat = next - who.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.000001f)
                        who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(flat), 540f * Time.deltaTime);
                    who.position = next;
                    yield return null;
                }
            }
        }

        // ---- The Lion's moves ----

        /// <summary>He throws his head up and his chest with it, and lets them down: a roar, or his pride. The body keeps its size.</summary>
        IEnumerator HeadUp(float seconds)
        {
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.22f) * (1f - Mathf.SmoothStep(0f, 1f, (t - (seconds - 0.35f)) / 0.35f));
                m_LionHead.localRotation = Quaternion.Euler(-24f * k, 0f, 0f);
                if (pose != null)
                    pose.ChestDip = -8f * k;
                yield return null;
            }
            m_LionHead.localRotation = Quaternion.identity;
            if (pose != null)
                pose.ChestDip = 0f;
        }

        /// <summary>He hangs his head: the head a long way, the chest a little over legs that stay straight.</summary>
        IEnumerator HangHead(float headDegrees, float chestDegrees, float seconds)
        {
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            var from = m_LionHead.localRotation;
            var to = Quaternion.Euler(headDegrees, 0f, 0f);
            float chestFrom = pose != null ? pose.ChestDip : 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                m_LionHead.localRotation = Quaternion.Slerp(from, to, k);
                if (pose != null)
                    pose.ChestDip = Mathf.Lerp(chestFrom, chestDegrees, k);
                yield return null;
            }
            m_LionHead.localRotation = to;
            if (pose != null)
                pose.ChestDip = chestDegrees;
        }

        /// <summary>
        /// "Giving a great spring, he shot through the air" (book VII). He gathers himself, the body sinking over folded legs, the hind
        /// legs thrust, and he flies a true parabola with his body along its tangent, fore legs out, hind legs tucking; the fore feet
        /// come down first and the body sinks into the landing. Whatever sits on his saddle flies with him, and stays more upright than he does.
        /// </summary>
        IEnumerator Leap(Vector3 to, float seconds, float height, bool crouch = true, Quaternion? keepFacing = null)
        {
            var from = m_Lion.position;
            var flat = to - from;
            flat.y = 0f;
            float distance = flat.magnitude;
            var facing = keepFacing ?? (flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat) : m_Lion.rotation);
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            var gait = m_Lion.GetComponent<BeastGait>();
            if (gait != null)
                gait.Held = true;
            void Pose(float sink, float fore, float hind)
            {
                m_LionVisual.localPosition = Vector3.down * (sink * k_LionCrouchDrop);
                if (pose != null)
                {
                    pose.Crouch = sink;
                    pose.ForeReach = fore;
                    pose.HindReach = hind;
                }
            }
            // The body turns about its middle, not its feet.
            void Place(Vector3 feet, float pitch)
            {
                var turned = facing * Quaternion.Euler(pitch, 0f, 0f);
                m_Lion.SetPositionAndRotation(feet + Vector3.up * k_LionMiddle - turned * Vector3.up * k_LionMiddle, turned);
                if (m_LionSaddle != null)
                    m_LionSaddle.localRotation = Quaternion.Euler(-pitch * 0.6f, 0f, 0f);
            }
            if (crouch)
            {
                yield return Face(m_Lion, to, 0.3f);
                // Down slowly, a beat held, then up and out fast.
                for (float t = 0f; t < k_LionGather; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / k_LionGather);
                    Pose(k, 0f, 12f * k);
                    Place(from, 7f * k);        // haunches low
                    yield return null;
                }
                yield return new WaitForSeconds(0.1f);
                for (float t = 0f; t < k_LionThrust; t += Time.deltaTime)
                {
                    float k = t / k_LionThrust;
                    k *= k;
                    Pose(1f - k, 40f * k, Mathf.Lerp(12f, -50f, k));
                    Place(from, Mathf.Lerp(7f, -24f, k));
                    yield return null;
                }
            }
            float slope = distance > 0.01f ? 4f * height / distance : 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var p = Vector3.Lerp(from, to, k);
                p.y += height * 4f * k * (1f - k);
                // Along the curve's tangent, kept a little shallower than it is.
                float pitch = -Mathf.Atan(slope * (1f - 2f * k)) * Mathf.Rad2Deg * 0.72f;
                Place(p, pitch);
                Pose(0f, Mathf.Lerp(46f, 22f, Mathf.Sin(Mathf.PI * k)) + 18f * Mathf.SmoothStep(0.6f, 1f, k), Mathf.Lerp(-50f, 34f, Mathf.SmoothStep(0f, 0.55f, k)) - 26f * Mathf.SmoothStep(0.8f, 1f, k));
                yield return null;
            }
            AudioDirector.PlayAt("SFX-23", to, 0.7f);
            // Into the landing and up out of it.
            const float sink = 0.16f, rise = 0.42f;
            for (float t = 0f; t < sink; t += Time.deltaTime)
            {
                float k = t / sink;
                Pose(0.75f * k * (2f - k), Mathf.Lerp(40f, 0f, k), Mathf.Lerp(8f, 10f, k));
                Place(to, Mathf.Lerp(16f, 3f, k));
                yield return null;
            }
            for (float t = 0f; t < rise; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / rise);
                Pose(0.75f * (1f - k), 0f, 10f * (1f - k));
                Place(to, 3f * (1f - k));
                yield return null;
            }
            Pose(0f, 0f, 0f);
            Place(to, 0f);
            if (gait != null)
                gait.Held = false;
        }

        /// <summary>The first gulf's leap: an arc this high takes about this long under a slightly generous gravity (13 m/s^2).</summary>
        const float k_GulfLeapHeight = 2.4f, k_GulfLeapSeconds = 1.2f;
        /// <summary>How far the body sinks in a full crouch, m; where it turns about in the air, above the feet; seconds of gathering and of thrust.</summary>
        const float k_LionCrouchDrop = 0.3f, k_LionMiddle = 0.75f, k_LionGather = 0.55f, k_LionThrust = 0.12f;

        /// <summary>A short rush at <paramref name="target"/>, stopping a pace short.</summary>
        IEnumerator Lunge(Vector3 target)
        {
            var dir = target - m_Lion.position;
            dir.y = 0f;
            if (dir.magnitude < 1.6f)
                yield break;
            var to = Grounded(target - dir.normalized * 1.5f);
            yield return Leap(to, 0.35f, 0.5f, crouch: false);
        }

        /// <summary>He pants like a big dog that has run too long: his chest heaves and his head bobs, hanging a little.</summary>
        IEnumerator Panting(float seconds)
        {
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(t * 9f);
                float settled = Mathf.SmoothStep(0f, 1f, t / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (t - (seconds - 0.5f)) / 0.5f));
                m_LionHead.localRotation = Quaternion.Euler(settled * (9f + 3f * k), 0f, 0f);
                if (pose != null)
                    pose.ChestDip = settled * (3f + 2.5f * k);
                yield return null;
            }
            m_LionHead.localRotation = Quaternion.identity;
            if (pose != null)
                pose.ChestDip = 0f;
        }

        /// <summary>
        /// He butts the tree: the fore legs bend and the head draws back, then neck and head drive into the trunk, the body following only
        /// a hand's width, and it rocks him back a little. Off his mesh for it, so he can come right up to the bark.
        /// </summary>
        IEnumerator LionButts(Vector3 trunk, float trunkRadius)
        {
            m_LionFollower.Stay();
            m_LionFollower.enabled = false;
            m_LionAgent.enabled = false;
            yield return Face(m_Lion, trunk, 0.3f);
            var along = trunk - m_Lion.position;
            along.y = 0f;
            along.Normalize();
            float reach = Vector3.Dot(m_SlapLion.transform.position - m_Lion.position, m_Lion.forward);
            var up = Grounded(trunk - along * (trunkRadius + reach + 0.1f));
            if (PlanarDistance(m_Lion.position, up) > 0.05f)
                yield return Glide(m_Lion, new[] { up }, 1.6f);
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            var gait = m_Lion.GetComponent<BeastGait>();
            if (gait != null)
                gait.Held = true;
            void Body(float crouch, float forward, float head, float chest)
            {
                m_LionVisual.localPosition = Vector3.down * (crouch * k_LionCrouchDrop) + Vector3.forward * forward;
                m_LionHead.localRotation = Quaternion.Euler(head, 0f, 0f);
                if (pose != null)
                {
                    pose.Crouch = crouch;
                    pose.ChestDip = chest;
                }
            }
            const float gather = 0.45f, strike = 0.13f, rock = 0.34f, settle = 0.3f;
            for (float t = 0f; t < gather; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / gather);
                Body(0.3f * k, -0.1f * k, -18f * k, -5f * k);
                yield return null;
            }
            yield return new WaitForSeconds(0.08f);
            for (float t = 0f; t < strike; t += Time.deltaTime)
            {
                float k = t / strike;
                k *= k;
                Body(Mathf.Lerp(0.3f, 0.12f, k), Mathf.Lerp(-0.1f, 0.14f, k), Mathf.Lerp(-18f, 30f, k), Mathf.Lerp(-5f, 12f, k));
                yield return null;
            }
            AudioDirector.PlayAt("SFX-23", trunk, 1f);
            for (float t = 0f; t < rock; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / rock);
                Body(0.12f * (1f - k), Mathf.Lerp(0.14f, -0.04f, k), Mathf.Lerp(30f, 8f, k), 12f * (1f - k));
                yield return null;
            }
            for (float t = 0f; t < settle; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / settle);
                Body(0f, -0.04f * (1f - k), 8f * (1f - k), 0f);
                yield return null;
            }
            Body(0f, 0f, 0f, 0f);
            m_LionVisual.localPosition = Vector3.zero;
            if (gait != null)
                gait.Held = false;
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            m_LionFollower.Stay();
        }

        // ---- 4-2 ----

        /// <summary>
        /// A roar; he bounds onto the road ahead of her, sends the Scarecrow spinning to its edge with one
        /// blow, strikes the Tin Woodman over, and turns on Toto, who has run barking at him. She is held
        /// still to see it (the view stays hers), then runs to him.
        /// </summary>
        IEnumerator TheLionBounds()
        {
            StayAll();
            // He lands on the road a few steps ahead of her (she may be a line's walk past the spot), short of the gulf;
            // if she has gone on past his trees, he has crept along in them beside her.
            var landing = m_AmbushLanding.position;
            landing = Grounded(new Vector3(landing.x, landing.y, Mathf.Clamp(Player.position.z + 4.5f, landing.z, m_DitchEdge1.position.z - 2.5f)));
            if (m_Lion.position.z < Player.position.z + 3f)
                m_Lion.position = Grounded(new Vector3(m_Lion.position.x, m_Lion.position.y, landing.z + 5f));
            // The roar has no name yet, only the sound (the user, 2026-10-30: not "A roar: ROAR!"). She turns to the
            // trees it came from, Toto barks at them, and the two friends hurry up to her sides, so all of them
            // are in front of her when he comes out.
            m_Hud.Say(null, L("ch4_roar_line"), 2.5f);
            AudioDirector.PlayAt("SFX-40_lion_roar_far_a", m_Lion.position, 1f);    // public domain (far_b would need a credit)
            m_LionRim = RimLight(m_Lion);
            m_TotoBark.Bark();
            var ahead = landing - Player.position;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, ahead);
            m_ScarecrowFollower.MoveTo(Grounded(Player.position + ahead * 1.6f - side * 1.5f), true);
            m_TinFollower.MoveTo(Grounded(Player.position + ahead * 1.2f + side * 1.6f), true);
            // He rises up in the trees, roaring, then springs onto the road.
            yield return Face(m_Lion, landing, 0.3f);
            yield return HeadUp(0.8f);
            yield return WaitUntilOrTimeout(() => m_ScarecrowFollower.HasArrived && m_TinFollower.HasArrived, 1.0f);
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            yield return Leap(landing, 0.9f, 2.6f);
            yield return Face(m_Lion, m_Scarecrow.position, 0.25f);
            yield return Lunge(m_Scarecrow.position);
            StartCoroutine(ScarecrowSpins());
            yield return new WaitForSeconds(0.55f);
            yield return Face(m_Lion, m_TinMan.position, 0.25f);
            yield return Lunge(m_TinMan.position);
            StartCoroutine(TinFallsOver());
            yield return new WaitForSeconds(0.5f);
            // Toto runs at him, barking; the great jaws open.
            m_TotoBark.Bark();
            var towardLion = m_Lion.position + (m_Toto.transform.position - m_Lion.position).normalized * 2.0f;
            m_Toto.MoveTo(towardLion, true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 4f);
            m_Toto.Stay();
            m_TotoBark.Bark();
            yield return Face(m_Lion, m_Toto.transform.position, 0.3f);
            yield return RotateLocal(m_LionHead, Quaternion.Euler(-16f, 0f, 0f), 0.4f);
        }

        /// <summary>"Spinning over and over to the edge of the road": off the mesh, away from the Lion, round and down.</summary>
        IEnumerator ScarecrowSpins()
        {
            m_ScarecrowAgent.enabled = false;
            var from = m_Scarecrow.position;
            var away = from - m_Lion.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : m_Lion.right;
            var to = Grounded(from + away * 2.8f);
            float yaw = m_Scarecrow.eulerAngles.y;
            const float seconds = 0.9f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var p = Vector3.Lerp(from, to, k);
                p.y += 0.5f * Mathf.Sin(Mathf.PI * k);
                m_Scarecrow.SetPositionAndRotation(p, Quaternion.Euler(-80f * Mathf.SmoothStep(0f, 1f, k), yaw + 720f * k, 0f));
                yield return null;
            }
            m_Scarecrow.SetPositionAndRotation(to, Quaternion.Euler(-80f, yaw, 0f));
            AudioDirector.PlayAt("SFX-23", to, 0.3f);
        }

        /// <summary>"The Woodman fell over in the road and lay still": he tips over backward, stiff as a post.</summary>
        IEnumerator TinFallsOver()
        {
            m_TinAgent.enabled = false;
            var rest = m_TinMan.rotation;
            var down = Quaternion.Euler(0f, m_TinMan.eulerAngles.y, 0f) * Quaternion.Euler(-86f, 0f, 0f);
            const float seconds = 0.6f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                m_TinMan.rotation = Quaternion.Slerp(rest, down, k * k);
                yield return null;
            }
            m_TinMan.rotation = down;
            AudioDirector.PlayAt("SFX-25", m_TinMan.position, 0.7f);
        }

        /// <summary>She sets a fallen friend on his feet again, and he is back on the mesh.</summary>
        IEnumerator PickUp(Transform who, NavMeshAgent agent)
        {
            var from = who.rotation;
            var flat = Player.position - who.position;
            flat.y = 0f;
            var to = flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : Quaternion.Euler(0f, who.eulerAngles.y, 0f);
            const float seconds = 0.7f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.rotation = to;
            who.position = Grounded(who.position);
            OntoNavMesh(agent, who.position);
        }

        /// <summary>
        /// The slap: his head jolts, he rubs his nose, hangs his head, and the long talk of book VI
        /// follows: coward, stuffed, tin, "a meat dog", the heart that beats fast, brains, and what each
        /// will ask of Oz. Then he joins (4-3), and Toto keeps back a moment before making friends.
        /// </summary>
        IEnumerator TheSlap()
        {
            SetPlayerControl(false);
            yield return Face(Player, m_Lion.position, 0.25f);
            yield return Face(m_Lion, Player.position, 0.15f);
            AudioDirector.PlayAt("SFX-23", m_LionHead.position, 0.5f);
            // His head jolts and he starts back from her, so they talk a pace apart and not with her face in his.
            StartCoroutine(RotateLocal(m_LionHead, Quaternion.Euler(8f, 28f, 0f), 0.1f));
            float gap = PlanarDistance(Player.position, m_SlapLion.transform.position);
            yield return Leap(Grounded(m_Lion.position - m_Lion.forward * Mathf.Clamp(2.6f - gap, 0.5f, 1.8f)), 0.32f, 0.22f, crouch: false, keepFacing: Quaternion.Euler(0f, m_Lion.eulerAngles.y, 0f));
            yield return RotateLocal(m_LionHead, Quaternion.identity, 0.3f);
            yield return Conversation((Dorothy, L("ch4_dor_002")), (Lion, L("ch4_lion_001")), (Dorothy, L("ch4_dor_003")));
            yield return HangHead(k_HangHead, k_HangChest, 0.7f);
            yield return Conversation((Lion, L("ch4_lion_002")), (Dorothy, L("ch4_dor_004")), (Lion, L("ch4_lion_003")));
            yield return PickUp(m_Scarecrow, m_ScarecrowAgent);
            yield return Conversation((Dorothy, L("ch4_dor_005")), (Lion, L("ch4_lion_004")), (Dorothy, L("ch4_dor_006")));
            yield return PickUp(m_TinMan, m_TinAgent);
            yield return Conversation(
                (Lion, L("ch4_lion_005")), (Dorothy, L("ch4_dor_007")), (Lion, L("ch4_lion_006")), (Dorothy, L("ch4_dor_008")),
                (Lion, L("ch4_lion_007")), (Dorothy, L("ch4_dor_009")), (Lion, L("ch4_lion_008")), (Lion, L("ch4_lion_009")),
                (Scarecrow, L("ch4_sc_002")), (Lion, L("ch4_lion_010")), (TinMan, L("ch4_tin_003")), (Lion, L("ch4_lion_011")),
                (TinMan, L("ch4_tin_004")), (Lion, L("ch4_lion_012")), (Scarecrow, L("ch4_sc_003")), (Lion, L("ch4_lion_013")),
                (Scarecrow, L("ch4_sc_004")), (TinMan, L("ch4_tin_005")), (Dorothy, L("ch4_dor_010")), (Lion, L("ch4_lion_014")),
                (Scarecrow, L("ch4_sc_005")), (TinMan, L("ch4_tin_006")), (Dorothy, L("ch4_dor_011")), (Lion, L("ch4_lion_015")),
                (Dorothy, L("ch4_dor_012")), (Lion, L("ch4_lion_016")));
            yield return HangHead(0f, 0f, 0.5f);

            // 4-3 He is one of the party now.
            if (m_LionRim != null)
                Destroy(m_LionRim.gameObject);
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            WorldCast.Adopt(CastRole.Lion, m_Lion);     // on the big map he walks on with her from here
            yield return m_Hud.ShowNarration(null, L("ch4_narr_join"));
            yield return Conversation((Dorothy, L("ch4_dor_013")), (Lion, L("ch4_lion_017")));
            yield return m_Hud.ShowNarration(null, L("ch4_narr_friends"));
            FollowAll();
            SetPlayerControl(true);
        }

        /// <summary>How far he hangs his head and bows his chest when she calls him a coward, degrees.</summary>
        const float k_HangHead = 30f, k_HangChest = 7f;

        // ---- 4-4 ----

        /// <summary>The seated pose laid over a rider's own controller, per rider (the same trick as Chop).</summary>
        readonly Dictionary<Animator, (PlayableGraph graph, AnimationMixerPlayable mixer)> m_Riding = new();

        /// <summary>Hips ahead of the root, as a share of the figure's human scale, in the ride pose (A_RideLion).</summary>
        const float k_RideHipsZ = 0.14f;
        /// <summary>
        /// The root's height under the saddle for the hips to sit on his back (N-52, measured on the baked skins: docs/reviews/n52-20261104): with the first seat they rode 40 cm above it, legs in the air.
        /// A figure in trousers: -(k_RideDown + k_RideDownPerScale x its scale), hips 12-14 cm above his back. Dorothy sits 22 cm above it: any lower and her skirt comes through him and out at his flank.
        /// </summary>
        const float k_RideDown = 0.7f, k_RideDownPerScale = 0.17f, k_RideDownInASkirt = 0.7f;

        /// <summary>Where a figure's root goes on the saddle: its own size decides.</summary>
        static Vector3 RideSeat(Animator animator, float along, bool inASkirt = false)
        {
            float scale = animator != null && animator.isHuman ? animator.humanScale : 1f;
            return new Vector3(0f, inASkirt ? -k_RideDownInASkirt : -k_RideDown - k_RideDownPerScale * scale, along - k_RideHipsZ * scale);
        }

        void BeginRide(Animator animator)
        {
            if (animator == null || m_RideClip == null || m_Riding.ContainsKey(animator))
                return;
            var graph = PlayableGraph.Create("Ride");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Ride", animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var own = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            own.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(graph, m_RideClip);
            clip.SetApplyFootIK(false);
            graph.Connect(own, 0, mixer, 0);
            graph.Connect(clip, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
            output.SetSourcePlayable(mixer);
            graph.Play();
            m_Riding[animator] = (graph, mixer);
        }

        void RideWeight(Animator animator, float weight)
        {
            if (animator != null && m_Riding.TryGetValue(animator, out var ride))
            {
                ride.mixer.SetInputWeight(0, 1f - weight);
                ride.mixer.SetInputWeight(1, weight);
            }
        }

        void EndRide(Animator animator)
        {
            if (animator != null && m_Riding.TryGetValue(animator, out var ride))
            {
                ride.graph.Destroy();
                m_Riding.Remove(animator);
            }
        }

        void OnDestroy()
        {
            foreach (var ride in m_Riding.Values)
                if (ride.graph.IsValid())
                    ride.graph.Destroy();
            m_Riding.Clear();
        }

        /// <summary>He goes down on his fore legs and hind, or gets up again.</summary>
        IEnumerator LionKneel(float from, float to, float seconds)
        {
            var pose = m_Lion.GetComponent<BeastLeapPose>();
            var gait = m_Lion.GetComponent<BeastGait>();
            if (gait != null)
                gait.Held = true;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float crouch = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                m_LionVisual.localPosition = Vector3.down * (crouch * k_LionCrouchDrop);
                if (pose != null)
                    pose.Crouch = crouch;
                yield return null;
            }
            m_LionVisual.localPosition = Vector3.down * (to * k_LionCrouchDrop);
            if (pose != null)
                pose.Crouch = to;
            if (gait != null && to == 0f)
                gait.Held = false;
        }

        /// <summary>A figure walks up to his nearer flank and turns to him; he kneels; it jumps up on his back (off its mesh, parented to the saddle), settling into the seat as it goes; he rises.</summary>
        IEnumerator Mount(Transform who, NavMeshAgent agent, CompanionFollower follower, Vector3 offset)
        {
            float side = Vector3.Dot(who.position - m_Lion.position, m_Lion.right) < 0f ? -1f : 1f;
            follower.MoveTo(Grounded(m_Lion.position + m_Lion.right * (side * 1.3f) - m_Lion.forward * 0.25f), false);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, 6f);
            follower.Stay();
            yield return Face(who, m_Lion.position, 0.25f);
            agent.enabled = false;
            var animator = who.GetComponentInChildren<Animator>();
            BeginRide(animator);
            yield return ClimbOn(who, animator, RideSeat(animator, offset.z), null, Vector3.zero);
        }

        /// <summary>The climb both Mount and MountDorothy use: <paramref name="also"/> (Toto) is carried up beside.</summary>
        IEnumerator ClimbOn(Transform who, Animator animator, Vector3 seat, Transform also, Vector3 alsoAt)
        {
            const float climb = 0.85f;
            yield return LionKneel(0f, k_RideKneel, 0.45f);
            var from = who.position;
            var fromRot = who.rotation;
            var alsoFrom = also != null ? also.position : Vector3.zero;
            for (float t = 0f; t < climb; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / climb);
                var p = Vector3.Lerp(from, m_LionSaddle.TransformPoint(seat), k);
                p.y += 0.7f * Mathf.Sin(Mathf.PI * k);
                who.SetPositionAndRotation(p, Quaternion.Slerp(fromRot, m_LionSaddle.rotation, k));
                RideWeight(animator, Mathf.SmoothStep(0.15f, 0.85f, t / climb));
                if (also != null)
                {
                    var q = Vector3.Lerp(alsoFrom, m_LionSaddle.TransformPoint(alsoAt), k);
                    q.y += 0.5f * Mathf.Sin(Mathf.PI * k);
                    also.SetPositionAndRotation(q, m_LionSaddle.rotation);
                }
                yield return null;
            }
            RideWeight(animator, 1f);
            who.SetParent(m_LionSaddle, true);
            who.SetLocalPositionAndRotation(seat, Quaternion.identity);
            if (also != null)
            {
                also.SetParent(m_LionSaddle, true);
                also.SetLocalPositionAndRotation(alsoAt, Quaternion.identity);
            }
            yield return LionKneel(k_RideKneel, 0f, 0.45f);
        }

        const float k_RideKneel = 0.75f;

        /// <summary>Out over his flank and down: first sideways off his back, then to the ground beside him. <paramref name="side"/> is his right (+1) or left.</summary>
        IEnumerator SlideOff(Transform who, Animator animator, float side, Vector3 target, Quaternion toRot)
        {
            var from = who.position;
            var fromRot = who.rotation;
            var flank = from + m_Lion.right * (side * 1.05f) + Vector3.up * 0.08f;
            const float seconds = 0.65f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                who.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(from, flank, k), Vector3.Lerp(flank, target, k), k), Quaternion.Slerp(fromRot, toRot, k));
                RideWeight(animator, 1f - k);
                yield return null;
            }
        }

        /// <summary>He kneels, a figure gets down off his <paramref name="side"/> flank, back on the mesh there, and walks on to <paramref name="to"/>; he rises.</summary>
        IEnumerator Dismount(Transform who, NavMeshAgent agent, CompanionFollower follower, float side, Transform to)
        {
            yield return LionKneel(0f, k_RideKneel, 0.35f);
            who.SetParent(m_HomeParents.TryGetValue(who, out var home) ? home : null, true);
            var animator = who.GetComponentInChildren<Animator>();
            var target = Grounded(m_Lion.position + m_Lion.right * (side * 1.4f));
            var toRot = Quaternion.Euler(0f, m_Lion.eulerAngles.y, 0f);
            yield return SlideOff(who, animator, side, target, toRot);
            EndRide(animator);
            who.SetPositionAndRotation(target, toRot);
            OntoNavMesh(agent, target);
            follower.MoveTo(Grounded(to.position), false);
            yield return LionKneel(k_RideKneel, 0f, 0.35f);
        }

        /// <summary>
        /// Dorothy climbs on with Toto in her arms: her controller is off and she rides the saddle, so the
        /// leap carries her and her camera target; the look driver stays hers, so she can turn and look
        /// down into the gulf as she flies.
        /// </summary>
        IEnumerator MountDorothy()
        {
            m_Toto.Stay();
            m_Toto.Agent.enabled = false;
            m_Player.enabled = false;
            m_Player.GetComponent<CharacterController>().enabled = false;
            // Seated, not walking: her locomotion animator would read the ride as running.
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var walkAnim))
                walkAnim.enabled = false;
            var animator = m_Player.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetFloat("Speed", 0f);
            BeginRide(animator);
            // Toto sits in front of her, between her arms, on the mane.
            var toto = m_Toto.GetComponentInChildren<Animator>();
            if (toto != null && toto.runtimeAnimatorController != null)
                toto.SetBool("Sit", true);
            yield return ClimbOn(Player, animator, RideSeat(animator, 0f, inASkirt: true), m_Toto.transform, new Vector3(0f, -0.03f, 0.42f));
        }

        /// <summary>She gets down off his left flank; Toto jumps down after her, from the same side; he rises.</summary>
        IEnumerator DismountDorothy()
        {
            const float side = -1f;
            yield return LionKneel(0f, k_RideKneel, 0.35f);
            var who = Player;
            who.SetParent(m_HomeParents.TryGetValue(who, out var home) ? home : null, true);
            var animator = m_Player.GetComponentInChildren<Animator>();
            var target = Grounded(m_Lion.position + m_Lion.right * (side * 1.4f));
            var facing = Quaternion.Euler(0f, m_Lion.eulerAngles.y, 0f);
            yield return SlideOff(who, animator, side, target, facing);
            EndRide(animator);
            var totoAnimator = m_Toto.GetComponentInChildren<Animator>();
            if (totoAnimator != null && totoAnimator.runtimeAnimatorController != null)
                totoAnimator.SetBool("Sit", false);
            m_Player.enabled = true;
            m_Player.Teleport(target, facing);
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var walkAnim))
                walkAnim.enabled = true;
            var toto = m_Toto.transform;
            toto.SetParent(m_HomeParents.TryGetValue(toto, out var totoHome) ? totoHome : null, true);
            var totoFrom = toto.position;
            var totoTo = Grounded(target + m_Lion.right * (side * 0.7f) + m_Lion.forward * 0.5f);
            const float jump = 0.5f;
            for (float t = 0f; t < jump; t += Time.deltaTime)
            {
                float k = t / jump;
                var p = Vector3.Lerp(totoFrom, totoTo, k);
                p.y += 0.35f * Mathf.Sin(Mathf.PI * k);
                toto.SetPositionAndRotation(p, facing);
                yield return null;
            }
            toto.SetPositionAndRotation(totoTo, facing);
            OntoNavMesh(m_Toto.Agent, toto.position);
            yield return LionKneel(k_RideKneel, 0f, 0.35f);
        }

        /// <summary>
        /// The gulf: the talk, everyone to the bank, then three leaps the player starts with F: the
        /// Scarecrow first, Dorothy (with Toto) second, riding, and the Tin Woodman fetched last.
        /// </summary>
        IEnumerator TheFirstGulf()
        {
            SetPlayerControl(false);
            StayAll();
            yield return Face(Player, m_LionLand1.position, 0.3f);
            yield return Conversation((Dorothy, L("ch4_dor_014")), (TinMan, L("ch4_tin_007")), (Scarecrow, L("ch4_sc_006")), (Lion, L("ch4_lion_018")),
                (Scarecrow, L("ch4_sc_007")), (Lion, L("ch4_lion_019")), (Scarecrow, L("ch4_sc_008")), (Lion, L("ch4_lion_020")));
            m_LionFollower.MoveTo(m_LionStand1.position, false);
            m_ScarecrowFollower.MoveTo(m_WaitScarecrow1.position, false);
            m_TinFollower.MoveTo(m_WaitTin1.position, false);
            yield return WaitUntilOrTimeout(() => m_LionFollower.HasArrived && m_ScarecrowFollower.HasArrived && m_TinFollower.HasArrived, 9f);
            m_LionFollower.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            yield return Face(m_Lion, m_LionLand1.position, 0.3f);
            SetPlayerControl(true);

            // First, the Scarecrow.
            m_Hud.SetObjective(L("ch4_obj_ride_sc"));
            yield return WaitForInteract(m_RideScarecrow, L("ch4_hint_ride"));
            m_Hud.ClearObjective();
            yield return Mount(m_Scarecrow, m_ScarecrowAgent, m_ScarecrowFollower, new Vector3(0f, 0.05f, -0.15f));
            yield return Conversation((Scarecrow, L("ch4_sc_009")), (Lion, L("ch4_lion_021")));
            m_LionFollower.Stay();
            m_LionFollower.enabled = false;
            m_LionAgent.enabled = false;        // off the mesh while he flies
            yield return Leap(Grounded(m_LionLand1.position), k_GulfLeapSeconds, k_GulfLeapHeight);
            yield return Dismount(m_Scarecrow, m_ScarecrowAgent, m_ScarecrowFollower, -1f, m_DismountScarecrow);
            yield return new WaitForSeconds(0.3f);
            yield return Leap(Grounded(m_LionStand1.position), k_GulfLeapSeconds, k_GulfLeapHeight);
            yield return Face(m_Lion, Player.position, 0.3f);
            yield return Conversation((Lion, L("ch4_lion_022")));

            // Second, Dorothy, with Toto in her arms: the player rides.
            m_Hud.SetObjective(L("ch4_obj_ride_me"));
            yield return WaitForInteract(m_RideDorothy, L("ch4_hint_ride"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return MountDorothy();
            yield return Leap(Grounded(m_LionLand1.position), k_GulfLeapSeconds, k_GulfLeapHeight);
            yield return DismountDorothy();
            yield return new WaitForSeconds(0.3f);
            yield return Conversation((Dorothy, L("ch4_dor_015")));
            yield return Leap(Grounded(m_LionStand1.position), k_GulfLeapSeconds, k_GulfLeapHeight);
            SetPlayerControl(true);

            // Third, the Tin Woodman, called for from the far bank.
            m_Hud.SetObjective(L("ch4_obj_ride_tin"));
            yield return WaitForInteract(m_CallLion, L("ch4_hint_ride"));
            m_Hud.ClearObjective();
            yield return Mount(m_TinMan, m_TinAgent, m_TinFollower, new Vector3(0f, 0.05f, -0.15f));
            yield return Leap(Grounded(m_LionLand1.position), k_GulfLeapSeconds, k_GulfLeapHeight);
            yield return Dismount(m_TinMan, m_TinAgent, m_TinFollower, 1f, m_DismountTin);
            OntoNavMesh(m_LionAgent, m_Lion.position);
            m_LionFollower.enabled = true;
            yield return Face(m_Lion, Player.position, 0.3f);
            StartCoroutine(Panting(5f));
            yield return Conversation((Lion, L("ch4_lion_023")), (Dorothy, L("ch4_dor_016")));
            FollowAll();
            SetPlayerControl(true);
        }

        // ---- 4-5 ----

        /// <summary>Strange noises in the depths of the forest; the Lion whispers whose country this is (lines move on by themselves).</summary>
        IEnumerator TheGrowl()
        {
            // Heard first, off in the trees; and then, if she looks, something looking back.
            AudioDirector.PlayAt("SFX-40", Player.position + Vector3.forward * 14f + Vector3.right * 9f, 0.75f);
            m_Hud.Say(Growl, L("ch4_growl_line"), 2.5f);
            StartCoroutine(EyesWatch(9f));
            yield return new WaitForSeconds(1.6f);
            yield return Musing(5f, (Lion, L("ch4_lion_024")), (Dorothy, L("ch4_dor_017")), (Lion, L("ch4_lion_025")), (Dorothy, L("ch4_dor_018")));
        }

        const float k_EyeSize = 0.11f;

        /// <summary>Eyes open back in the dark, turned to her, blink, and are gone; a look away, nothing is there.</summary>
        IEnumerator EyesWatch(float seconds)
        {
            if (m_EyesInTheDark == null)
                yield break;
            m_EyesInTheDark.gameObject.SetActive(true);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float open = Mathf.SmoothStep(0f, 1f, t / 0.5f) * Mathf.SmoothStep(0f, 1f, (seconds - t) / 0.4f);
                // A slow blink, each pair at its own time.
                for (int i = 0; i < m_EyesInTheDark.childCount; i++)
                {
                    var eye = m_EyesInTheDark.GetChild(i);
                    float blink = Mathf.Repeat(t * 0.31f + (i < 2 ? 0f : 0.37f), 1f) < 0.035f ? 0.1f : 1f;
                    eye.localScale = new Vector3(k_EyeSize, k_EyeSize * open * blink, k_EyeSize);
                    eye.rotation = Quaternion.LookRotation(eye.position - Player.position - Vector3.up * 1.2f);
                }
                yield return null;
            }
            m_EyesInTheDark.gameObject.SetActive(false);
        }

        /// <summary>A Kalidah rears on its hind legs, fore legs out, and comes down again.</summary>
        IEnumerator KalidahRears(Transform kalidah, float seconds)
        {
            var pose = kalidah.GetComponent<BeastLeapPose>();
            var gait = kalidah.GetComponent<BeastGait>();
            if (gait != null)
                gait.Held = true;
            var rot = kalidah.rotation;
            var at = kalidah.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / seconds));
                k = Mathf.Pow(k, 0.6f);
                kalidah.SetPositionAndRotation(at + Vector3.up * (0.15f * k), rot * Quaternion.Euler(-12f * k, 0f, 0f));
                if (pose != null)
                {
                    pose.ForeReach = 42f * k;
                    pose.HindReach = 10f * k;
                    pose.HeadNod = 30f * k;
                }
                yield return null;
            }
            kalidah.SetPositionAndRotation(at, rot);
            AudioDirector.PlayAt("SFX-23", at, 0.8f);
            if (pose != null)
            {
                pose.ForeReach = 0f;
                pose.HindReach = 0f;
                pose.HeadNod = 0f;
            }
            if (gait != null)
                gait.Held = false;
        }

        /// <summary>
        /// The wider gulf: the Scarecrow's idea; she asks, and the player is the Tin Woodman for the chop (N-54); the Lion butts the tree over. From there on it can be
        /// played again: the crossing, the Kalidahs after them, and the chop. Too slow with the axe and a Kalidah comes over the tree, and it is the death page and back to here (N-55).
        /// </summary>
        IEnumerator TheSecondGulf()
        {
            SetPlayerControl(false);
            StayAll();
            yield return Face(Player, m_BridgeTree.position, 0.3f);
            yield return Conversation((Lion, L("ch4_lion_026")), (Scarecrow, L("ch4_sc_010")), (Lion, L("ch4_lion_027")), (TinMan, L("ch4_tin_008")));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch4_obj_chop_tree"));
            yield return WaitForInteract(m_ChopTree, L("ch4_hint_chop_tree"));
            m_Hud.ClearObjective();
            yield return ChopTheTreeAsTin();
            yield return TreeFalls();

            var start = new RewindPoint(Player, m_Toto.transform, m_Scarecrow, m_TinMan, m_Lion, m_Kalidahs[0], m_Kalidahs[1]);
            while (true)
            {
                FriendsStandBack();
                yield return TheCrossing();
                if (!m_Caught)
                    yield break;
                yield return DorothyDies(m_CaughtArt, "kalidah_caught");
                PutTheCrossingBack(start);
                yield return m_Hud.FadeTo(0f, 0.8f);
                SetPlayerControl(true);
            }
        }

        /// <summary>
        /// Under the black everyone is put back and the beasts are gone again. What is still running of the last try is stopped; the tree, the deck and the gates are as they were,
        /// for they only change when the root is cut, and that try never cut it.
        /// </summary>
        void PutTheCrossingBack(RewindPoint start)
        {
            m_Hunting = false;
            m_WatchingHer = false;
            EndTinTurn();
            m_LionFollower.enabled = true;
            start.Restore();
            m_LionVisual.localPosition = Vector3.zero;
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null)
                {
                    if (kalidah.TryGetComponent<BeastGait>(out var gait))
                    {
                        gait.Held = false;
                        gait.Stalking = false;
                    }
                    if (kalidah.TryGetComponent<BeastLeapPose>(out var pose))
                    {
                        pose.ForeReach = 0f;
                        pose.HindReach = 0f;
                        pose.HeadNod = 0f;
                        pose.PawStrike = 0f;
                    }
                    kalidah.gameObject.SetActive(false);
                }
            StayAll();
            m_Hud.ClearObjective();
        }

        /// <summary>From her crossing to the chop, or to a Kalidah on the bank. <see cref="m_Caught"/> says which.</summary>
        IEnumerator TheCrossing()
        {
            m_Caught = false;
            m_KalidahsLanded = 0;
            m_HuntOntoTree = false;
            m_PartyAcross = false;
            m_KalidahAtBank = false;
            m_RootBeingCut = false;
            m_Hud.SetObjective(L("ch4_obj_cross"));
            Mark(m_BridgeNorth);
            yield return WaitWithHint(() => Player.position.z > m_BridgeSouth.position.z + 3.5f, L("ch4_hint_cross"));
            // She keeps her feet: nothing here stops her. They burst out behind the friends, half a second later the friends run for it,
            // and the beasts come on low, a little at a time, until the Lion is across and they follow onto the tree (the user, 2026-11-03).
            yield return KalidahsAppear();
            m_Daring = true;
            StartCoroutine(KalidahDare());
            StartCoroutine(KalidahsHunt());
            yield return PartyFlees();
            yield return WaitWithHint(() => Player.position.z > m_BridgeNorth.position.z - 1.5f, L("ch4_hint_cross"));
            Unmark(m_BridgeNorth);
            m_Hud.ClearObjective();
            m_Daring = false;
            while (m_SwipingKalidah != null)
                yield return null;
            // Both on the tree before it can be cut from under them; then the player is the Tin Woodman, at once, with the beasts coming.
            yield return WaitUntilOrTimeout(KalidahsOnTree, 8f);
            StartCoroutine(Musing(3f, (Lion, L("ch4_lion_029")), (Scarecrow, L("ch4_sc_013"))));
            yield return BeginTinTurn(0.25f);
            m_OnTreeSpeed = Mathf.Clamp((m_BridgeNorth.position.z - k_BankReached - m_Kalidahs[0].position.z) / k_SecondsToCross, 0.75f, 1.5f);
            m_PartyAcross = true;
            m_Hud.SetObjective(L("ch4_obj_chop_root"));

            bool chosen = false;
            void OnChop(Interactable _) => chosen = true;
            m_ChopRoot.enabled = true;
            m_ChopRoot.Interacted += OnChop;
            Mark(m_ChopRoot.transform);
            yield return WaitWithHint(() => chosen || m_KalidahAtBank, L("ch4_hint_chop_root"));
            m_ChopRoot.Interacted -= OnChop;
            m_ChopRoot.enabled = false;
            Unmark(m_ChopRoot.transform);
            m_Hud.ClearObjective();
            if (chosen)
            {
                m_RootBeingCut = true;
                yield return TreeDrops();
                yield break;
            }
            yield return KalidahStrikes();
            m_Caught = true;
        }

        // ---- The player as the Tin Woodman (as in Chapter 3: Dorothy stands, the camera and the keys go to him) ----

        Transform m_TinView, m_DorothyView;
        HumanoidAnimator m_TinWalk;
        Animator m_TinAnimator;
        bool m_SteeringTin;
        const float k_TinWalkSpeed = 2.4f;

        IEnumerator BeginTinTurn(float fade, System.Action underTheBlack = null)
        {
            SetPlayerControl(false);
            StayAll();
            yield return m_Hud.FadeTo(1f, fade);
            underTheBlack?.Invoke();
            m_TinView = new GameObject("TinCameraTarget").transform;
            m_TinView.SetParent(m_TinMan, false);
            m_TinView.localPosition = new Vector3(0f, 1.5f, 0f);
            m_DorothyView = m_PlayerCamera.Follow;
            m_PlayerCamera.Follow = m_TinView;
            m_PlayerCamera.LookAt = m_TinView;
            m_Interactor.Origin = m_TinMan;
            m_Interactor.enabled = true;
            m_TinAnimator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_TinMan.TryGetComponent(out m_TinWalk))
                m_TinWalk.enabled = false;
            m_TinFollower.Stay();
            m_SteeringTin = true;
            yield return m_Hud.FadeTo(0f, fade);
        }

        /// <summary>The keys and the view go back to Dorothy at once (the black, if any, is the caller's).</summary>
        void EndTinTurn()
        {
            StopSteering();
            if (m_TinView == null)
                return;
            m_Interactor.Origin = null;
            m_Interactor.enabled = false;
            m_PlayerCamera.Follow = m_DorothyView;
            m_PlayerCamera.LookAt = m_DorothyView;
            Destroy(m_TinView.gameObject);
            m_TinView = null;
        }

        /// <summary>He stops being steered and walks by his own legs again; the camera stays on him.</summary>
        void StopSteering()
        {
            m_SteeringTin = false;
            m_Interactor.enabled = false;
            if (m_TinWalk != null)
                m_TinWalk.enabled = true;
        }

        void Update()
        {
            if (!m_SteeringTin || GamePause.IsPaused || !m_TinAgent.enabled || !m_TinAgent.isOnNavMesh)
                return;
            var input = Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f);
            var view = Camera.main != null ? Camera.main.transform : m_TinMan;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            var direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            if (direction.sqrMagnitude > 0.0001f)
            {
                m_TinAgent.Move(direction * (k_TinWalkSpeed * Time.deltaTime));
                m_TinMan.rotation = Quaternion.RotateTowards(m_TinMan.rotation, Quaternion.LookRotation(direction), 540f * Time.deltaTime);
            }
            // His walk reads the agent's speed, and Move leaves that at nothing: tell the legs here.
            if (m_TinAnimator != null && m_TinAnimator.runtimeAnimatorController != null)
                m_TinAnimator.SetFloat("Speed", direction.magnitude * k_TinWalkSpeed, 0.12f, Time.deltaTime);
        }

        /// <summary>
        /// N-54 (the user, 2026-11-04): she asks and the player is the Tin Woodman; he walks up and chops. Under the first dark the others are moved out of the Lion's way, as the user
        /// asked, so that when the view comes back to her the Lion has a clear run at the tree and the Tin Woodman stands where he chopped, beside it.
        /// </summary>
        IEnumerator ChopTheTreeAsTin()
        {
            yield return BeginTinTurn(0.45f, () =>
            {
                var tree = m_BridgeTree.position;
                OutOfTheWay(m_Player.transform, tree + new Vector3(-4.4f, 0f, -4.6f), tree);
                OutOfTheWay(m_Scarecrow, tree + new Vector3(-5.6f, 0f, -2.6f), tree);
                OutOfTheWay(m_Toto.transform, tree + new Vector3(-3.2f, 0f, -5.8f), tree);
                OutOfTheWay(m_Lion, tree + new Vector3(1.4f, 0f, -8f), tree);
            });
            m_Hud.SetObjective(L("ch4_obj_tin_tree"));
            yield return WaitForInteract(m_TinChopTree, L("ch4_hint_tin_tree"));
            m_Hud.ClearObjective();
            StopSteering();
            m_TinFollower.MoveTo(m_ChopStand.position, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 6f);
            m_TinFollower.Stay();
            yield return Face(m_TinMan, m_BridgeTree.position, 0.3f);
            yield return Chops(m_BridgeTree.position, ((CapsuleCollider)m_TrunkCollider).radius, 3);
            yield return m_Hud.FadeTo(1f, 0.35f);
            EndTinTurn();
            yield return m_Hud.FadeTo(0f, 0.35f);
        }

        /// <summary>Under the black only: to the nearest walkable place to that spot, on the mesh, turned to look at <paramref name="at"/>.</summary>
        void OutOfTheWay(Transform who, Vector3 spot, Vector3 at)
        {
            var place = NavMesh.SamplePosition(Grounded(spot), out var hit, 3f, NavMesh.AllAreas) ? hit.position : Grounded(spot);
            var flat = at - place;
            flat.y = 0f;
            var facing = flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : who.rotation;
            if (who == Player)
            {
                m_Player.Teleport(place, facing);
                return;
            }
            var agent = who.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.Warp(place);
            else
                who.position = place;
            who.rotation = facing;
        }

        /// <summary>The first beast is over the tree: it picks one of them, bounds up and swings, and the rest is the death page.</summary>
        IEnumerator KalidahStrikes()
        {
            m_Hunting = false;
            StopSteering();
            var kalidah = m_Kalidahs[0];
            var party = new[] { Player, m_Toto.transform, m_Scarecrow, m_TinMan, m_Lion };
            var victim = party[Random.Range(0, party.Length)];
            if (kalidah.TryGetComponent<BeastGait>(out var gait))
                gait.Stalking = false;
            var toward = kalidah.position - victim.position;
            toward.y = 0f;
            m_Hud.Say(Growl, L("ch4_growl_line"), 1.5f);
            AudioDirector.PlayAt("SFX-41", kalidah.position, 1f);
            yield return Face(kalidah, victim.position, 0.2f);
            yield return Glide(kalidah, new[] { Grounded(victim.position + toward.normalized * 1.8f) }, 7.5f);
            yield return Face(kalidah, victim.position, 0.12f);
            yield return PawBlow(kalidah, victim);
        }

        /// <summary>It rises on its hind legs with one paw drawn up and back, the paw comes down across, and whoever it was goes over stiff, away from it. The black comes down on that.</summary>
        IEnumerator PawBlow(Transform kalidah, Transform victim)
        {
            var pose = kalidah.GetComponent<BeastLeapPose>();
            var gait = kalidah.GetComponent<BeastGait>();
            if (gait != null)
                gait.Held = true;
            var rot = kalidah.rotation;
            var at = kalidah.position;
            void Set(float rise, float paw)
            {
                kalidah.SetPositionAndRotation(at + Vector3.up * (0.15f * rise), rot * Quaternion.Euler(-12f * rise, 0f, 0f));
                if (pose == null)
                    return;
                pose.ForeReach = 30f * rise;
                pose.HeadNod = 30f * rise;
                pose.HindReach = 10f * rise;
                pose.PawStrike = paw;
            }
            const float rising = 0.34f, lash = 0.12f;
            for (float t = 0f; t < rising; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / rising);
                Set(k, 36f * k);
                yield return null;
            }
            for (float t = 0f; t < lash; t += Time.deltaTime)
            {
                float k = t / lash;
                Set(1f, Mathf.Lerp(36f, -42f, k * k));
                yield return null;
            }
            AudioDirector.PlayAt("SFX-23", victim.position, 1f);
            StartCoroutine(GoesOver(victim, kalidah.position));
            yield return new WaitForSeconds(0.32f);
        }

        /// <summary>Down like a post, away from what struck them. Only ever just before the black: RewindPoint stands them up again.</summary>
        IEnumerator GoesOver(Transform who, Vector3 from)
        {
            if (who.TryGetComponent<NavMeshAgent>(out var agent))
                agent.enabled = false;
            var away = who.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -who.forward;
            var axis = Vector3.Cross(Vector3.up, away);
            var rest = who.rotation;
            const float seconds = 0.42f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                who.rotation = Quaternion.AngleAxis(84f * k * k, axis) * rest;
                yield return null;
            }
            who.rotation = Quaternion.AngleAxis(84f, axis) * rest;
        }

        // ---- The hidden achievement "Asking for It" (the user, 2026-10-28) ----

        bool m_Daring;
        const float k_DareReach = 4.5f;      // from a Kalidah's middle: a pace or two from its nose
        const float k_DareAngle = 45f;       // she faces it
        const float k_DareSeconds = 3f;      // and stands there, staring it out

        /// <summary>
        /// While the Kalidahs are at the bridge and she is free: stand close in front of one, facing it, without
        /// moving, and after three seconds it knocks her flat. Revived on the same spot, turned away, the story
        /// goes on where it was. The first time unlocks "kalidah_dare".
        /// </summary>
        IEnumerator KalidahDare()
        {
            float still = 0f;
            var last = Player.position;
            while (m_Daring)
            {
                yield return null;
                var moved = Player.position - last;
                moved.y = 0f;
                last = Player.position;
                bool standing = Time.deltaTime > 0f && moved.magnitude / Time.deltaTime < 0.2f;
                var kalidah = m_Player.InputEnabled && standing ? DaredKalidah() : null;
                still = kalidah != null ? still + Time.deltaTime : 0f;
                if (still < k_DareSeconds)
                    continue;
                yield return KalidahSwipe(kalidah);
                still = 0f;
                last = Player.position;
            }
        }

        /// <summary>The Kalidah she stands close in front of, facing, if any.</summary>
        Transform DaredKalidah()
        {
            var facing = Vector3.ProjectOnPlane(Player.forward, Vector3.up);
            foreach (var kalidah in m_Kalidahs)
            {
                if (kalidah == null || !kalidah.gameObject.activeInHierarchy)
                    continue;
                var to = kalidah.position - Player.position;
                to.y = 0f;
                if (to.magnitude < k_DareReach && Vector3.Angle(facing, to) < k_DareAngle)
                    return kalidah;
            }
            return null;
        }

        /// <summary>One swipe of the paw: black, a page with "Revive" for its button, and back on her feet.</summary>
        IEnumerator KalidahSwipe(Transform kalidah)
        {
            m_SwipingKalidah = kalidah;
            SetPlayerControl(false);
            var home = kalidah.position;
            var homeRot = kalidah.rotation;
            var spot = Player.position;
            var toward = kalidah.position - spot;
            toward.y = 0f;
            m_Hud.Say(Growl, L("ch4_growl_line"), 1.5f);
            yield return Face(kalidah, spot, 0.2f);
            yield return Glide(kalidah, new[] { Grounded(spot + toward.normalized * 1.7f) }, 9f);
            AudioDirector.PlayAt("SFX-23", spot, 1f);
            yield return m_Hud.FadeTo(1f, 0.12f);
            kalidah.SetPositionAndRotation(home, homeRot);
            m_Hud.SetContinueText(L("ch4_revive"));
            yield return m_Hud.ShowNarration(null, L("ch4_dare_down"));
            m_Hud.SetContinueText(UI("ui_continue"));
            m_Player.Teleport(spot, Quaternion.LookRotation(toward.sqrMagnitude > 0.001f ? -toward : -Player.forward));
            yield return m_Hud.FadeTo(0f, 0.8f);
            SetPlayerControl(true);
            m_SwipingKalidah = null;
            if (GameSettings.UnlockAchievement("kalidah_dare"))
                StartCoroutine(m_Hud.ShowAchievement(UI("ach_kalidah_dare")));
        }

        /// <summary>Three blows at the wood whose middle is at <paramref name="at"/>. Each lands on the side facing him, at the height of his swing.</summary>
        IEnumerator Chops(Vector3 at, float radius, int swings)
        {
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            // Since Chapter 3 he floats his axe behind his back when he walks (Ch3AxeOnBack): it comes to his hand to chop, and goes back after.
            Transform grip = null, back = null, axe = null;
            foreach (var bone in m_TinMan.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "AxeGrip")
                    grip = bone;
                else if (bone.name == "AxeBack")
                    back = bone;
            }
            if (grip != null && back != null && back.childCount > 0)
            {
                axe = back.GetChild(0);
                axe.SetParent(grip, false);
                axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            if (m_ChopClip == null || animator == null || animator.avatar == null)
            {
                for (int i = 0; i < swings; i++)
                {
                    yield return Bow(m_TinMan, 34f, 0.5f);
                    Bite(at, radius);
                    yield return new WaitForSeconds(0.15f);
                }
                yield break;
            }
            for (int i = 0; i < swings; i++)
                yield return Chop(animator, at, radius);
            if (axe != null)
            {
                axe.SetParent(back, false);
                axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        /// <summary>The blade lands: the chop's own sound, chips off the wood on his side, and the whole tree feels it.</summary>
        void Bite(Vector3 at, float radius)
        {
            var toHim = m_TinMan.position - at;
            toHim.y = 0f;
            var bite = at + (toHim.sqrMagnitude > 0.01f ? toHim.normalized : Vector3.back) * radius;
            bite.y = m_TinMan.position.y + 1.05f;
            AudioDirector.PlayAt("SFX-56_chop", bite, 0.9f);
            if (m_WoodChips != null)
                m_WoodChips.Emit(new ParticleSystem.EmitParams { position = bite, applyShapeToPosition = true }, 24);
            StartCoroutine(TreeShudders());
        }

        /// <summary>A shiver up the trunk and out, a fraction of a degree: a tree this big doesn't sway for an axe.</summary>
        IEnumerator TreeShudders()
        {
            var rest = m_BridgeTree.rotation;
            const float seconds = 0.28f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                m_BridgeTree.rotation = rest * Quaternion.Euler(0.7f * Mathf.Sin(t * 60f) * (1f - t / seconds), 0f, 0f);
                yield return null;
            }
            m_BridgeTree.rotation = rest;
        }

        /// <summary>Where in the clip the blade lands (a share of its length, from sampling the right hand's lowest point).</summary>
        const float k_ChopHit = 0.40f;     // the hand lowest at 0.9 s of 2.2 (sampled)
        const float k_ChopSpeed = 1.25f;

        /// <summary>
        /// One downward chop: the clip is mixed over his own controller in a graph of its own (faded in
        /// and out over 0.15 s), so the shared motion set is untouched and he is back in his blend tree
        /// the moment the graph goes. The chop sound lands with the blade.
        /// </summary>
        IEnumerator Chop(Animator animator, Vector3 at, float radius)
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
                    Bite(at, radius);
                }
                yield return null;
            }
            graph.Destroy();
        }

        /// <summary>How far it turns: a little past level, to rest on the far rim, which is lower (the builder's k_BridgeTilt).</summary>
        const float k_TreeLies = 92f;

        /// <summary>
        /// He has chopped it nearly through; the Lion comes up the clear way and butts it, and the tree tips over the gulf and lands on the
        /// far bank: the trunk's collider goes off, the deck comes on, the bank gates open.
        /// </summary>
        IEnumerator TreeFalls()
        {
            SetPlayerControl(true);
            StayAll();
            m_LionFollower.MoveTo(m_PushStand.position, false);
            yield return WaitUntilOrTimeout(() => m_LionFollower.HasArrived, 6f);
            yield return LionButts(m_BridgeTree.position, ((CapsuleCollider)m_TrunkCollider).radius);
            // Slowly it tips, faster as it goes, and lands with a crash across the ditch.
            var baseRot = m_BridgeTree.rotation;
            var basePos = m_BridgeTree.position;
            var lands = m_TreeLandsAt.position;     // the butt kicks off its stump as it comes down, and lies beside it
            const float seconds = 1.7f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float e = k * k;
                m_BridgeTree.SetPositionAndRotation(Vector3.Lerp(basePos, lands, e * e), baseRot * Quaternion.Euler(k_TreeLies * e, 0f, 0f));
                yield return null;
            }
            m_BridgeTree.SetPositionAndRotation(lands, baseRot * Quaternion.Euler(k_TreeLies, 0f, 0f));
            if (m_TreeNear != null && m_TreeLying != null)
                m_TreeNear.sharedMesh = m_TreeLying;      // as it lands, in the crash: the lane through the crown opens
            AudioDirector.PlayAt("SFX-56_fall", m_BridgeNorth.position, 1f);
            yield return RotateLocal(m_BridgeTree, baseRot * Quaternion.Euler(k_TreeLies - 4f, 0f, 0f), 0.12f);
            yield return RotateLocal(m_BridgeTree, baseRot * Quaternion.Euler(k_TreeLies, 0f, 0f), 0.2f);
            if (m_TrunkCollider != null)
                m_TrunkCollider.enabled = false;
            if (m_BridgeDeck != null)
                m_BridgeDeck.SetActive(true);
            foreach (var gate in m_Gates)
                if (gate != null)
                    gate.SetActive(false);
            yield return Conversation((Scarecrow, L("ch4_sc_011")));
        }

        /// <summary>The friends stand back either side of the bridge's foot, leaving her the way up, and watch her go (the user, 2026-11-03: they all turned their backs and walked off down the road).</summary>
        void FriendsStandBack()
        {
            var foot = m_BridgeSouth.position;
            m_Toto.MoveTo(Grounded(foot + new Vector3(-1.2f, 0f, -1.6f)), false);
            m_ScarecrowFollower.MoveTo(Grounded(foot + new Vector3(-4f, 0f, -0.3f)), false);
            m_TinFollower.MoveTo(Grounded(foot + new Vector3(1.6f, 0f, -1.7f)), false);
            m_LionFollower.MoveTo(Grounded(foot + new Vector3(3.3f, 0f, -0.9f)), false);
            m_WatchingHer = true;
            StartCoroutine(WatchHer());
        }

        bool m_WatchingHer;

        /// <summary>Once each friend has reached their place they keep turning to look at her, until she is across.</summary>
        IEnumerator WatchHer()
        {
            var watchers = new (Transform who, CompanionFollower follower)[] { (m_Toto.transform, m_Toto), (m_Scarecrow, m_ScarecrowFollower), (m_TinMan, m_TinFollower), (m_Lion, m_LionFollower) };
            while (m_WatchingHer)
            {
                foreach (var (who, follower) in watchers)
                {
                    if (!follower.HasArrived)
                        continue;
                    var flat = Player.position - who.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.04f)
                        who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(flat), 200f * Time.deltaTime);
                }
                yield return null;
            }
        }

        /// <summary>Two great beasts burst out of the trees behind the friends and rear up, roaring, each to its own side of the road. She is free the whole time.</summary>
        IEnumerator KalidahsAppear()
        {
            m_WatchingHer = false;
            float x = m_BridgeSouth.position.x;
            float z = m_BridgeSouth.position.z;
            for (int i = 0; i < m_Kalidahs.Length; i++)
            {
                var kalidah = m_Kalidahs[i];
                if (kalidah == null)
                    continue;
                kalidah.gameObject.SetActive(true);
                float side = i == 0 ? -1f : 1f;
                var points = new List<Vector3> { Grounded(new Vector3(x + side * 3.6f, 0f, z - 9f)), Grounded(new Vector3(x + side * 2.4f, 0f, z - 5.5f)) };
                StartCoroutine(RushThenRear(kalidah, points));
                AudioDirector.PlayAt("SFX-41", kalidah.position, 0.85f);
            }
            m_Hud.Say(Growl, L("ch4_growl_line"), 2.5f);
            m_Hud.SetObjective(L("ch4_obj_run"));
            StartCoroutine(FootfallsAndRoar());
            yield return new WaitForSeconds(0.5f);
            StartCoroutine(Musing(1.6f, (Lion, L("ch4_lion_028")), (Scarecrow, L("ch4_sc_012"))));
        }

        IEnumerator RushThenRear(Transform kalidah, List<Vector3> points)
        {
            yield return Glide(kalidah, points, 7.5f);
            yield return KalidahRears(kalidah, 1.1f);
            m_KalidahsLanded++;
        }

        /// <summary>Their weight on the ground as they come.</summary>
        IEnumerator FootfallsAndRoar()
        {
            for (int step = 0; step < 4; step++)
            {
                AudioDirector.PlayAt("SFX-23", KalidahMidpoint(), 0.45f + 0.1f * step);
                yield return new WaitForSeconds(0.28f);
            }
            AudioDirector.PlayAt("SFX-40", KalidahMidpoint(), 1f);
        }

        const float k_StepOffFrom = 6f, k_StepOffTo = 2.4f;     // where the ramp leaves the log for the far marker, short of it: OzProps4 has the same numbers

        /// <summary>A companion hurries over the tree after her (off its mesh on the way, back on it on the far bank).</summary>
        IEnumerator CrossBridge(Transform who, NavMeshAgent agent, float speed, Vector3 landing, float behindHer = 0f)
        {
            agent.enabled = false;
            float x = m_BridgeSouth.position.x, northZ = m_BridgeNorth.position.z;
            float LaneX(float along) => Mathf.Lerp(x, m_BridgeNorth.position.x, Mathf.InverseLerp(northZ - k_StepOffFrom, northZ - k_StepOffTo, along));
            yield return Glide(who, new[] { Grounded(new Vector3(x, who.position.y, m_BridgeSouth.position.z)) }, speed);
            // On her heels, never past her: they take her pace on the tree, however she goes.
            while (who.position.z < northZ)
            {
                // Once she is off the tree they may pass her: the guide lets her stop short of the end marker, and they would wait behind her for ever.
                float limit = Player.position.z < northZ - k_BankReached ? Player.position.z - behindHer : northZ;
                float z = Mathf.MoveTowards(who.position.z, Mathf.Min(northZ, Mathf.Max(limit, who.position.z)), speed * Time.deltaTime);
                who.position = Grounded(new Vector3(LaneX(z), who.position.y, z));
                who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.identity, 540f * Time.deltaTime);
                yield return null;
            }
            yield return Glide(who, new[] { landing }, speed);
            OntoNavMesh(agent, who.position);
        }

        /// <summary>
        /// Everyone runs for the tree at once, on her heels; the Lion, last, spins on the beasts and roars so that they flinch, then bounds across. All of them turn at the far side.
        /// </summary>
        IEnumerator PartyFlees()
        {
            var north = m_BridgeNorth.position;
            var right = Vector3.right;
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            m_LionFollower.Stay();
            m_LionFollower.enabled = false;
            var totoRun = StartCoroutine(CrossBridge(m_Toto.transform, m_Toto.Agent, 4.5f, Grounded(north + Vector3.forward * 1.5f + right * 1.2f), 1.3f));
            var tinRun = StartCoroutine(CrossBridge(m_TinMan, m_TinAgent, 5f, Grounded(north + Vector3.forward * 2.2f + right * 2.4f), 2.4f));
            yield return new WaitForSeconds(0.2f);
            var scRun = StartCoroutine(CrossBridge(m_Scarecrow, m_ScarecrowAgent, 5.2f, Grounded(north + Vector3.forward * 2.6f - right * 1.8f), 3.5f));
            m_LionAgent.enabled = false;
            yield return Face(m_Lion, KalidahMidpoint(), 0.22f);
            m_Hud.Say(Lion, L("ch4_roar_line"), 1.6f);
            AudioDirector.PlayAt("SFX-41", m_Lion.position, 1f);     // near_a or near_b, both public domain
            m_HuntFlinchUntil = Time.time + 0.8f;
            yield return HeadUp(0.7f);
            m_HuntOntoTree = true;
            yield return CrossBridge(m_Lion, m_LionAgent, 6.5f, Grounded(north + Vector3.forward * 1.8f), 4.8f);
            yield return totoRun;
            yield return tinRun;
            yield return scRun;
            m_LionFollower.enabled = true;
            m_LionFollower.Stay();
            var beasts = KalidahMidpoint();
            StartCoroutine(Face(m_Scarecrow, beasts, 0.3f));
            StartCoroutine(Face(m_TinMan, beasts, 0.3f));
            yield return Face(m_Lion, beasts, 0.3f);
        }

        // ---- The hunt ----

        const float k_HuntGap = 4f;          // between the two of them, middle to middle: they never run into each other
        const float k_SecondsToCross = 18f;  // how long the player has with the axe, about, once all are over: from where the first beast then is to the bank
        const float k_HalfwayShare = 0.36f;  // how far along the tree it may be while any of them is still on it
        bool m_Hunting, m_HuntOntoTree, m_PartyAcross, m_KalidahAtBank, m_RootBeingCut, m_Caught;
        float m_OnTreeSpeed = 1.2f;
        float m_HuntFlinchUntil = -10f;
        int m_KalidahsLanded;
        Transform m_SwipingKalidah;

        bool KalidahsOnTree()
        {
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null && kalidah.position.z < m_BridgeSouth.position.z + 3f)
                    return false;
            return true;
        }

        /// <summary>The nearest of those still within their reach, for them to fix on.</summary>
        Vector3 Prey(Vector3 from)
        {
            var best = Player.position;
            float nearest = PlanarDistance(from, best);
            foreach (var who in new[] { m_Toto.transform, m_Scarecrow, m_TinMan, m_Lion })
            {
                float d = PlanarDistance(from, who.position);
                if (d < nearest)
                {
                    nearest = d;
                    best = who.position;
                }
            }
            return best;
        }

        /// <summary>
        /// Low on their bellies, shoulder blades working, a little at a time: they fan out either side of the road and close on the foot of the tree, always fixed on the nearest of the party, never
        /// still. At the Lion's roar they shrink back and come straight on again. Once he goes they rush the tree one behind the other, then slow to a creep at a distance behind her, and on it they
        /// come until the Tin Woodman's axe drops them. Each keeps its own ground: the one behind gives way, and on the tree the second keeps a body's length back.
        /// </summary>
        IEnumerator KalidahsHunt()
        {
            m_Hunting = true;
            while (m_KalidahsLanded < 2)
                yield return null;
            float x = m_BridgeSouth.position.x, southZ = m_BridgeSouth.position.z, northZ = m_BridgeNorth.position.z;
            var gaits = new BeastGait[m_Kalidahs.Length];
            for (int i = 0; i < m_Kalidahs.Length; i++)
                if (m_Kalidahs[i] != null)
                    gaits[i] = m_Kalidahs[i].GetComponent<BeastGait>();
            while (m_Hunting)
            {
                bool flinching = Time.time < m_HuntFlinchUntil;
                for (int i = 0; i < m_Kalidahs.Length; i++)
                {
                    var kalidah = m_Kalidahs[i];
                    if (kalidah == null)
                        continue;
                    if (kalidah == m_SwipingKalidah)
                    {
                        gaits[i].Stalking = false;
                        continue;
                    }
                    float side = i == 0 ? -1f : 1f;
                    Vector3 goal;
                    float speed;
                    if (flinching)
                    {
                        goal = kalidah.position - kalidah.forward * 2f;
                        speed = 3f;
                    }
                    else if (m_HuntOntoTree)
                    {
                        (goal, speed) = HuntOnTree(i, kalidah.position, m_Kalidahs[0] != null ? m_Kalidahs[0].position.z : kalidah.position.z, x, southZ, northZ, Player.position.z, m_Lion.position.z, m_PartyAcross, m_RootBeingCut, m_OnTreeSpeed);
                    }
                    else
                    {
                        // Fan out and close: a body's length from the foot of the tree, each on its own side, and pacing there, looking for the way in.
                        goal = new Vector3(x + side * (2.6f + 0.9f * Mathf.Sin(Time.time * 0.7f + i * 2f)), kalidah.position.y, southZ - 1.6f - 0.7f * Mathf.Cos(Time.time * 0.5f + i));
                        speed = 0.65f + 0.55f * Mathf.Max(0f, Mathf.Sin(Time.time * 2.4f + i * 1.7f));
                    }
                    var offset = goal - kalidah.position;
                    offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    bool there = offset.magnitude < 0.1f;
                    if (!there)
                        kalidah.position = Grounded(kalidah.position + offset.normalized * Mathf.Min(step, offset.magnitude));
                    // Eyes on the nearest of the party unless it is running flat out.
                    var look = speed > 3f && !flinching ? offset : Prey(kalidah.position) - kalidah.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                        kalidah.rotation = Quaternion.RotateTowards(kalidah.rotation, Quaternion.LookRotation(look), 200f * Time.deltaTime);
                    if (gaits[i] != null)
                        gaits[i].Stalking = speed <= 3f;
                }
                // Over the gulf and onto the bank where they stand: nothing is between it and them now.
                if (m_PartyAcross && !m_RootBeingCut && m_Kalidahs[0] != null && m_Kalidahs[0].position.z >= northZ - k_BankReached)
                    m_KalidahAtBank = true;
                // Never in one another's space: the second gives way.
                if (m_Kalidahs.Length > 1 && m_Kalidahs[0] != null && m_Kalidahs[1] != null && m_Kalidahs[1] != m_SwipingKalidah)
                {
                    var apart = m_Kalidahs[1].position - m_Kalidahs[0].position;
                    apart.y = 0f;
                    if (apart.magnitude < k_HuntGap)
                    {
                        var away = apart.sqrMagnitude > 0.01f ? apart.normalized : Vector3.right;
                        m_Kalidahs[1].position = Grounded(m_Kalidahs[0].position + away * k_HuntGap);
                    }
                }
                yield return null;
            }
        }

        /// <summary>From the far end marker back to where a beast has walked the gulf and its nose is at the party on the far bank (the gulf's edge is 7.3 m before the marker, the log's butt 2.6).</summary>
        internal const float k_BankReached = 4.7f;
        const float k_OnFoot = 2f;           // past the foot of the tree (BridgeSouth), far enough to count as up on it (1.5)

        /// <summary>
        /// Where a beast is heading on the tree, and how fast. The first holds a gap behind her and the Lion and no more than part of the way while any of them is on it, then, once all are
        /// over, comes on to the bank. The second a body's length behind; off the tree it waits to the side until the first is up. Static, to be run by a fixed-time test without play
        /// (the first version stopped short of its own "up on the tree" mark and never moved again: N-55).
        /// </summary>
        internal static (Vector3 goal, float speed) HuntOnTree(int i, Vector3 at, float firstZ, float x, float southZ, float northZ, float herZ, float lionZ, bool partyAcross, bool beingCut, float onTree)
        {
            if (at.z < southZ + 1.5f)
            {
                if (i == 1 && firstZ < southZ + 1.5f)
                    return (new Vector3(x + 2.6f, at.y, southZ - 2.6f), 5f);
                return (new Vector3(x, at.y, southZ + k_OnFoot), 5f);
            }
            float lead = northZ - k_BankReached + 0.5f;     // past the mark that says it has arrived: it stops 0.1 m short of a goal
            if (beingCut)
                lead = at.z;
            else if (!partyAcross)
            {
                lead = Mathf.Min(southZ + (northZ - southZ) * k_HalfwayShare, herZ - 8f, lionZ - 3.6f);
                lead = Mathf.Max(lead, southZ + k_OnFoot);
            }
            float along = i == 0 ? lead : Mathf.Min(lead - k_HuntGap - 0.6f, firstZ - k_HuntGap - 0.6f);
            return (new Vector3(x, at.y, Mathf.Max(along, at.z)), onTree);
        }

        Vector3 KalidahMidpoint()
        {
            var sum = Vector3.zero;
            int count = 0;
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null)
                {
                    sum += kalidah.position;
                    count++;
                }
            return count > 0 ? sum / count : m_BridgeSouth.position;
        }

        /// <summary>
        /// He chops the end on their side; the tree, with the beasts on it, drops into the gulf. All of them are over before this can happen, so nobody is on the deck. The view stays on him until it has gone.
        /// </summary>
        IEnumerator TreeDrops()
        {
            StopSteering();
            m_TinFollower.MoveTo(m_RootStand.position, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 5f);
            m_TinFollower.Stay();
            var rootEnd = new Vector3(m_BridgeSouth.position.x, m_TinMan.position.y, m_TinMan.position.z);      // square at the log beside him
            yield return Face(m_TinMan, rootEnd, 0.3f);
            StartCoroutine(Face(Player, rootEnd, 0.3f));
            yield return Chops(rootEnd, 0.6f, 3);
            // The gates close again, the deck is gone, and the tree carries the beasts down.
            m_Hunting = false;
            if (m_BridgeDeck != null)
                m_BridgeDeck.SetActive(false);
            foreach (var gate in m_Gates)
                if (gate != null)
                    gate.SetActive(true);
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null)
                    kalidah.SetParent(m_BridgeTree, true);
            m_Hud.Say(Growl, L("ch4_growl_line"), 2f);
            var from = m_BridgeTree.position;
            var fromRot = m_BridgeTree.rotation;
            var toRot = fromRot * Quaternion.Euler(0f, 0f, 22f) * Quaternion.Euler(8f, 0f, 0f);
            // Into the black and out of sight, their howl going down with them; what they hit is a long way below, and faint.
            AudioDirector.PlayAt("SFX-40", m_BridgeTree.position, 1f);
            const float seconds = 2.2f, depth = 30f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float e = k * k;
                m_BridgeTree.SetPositionAndRotation(from + Vector3.down * depth * e, Quaternion.Slerp(fromRot, toRot, Mathf.Min(1f, e * 2f)));
                yield return null;
            }
            m_BridgeTree.SetPositionAndRotation(from + Vector3.down * depth, toRot);
            yield return new WaitForSeconds(0.7f);
            AudioDirector.PlayAt("SFX-23", from + Vector3.down * 8f, 0.3f);
            yield return new WaitForSeconds(0.6f);
            foreach (var kalidah in m_Kalidahs)
                if (kalidah != null)
                    kalidah.gameObject.SetActive(false);
            yield return m_Hud.FadeTo(1f, 0.35f);
            EndTinTurn();
            yield return m_Hud.FadeTo(0f, 0.35f);
            StartCoroutine(Panting(4f));
            yield return Conversation((Lion, L("ch4_lion_030")), (TinMan, L("ch4_tin_009")), (Dorothy, L("ch4_dor_019")), (Lion, L("ch4_lion_031")), (Scarecrow, L("ch4_sc_014")));
            FollowAll();
            SetPlayerControl(true);
            yield return Musing(5f, (null, L("ch4_narr_thin")));
        }

        // ---- 4-6 ----

        /// <summary>The forest's fog thins as she walks north out of the trees.</summary>
        IEnumerator FogLifts()
        {
            float open = m_ForestFog * 0.3f;
            float fromZ = m_ForestExit.position.z - 14f, toZ = m_ForestExit.position.z;
            while (!m_OutOfForest)
            {
                float k = Mathf.InverseLerp(fromZ, toZ, Player.position.z);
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

        void SetGlint(float strength)
        {
            if (m_Glint == null)
                return;
            var block = new MaterialPropertyBlock();
            block.SetColor(k_EmissionColor, m_GlintColor * strength);
            foreach (var renderer in m_Glint)
                if (renderer != null)
                    renderer.SetPropertyBlock(block);
        }

        /// <summary>
        /// The river before them and the far country; then Dorothy sees a green light on the horizon and
        /// they all look: the Emerald City, pulsing brighter each time, and the friends' joy (moved here
        /// from the end of Chapter 3; the user, 2026-10-29. In the book they first see it in chapter X).
        /// Then how to cross, and the night by the river.
        /// </summary>
        IEnumerator TheRiver()
        {
            SetPlayerControl(false);
            StayAll();
            var north = Player.position + Vector3.forward * 20f;
            yield return Face(Player, north, 0.5f);
            yield return Face(m_Scarecrow, north, 0.5f);
            yield return Face(m_TinMan, north, 0.5f);
            yield return Face(m_Lion, north, 0.5f);
            yield return m_Hud.ShowNarration(null, L("ch4_narr_river"));

            // A flicker far off; she sees it first and turns to it, and so do they.
            var city = GlintCentre();
            var toward = city - Player.position;
            toward.y = 0f;
            toward.Normalize();
            var right = Vector3.Cross(Vector3.up, toward);
            yield return GlintFlicker();
            yield return Face(Player, city, 0.6f);
            yield return Conversation((Dorothy, L("ch4_dor_021")));
            StartCoroutine(Face(m_Scarecrow, city, 0.5f));
            StartCoroutine(Face(m_TinMan, city, 0.6f));
            StartCoroutine(Face(m_Lion, city, 0.6f));
            var rising = StartCoroutine(GlintRises());

            // Toto dashes to the bank barking; the Scarecrow and the Lion come up beside her.
            m_TotoBark.Bark();
            m_Toto.MoveTo(Grounded(Player.position + toward * 3f + right * 0.6f), true);
            m_ScarecrowFollower.MoveTo(Grounded(Player.position + toward * 1.4f - right * 1.9f), false);
            m_LionFollower.MoveTo(Grounded(Player.position + toward * 0.8f + right * 2.4f), false);
            yield return Face(m_Scarecrow, city, 0.3f);
            yield return Conversation((Scarecrow, L("ch4_sc_016")), (TinMan, L("ch4_tin_011")));
            yield return Face(m_Lion, city, 0.3f);
            StartCoroutine(HeadUp(1.1f));     // proud and glad
            yield return Conversation((Lion, L("ch4_lion_033")), (Dorothy, L("ch4_dor_022")));
            m_TotoBark.Bark();
            yield return rising;

            yield return Conversation((Dorothy, L("ch4_dor_020")), (Scarecrow, L("ch4_sc_015")), (TinMan, L("ch4_tin_010")), (Lion, L("ch4_lion_032")));
        }

        /// <summary>The middle of the far green light.</summary>
        Vector3 GlintCentre()
        {
            var sum = Vector3.zero;
            int count = 0;
            if (m_Glint != null)
                foreach (var renderer in m_Glint)
                    if (renderer != null)
                    {
                        sum += renderer.bounds.center;
                        count++;
                    }
            return count > 0 ? sum / count : Player.position + Vector3.forward * 180f;
        }

        /// <summary>The first sign: two quick, faint flickers.</summary>
        IEnumerator GlintFlicker()
        {
            for (int i = 0; i < 2; i++)
            {
                for (float t = 0f; t < 0.5f; t += Time.deltaTime)
                {
                    SetGlint(Mathf.Lerp(0.6f, 2.2f, Mathf.Sin(Mathf.PI * t / 0.5f)));
                    yield return null;
                }
                yield return new WaitForSeconds(0.25f);
            }
            SetGlint(0.9f);
        }

        /// <summary>Three slow pulses, each brighter than the last, settling to a steady glow.</summary>
        IEnumerator GlintRises()
        {
            float[] peaks = { 3.5f, 5.5f, 8f };
            float rest = 0.9f;
            foreach (var peak in peaks)
            {
                const float seconds = 1.6f;
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    float k = Mathf.Sin(Mathf.PI * t / seconds);
                    SetGlint(Mathf.Lerp(rest, peak, k * k));
                    yield return null;
                }
                rest += 0.5f;
                yield return new WaitForSeconds(0.4f);
            }
            SetGlint(2.4f);
        }
    }
}
