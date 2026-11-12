using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>Where the far places of Chapter 8 lie, for the builder, the director and the checks alike. The Emerald City is where Chapter 6 has it, at the origin.</summary>
    public static class Ch8Layout
    {
        /// <summary>Glinda's castle, on the edge of the desert; the desert is to the west (-x), where the sun goes down.</summary>
        public static readonly Vector3 Quadling = new(-1200f, 0f, 0f);
        /// <summary>The new farmhouse's door faces south (-z), the prairie all round.</summary>
        public static readonly Vector3 Kansas = new(1200f, 0f, 0f);

        public static Vector3 Q(float x, float z) => Quadling + new Vector3(x, 0f, z);
        public static Vector3 K(float x, float z) => Kansas + new Vector3(x, 0f, z);

        public const float StreetTop = 0.14f;
        public static Vector3 City(float x, float z) => new(x, StreetTop, z);
        /// <summary>Where the balloon goes up, on the square's west side, clear of the fountain and the hat cart.</summary>
        public static readonly Vector3 BalloonAt = City(-12f, 62f);
    }

    /// <summary>
    /// Chapter 8, "Home Again" (docs/chapters/ch8_outline.md; book chapters XV to XXIV). One scene and eight stages: back through the Emerald City (Chapter 6's own, built by the same code),
    /// the empty Throne Room and the screen, the three gifts, the balloon, the Scarecrow's throne, Glinda on the edge of the desert, the good-byes, Kansas at evening.
    /// Each stage has its checkpoint and puts everyone where they need to be (<see cref="Arrange"/>). Nothing here fails. All new things are graybox so far (docs/chapters/ch8_assets.md).
    /// </summary>
    public partial class Ch8Director : StoryDirector
    {
        public enum Stage { Return, Humbug, Gifts, Balloon, Throne, Glinda, Farewell, Home, Count }

        /// <summary>The checkpoint: in PlayerPrefs with the rest of the progress, gone when the chapter is done. YBR/Dev/Chapter 8 from... writes it.</summary>
        public const string k_StageKey = "ybr.ch8.stage";
        const string k_Table = "Ch8";

        [Header("Places: only the one she is in is on")]
        [SerializeField] GameObject m_City;
        [SerializeField] GameObject m_Country;
        [SerializeField] GameObject m_QuadlingPlace;
        [SerializeField] GameObject m_KansasPlace;
        [SerializeField] Light m_Sun;

        [Header("The cast")]
        [SerializeField] Transform m_Scarecrow;
        [SerializeField] CompanionFollower m_ScarecrowFollower;
        [SerializeField] Transform m_TinMan;
        [SerializeField] CompanionFollower m_TinFollower;
        [SerializeField] Transform m_Lion;
        [SerializeField] CompanionFollower m_LionFollower;
        [SerializeField] Transform m_Oz;
        [SerializeField] CompanionFollower m_OzFollower;
        [SerializeField] Transform m_Guardian;
        [SerializeField] CompanionFollower m_GuardianFollower;
        [SerializeField] Transform m_Soldier;
        [SerializeField] CompanionFollower m_SoldierFollower;
        [SerializeField] Transform m_Maid;
        [SerializeField] CompanionFollower m_MaidFollower;
        [SerializeField] Transform m_Glinda;
        [SerializeField] Transform m_GuardGirl;
        [SerializeField] Transform m_Em;
        [SerializeField] Transform m_Henry;
        [SerializeField] Transform m_King;
        [SerializeField] Transform[] m_Monkeys;
        [Tooltip("The great crowd that follows her: in the street at first, about the square afterwards.")]
        [SerializeField] CompanionFollower[] m_Crowd;
        [SerializeField] Transform[] m_CrowdHomes;
        [SerializeField] Transform[] m_CrowdOnSquare;
        [SerializeField] Transform[] m_Standers;
        [Tooltip("F to greet one of them: Chapter 6's lines (book XI: no one spoke to them).")]
        [SerializeField] Interactable[] m_Hellos;

        [Header("What they carry")]
        [Tooltip("Chapter 7's gifts, on them from the first.")]
        [SerializeField] GameObject m_OldAxe;
        [SerializeField] GameObject[] m_Gifts;
        [SerializeField] GameObject m_Cap;
        [SerializeField] GameObject m_GlindasCap;
        [SerializeField] GameObject m_Pins;
        [SerializeField] GameObject m_Patch;

        static LocalizedString L(string key) => Loc.Get(k_Table, key);
        static LocalizedString ScarecrowName => L("ch8_spk_scarecrow");
        static LocalizedString TinName => L("ch8_spk_tin");
        static LocalizedString LionName => L("ch8_spk_lion");
        static LocalizedString GuardianName => L("ch8_spk_guardian");
        static LocalizedString SoldierName => L("ch8_spk_soldier");
        static LocalizedString MaidName => L("ch8_spk_maid");
        static LocalizedString OzName => L("ch8_spk_oz");
        static LocalizedString Voice => L("ch8_spk_voice");
        static LocalizedString KingName => L("ch8_spk_king");
        static LocalizedString GlindaName => L("ch8_spk_glinda");
        static LocalizedString GuardGirlName => L("ch8_spk_guard");
        static LocalizedString EmName => L("ch8_spk_em");
        static LocalizedString HenryName => L("ch8_spk_henry");
        static LocalizedString CrowdName => L("ch8_spk_crowd");

        Transform Player => m_Player.transform;
        Volume m_Volume;
        ColorAdjustments m_Adjustments;
        Bloom m_Bloom;
        float m_BaseExposure, m_BaseDirt;
        Renderer[] m_PalaceShell;
        Color m_CityFog, m_CityAmbient, m_CitySun;
        float m_CityFogDensity, m_CitySunPower;
        Quaternion m_CitySunTurn;

        protected override IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, Player, m_Scarecrow, m_TinMan, m_Lion, m_Oz, m_Soldier, m_Guardian, m_Maid, m_Glinda, m_Em, m_Henry }.Where(one => one != null);     // the prologue's farm has only the homecoming's people

        public override Transform TalkBodyOf(string role) => role switch
        {
            "scarecrow" => m_Scarecrow,
            "tin" => m_TinMan,
            "lion" => m_Lion,
            "oz" => m_Oz,
            "guardian" => m_Guardian,
            "soldier" => m_Soldier,
            "maid" => m_Maid,
            "king" => m_King,
            "glinda" => m_Glinda,
            "guard" => m_GuardGirl,
            "em" => m_Em,
            "henry" => m_Henry,
            // A Voice from the dome and the people all round have no one body.
            _ => base.TalkBodyOf(role),
        };

        [Header("The homecoming, on the prologue's farm (N-184)")]
        [Tooltip("This director is the one in the prologue's scene: it plays only the homecoming (Ch8HomeAgain wakes it).")]
        [SerializeField] bool m_HomeOnly;
        [Tooltip("Her body for the homecoming, the gingham and the stockings (SK_DorothyStockings), beside the prologue's Kansas one; named BodyOz so the lying-down finds it.")]
        [SerializeField] GameObject m_HomeBody;
        [Tooltip("Where she lies when the white goes, and which way she faces.")]
        [SerializeField] Transform m_WakeSpot;

        IEnumerator Start()
        {
            SetPlayerControl(false);
            m_Volume = m_Grade.GetComponent<Volume>();
            if (m_Volume != null)
            {
                m_Volume.profile.TryGet(out m_Adjustments);
                m_Volume.profile.TryGet(out m_Bloom);
            }
            m_BaseExposure = m_Adjustments != null ? m_Adjustments.postExposure.value : 0f;
            m_BaseDirt = m_Bloom != null ? m_Bloom.dirtIntensity.value : 0f;
            // Into the farm still in the white the heels left (N-247): no black frame before it.
            if (m_HomeOnly)
                WhiteAtOnce();
            else
                m_Hud.SetFadeInstant(1f);
            if (m_HomeOnly)
            {
                yield return HomeOnly();
                yield break;
            }
            m_CityFog = RenderSettings.fogColor;
            m_CityFogDensity = RenderSettings.fogDensity;
            m_CityAmbient = RenderSettings.ambientLight;
            m_CitySun = m_Sun.color;
            m_CitySunPower = m_Sun.intensity;
            m_CitySunTurn = m_Sun.transform.rotation;
            Shader.SetGlobalFloat(k_SpectacledSky, 0f);
            foreach (var one in new[] { m_RingBell, m_AskThrone, m_LeaveThrone, m_GoToBed, m_SewSpot, m_PickToto, m_WipeTin, m_LiftToto, m_Heels, m_TalkEm, m_TalkHenry, m_PatToto, m_GoIn })
                if (one != null)
                    one.enabled = false;
            foreach (var bye in m_Byes)
                bye.enabled = false;
            foreach (var gift in m_Gifts)
                gift.SetActive(true);
            if (m_OldAxe != null)
                m_OldAxe.SetActive(false);
            HookTheScreen();
            foreach (var hello in m_Hellos)
            {
                string line = hello.name;
                var spot = hello;
                hello.Interacted += _ => StartCoroutine(SayHello(spot, line));
            }
            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetIndoors(false);

            var stage = (Stage)Mathf.Clamp(PlayerPrefs.GetInt(k_StageKey, 0), 0, (int)Stage.Count - 1);
            for (bool first = true; stage < Stage.Count; stage++, first = false)
            {
                PlayerPrefs.SetInt(k_StageKey, (int)stage);
                PlayerPrefs.Save();
                Arrange(stage);
                // Come back to a later stage (Continue), the chapter's title still comes first (N-202), over the picture.
                if (first && stage is > Stage.Return and < Stage.Glinda)
                {
                    yield return m_Hud.FadeTo(0f, 1.2f);
                    yield return m_Hud.ShowTitleBanner(L("ch8_title"), 8);
                }
                yield return Run(stage);
            }
            PlayerPrefs.DeleteKey(k_StageKey);
            PlayerPrefs.Save();
            yield return TheEnd();
        }

        IEnumerator Run(Stage stage) => stage switch
        {
            Stage.Return => TheReturn(),
            Stage.Humbug => TheHumbug(),
            Stage.Gifts => TheGifts(),
            Stage.Balloon => TheBalloon(),
            Stage.Throne => TheThrone(),
            Stage.Glinda => TheCastle(),
            Stage.Farewell => TheGoodbyes(),
            _ => GoHome(),
        };

        /// <summary>Chapter 8's own scene has no Kansas now (N-184): home is the prologue's farm. Kept as the stage, so Continue comes back to it.</summary>
        IEnumerator GoHome()
        {
            Ch8HomeAgain.Requested = true;
            string scene = ContentGate.HomecomingScene;
            // Come from the heels the picture is white: the farm loads under it, not behind the black loading screen (N-247).
            if (m_Adjustments != null && m_Adjustments.postExposure.value > m_BaseExposure + 5f)
            {
                GameSettings.Save();
                // The scene goes with this director in it once the farm has loaded. Its pack can't be had: the asks below, by the loading screen.
                var farm = ContentGate.OpenSingle(scene);
                while (!farm.Failed)
                    yield return null;
            }
            // Asked again until it takes (N-215): come back to this stage from the map or Continue, this runs while the loading screen is still
            // finishing this scene, and LoadingScreen ignores a load asked for then; the director used to wait under the black for ever.
            // Once the farm's load has started, the asks after it are ignored the same way, and the scene goes with this director in it.
            while (true)
            {
                ChapterFlow.Load(scene);
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        /// <summary>The homecoming on the prologue's farm: her stockings on, the evening light, and the last of the book.</summary>
        IEnumerator HomeOnly()
        {
            WearHomeClothes();
            foreach (var one in new[] { m_TalkEm, m_TalkHenry, m_PatToto, m_GoIn })
                one.enabled = false;
            HookHome();
            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetIndoors(false);
            SetTheLight(Stage.Home);
            yield return TheHome();
            PlayerPrefs.DeleteKey(k_StageKey);
            PlayerPrefs.Save();
            yield return TheEnd();
        }

        /// <summary>The prologue's Kansas body out, hers from Oz (gingham, stockings, the shoes lost in the desert) in.</summary>
        void WearHomeClothes()
        {
            var kansas = Player.Find("Body");
            if (m_HomeBody == null || kansas == null)
                return;
            kansas.gameObject.SetActive(false);
            m_HomeBody.SetActive(true);
            if (m_Player.TryGetComponent<HumanoidAnimator>(out var driver))
                driver.Configure(m_HomeBody.GetComponent<Animator>());
        }

        void Update()
        {
            if (m_Standers != null && m_City != null && m_City.activeSelf)
                foreach (var stander in m_Standers)
                {
                    if (stander == null)
                        continue;
                    var toHer = Vector3.ProjectOnPlane(Player.position - stander.position, Vector3.up);
                    if (toHer.sqrMagnitude < 36f && toHer.sqrMagnitude > 0.01f)
                        stander.rotation = Quaternion.RotateTowards(stander.rotation, Quaternion.LookRotation(toHer), 90f * Time.deltaTime);
                }
            PalaceShellFromInside();
        }

        /// <summary>As Chapter 6's: the palace's shell runs through the rooms built inside it, so it isn't drawn while the camera is within its walls.</summary>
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

        // ---- Everyone in their place, whichever way the stage was reached ----

        void Arrange(Stage stage)
        {
            SetPlayerControl(false);
            if (stage == Stage.Home)
                return;     // on the prologue's farm (GoHome)
            StandAll();
            bool inCity = stage < Stage.Home;     // all of it in the city now (N-201)
            bool quadling = false;
            m_City.SetActive(inCity);
            m_Country.SetActive(inCity);
            m_QuadlingPlace.SetActive(quadling);
            StartCoroutine(CastleDoors(false, 0f));
            SetTheLight(stage);

            // What the earlier stages left behind, however this one was reached.
            m_Pins.SetActive(stage > Stage.Gifts);
            m_Patch.SetActive(stage > Stage.Gifts);
            // The Golden Cap is carried, not worn, in this chapter (the commander, 2026-11-08: a cap over the bonnet in the morning shot; the book has her give it
            // to Glinda at the end, and nothing here needs it seen): the sunbonnet only, all through.
            m_Cap.SetActive(false);
            BareHead(false);
            m_GlindasCap.SetActive(stage == Stage.Farewell);
            m_Glinda.gameObject.SetActive(stage is Stage.Glinda or Stage.Farewell);
            HoldToto(false);
            m_Oz.gameObject.SetActive(stage == Stage.Gifts || stage == Stage.Balloon);
            if (stage > Stage.Humbug)
                KnockTheScreenDown(true);
            m_Balloon.gameObject.SetActive(false);
            m_Kitten.SetActive(false);
            m_Fire.SetActive(false);
            foreach (var strip in m_SilkOnTable)
                strip.SetActive(false);
            foreach (var monkey in m_Monkeys)
                monkey.gameObject.SetActive(false);
            m_King.gameObject.SetActive(false);
            CrowdTo(stage);

            var hall = new Vector3(-3f, Ch8Layout.StreetTop, 79f);
            switch (stage)
            {
                case Stage.Return:
                    Put(Player, m_ReturnStart.position, 0f);
                    Put(m_Toto.transform, m_ReturnStart.position + new Vector3(0.9f, 0f, -0.8f), 0f);
                    Put(m_Scarecrow, m_ReturnStart.position + new Vector3(-1.6f, 0f, -1.6f), 0f);
                    Put(m_TinMan, m_ReturnStart.position + new Vector3(1.8f, 0f, -2.2f), 0f);
                    Put(m_Lion, m_ReturnStart.position + new Vector3(-0.4f, 0f, -4.2f), 0f);
                    break;
                case Stage.Humbug:
                case Stage.Gifts:
                    Put(Player, hall, 90f);
                    Put(m_Toto.transform, hall + new Vector3(0.8f, 0f, -1.6f), 90f);
                    Put(m_Scarecrow, hall + new Vector3(1.8f, 0f, 1.1f), 270f);
                    Put(m_TinMan, hall + new Vector3(1.9f, 0f, -1.1f), 270f);
                    Put(m_Lion, hall + new Vector3(0.2f, 0f, 2.7f), 180f);
                    if (stage == Stage.Humbug)
                        Put(m_Soldier, hall + new Vector3(3.6f, 0f, 0f), 270f);
                    else
                        Put(m_Soldier, m_SoldierPost.position, 180f);
                    break;
                case Stage.Balloon:
                    Put(Player, m_ThroneStand.position, 0f);
                    Put(m_Toto.transform, m_ThroneStand.position + new Vector3(0.9f, 0f, -1.1f), 0f);
                    Put(m_Oz, m_SewTableSide.position, 90f);
                    Put(m_Scarecrow, hall + new Vector3(1.8f, 0f, 1.1f), 270f);
                    Put(m_TinMan, hall + new Vector3(1.9f, 0f, -1.1f), 270f);
                    Put(m_Lion, hall + new Vector3(0.2f, 0f, 2.7f), 180f);
                    Put(m_Soldier, m_SoldierPost.position, 180f);
                    foreach (var strip in m_SilkOnTable)
                        strip.SetActive(false);
                    break;
                case Stage.Throne:
                    Put(Player, m_ThroneStand.position, 0f);
                    Put(m_Toto.transform, m_ThroneStand.position + new Vector3(0.9f, 0f, -1.1f), 0f);
                    Put(m_Scarecrow, m_ThroneFront.position, 180f);
                    Put(m_TinMan, m_ThroneStand.position + new Vector3(1.7f, 0f, 0.4f), 340f);
                    Put(m_Lion, m_ThroneStand.position + new Vector3(-2.2f, 0f, 0.2f), 20f);
                    Put(m_Soldier, m_SoldierPost.position, 180f);
                    break;
                case Stage.Glinda:
                    // In the throne room where they stood, and Glinda come to them between Dorothy and the throne (N-201).
                    Put(Player, m_ThroneStand.position, 0f);
                    Put(m_Toto.transform, m_ThroneStand.position + new Vector3(0.9f, 0f, -1.1f), 0f);
                    Put(m_Scarecrow, m_ThroneStand.position + new Vector3(-1.9f, 0f, 1.3f), 120f);
                    Put(m_TinMan, m_ThroneStand.position + new Vector3(1.9f, 0f, 0.6f), 300f);
                    Put(m_Lion, m_ThroneStand.position + new Vector3(-2.6f, 0f, -0.6f), 60f);
                    m_Glinda.SetPositionAndRotation(m_ThroneStand.position + new Vector3(0f, 0f, 1.8f), Quaternion.Euler(0f, 180f, 0f));     // her hem clear of the dais's first step
                    SeatGlindaFor(stage);
                    break;
                case Stage.Farewell:
                    // About the room, each a few steps from her: she goes to them in the order she chooses.
                    Put(Player, m_ThroneStand.position + new Vector3(0f, 0f, -2.5f), 0f);
                    Put(m_Toto.transform, m_ThroneStand.position + new Vector3(0f, 0f, -5.5f), 0f);
                    Put(m_Lion, m_ThroneStand.position + new Vector3(-3.4f, 0f, 0.6f), 90f);     // clear of the sewing table behind him
                    Put(m_TinMan, m_ThroneStand.position + new Vector3(4.2f, 0f, -1.5f), 270f);
                    Put(m_Scarecrow, m_ThroneStand.position + new Vector3(-2.6f, 0f, 2.6f), 150f);
                    m_Glinda.SetPositionAndRotation(m_ThroneStand.position + new Vector3(2.6f, 0f, 2.6f), Quaternion.Euler(0f, 210f, 0f));
                    SeatGlindaFor(stage);
                    break;
            }
        }

        void Put(Transform who, Vector3 at, float yaw)
        {
            var facing = Quaternion.Euler(0f, yaw, 0f);
            if (who == Player)
                m_Player.Teleport(at, facing);
            else if (who.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled)
                agent.Warp(at);
            else
                who.position = at;
            who.rotation = facing;
        }

        void StandAll()
        {
            m_Toto.Stay();
            m_ScarecrowFollower.Stay();
            m_TinFollower.Stay();
            m_LionFollower.Stay();
        }

        void FollowHer()
        {
            m_Toto.Follow(Player);
            m_ScarecrowFollower.Follow(Player);
            m_TinFollower.Follow(Player);
            m_LionFollower.Follow(Player);
        }

        // ---- The light of each place ----

        /// <summary>The city as Chapter 6 built it; the Quadling evening, red and gold, the sun low over the desert; Kansas at evening, the colour nearly gone and all of it warm (the user, 11-02: as inviting as it can be).</summary>
        void SetTheLight(Stage stage)
        {
            bool city = stage < Stage.Home;
            bool quadling = false;
            if (city)
            {
                // Warmer and a touch stronger than Chapter 6's (N-245, docs/REFERENCE_SAC.md: the look is the light): a late-morning gold.
                m_Sun.color = Color.Lerp(m_CitySun, k_CitySunGold, k_CitySunWarmth);
                m_Sun.intensity = m_CitySunPower * k_CitySunLift;
                m_Sun.transform.rotation = k_CitySunLow;
                RenderSettings.fogColor = Color.Lerp(m_CityFog, k_CityHaze, k_CityHazeWarmth);
                RenderSettings.fogDensity = m_CityFogDensity * k_CityFogKept;     // clearer: the haze greyed the street (N-245)
                RenderSettings.ambientLight = m_CityAmbient;
                m_Grade.SetSaturation(0f);
                Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            }
            else if (quadling)
            {
                m_Sun.color = new Color(1f, 0.74f, 0.5f);
                m_Sun.intensity = 2.2f;
                m_Sun.transform.rotation = Quaternion.Euler(14f, 90f, 0f);
                RenderSettings.fogColor = new Color(0.86f, 0.62f, 0.5f);
                RenderSettings.fogDensity = 0.0035f;
                RenderSettings.ambientLight = new Color(0.46f, 0.36f, 0.34f);
                m_Grade.SetSaturation(12f);
                Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            }
            else
            {
                m_Sun.color = new Color(1f, 0.8f, 0.6f);
                m_Sun.intensity = 1.9f;
                m_Sun.transform.rotation = Quaternion.Euler(13f, 60f, 0f);
                RenderSettings.fogColor = new Color(0.72f, 0.66f, 0.58f);
                RenderSettings.fogDensity = 0.004f;
                RenderSettings.ambientLight = new Color(0.42f, 0.4f, 0.38f);
                m_Grade.SetSaturation(-28f);
                Sound?.SetAmbience(AudioDirector.Ambience.Kansas);
            }
            if (m_Adjustments != null)
                m_Adjustments.colorFilter.value = Color.white;
            Shader.SetGlobalFloat(k_SpectacledSky, 0f);
        }

        /// <summary>Pure white at once (the heels' light, the farm's first frame); the bloom's lens dirt off while it lasts, or it showed as a stain in the corner (N-247).</summary>
        void WhiteAtOnce()
        {
            m_Hud.SetFadeInstant(0f);
            if (m_Adjustments != null)
                m_Adjustments.postExposure.value = m_BaseExposure + 11f;
            if (m_Bloom != null)
                m_Bloom.dirtIntensity.value = 0f;
        }

        /// <summary>
        /// The city in Chapter 8 (N-245, the commander: "诱人"): a late-afternoon gold, the sun low in the south-west so the shadows lie long and clear,
        /// and a warm air in the distance (the haze tinted gold, not thinned). Public for the edit-mode shots.
        /// </summary>
        public const float k_CityFogKept = 0.9f, k_CitySunWarmth = 0.75f, k_CitySunLift = 1.35f, k_CityHazeWarmth = 0.55f;
        public static readonly Color k_CitySunGold = new(1f, 0.74f, 0.46f), k_CityHaze = new(1f, 0.82f, 0.58f);
        public static readonly Quaternion k_CitySunLow = Quaternion.Euler(21f, 52f, 0f);

        /// <summary>OzEmeraldSky.hlsl: 1 is the sky through green glass.</summary>
        static readonly int k_SpectacledSky = Shader.PropertyToID("_EC_Spectacled");

        /// <summary>The curtain's tint, Chapter 6's. Every stage in the city after the curtain has it on.</summary>
        IEnumerator Tint(bool on, float seconds)
        {
            var from = m_Adjustments != null ? m_Adjustments.colorFilter.value : Color.white;
            var to = on ? new Color(0.94f, 1f, 0.94f) : Color.white;
            float fromSat = on ? 0f : 10f, toSat = on ? 10f : 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (m_Adjustments != null)
                    m_Adjustments.colorFilter.value = Color.Lerp(from, to, k);
                m_Grade.SetSaturation(Mathf.Lerp(fromSat, toSat, k));
                Shader.SetGlobalFloat(k_SpectacledSky, on ? k : 1f - k);
                yield return null;
            }
            if (m_Adjustments != null)
                m_Adjustments.colorFilter.value = to;
            m_Grade.SetSaturation(toSat);
            Shader.SetGlobalFloat(k_SpectacledSky, on ? 1f : 0f);
        }

        void GreenAtOnce()
        {
            if (m_Adjustments != null)
                m_Adjustments.colorFilter.value = new Color(0.94f, 1f, 0.94f);
            m_Grade.SetSaturation(10f);
            Shader.SetGlobalFloat(k_SpectacledSky, 1f);
        }

        /// <summary>Music that may not have come yet: its stand-in until 音效 delivers it (docs/chapters/ch8_assets.md).</summary>
        static void Music(string wanted, string standIn, float fade = 3f) => Sound?.PlayMusic(AudioDirector.Has(wanted) ? wanted : standIn, fade);

        static void Effect(string wanted, string standIn, Vector3 at, float volume = 1f) => AudioDirector.PlayAt(AudioDirector.Has(wanted) ? wanted : standIn, at, volume);

        /// <summary>A narrator's line over the live picture, for as long as it takes to read.</summary>
        IEnumerator Told(string key)
        {
            var line = L(key);
            float seconds = ReadSeconds(line);
            m_Hud.Say(null, line, seconds);
            yield return new WaitForSeconds(seconds);
        }

        static float ReadSeconds(LocalizedString line)
        {
            string text = Loc.TextNow(line) ?? Loc.Unread;
            bool wide = text.Length > 0 && text[0] > 0x2E80;
            return 1.2f + text.Length * (wide ? 0.11f : 0.045f);     // a subtitle's pace (N-240: 1.6 + 0.14 a character held her too long)
        }

        /// <summary>A page or more under the black, a picture to each when there is one (empty until GPT's come).</summary>
        IEnumerator Pages(params (string key, string art)[] pages)
        {
            yield return m_Hud.ShowNarration(null, pages.Select(p => L(p.key)).ToArray(), pages.Select(p => PageArt(p.art)).ToArray());
        }

        [Header("Pages (empty until painted)")]
        [SerializeField] Texture2D[] m_PageArt;
        /// <summary>A citizen's hello, with no F prompt over it while it is said (N-260).</summary>
        IEnumerator SayHello(Interactable hello, string line)
        {
            hello.enabled = false;
            m_Hud.Say(null, Loc.Get("Ch6", line), 4.5f);
            yield return new WaitForSeconds(4.5f);
            hello.enabled = true;
        }

        /// <summary>A card between two days: black, the words typed in the middle, a moment, gone (N-241, N-268: 「直接用文字显示第二天就好」).</summary>
        IEnumerator NextDayCard()
        {
            yield return Ch8Ending.Card(m_Hud, L("ch8_card_next_day"));
        }

        Texture PageArt(string name) => m_PageArt?.FirstOrDefault(t => t != null && t.name == name);

        // ---- Moving people about ----

        IEnumerator WalkFigure(CompanionFollower follower, Vector3 to, bool run, float timeout = 12f)
        {
            follower.enabled = true;
            follower.MoveTo(to, run);
            yield return WaitUntilOrTimeout(() => follower.HasArrived, timeout);
            follower.Stay();
        }

        /// <summary>The story walks her on her own legs and collider (she is held); a little short of it if someone stands there.</summary>
        IEnumerator WalkHerTo(Vector3 spot, float within = 0.2f, float giveUpAfter = 14f)
        {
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
                    leaves[i].localRotation = Quaternion.Slerp(from[i], Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * degrees, 0f), k);
                yield return null;
            }
            for (int i = 0; i < leaves.Length; i++)
                leaves[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * degrees, 0f);
        }

        IEnumerator OpenDoors(Transform[] leaves, bool open, Vector3 soundAt, float degrees = 105f, float seconds = 0f)
        {
            // The palace's doors have their own sound (音效, SFX-130/131); the city gate keeps the old one.
            if (leaves == m_PalaceLeaves)
                AudioDirector.PlayAt(AudioDirector.Prefer(open ? "SFX-130" : "SFX-131", "SFX-24"), soundAt, 0.5f);
            else
                AudioDirector.PlayAt("SFX-24", soundAt, 0.5f);
            yield return Swing(leaves, open ? degrees : 0f, seconds > 0f ? seconds : open ? 1.6f : 1.2f);
        }

        /// <summary>Toto in her arms (a mount before her chest, until the clip comes), or back on his own feet beside her.</summary>
        void HoldToto(bool held)
        {
            if (m_TotoInArms == held)
                return;
            m_TotoInArms = held;
            var toto = m_Toto.transform;
            var agent = m_Toto.Agent;
            var body = toto.GetComponent<Collider>();
            if (held)
            {
                m_Toto.Stay();
                m_Toto.enabled = false;
                agent.enabled = false;
                if (body != null)
                    body.enabled = false;
                toto.SetParent(Player, true);
                toto.SetLocalPositionAndRotation(new Vector3(0f, 0.72f, 0.3f), Quaternion.Euler(0f, 80f, 0f));
            }
            else
            {
                toto.SetParent(m_TotoHome, true);
                var at = Player.position + Player.forward * 0.8f + Player.right * 0.3f;
                if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas))
                    at = hit.position;
                toto.position = at;
                toto.rotation = Quaternion.Euler(0f, Player.eulerAngles.y, 0f);
                agent.enabled = true;
                agent.Warp(at);
                m_Toto.enabled = true;
                if (body != null)
                    body.enabled = true;
            }
        }

        bool m_TotoInArms;
        Transform m_TotoHome;

        protected override void Awake()
        {
            base.Awake();
            m_TotoHome = m_Toto.transform.parent;
        }

        // ---- The bed, as Chapter 6's (N-166), and on the Kansas grass ----

        static readonly Vector3 k_BedCentre = new(-16f, 0f, 78.3f);
        const float k_BedHalfWidth = 0.6f;

        [Header("Home")]
        [Tooltip("SK_DorothyStockings' mesh and look: in place of her body's at home, the shoes gone (book XXIII). Empty when its bones don't match hers.")]
        [SerializeField] Mesh m_StockingMesh;
        [SerializeField] Material m_StockingLook;

        [Tooltip("Her body with the sunbonnet, and 建模's without it (sub-mesh 1 her hair, in m_HairLook): one hat at a time (N-175). Empty: the cap sits over the bonnet.")]
        [SerializeField] Mesh m_BonnetMesh;
        [SerializeField] Mesh m_BareHeadMesh;
        [SerializeField] Material m_HairLook;

        /// <summary>The bonnet off while the Golden Cap is on her head, back on when she has given it away.</summary>
        void BareHead(bool bare)
        {
            if (m_BareHeadMesh == null || m_BonnetMesh == null)
                return;
            var body = Player.Find("Body");
            var skin = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (skin == null)
                return;
            var look = skin.sharedMaterials[0];
            skin.sharedMesh = bare ? m_BareHeadMesh : m_BonnetMesh;
            skin.sharedMaterials = bare ? new[] { look, m_HairLook } : new[] { look };
        }

        void InStockings()
        {
            if (m_StockingMesh == null || m_HomeOnly)
                return;
            var body = Player.Find("Body");
            var skin = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (skin == null)
                return;
            skin.sharedMesh = m_StockingMesh;
            if (m_StockingLook != null)
                skin.sharedMaterial = m_StockingLook;
        }

        [Header("Lying down")]
        [Tooltip("A_Dorothy_LieDown: made for the bed, her hips 0.65 m up all through it, so on the grass she lies that much lower (k_GrassLower).")]
        [SerializeField] AnimationClip m_LieClip;
        [Tooltip("A_Dorothy_StandUpHolding: from a crouch on the ground to her feet; how she gets up out of the grass. None = she stands at once.")]
        [SerializeField] AnimationClip m_StandUpClip;
        const float k_GrassLower = 0.52f;
        Animator m_BodyAnimator;
        PlayableGraph m_LieGraph;
        AnimationMixerPlayable m_LieMixer;
        AnimationClipPlayable m_LieClipPlay, m_StandUpPlay;
        FootGrounder m_Grounder;

        void StartLying(bool slowly)
        {
            var body = m_Player.GetComponent<CharacterController>();
            body.enabled = false;
            var wearing = Player.Find("BodyOz");
            m_BodyAnimator = (wearing != null && wearing.gameObject.activeSelf ? wearing : Player.Find("Body")).GetComponent<Animator>();
            if (m_BodyAnimator.TryGetComponent(out m_Grounder))
                m_Grounder.enabled = false;
            m_LieGraph = PlayableGraph.Create("Ch8Lie");
            m_LieGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(m_LieGraph, "Lie", m_BodyAnimator);
            m_LieMixer = AnimationMixerPlayable.Create(m_LieGraph, 3);
            var own = AnimatorControllerPlayable.Create(m_LieGraph, m_BodyAnimator.runtimeAnimatorController);
            own.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(m_LieGraph, m_LieClip);
            m_LieClipPlay = clip;
            clip.SetDuration(m_LieClip.length);
            if (!slowly)
            {
                clip.SetTime(m_LieClip.length);
                clip.SetSpeed(0d);
            }
            m_LieGraph.Connect(own, 0, m_LieMixer, 0);
            m_LieGraph.Connect(clip, 0, m_LieMixer, 1);
            if (m_StandUpClip != null)
            {
                m_StandUpPlay = AnimationClipPlayable.Create(m_LieGraph, m_StandUpClip);
                m_StandUpPlay.SetSpeed(0d);
                m_LieGraph.Connect(m_StandUpPlay, 0, m_LieMixer, 2);
            }
            output.SetSourcePlayable(m_LieMixer);
            m_LieMixer.SetInputWeight(0, slowly ? 1f : 0f);
            m_LieMixer.SetInputWeight(1, slowly ? 0f : 1f);
            m_LieGraph.Play();
        }

        /// <summary>Up out of the grass: from lying into the crouch the stand-up clip starts from, her body raised back to the ground as she comes up, then the clip to her feet and her own clips for the last of it.</summary>
        IEnumerator GetUp(Vector3 groundAt)
        {
            if (!m_LieGraph.IsValid() || !m_StandUpPlay.IsValid())
                yield break;
            var from = Player.position;
            const float roll = 0.7f, blend = 0.3f;
            m_StandUpPlay.SetTime(0d);
            for (float t = 0f; t < roll; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / roll);
                m_LieMixer.SetInputWeight(1, 1f - k);
                m_LieMixer.SetInputWeight(2, k);
                Player.position = Vector3.Lerp(from, groundAt, k);
                yield return null;
            }
            Player.position = groundAt;
            float length = m_StandUpClip.length;
            for (float t = 0f; t < length; t += Time.deltaTime)
            {
                m_StandUpPlay.SetTime(t);
                float w = Mathf.Clamp01((length - t) / blend);
                m_LieMixer.SetInputWeight(0, 1f - w);
                m_LieMixer.SetInputWeight(2, w);
                yield return null;
            }
        }

        void StopLying(Vector3 standAt, Quaternion facing)
        {
            if (m_LieGraph.IsValid())
                m_LieGraph.Destroy();
            if (m_Grounder != null)
                m_Grounder.enabled = true;
            m_Player.GetComponent<CharacterController>().enabled = true;
            m_Player.Teleport(standAt, facing);
        }

        /// <summary>Where she stood by the bed, and faced from it, for the morning (N-256).</summary>
        public Vector3 Bedside { get; private set; }
        public Quaternion FromTheBed { get; private set; }

        /// <summary>
        /// To the bedside, a turn to the bed, and the night: the screen goes dark there (N-256, the user: lying down threw her skirt up and her legs looked hollow;
        /// 「实在太难的话……就直接不让他躺下，直接跳过」). A skirt that lies flat needs its own draped shape; until then she doesn't lie down at all, and wakes standing by the bed.
        /// </summary>
        IEnumerator GetIntoBed()
        {
            var centre = new Vector3(k_BedCentre.x, Player.position.y, k_BedCentre.z);
            var across = Player.position.x > centre.x ? Vector3.right : Vector3.left;
            var bedside = centre + across * (k_BedHalfWidth + 0.5f);
            for (float t = 0f; t < 2.5f && PlanarDistance(Player.position, bedside) > 0.1f; t += Time.deltaTime)
            {
                m_Player.StoryDirection = Vector3.ProjectOnPlane(bedside - Player.position, Vector3.up).normalized;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
            Bedside = Player.position;
            FromTheBed = Quaternion.LookRotation(across);
            var fromTurn = Player.rotation;
            var toBed = Quaternion.LookRotation(-across);
            StartCoroutine(m_Hud.FadeTo(1f, 1.6f));
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                Player.rotation = Quaternion.Slerp(fromTurn, toBed, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                yield return null;
            }
            Player.rotation = toBed;
            yield return new WaitForSeconds(1.1f);
        }
    }
}
