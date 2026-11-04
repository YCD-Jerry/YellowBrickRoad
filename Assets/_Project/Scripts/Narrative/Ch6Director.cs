using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 6, "The Emerald City" (docs/chapters/ch6_emerald_city.md; book chapters X, XI and the
    /// start of XII): the road ends at the green wall; F rings the bell and the Guardian of the Gates
    /// opens; F takes the spectacles from his chest and he locks a pair on everyone, Toto too, and the
    /// picture turns faintly green; through the gate into the street of green marble, where the people
    /// hide from the Lion; the soldier with the green whiskers at the palace, the maid to the guest room,
    /// a night; Dorothy alone before the great Head, who demands the death of the Wicked Witch of the
    /// West; the Scarecrow, the Tin Woodman and the Lion each go in on the next mornings (storybook pages
    /// painted by the throne room's own camera: the Lady, the Beast, the Ball of Fire) and come back with
    /// the same answer; the four decide to go west; the Guardian unlocks the spectacles and points to
    /// where the sun sets. The player keeps the camera through all of it (she is only ever held still,
    /// never looked away from). Steps 6-0 to 6-7 follow the script. Nothing here fails.
    /// </summary>
    public class Ch6Director : StoryDirector
    {
        const string k_Table = "Ch6";

        [Header("Spots")]
        [Tooltip("Just inside the Guardian's inner door, where the street begins.")]
        [SerializeField] Transform m_StreetStart;
        [Tooltip("Before the palace gate, where the soldier receives them.")]
        [SerializeField] Transform m_PalaceGateSpot;
        [SerializeField] Transform m_HallSpot;
        [Tooltip("Where the three companions wait in the hall, in order: Scarecrow, Tin Woodman, Lion.")]
        [SerializeField] Transform[] m_HallWaits;
        [Tooltip("Where the three companions wait in a row before the city gate, facing it: Scarecrow, Tin Woodman, Lion.")]
        [SerializeField] Transform[] m_GateWaits;
        [SerializeField] Transform m_RoomDoor;
        [SerializeField] Transform m_RoomSpot;
        [SerializeField] Transform m_ThroneDoor;
        [SerializeField] Transform m_ThroneStand;
        [Tooltip("Where the Guardian stands in the open gate, and his post in his room.")]
        [SerializeField] Transform m_GuardianGate;
        [SerializeField] Transform m_GuardianPost;
        [SerializeField] Transform m_MaidPost;
        [SerializeField] Transform m_ChapterEnd;

        [Header("The gate")]
        [SerializeField] Transform[] m_GateLeaves;
        [SerializeField] Transform[] m_InnerLeaves;
        [SerializeField] Transform[] m_PalaceLeaves;
        [SerializeField] Interactable m_RingBell;
        [SerializeField] Interactable m_OpenChest;
        [SerializeField] Interactable m_AskGuardian;
        [Tooltip("Five pairs, hidden in the chest: Dorothy, Toto, the Scarecrow, the Tin Woodman, the Lion.")]
        [SerializeField] Transform[] m_Spectacles;
        [SerializeField] Transform[] m_SpectacleMounts;

        [Header("The people of the city")]
        [SerializeField] Transform m_Guardian;
        [SerializeField] CompanionFollower m_GuardianFollower;
        [SerializeField] Transform m_Soldier;
        [SerializeField] CompanionFollower m_SoldierFollower;
        [SerializeField] Transform m_Maid;
        [SerializeField] CompanionFollower m_MaidFollower;
        [SerializeField] Transform[] m_Citizens;
        [Tooltip("Where the citizens walk and stop: the street's sides and the square, clear of the middle lane and the doors.")]
        [SerializeField] Transform[] m_CitizenWalks;
        [Tooltip("Where the maid walks about the hall when she is free.")]
        [SerializeField] Transform[] m_MaidWalks;
        [SerializeField] Transform m_Child;
        /// <summary>The people who have stopped: they turn to look at her as she passes.</summary>
        [SerializeField] Transform[] m_Standers;
        /// <summary>F to greet one of them; none of them speaks (book XI: "no one spoke to them"): a look, a line.</summary>
        [SerializeField] Interactable[] m_Hellos;
        /// <summary>The lemonade cart: nothing asks her to buy (hidden achievement).</summary>
        [SerializeField] Interactable m_Lemonade;
        /// <summary>The three other audiences' pages, two each: the Lady, the Beast, the Fire (GPT's ART-183, each with its own framing and light).</summary>
        [SerializeField] Texture2D[] m_AudienceArt;

        [Header("The Scarecrow")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] NavMeshAgent m_ScarecrowAgent;

        [Header("The Tin Woodman")]
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] NavMeshAgent m_TinAgent;

        [Header("The Lion")]
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] NavMeshAgent m_LionAgent;

        [Header("Oz")]
        [SerializeField] Transform m_GreatHead;
        [SerializeField] Transform m_OzEyes;
        [SerializeField] Transform m_OzJaw;
        [SerializeField] Light m_OzLight;
        [SerializeField] Transform m_LovelyLady;
        [SerializeField] Transform m_TerribleBeast;
        [SerializeField] Transform m_BallOfFire;
        [Tooltip("Off; renders the throne room onto the storybook pages of the other three audiences.")]
        [SerializeField] Camera m_TableauCamera;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D[] m_EndArt;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString Guardian => L("ch6_spk_guardian");
        static LocalizedString Soldier => L("ch6_spk_soldier");
        static LocalizedString Maid => L("ch6_spk_maid");
        static LocalizedString Oz => L("ch6_spk_oz");
        static LocalizedString Child => L("ch6_spk_child");
        static LocalizedString Seller => L("ch6_spk_seller");
        static LocalizedString Lion => L("ch6_spk_lion");
        static LocalizedString TinMan => L("ch6_spk_tinman");
        static LocalizedString Scarecrow => L("ch6_spk_scarecrow");

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "tinman" => m_TinMan,
            "lion" => m_Lion,
            "guardian" => m_Guardian,
            "soldier" => m_Soldier,
            "maid" => m_Maid,
            "child" => m_Child,
            "oz" => m_OzEyes,
            _ => base.TalkBodyOf(role),
        };

        readonly List<Stroller> m_Strollers = new();
        Stroller m_MaidStroll;
        readonly List<RenderTexture> m_Tableaux = new();
        ColorAdjustments m_Adjustments;
        bool m_OzSpeaking;
        bool m_Spectacled;
        float m_FireBob;
        Transform m_HeadModel;
        Renderer[] m_PalaceShell;
        bool m_LineUpBegun;
        bool m_LinedUp;

        Transform Player => m_Player.transform;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, Player, m_Scarecrow, m_TinMan, m_Lion, m_Guardian, m_Soldier, m_Maid };

        IEnumerator Start()
        {
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            m_Toto.Stay();
            foreach (var spot in new[] { m_RingBell, m_OpenChest, m_AskGuardian })
                if (spot != null)
                    spot.enabled = false;
            foreach (var citizen in m_Citizens)
                if (citizen != null && citizen.TryGetComponent<CompanionFollower>(out var walker))
                    m_Strollers.Add(new Stroller(walker, m_CitizenWalks));
            for (int i = 0; m_Hellos != null && i < m_Hellos.Length; i++)
            {
                string line = "ch6_narr_hello_" + (i + 1);
                m_Hellos[i].Interacted += _ => m_Hud.Say(null, L(line), 4.5f);
            }
            if (m_Lemonade != null)
                m_Lemonade.Interacted += BoughtLemonade;
            if (m_MaidFollower != null)
                m_MaidStroll = new Stroller(m_MaidFollower, m_MaidWalks) { Free = false };
            // The post volume's own copy (ColorGrade already clones it): the spectacles tint it.
            var volume = m_Grade.GetComponent<Volume>();
            if (volume != null)
                volume.profile.TryGet(out m_Adjustments);
            m_Grade.SetSaturation(0f);
            Shader.SetGlobalFloat(k_SpectacledSky, 0f);
            foreach (var leaf in m_PalaceLeaves)
                leaf.localRotation = Quaternion.identity;

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            Sound?.SetIndoors(false);

            // 6-0 Title and the opening pages.
            yield return m_Hud.ShowTitleCard(L("ch6_title"), 6);
            yield return m_Hud.ShowNarration(null, new[] { L("ch6_intro_1"), L("ch6_intro_2") }, new Texture[] { null, m_IntroArt });

            // 6-1 The road's end: the green wall and the gate's bell.
            yield return m_Hud.FadeTo(0f, 1.5f);
            Sound?.PlayMusic("MUS-06", 3f);
            SetPlayerControl(true);
            FollowAll();
            StartCoroutine(LineUpWhenNear());
            yield return Musing(4.5f, (Dorothy, L("ch6_dor_001")), (Scarecrow, L("ch6_sc_001")), (Lion, L("ch6_lion_001")));
            m_Hud.SetObjective(L("ch6_obj_gate"));
            yield return WaitForInteract(m_RingBell, L("ch6_hint_gate"));
            m_Hud.ClearObjective();
            yield return TheGuardian();

            // 6-2 The spectacles.
            m_Hud.SetObjective(L("ch6_obj_spectacles"));
            yield return WaitForInteract(m_OpenChest, L("ch6_hint_chest"));
            m_Hud.ClearObjective();
            yield return TheSpectacles();

            // 6-3 The street of green marble.
            yield return TheStreet();

            // 6-4 The palace gate, the soldier, the maid, a night.
            yield return ThePalace();

            // 6-5 Dorothy before the great Head.
            yield return TheGreatHead();

            // 6-6 The other three audiences, one each morning.
            yield return TheOtherAudiences();

            // 6-7 West: the Guardian unlocks the spectacles and points the way.
            yield return TheWayWest();

            SetPlayerControl(false);
            StayAll();
            yield return m_Hud.FadeTo(1f, 1.8f);
            Sound?.PlayMusic(null, 3f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch6_end_1"), L("ch6_end_2") }, m_EndArt);
            foreach (var rt in m_Tableaux)
                if (rt != null)
                    rt.Release();
            yield return EndChapter(6, L("ch6_end_card"));
        }

        void Update()
        {
            foreach (var stroller in m_Strollers)
                stroller.Tick(m_Lion, m_Strollers);
            m_MaidStroll?.Tick(null, null);
            if (m_Standers != null)
                foreach (var stander in m_Standers)
                {
                    var toHer = Vector3.ProjectOnPlane(Player.position - stander.position, Vector3.up);
                    if (toHer.sqrMagnitude < 25f && toHer.sqrMagnitude > 0.01f)
                        stander.rotation = Quaternion.RotateTowards(stander.rotation, Quaternion.LookRotation(toHer), 90f * Time.deltaTime);
                }
            PalaceShellFromInside();
            if (m_GreatHead != null && m_GreatHead.gameObject.activeSelf && m_OzEyes != null)
            {
                // The eyes turn to whoever stands before the throne (book XI: "the eyes turned slowly").
                var to = Player.position + Vector3.up * 1.4f - m_OzEyes.position;
                if (to.sqrMagnitude > 0.01f)
                    m_OzEyes.rotation = Quaternion.Slerp(m_OzEyes.rotation, Quaternion.LookRotation(to), 2f * Time.deltaTime);
                if (m_OzJaw != null)
                    m_OzJaw.localScale = new Vector3(1f, m_OzSpeaking ? 1f + 1.6f * Mathf.Abs(Mathf.Sin(Time.time * 9f)) : 1f, 1f);
                // The Tripo head (its face painted on, nothing to roll or open) floats, very slowly.
                m_HeadModel ??= m_GreatHead.Find("SM_OZ_GreatHead");
                if (m_HeadModel != null)
                    m_HeadModel.localPosition = Vector3.up * (0.12f * Mathf.Sin(Time.time * 0.55f));
            }
            if (m_BallOfFire != null && m_BallOfFire.gameObject.activeSelf)
            {
                m_FireBob += Time.deltaTime;
                m_BallOfFire.localPosition += Vector3.up * (0.004f * Mathf.Sin(m_FireBob * 2.4f));
                m_BallOfFire.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(m_FireBob * 7f));
            }
        }

        /// <summary>
        /// The Tripo palace is one shell over rooms built inside it, and its facade's columns and arches run
        /// through them (the hall's ceiling, the guest room). The rooms are closed, so from inside the shell is
        /// never seen: it is not drawn while the camera is within the palace's walls (z 72.3..118, x ±20).
        /// </summary>
        void PalaceShellFromInside()
        {
            if (m_PalaceShell == null)
            {
                var shell = GameObject.Find("SM_EC_PalaceFacade_Frame");
                m_PalaceShell = shell != null ? shell.GetComponentsInChildren<Renderer>() : System.Array.Empty<Renderer>();
            }
            var view = Camera.main;
            if (m_PalaceShell.Length == 0 || view == null)
                return;
            var p = view.transform.position;
            bool inside = p.z > 72.3f && p.z < 118f && Mathf.Abs(p.x) < 20f && p.y < 20f;
            foreach (var r in m_PalaceShell)
                r.enabled = !inside;
        }

        /// <summary>
        /// A townsperson walking about on his own (the commander, 2026-10-30): to a walk point not far off
        /// that nobody else is making for, a pause there (3-9 s, turned to look about), then the next, at an
        /// easy walk, the shared Idle/Walk on his figure following. Book XI: "the children all ran away and hid
        /// behind their mothers when they saw the Lion": with the Lion within 6 m he makes for the point
        /// farthest from him. Not free (the maid in her scenes) he is left to the story.
        /// </summary>
        sealed class Stroller
        {
            readonly CompanionFollower m_Walker;
            readonly Transform[] m_Points;
            int m_Target = -1;
            float m_PauseUntil;
            float m_GaveUpAt;
            bool m_Fleeing;

            public bool Free = true;

            public Stroller(CompanionFollower walker, Transform[] points)
            {
                m_Walker = walker;
                m_Points = points ?? System.Array.Empty<Transform>();
                m_PauseUntil = Time.time + Random.Range(0f, 4f);
            }

            public void Tick(Transform lion, List<Stroller> others)
            {
                if (!Free || m_Points.Length == 0 || m_Walker == null || !m_Walker.gameObject.activeInHierarchy)
                    return;
                if (!m_Walker.enabled)
                    m_Walker.enabled = true;
                var at = m_Walker.transform.position;
                if (lion != null && PlanarDistance(at, lion.position) < 6f && !m_Fleeing)
                {
                    // Away from him: the farthest point within 12 m.
                    int best = -1;
                    float bestFrom = 0f;
                    for (int i = 0; i < m_Points.Length; i++)
                    {
                        float from = PlanarDistance(m_Points[i].position, lion.position);
                        if (PlanarDistance(m_Points[i].position, at) < 12f && from > bestFrom && !Claimed(i, others))
                        {
                            best = i;
                            bestFrom = from;
                        }
                    }
                    if (best >= 0)
                        Go(best);
                    m_Fleeing = true;
                    return;
                }
                if (m_Target >= 0 && m_Walker.CurrentMode == CompanionFollower.Mode.MoveTo && !m_Walker.HasArrived && Time.time < m_GaveUpAt)
                    return;
                if (m_Target >= 0 && m_Walker.CurrentMode == CompanionFollower.Mode.MoveTo)
                {
                    // Arrived: stand a while, looking about.
                    m_Walker.Stay();
                    m_Fleeing = false;
                    m_PauseUntil = Time.time + Random.Range(3f, 9f);
                    var look = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                    m_Walker.transform.rotation = Quaternion.LookRotation(look);
                    return;
                }
                if (Time.time < m_PauseUntil || (lion != null && PlanarDistance(at, lion.position) < 9f && m_Fleeing))
                    return;
                // The next point: a random one 3-12 m off that nobody else is making for.
                for (int tries = 0; tries < 12; tries++)
                {
                    int i = Random.Range(0, m_Points.Length);
                    float d = PlanarDistance(m_Points[i].position, at);
                    if (i != m_Target && d > 3f && d < 12f && !Claimed(i, others))
                    {
                        Go(i);
                        return;
                    }
                }
                m_PauseUntil = Time.time + 2f;
            }

            void Go(int point)
            {
                m_Target = point;
                m_GaveUpAt = Time.time + 25f;       // blocked on the way: he stops where he is
                m_Walker.MoveTo(m_Points[point].position, false);
            }

            bool Claimed(int point, List<Stroller> others)
            {
                if (others == null)
                    return false;
                foreach (var other in others)
                    if (other != this && other.m_Target == point)
                        return true;
                return false;
            }

            static float PlanarDistance(Vector3 a, Vector3 b)
            {
                a.y = b.y = 0f;
                return Vector3.Distance(a, b);
            }
        }

        // ---- The party ----

        void FollowAll()
        {
            m_Toto.Follow(Player);
            if (m_ScarecrowAgent.enabled)
                m_ScarecrowFollower.Follow(Player);
            if (m_TinAgent.enabled)
                m_TinFollower.Follow(Player);
            if (m_LionAgent.enabled)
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

        /// <summary>Once she is near the gate, the companions go and wait before it.</summary>
        IEnumerator LineUpWhenNear()
        {
            var bell = m_RingBell.transform.position;
            yield return new WaitUntil(() => m_LineUpBegun || Vector3.ProjectOnPlane(Player.position - bell, Vector3.up).magnitude < 10f);
            if (!m_LineUpBegun)
                yield return LineUpAtGate();
        }

        /// <summary>
        /// The three companions walk to their places in a row before the gate and stand there facing it,
        /// quite still, until she has her spectacles (the user, 2026-10-30: at the gate they wait respectfully;
        /// they neither stroll about nor crowd into the little gate room).
        /// </summary>
        IEnumerator LineUpAtGate()
        {
            m_LineUpBegun = true;
            var party = new[] { m_ScarecrowFollower, m_TinFollower, m_LionFollower };
            var agents = new[] { m_ScarecrowAgent, m_TinAgent, m_LionAgent };
            for (int i = 0; i < party.Length; i++)
                if (agents[i].enabled)
                    party[i].MoveTo(m_GateWaits[i].position, false);
            yield return WaitUntilOrTimeout(() => party.Where((f, i) => agents[i].enabled).All(f => f.HasArrived), 12f);
            for (int i = 0; i < party.Length; i++)
                if (agents[i].enabled)
                {
                    party[i].Stay();
                    StartCoroutine(Face(party[i].transform, party[i].transform.position + m_GateWaits[i].forward, 0.5f));
                }
            m_LinedUp = true;
        }

        /// <summary>The maid goes back to her post, then walks about the hall when she likes.</summary>
        IEnumerator MaidBackToHerWalks()
        {
            yield return WalkFigure(m_MaidFollower, m_MaidPost.position, false, 10f);
            m_MaidStroll.Free = true;
        }

        /// <summary>The three companions walk to their waiting places in the hall and stay there.</summary>
        IEnumerator CompanionsWait()
        {
            m_ScarecrowFollower.MoveTo(m_HallWaits[0].position, false);
            m_TinFollower.MoveTo(m_HallWaits[1].position, false);
            m_LionFollower.MoveTo(m_HallWaits[2].position, false);
            yield return WaitUntilOrTimeout(() => m_ScarecrowFollower.HasArrived && m_TinFollower.HasArrived && m_LionFollower.HasArrived, 14f);
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            m_LionFollower.Stay();
        }

        static IEnumerator Swing(Transform[] leaves, float degrees, float seconds)
        {
            var from = new Quaternion[leaves.Length];
            for (int i = 0; i < leaves.Length; i++)
                from[i] = leaves[i].localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                for (int i = 0; i < leaves.Length; i++)
                {
                    float side = i == 0 ? -1f : 1f;      // the left leaf swings one way, the right the other
                    leaves[i].localRotation = Quaternion.Slerp(from[i], Quaternion.Euler(0f, side * degrees, 0f), k);
                }
                yield return null;
            }
            for (int i = 0; i < leaves.Length; i++)
                leaves[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * degrees, 0f);
        }

        /// <summary>Opens a pair of leaves inward (into the city, +Z) or closes them.</summary>
        IEnumerator OpenDoors(Transform[] leaves, bool open, Vector3 soundAt, float degrees = 105f)
        {
            AudioDirector.PlayAt("SFX-24", soundAt, 0.5f);
            yield return Swing(leaves, open ? degrees : 0f, open ? 1.6f : 1.2f);
        }

        /// <summary>A figure walks (its follower's agent) to a point and stops there, or gives up after a while.</summary>
        IEnumerator WalkFigure(CompanionFollower follower, Vector3 to, bool run, float timeout = 12f)
        {
            follower.enabled = true;
            follower.MoveTo(to, run);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, timeout);
            follower.Stay();
        }

        /// <summary>OzEmeraldSky.hlsl: 1 is the sky through green glass.</summary>
        static readonly int k_SpectacledSky = Shader.PropertyToID("_EC_Spectacled");

        /// <summary>The spectacles' tint (book X: "everything was green") comes on or goes off over a moment.</summary>
        IEnumerator Tint(bool on, float seconds)
        {
            var fromFilter = m_Adjustments != null ? m_Adjustments.colorFilter.value : Color.white;
            var toFilter = on ? new Color(0.94f, 1f, 0.94f) : Color.white;
            float fromSat = on ? 0f : 10f, toSat = on ? 10f : 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (m_Adjustments != null)
                    m_Adjustments.colorFilter.value = Color.Lerp(fromFilter, toFilter, k);
                m_Grade.SetSaturation(Mathf.Lerp(fromSat, toSat, k));
                Shader.SetGlobalFloat(k_SpectacledSky, on ? k : 1f - k);
                yield return null;
            }
            if (m_Adjustments != null)
                m_Adjustments.colorFilter.value = toFilter;
            m_Grade.SetSaturation(toSat);
            Shader.SetGlobalFloat(k_SpectacledSky, on ? 1f : 0f);
            m_Spectacled = on;
        }

        // ---- 6-1 ----

        /// <summary>
        /// The bell rings, the gate swings open and the Guardian of the Gates stands in it, green from head
        /// to foot (book X): the talk about seeing Oz, and the spectacles everyone must wear.
        /// </summary>
        IEnumerator TheGuardian()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            if (!m_LineUpBegun)
                StartCoroutine(LineUpAtGate());
            AudioDirector.PlayFlat("UI-01", 0.8f);
            yield return Face(Player, m_RingBell.transform.position, 0.3f);
            yield return WaitUntilOrTimeout(() => m_LinedUp, 8f);
            m_Guardian.position = m_GuardianGate.position;
            // The city gate's leaves open square to the frame and lie flat along the passage walls.
            yield return OpenDoors(m_GateLeaves, true, m_GuardianGate.position, 90f);
            yield return Face(m_Guardian, Player.position, 0.3f);
            yield return Face(Player, m_Guardian.position, 0.3f);
            yield return Conversation((Guardian, L("ch6_guard_001")), (Dorothy, L("ch6_dor_002")), (Guardian, L("ch6_guard_002")), (Scarecrow, L("ch6_sc_002")),
                (Guardian, L("ch6_guard_003")), (Dorothy, L("ch6_dor_003")), (Guardian, L("ch6_guard_004")));
            // He goes back in to his chest; she follows and takes the spectacles.
            yield return WalkFigure(m_GuardianFollower, m_GuardianPost.position, false, 6f);
            yield return Face(m_Guardian, m_OpenChest.transform.position, 0.3f);
            // Only she (and Toto) go in to him; the others wait at the gate.
            m_Toto.Follow(Player);
            SetPlayerControl(true);
        }

        // ---- 6-2 ----

        /// <summary>
        /// The chest of spectacles of every size (book X): a pair for each of them and for Toto, locked on
        /// with his key, and from then on the picture is a little green.
        /// </summary>
        IEnumerator TheSpectacles()
        {
            SetPlayerControl(false);
            m_Toto.Stay();
            yield return Face(Player, m_OpenChest.transform.position, 0.3f);
            yield return m_Hud.ShowNarration(null, L("ch6_narr_spectacles"));
            yield return Face(m_Guardian, Player.position, 0.3f);
            // Each pair in turn, with a little click of the lock.
            for (int i = 0; i < m_Spectacles.Length && i < m_SpectacleMounts.Length; i++)
            {
                if (m_Spectacles[i] == null || m_SpectacleMounts[i] == null)
                    continue;
                if (i == 2)
                {
                    // The companions' pairs: he carries them out to where they wait in the gateway.
                    yield return WalkFigure(m_GuardianFollower, m_GuardianGate.position, false, 6f);
                    yield return Face(m_Guardian, m_GateWaits[1].position, 0.3f);
                }
                m_Spectacles[i].gameObject.SetActive(true);
                m_Spectacles[i].SetParent(m_SpectacleMounts[i], false);
                m_Spectacles[i].SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var scale = m_SpectacleMounts[i].lossyScale;
                float wanted = i == 1 ? 0.6f : 1f;      // Toto's pair is small
                m_Spectacles[i].localScale = new Vector3(wanted / scale.x, wanted / scale.y, wanted / scale.z);
                AudioDirector.PlayAt("UI-01", m_SpectacleMounts[i].position, 0.3f);
                yield return new WaitForSeconds(0.45f);
            }
            yield return WalkFigure(m_GuardianFollower, m_GuardianPost.position, false, 6f);
            yield return Face(m_Guardian, Player.position, 0.3f);
            yield return Conversation((Guardian, L("ch6_guard_005")));
            yield return Tint(true, 2f);
            yield return Conversation((Dorothy, L("ch6_dor_004")), (Guardian, L("ch6_guard_006")));
            yield return OpenDoors(m_InnerLeaves, true, m_StreetStart.position);
            yield return Conversation((Guardian, L("ch6_guard_007")));
            FollowAll();
            SetPlayerControl(true);
        }

        // ---- 6-3 ----

        /// <summary>
        /// The street of green marble (book XI): the houses, the shops, the lemonade cart, the people
        /// who hide from the Lion. She walks freely; the lines move on by themselves; the palace gate is marked.
        /// </summary>
        IEnumerator TheStreet()
        {
            m_Hud.SetObjective(L("ch6_obj_palace"));
            Mark(m_PalaceGateSpot);
            yield return WaitWithHint(() => Player.position.z > m_StreetStart.position.z + 1.5f, null);
            yield return Musing(5f, (Dorothy, L("ch6_dor_005")), (Scarecrow, L("ch6_sc_003")), (TinMan, L("ch6_tin_001")));
            yield return WaitWithHint(() => Player.position.z > 30f, null);
            yield return Musing(5f, (Lion, L("ch6_lion_002")), (Child, L("ch6_child_001")), (Dorothy, L("ch6_dor_006")));
            yield return WaitWithHint(() => Player.position.z > m_PalaceGateSpot.position.z - 4f && Mathf.Abs(Player.position.x) < 6f, L("ch6_hint_palace"));
            Unmark(m_PalaceGateSpot);
            m_Hud.ClearObjective();
        }

        /// <summary>The green penny (book XI): the seller wants one, she has none, the child gives her his. She can go on walking.</summary>
        void BoughtLemonade(Interactable spot)
        {
            spot.Interacted -= BoughtLemonade;
            spot.enabled = false;
            StartCoroutine(Lemonade());
        }

        IEnumerator Lemonade()
        {
            m_Hud.Say(Seller, L("ch6_seller_001"), 2.6f);
            yield return new WaitForSeconds(2.6f);
            m_Hud.Say(Dorothy, L("ch6_dor_lemonade"), 2.8f);
            yield return new WaitForSeconds(2.8f);
            m_Hud.Say(Child, L("ch6_child_002"), 2.8f);
            yield return new WaitForSeconds(2.8f);
            m_Hud.Say(null, L("ch6_narr_lemonade"), 4f);
            if (GameSettings.UnlockAchievement("green_penny"))
                yield return m_Hud.ShowAchievement(UI("ach_green_penny"));
        }

        // ---- 6-4 ----

        /// <summary>
        /// The soldier with the green whiskers (book XI) carries the message in and brings Oz's answer:
        /// one of them each day. The maid leads Dorothy to the sweetest little room; night falls.
        /// </summary>
        IEnumerator ThePalace()
        {
            SetPlayerControl(false);
            StayAll();
            yield return Face(m_Soldier, Player.position, 0.3f);
            yield return Face(Player, m_Soldier.position, 0.3f);
            yield return Conversation((Soldier, L("ch6_soldier_001")), (Dorothy, L("ch6_dor_007")), (Soldier, L("ch6_soldier_002")));
            yield return OpenDoors(m_PalaceLeaves, true, m_PalaceGateSpot.position);
            yield return WalkFigure(m_SoldierFollower, m_HallSpot.position + new Vector3(0f, 0f, 3f), false, 10f);
            yield return m_Hud.ShowNarration(null, L("ch6_narr_soldier_goes"));
            yield return WalkFigure(m_SoldierFollower, m_PalaceGateSpot.position + new Vector3(2f, 0f, 1.5f), false, 10f);
            yield return Face(m_Soldier, Player.position, 0.3f);
            yield return Conversation((Soldier, L("ch6_soldier_003")), (Dorothy, L("ch6_dor_008")), (Soldier, L("ch6_soldier_004")), (Dorothy, L("ch6_dor_009")));
            // The maid takes them in: she leads, waiting for Dorothy; the others follow to the hall.
            m_MaidStroll.Free = false;
            m_Maid.position = m_HallSpot.position;
            yield return Face(m_Maid, Player.position, 0.3f);
            yield return Conversation((Maid, L("ch6_maid_001")));
            m_MaidFollower.enabled = true;
            m_MaidFollower.Lead(m_RoomSpot.position, Player, 5f);
            m_Hud.SetObjective(L("ch6_obj_room"));
            Mark(m_RoomSpot);
            FollowAll();
            SetPlayerControl(true);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_RoomSpot.position) < 2.5f, L("ch6_hint_room"));
            Unmark(m_RoomSpot);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            m_Toto.Stay();
            StartCoroutine(CompanionsWait());
            m_MaidFollower.Stay();
            yield return Face(m_Maid, Player.position, 0.3f);
            yield return Face(Player, m_Maid.position, 0.3f);
            yield return Conversation((Maid, L("ch6_maid_002")), (Dorothy, L("ch6_dor_010")), (Maid, L("ch6_maid_003")));
            yield return WalkFigure(m_MaidFollower, m_MaidPost.position, false, 10f);
            yield return Musing(5f, (Dorothy, L("ch6_dor_011")));
            // Night.
            yield return m_Hud.FadeTo(1f, 2f);
            yield return m_Hud.ShowNarration(null, L("ch6_narr_night"));
            yield return Face(Player, m_RoomDoor.position, 0.01f);
            yield return m_Hud.FadeTo(0f, 1.5f);
        }

        // ---- 6-5 ----

        /// <summary>
        /// Morning: the maid calls her to the throne room. Alone she enters the great round hall and the
        /// enormous Head on the throne speaks (book XI): kill the Wicked Witch of the West. The camera is
        /// the player's throughout; she walks there and back herself.
        /// </summary>
        IEnumerator TheGreatHead()
        {
            m_MaidStroll.Free = false;
            yield return WalkFigure(m_MaidFollower, m_RoomDoor.position, false, 10f);
            yield return Face(m_Maid, Player.position, 0.3f);
            yield return Conversation((Maid, L("ch6_maid_004")));
            StartCoroutine(MaidBackToHerWalks());
            m_GreatHead.gameObject.SetActive(true);
            AudioDirector.PlayAt("SFX-15", m_GreatHead.position, 0.3f);
            m_Hud.SetObjective(L("ch6_obj_throne"));
            Mark(m_ThroneDoor);
            SetPlayerControl(true);
            yield return WaitWithHint(() => Player.position.z > m_ThroneDoor.position.z + 0.5f && Mathf.Abs(Player.position.x) < 2.5f, L("ch6_hint_throne"));
            Unmark(m_ThroneDoor);
            m_Hud.ClearObjective();
            m_Hud.SetObjective(L("ch6_obj_head"));
            Mark(m_ThroneStand);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_ThroneStand.position) < 3f, L("ch6_hint_head"));
            Unmark(m_ThroneStand);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return Face(Player, m_GreatHead.position, 0.4f);
            yield return OzTalk(L("ch6_oz_001"));
            yield return Conversation((Dorothy, L("ch6_dor_012")));
            yield return OzTalk(L("ch6_oz_002"));
            yield return Conversation((Dorothy, L("ch6_dor_013")));
            yield return OzTalk(L("ch6_oz_003"));
            yield return Conversation((Dorothy, L("ch6_dor_014")));
            yield return OzTalk(L("ch6_oz_004"));
            yield return Conversation((Dorothy, L("ch6_dor_015")));
            yield return OzTalk(L("ch6_oz_005"));
            yield return Conversation((Dorothy, L("ch6_dor_016")));
            yield return OzTalk(L("ch6_oz_006"));
            yield return Conversation((Dorothy, L("ch6_dor_017")));
            yield return OzTalk(L("ch6_oz_007"));
            yield return Conversation((Dorothy, L("ch6_dor_018")));
            yield return OzTalk(L("ch6_oz_008"));
            yield return Conversation((Dorothy, L("ch6_dor_019")));
            yield return OzTalk(L("ch6_oz_009"));
            yield return Conversation((Dorothy, L("ch6_dor_020")));
            yield return OzTalk(L("ch6_oz_010"));
            // Back to the others in the hall.
            m_Hud.SetObjective(L("ch6_obj_back"));
            Mark(m_HallSpot);
            SetPlayerControl(true);
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_HallSpot.position) < 4f, L("ch6_hint_back"));
            Unmark(m_HallSpot);
            m_Hud.ClearObjective();
            m_GreatHead.gameObject.SetActive(false);
            SetPlayerControl(false);
            yield return Face(Player, m_Scarecrow.position, 0.3f);
            yield return Face(m_Scarecrow, Player.position, 0.3f);
            yield return Face(m_TinMan, Player.position, 0.3f);
            yield return Face(m_Lion, Player.position, 0.3f);
            yield return Conversation((Dorothy, L("ch6_dor_021")), (Scarecrow, L("ch6_sc_004")), (TinMan, L("ch6_tin_002")), (Lion, L("ch6_lion_003")));
        }

        /// <summary>A line of Oz's, the Head's mouth moving while it is up.</summary>
        IEnumerator OzTalk(LocalizedString line)
        {
            m_OzSpeaking = true;
            if (m_OzLight != null)
                m_OzLight.intensity = 4.5f;
            yield return m_Hud.Talk(Oz, line);
            m_OzSpeaking = false;
            if (m_OzLight != null)
                m_OzLight.intensity = 3f;
            if (m_OzJaw != null)
                m_OzJaw.localScale = Vector3.one;
        }

        // ---- 6-6 ----

        /// <summary>
        /// The next three mornings (book XI): the Scarecrow sees a lovely Lady, the Tin Woodman a terrible
        /// Beast, the Lion a Ball of Fire. Each walks off to the throne room; what he sees is a storybook
        /// page painted by the throne room's own camera (the player's camera never leaves her); he comes
        /// back with the same answer. She can walk about the hall and her room while she waits.
        /// </summary>
        IEnumerator TheOtherAudiences()
        {
            yield return Audience(0, "ch6_narr_day_scarecrow", "SFX-25", 0.5f, m_Scarecrow, m_ScarecrowFollower, Scarecrow, "ch6_sc_005", m_LovelyLady, "ch6_narr_lady_1", "ch6_narr_lady_2",
                new[] { (Scarecrow, L("ch6_sc_006")), (Dorothy, L("ch6_dor_022")), (Scarecrow, L("ch6_sc_007")) }, m_HallWaits[0]);
            yield return Audience(1, "ch6_narr_day_tin", "SFX-15", 0.9f, m_TinMan, m_TinFollower, TinMan, "ch6_tin_003", m_TerribleBeast, "ch6_narr_beast_1", "ch6_narr_beast_2",
                new[] { (TinMan, L("ch6_tin_004")), (Scarecrow, L("ch6_sc_008")), (TinMan, L("ch6_tin_005")) }, m_HallWaits[1]);
            yield return Audience(2, "ch6_narr_day_lion", "SFX-24", 0.7f, m_Lion, m_LionFollower, Lion, "ch6_lion_004", m_BallOfFire, "ch6_narr_fire_1", "ch6_narr_fire_2",
                new[] { (Lion, L("ch6_lion_005")), (Dorothy, L("ch6_dor_023")), (Lion, L("ch6_lion_006")) }, m_HallWaits[2]);
        }

        IEnumerator Audience(int day, string morning, string sound, float loudness, Transform who, CompanionFollower follower, LocalizedString speaker, string goLine, Transform shape, string page1, string page2,
            (LocalizedString speaker, LocalizedString line)[] report, Transform waitSpot)
        {
            // A night passes; in the morning he goes.
            SetPlayerControl(false);
            yield return m_Hud.FadeTo(1f, 1.5f);
            yield return m_Hud.ShowNarration(null, L(morning));
            yield return m_Hud.FadeTo(0f, 1.2f);
            yield return Face(who, Player.position, 0.3f);
            yield return Conversation((speaker, L(goLine)));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch6_obj_wait"));
            follower.MoveTo(m_ThroneStand.position, false);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, 18f);
            follower.Stay();
            // What he sees, on the page: each day its own light, its own framing, its own sound. The throne room through
            // its own camera only if the paintings aren't in.
            Texture wide, close;
            if (m_AudienceArt != null && m_AudienceArt.Length > day * 2 + 1 && m_AudienceArt[day * 2] != null)
            {
                wide = m_AudienceArt[day * 2];
                close = m_AudienceArt[day * 2 + 1];
            }
            else
            {
                shape.gameObject.SetActive(true);
                wide = close = Tableau();
                shape.gameObject.SetActive(false);
            }
            SetPlayerControl(false);
            AudioDirector.PlayAt(sound, Player.position, loudness);
            yield return m_Hud.ShowNarration(null, new[] { L(page1), L(page2) }, new[] { wide, close });
            SetPlayerControl(true);
            follower.MoveTo(waitSpot.position, false);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, 18f);
            follower.Stay();
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return Face(who, Player.position, 0.3f);
            yield return Face(Player, who.position, 0.3f);
            yield return Conversation(report);
        }

        /// <summary>Paints the throne room as it is now through the tableau camera; the texture is kept until the chapter ends.</summary>
        Texture Tableau()
        {
            if (m_TableauCamera == null)
                return null;
            var rt = new RenderTexture(1024, 576, 24, RenderTextureFormat.ARGB32) { name = "Tableau" };
            rt.Create();
            m_Tableaux.Add(rt);
            m_TableauCamera.targetTexture = rt;
            m_TableauCamera.Render();
            m_TableauCamera.targetTexture = null;
            return rt;
        }

        // ---- 6-7 ----

        /// <summary>
        /// Book XII's opening: the four decide there is nothing for it but the land of the Winkies. Back
        /// at the gate the Guardian unlocks the spectacles (the green goes out of the picture) and tells
        /// them there is no road: keep to the west, where the sun sets.
        /// </summary>
        IEnumerator TheWayWest()
        {
            yield return Conversation((Dorothy, L("ch6_dor_024")), (Lion, L("ch6_lion_007")), (Dorothy, L("ch6_dor_025")), (Lion, L("ch6_lion_008")),
                (Scarecrow, L("ch6_sc_009")), (TinMan, L("ch6_tin_006")), (Dorothy, L("ch6_dor_026")), (Dorothy, L("ch6_dor_027")),
                (Lion, L("ch6_lion_009")), (Scarecrow, L("ch6_sc_010")), (TinMan, L("ch6_tin_007")));
            m_Guardian.position = m_GuardianPost.position;
            FollowAll();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch6_obj_leave"));
            yield return WaitForInteract(m_AskGuardian, L("ch6_hint_leave"));
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            StayAll();
            yield return Face(m_Guardian, Player.position, 0.3f);
            yield return Face(Player, m_Guardian.position, 0.3f);
            yield return Conversation((Dorothy, L("ch6_dor_028")), (Guardian, L("ch6_guard_008")));
            // The key again: every pair back into the chest.
            for (int i = 0; i < m_Spectacles.Length; i++)
            {
                if (m_Spectacles[i] == null)
                    continue;
                AudioDirector.PlayAt("UI-01", m_Spectacles[i].position, 0.3f);
                m_Spectacles[i].gameObject.SetActive(false);
                yield return new WaitForSeconds(0.3f);
            }
            yield return Tint(false, 2f);
            yield return Conversation((Dorothy, L("ch6_dor_029")), (Guardian, L("ch6_guard_009")), (Dorothy, L("ch6_dor_030")), (Guardian, L("ch6_guard_010")),
                (Dorothy, L("ch6_dor_031")), (Guardian, L("ch6_guard_011")), (Guardian, L("ch6_guard_012")));
            yield return Face(m_Guardian, m_ChapterEnd.position, 0.4f);
            m_Hud.SetObjective(L("ch6_obj_west"));
            Mark(m_ChapterEnd);
            FollowAll();
            SetPlayerControl(true);
            yield return Musing(5f, (Scarecrow, L("ch6_sc_011")), (Dorothy, L("ch6_dor_032")));
            yield return WaitWithHint(() => PlanarDistance(Player.position, m_ChapterEnd.position) < 5f, L("ch6_hint_west"));
            Unmark(m_ChapterEnd);
            m_Hud.ClearObjective();
        }
    }
}
