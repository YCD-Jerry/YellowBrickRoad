using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// Prologue, "The Gray House": play fetch with Toto in gray Kansas, the cyclone comes,
    /// get Toto out from under the bed, the house rises, pull Toto back up through the trap door,
    /// fall asleep. Steps follow docs/PRD.md section 5, chapter 0.
    /// </summary>
    public class Ch0Director : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] Hud m_Hud;
        [SerializeField] CursorController m_Cursor;
        [SerializeField] CameraLookDriver m_Look;
        [SerializeField] CinemachineCamera m_PlayerCamera;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] ColorGrade m_Grade;
        [SerializeField] WindController m_Wind;

        [Header("Dorothy")]
        [SerializeField] PlayerController m_Player;
        [SerializeField] PlayerInteractor m_Interactor;
        [Tooltip("Where she holds the stick: a grip on her right hand bone when the model is in, else a marker.")]
        [SerializeField] Transform m_Hand;
        [SerializeField] Light m_WarmGlow;
        [Tooltip("The light in her laugh: a few warm motes rising round her (\"It was Toto that made Dorothy laugh\").")]
        [SerializeField] ParticleSystem m_LaughLight;
        [Tooltip("Her Animator; its \"Throw\" trigger plays the throw, if the controller has one.")]
        [SerializeField] Animator m_DorothyAnimator;
        [Tooltip("Seconds into the throw when the stick leaves her hand (Mixamo \"Throw\": the hand is fastest at 0.9 s).")]
        [SerializeField] float m_ThrowRelease = 0.82f;
        [Tooltip("Seconds she stands still for the throw.")]
        [SerializeField] float m_ThrowDuration = 1.4f;
        [Tooltip("Seconds into the crouching pick-up (\"PickUp\" trigger) when her hand is on the ground; 0 = no clip, the stick jumps to her hand.")]
        [SerializeField] float m_PickUpGrab;
        [Tooltip("Seconds she stands still for the pick-up.")]
        [SerializeField] float m_PickUpDuration;
        [Tooltip("How far from the stick she stops to kneel (m): on one knee her hand reaches about 0.2 m ahead of her feet.")]
        [SerializeField] float m_PickUpReach = 0.3f;

        [Header("Toto")]
        [SerializeField] CompanionFollower m_Toto;
        [SerializeField] Barker m_TotoBark;
        [SerializeField] CompanionAnimator m_TotoAnim;
        [SerializeField] Transform m_TotoMouth;
        [SerializeField] Interactable m_TotoUnderBed;

        [Header("Kansas")]
        [SerializeField] GameObject m_KansasRoot;
        [SerializeField] Rigidbody m_Stick;
        [SerializeField] Interactable m_StickPickup;
        [Tooltip("A little warm light on the stick that flashes, then glows, while it waits to be picked up.")]
        [SerializeField] Light m_StickGlow;
        [SerializeField] float m_StickGlowIntensity = 2.5f;
        [SerializeField] Transform m_Henry;
        [Tooltip("Henry's Animator when he sits at the door (Ch0_Henry.controller: SitIdle, StandUp, Locomotion); none = he stands.")]
        [SerializeField] Animator m_HenryAnimator;
        [Tooltip("Seconds of his stand-up, and how far forward his hips end up from where they sat (m).")]
        [SerializeField] float m_HenryStandUp;
        [SerializeField] float m_HenryRise;
        [SerializeField] Transform m_HenryRunTarget;
        [SerializeField] Transform m_HenryAtDoor;
        [SerializeField] Transform m_HenryInShed;
        [SerializeField] Transform m_ShedDoor;
        [SerializeField] Transform m_Em;
        [Tooltip("Em's Animator when her clips are in (Ch0_Em.controller: WashIdle, OpenHatch, ClimbDown, Locomotion); none = she walks and sinks.")]
        [SerializeField] Animator m_EmAnimator;
        [Tooltip("Seconds of her hatch-opening at its playback speed, and when in it her hands start to lift the lid.")]
        [SerializeField] float m_EmOpenHatch;
        [SerializeField] float m_EmHatchLift;
        [Tooltip("How far past the hole's middle she kneels to reach the lid's free edge (m): its edge is 0.5 m out, her kneeling hand about 0.2 m ahead.")]
        [SerializeField] float m_EmHatchReach = 0.7f;
        [SerializeField] Transform m_TrapdoorHole;
        [SerializeField] Transform m_TrapdoorLid;
        [Tooltip("The cellar ladder: tucked under the lid until it opens.")]
        [SerializeField] Transform m_CellarLadder;
        [SerializeField] Transform m_UnderBedSpot;
        [SerializeField] TornadoCutscene m_Tornado;
        [Tooltip("The cyclone seen: it comes down out of the storm and walks across the prairie towards the farm.")]
        [SerializeField] Twister m_Twister;

        [Header("Flying house")]
        [SerializeField] GameObject m_FlightRoot;
        [SerializeField] Transform m_FlightPlayerSpawn;
        [SerializeField] Transform m_FlightTotoSpawn;
        [SerializeField] Transform[] m_FlightTotoRunPoints;
        [SerializeField] Transform m_FlightTrapdoorHole;
        [SerializeField] Transform m_FlightTrapdoorLid;
        [Tooltip("The ladder, still hanging in the hole with the house in the air.")]
        [SerializeField] Transform m_FlightLadder;
        [SerializeField] LadderCling m_TotoCling;
        [SerializeField] Interactable m_FlightTrapdoor;
        [SerializeField] Interactable m_FlightBed;
        [Tooltip("Dorothy's bed in the air: she lies down along its length.")]
        [SerializeField] Renderer m_FlightBedBody;
        [Tooltip("How far up from the floor her root lies on the bed, and which way along it her feet go (+1 or -1 along its long side).")]

        [Header("Storybook illustrations (SourceArt ART-050..055), one per narration paragraph")]
        [SerializeField] Texture2D[] m_IntroArt;
        [SerializeField] Texture2D[] m_FlightArt;
        [SerializeField] Texture2D[] m_EndArt;

        [Header("Tuning")]
        [SerializeField] int m_FetchRounds = 2;
        [SerializeField] float m_LidOpenAngle = 110f;
        [SerializeField] float m_IndoorCameraRadius = 2.3f;
        [Tooltip("\"Halfway across the room\": how close to the trap door the house lurches.")]
        [SerializeField] float m_CellarTriggerRadius = 1.6f;
        [Tooltip("How far ahead of Toto's feet he sets the stick down: under his mouth, just past the forepaws.")]
        [SerializeField] float m_StickDropForward = 0.3f;

        static AudioDirector Sound => AudioDirector.Instance;

        static LocalizedString L(string key) => Loc.Get(Loc.Ch0, key);
        static LocalizedString UI(string key) => Loc.Get(Loc.UI, key);
        static LocalizedString Dorothy => UI("spk_dorothy");
        static LocalizedString Henry => UI("spk_henry");
        static LocalizedString Em => UI("spk_em");

        void Awake()
        {
            GameInput.EnsureEnabled();
        }

        IEnumerator Start()
        {
            // Chapter 8's homecoming on this farm (N-184): its own director has the scene; the prologue's story doesn't run.
            if (Ch8HomeAgain.Active)
            {
                enabled = false;
                yield break;
            }
            m_Hud.SetFadeInstant(1f);
            SetPlayerControl(false);
            m_FlightRoot.SetActive(false);
            m_KansasRoot.SetActive(true);
            m_TotoUnderBed.enabled = false;
            m_StickPickup.enabled = false;
            m_WarmGlow.intensity = 0f;
            m_Wind.SetImmediate(0.05f);
            m_Look.SetYaw(m_Player.transform.eulerAngles.y);
            // The old tight follow all through the prologue, not the 2-9 m stroll (PartyStroll): the yard and
            // the rooms are small, and fetch waits for him to bring the stick within 2.4 m of her.
            m_Toto.Spread = 0f;
            m_Toto.Follow(m_Player.transform);

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Kansas);
            Sound?.PlayMusic("MUS-01_intro", 3f);

            // 0-1 Opening narration over black.
            if (!WebPrologueIntro.TakeSeen())
            {
                yield return m_Hud.ShowTitleCard(L("ch0_title"), 0);
                yield return m_Hud.ShowNarration(null, new[] { L("ch0_intro_1"), L("ch0_intro_2"), L("ch0_intro_3") }, m_IntroArt);
            }
            Sound?.PlayMusic("MUS-02_fetch", 3f);
            // Hers from the first of the light (D-6): nothing is happening in it that she could spoil.
            SetPlayerControl(true);
            StartCoroutine(MoveAndLookTutorial());
            yield return m_Hud.FadeTo(0f, 1.5f);

            // 0-2 Fetch.
            yield return PlayFetch();

            // The second half of the prologue: the big map's first tile starts reading behind it (N-3).
            WorldMap.WorldWarmup.Begin();

            // 0-3 The two winds meet.
            m_Hud.ClearObjective();
            yield return new WaitForSeconds(1.5f);
            // The weather goes on its own slow clock from here, whatever the wind and the story do; the great shot finishes it under black if she is quick.
            m_Wind.TurnWeather(k_WeatherSeconds);
            m_Wind.RampTo(0.45f, 10f);
            StartCoroutine(TwisterComes());
            Sound?.PlayTension(5f);
            yield return new WaitForSeconds(3f);
            m_Hud.Say(Henry, L("ch0_henry_001"));
            // He calls over his shoulder to the open door; she looks up from the basin.
            var door = new GameObject("TowardsTheDoor").transform;
            door.SetParent(m_KansasRoot.transform, false);
            door.position = m_Henry.position + Quaternion.Euler(0f, k_HenryCallsAcross, 0f) * m_Henry.forward * 3f + Vector3.up;
            LookFor(m_Henry, door, 1.2f);
            LookFor(m_Em, m_Henry, 2.4f);
            yield return new WaitForSeconds(1.2f);
            StartCoroutine(HenryToTheBarn());
            yield return new WaitForSeconds(3.5f);

            // 0-4 Aunt Em opens the trap door; Toto bolts under the bed. With her clips in she walks over
            // and lifts the lid herself (EmClimbsDown); without them it swings open at once.
            if (m_EmAnimator == null)
                OpenTrapdoor(0.6f);
            m_Hud.Say(Em, L("ch0_em_001"));
            LookFor(m_Em, m_Player.transform, 1.5f);
            LookFor(m_Player.transform, m_Em, 1.5f);
            StartCoroutine(EmClimbsDown());
            m_TotoBark.Bark();
            m_Toto.MoveTo(m_UnderBedSpot.position, run: true);
            m_TotoBark.AutoInterval = 2.2f;
            m_TotoBark.AutoBark = true;
            yield return new WaitForSeconds(1.5f);
            m_Hud.Say(Dorothy, L("ch0_dor_001"));
            LookFor(m_Player.transform, m_Toto.transform, 2.5f);
            m_Hud.SetObjective(L("ch0_obj_find"));
            // A white marker over every place the prologue asks her to go or press F (the user, after playing it: 「凡是找到拖拖和睡床上等一些其他的操作，也都需要有一个白色引导点标着」).
            m_Hud.Markers?.Show(m_TotoUnderBed.transform);
            StartCoroutine(SprintTutorial());

            // 0-5 Reach under the bed.
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 12f);
            m_TotoUnderBed.enabled = true;
            bool gotToto = false;
            var kneeling = StartCoroutine(KneelWhileHeld(m_TotoUnderBed, m_UnderBedSpot.position, 0.95f, "ReachLoop"));
            void OnGotToto(Interactable _) => gotToto = true;
            m_TotoUnderBed.Interacted += OnGotToto;
            float searchTime = 0f;
            bool hinted = false;
            bool nearBed = false;
            float shuffle = 2f;
            while (!gotToto)
            {
                searchTime += Time.deltaTime;
                // Little paws shuffling under the bed now and then, so he can be found by ear.
                shuffle -= Time.deltaTime;
                if (shuffle <= 0f)
                {
                    shuffle = Random.Range(3.5f, 6f);
                    // Mostly paws and quilt shuffling, now and then a worried little whimper.
                    AudioDirector.PlayAt(Random.value < 0.35f ? "SFX-08" : "SFX-09", m_UnderBedSpot.position, 0.8f);
                }
                if (!hinted && searchTime > 45f)
                {
                    hinted = true;
                    m_Hud.Say(Dorothy, L("ch0_hint_bed"));
                }
                if (!nearBed && Vector3.Distance(m_Player.transform.position, m_UnderBedSpot.position) < 4f)
                {
                    nearBed = true;
                    m_Hud.SetObjective(L("ch0_obj_reach"));
                }
                yield return null;
            }
            StopCoroutine(kneeling);
            m_Hud.Markers?.Hide(m_TotoUnderBed.transform);
            m_TotoUnderBed.Interacted -= OnGotToto;
            m_TotoUnderBed.enabled = false;
            m_TotoBark.AutoBark = false;
            AudioDirector.PlayAt("SFX-10", m_Player.transform.position);
            if (m_TotoAnim != null)
                m_TotoAnim.WagFor(1.6f);
            Celebrate(-60f);
            m_TotoBark.Bark();
            m_Hud.Say(Dorothy, L("ch0_dor_002"));
            LookFor(m_Player.transform, m_Toto.transform, 2.5f);
            LookFor(m_Toto.transform, m_Player.transform, 2.5f);
            m_Toto.Follow(m_Player.transform);
            yield return GetUp();

            // 0-6 Halfway to the cellar the house lurches.
            m_Wind.RampTo(0.8f, 6f);
            m_Hud.SetObjective(L("ch0_obj_cellar"));
            m_Hud.Markers?.Show(m_TrapdoorHole);
            yield return new WaitUntil(() => PlanarDistance(m_Player.transform.position, m_TrapdoorHole.position) < m_CellarTriggerRadius);
            m_Hud.Markers?.Hide(m_TrapdoorHole);
            // "The house shook so hard that she lost her footing and sat down suddenly upon the floor."
            HoldStill(true);
            m_Hud.ClearObjective();
            m_Hud.HideTutorial();
            m_Wind.RampTo(1f, 0.6f);
            m_CameraFx.Shake(0.35f, 1.8f);
            AudioDirector.PlayFlat("SFX-15");
            m_Hud.Say(Dorothy, L("ch0_dor_003"), 1.5f);
            Story("Stumble", 0.1f);
            StartCoroutine(StumbleOnTheSpot());
            // The clip goes on to fall flat on its back; the light goes as she sits, which is what the book has.
            yield return new WaitForSeconds(k_StumbleSits);
            yield return m_Hud.FadeTo(1f, 0.45f);

            // 0-7 Seen from outside: the cyclone lifts the house.
            m_TwisterTaken = true;      // the great shot stands it round the house
            m_Wind.TurnWeather(0f);
            Sound?.SetAmbience(AudioDirector.Ambience.Cyclone);
            Sound?.PlayMusic("MUS-04_lift", 1.5f, loop: false);
            yield return m_Tornado.Play(m_Hud);
            SetPlayerControl(false);
            EnterFlyingHouse();
            yield return m_Hud.ShowNarration(null, new[] { L("ch0_flight_1") }, m_FlightArt);
            SetPlayerControl(true);
            yield return m_Hud.FadeTo(0f, 1.5f);

            // 0-8 Toto falls through the open trap door.
            yield return TotoFallsThrough();
            m_Hud.Say(Dorothy, L("ch0_dor_004"), 2f);
            LookFor(m_Player.transform, m_Toto.transform, 2f);
            m_Hud.SetObjective(L("ch0_obj_save"));
            m_FlightTrapdoor.enabled = true;
            kneeling = StartCoroutine(KneelWhileHeld(m_FlightTrapdoor, m_FlightTrapdoorHole.position, 0.72f, "KneelReachDown"));
            m_TotoBark.AutoBark = false;
            var whining = StartCoroutine(TotoWhimpers());
            m_Hud.Markers?.Show(m_FlightTrapdoor.transform);
            yield return WaitForInteract(m_FlightTrapdoor);
            m_Hud.Markers?.Hide(m_FlightTrapdoor.transform);
            StopCoroutine(whining);
            StopCoroutine(kneeling);
            m_FlightTrapdoor.enabled = false;
            AudioDirector.PlayAt("SFX-21", m_Player.transform.position);
            yield return PullTotoBack();
            yield return GetUp();
            Sound?.SetPulse(false, 3f);
            Celebrate(-40f);
            m_Hud.Say(Dorothy, L("ch0_dor_005"));
            LookFor(m_Player.transform, m_Toto.transform, 3f);
            LookFor(m_Toto.transform, m_Player.transform, 3f);
            yield return new WaitForSeconds(2.5f);

            // 0-9 Lie down.
            m_Hud.SetObjective(L("ch0_obj_bed"));
            m_FlightBed.enabled = true;
            m_Hud.Markers?.Show(m_FlightBed.transform);
            yield return WaitForInteract(m_FlightBed);
            m_Hud.Markers?.Hide(m_FlightBed.transform);
            m_FlightBed.enabled = false;
            AudioDirector.PlayFlat("SFX-22");
            AudioDirector.PlayFlat("SFX-23", 0.8f);
            Sound?.PlayMusic("MUS-06_lullaby", 4f);
            m_Hud.ClearObjective();
            // She can still look round the room as she lies down; the house rocks more and more gently as the light goes.
            yield return LieDown();
            SetPlayerControl(false);
            m_CameraFx.SwayDegrees = 0f;

            yield return m_Hud.ShowNarration(null, new[] { L("ch0_end_1"), L("ch0_end_2") }, m_EndArt);

            // The landing, heard in the dark, after a moment of quiet.
            m_Wind.RampTo(0f, 0.3f);
            Sound?.SetAmbience(AudioDirector.Ambience.Silent);
            Sound?.PlayMusic(null, 3f);
            yield return new WaitForSeconds(1.6f);
            AudioDirector.PlayFlat("SFX-24");
            m_CameraFx.Shake(0.5f, 0.8f);
            yield return new WaitForSeconds(2.5f);

            // The prologue is done; Chapter 1 follows straight on.
            GameSettings.CompleteChapter(0);
            // Straight on into Chapter 1 (the user, 2026-10-28: no title, no map between chapters).
            ChapterFlow.AfterChapter(0);
        }

        // ---- 0-2 Fetch ----

        IEnumerator PlayFetch()
        {
            // Step by step (the user, after playing it: 「首先是捡树枝，然后是把树枝扔出去，然后重复一次」): pick it up, throw it, which round of two.
            int fetched = 0;

            while (fetched < m_FetchRounds)
            {
                int round = fetched + 1;
                m_Hud.SetObjective(L("ch0_obj_pick"), value => string.Format(value, round));
                m_StickPickup.enabled = true;
                var beacon = StartCoroutine(StickBeacon());
                yield return WaitForInteract(m_StickPickup);
                StopCoroutine(beacon);
                EndStickBeacon();
                m_StickPickup.enabled = false;
                yield return PickUpStick();
                if (m_TotoAnim != null)
                    m_TotoAnim.SetSitting(false);
                m_Toto.Follow(m_Player.transform);

                m_Hud.SetObjective(L("ch0_obj_throw"), value => string.Format(value, round));
                m_Hud.SetManualPrompt(UI("ui_prompt_throw"));
                yield return WaitToThrow();
                m_Hud.SetManualPrompt(null);
                yield return ThrowStick();
                m_TotoBark.Bark();

                yield return new WaitForSeconds(0.4f);
                yield return WaitUntilOrTimeout(() => m_Stick.linearVelocity.sqrMagnitude < 0.04f, 2.5f);

                if (!NavMesh.SamplePosition(m_Stick.position, out var hit, 2.5f, NavMesh.AllAreas))
                {
                    // Landed somewhere Toto cannot reach: drop it back at Dorothy's feet.
                    DropStickAt(m_Player.transform.position + m_Player.transform.forward * 1.5f + Vector3.up * 0.3f);
                    continue;
                }

                m_Toto.MoveTo(hit.position, run: true);
                yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 8f);
                // He stops over it while it comes up into his mouth; it never jumps there.
                m_Toto.Stay();
                HoldStick(m_TotoMouth, k_TotoTakes);
                yield return new WaitForSeconds(k_TotoTakes);
                m_Toto.Follow(m_Player.transform);
                yield return WaitUntilOrTimeout(() => Vector3.Distance(m_Toto.transform.position, m_Player.transform.position) < 2.4f, 15f);
                // Toto stops, then sets the stick down right in front of his forepaws and waits by it.
                // Dropping while he still walked left it behind him once he came to a stop.
                m_Toto.Stay();
                yield return WaitUntilOrTimeout(() => m_Toto.Agent.velocity.sqrMagnitude < 0.01f, 0.6f);
                var toto = m_Toto.transform;
                DropStickAt(toto.position + toto.forward * m_StickDropForward + Vector3.up * 0.05f);
                m_TotoBark.Bark();
                // A happy wag, then he sits by the stick waiting for the next throw.
                if (m_TotoAnim != null)
                {
                    m_TotoAnim.WagFor(1.2f);
                    m_TotoAnim.SetSitting(true);
                }

                fetched++;
                Celebrate(-35f);
                m_Hud.Say(Dorothy, L(fetched == 1 ? "ch0_dor_laugh_1" : "ch0_dor_laugh_2"));
                LookFor(m_Player.transform, m_Toto.transform, 2.5f);
                LookFor(m_Toto.transform, m_Player.transform, 2.5f, turnBody: true);
                yield return new WaitForSeconds(1f);
            }
            m_Toto.Follow(m_Player.transform);
        }

        /// <summary>
        /// "Where's the stick?" in the long grass: three quick flashes of warm light on it, then a slow glow,
        /// and a marker on the HUD (on the screen edge when it is out of view) until she picks it up.
        /// </summary>
        IEnumerator StickBeacon()
        {
            m_Hud.Markers?.Show(m_Stick.transform);
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float level = t < 1.5f ? Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 4f)) : 0.35f + 0.25f * Mathf.Sin((t - 1.5f) * 2.5f);
                if (m_StickGlow != null)
                    m_StickGlow.intensity = level * m_StickGlowIntensity;
                yield return null;
            }
        }

        void EndStickBeacon()
        {
            m_Hud.Markers?.Hide(m_Stick.transform);
            if (m_StickGlow != null)
                m_StickGlow.intensity = 0f;
        }

        /// <summary>
        /// She walks to the stick's nearer end, on her legs (N-69), turns along it so it lies straight out ahead of her and never under her,
        /// goes down on one knee, takes it as her hand comes lowest and gets up. Toto steps out of her way first. Without the clip it goes into her hand at once.
        /// </summary>
        IEnumerator PickUpStick()
        {
            bool animated = m_DorothyAnimator != null && m_PickUpGrab > 0f && HasTrigger(m_DorothyAnimator, "PickUp");
            EndLook(m_Player.transform);
            if (animated)
            {
                m_PickingUp = true;
                HoldStill(true);
                var spot = PickUpSpot(m_Stick.position, m_Stick.transform.forward, m_Player.transform.position, out var along);
                TotoOutOfTheWay(spot, m_Stick.position);
                for (float t = 0f; t < 3f && PlanarDistance(m_Player.transform.position, spot) > 0.06f; t += Time.deltaTime)
                {
                    m_Player.StoryDirection = Vector3.ProjectOnPlane(spot - m_Player.transform.position, Vector3.up).normalized;
                    yield return null;
                }
                m_Player.StoryDirection = Vector3.zero;
                yield return RotateTo(m_Player.transform, Quaternion.LookRotation(along, Vector3.up), 0.3f);
                m_DorothyAnimator.SetTrigger("PickUp");
                m_ReachTo = m_Stick.position - along * (k_StickHalf - k_StickGripIn);
                m_ReachSince = Time.time;
                yield return new WaitForSeconds(m_PickUpGrab);
            }
            HoldStick(m_Hand, animated ? 0.25f : 0f);
            AudioDirector.PlayAt("SFX-03", m_Hand.position, 0.7f);
            if (animated)
            {
                // The clip goes on to reach down twice more: past that, on her knee, to where she starts to get up.
                yield return new WaitForSeconds(Mathf.Max(0f, PickUpCutFrom - m_PickUpGrab));
                m_DorothyAnimator.CrossFadeInFixedTime("PickUp", 0.2f, 0, PickUpCutTo);
                m_PickingUp = false;
                yield return new WaitForSeconds(Mathf.Max(0f, m_PickUpDuration - PickUpCutTo));
                HoldStill(false);
            }
        }

        /// <summary>In A_Dorothy_PickUpGround, seconds: she leaves the clip after her hand has come up with the stick and comes back where it has come up from the last reach; her arm and her body are about the same at both (measured).</summary>
        public const float PickUpCutFrom = 1.15f, PickUpCutTo = 2.55f;
        /// <summary>Her right fingers, from her feet, as she takes it (t 0.9 of the clip; measured).</summary>
        static readonly Vector3 k_PickUpHand = new(-0.04f, 0f, 0.24f);
        const float k_StickHalf = 0.25f, k_StickGripIn = 0.07f;

        /// <summary>Where she stands to take the stick, and which way she then faces: along it from its nearer end, with her fingers on it.</summary>
        public static Vector3 PickUpSpot(Vector3 stick, Vector3 stickForward, Vector3 from, out Vector3 along)
        {
            var axis = Vector3.ProjectOnPlane(stickForward, Vector3.up);
            axis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector3.forward;
            var flat = Vector3.ProjectOnPlane(from - stick, Vector3.up);
            along = Vector3.Dot(flat, axis) > 0f ? -axis : axis;
            var grip = stick - along * (k_StickHalf - k_StickGripIn);
            grip.y = from.y;
            return grip - Quaternion.LookRotation(along, Vector3.up) * k_PickUpHand;
        }

        Vector3 m_ReachTo;
        float m_ReachSince = -1f;

        void LateUpdate()
        {
            m_FeetDown = Mathf.MoveTowards(m_FeetDown, m_Kneeling || m_PickingUp ? 1f : 0f, Time.deltaTime / k_FeetDownSeconds);
            if (m_DorothyAnimator != null && m_FeetDown > 0f)
            {
                KneeIn(m_DorothyAnimator, Mathf.SmoothStep(0f, 1f, m_FeetDown));
                LayFeetDown(m_DorothyAnimator, Mathf.SmoothStep(0f, 1f, m_FeetDown));
            }
            if (m_ReachSince < 0f)
                return;
            float t = Time.time - m_ReachSince;
            if (t > m_PickUpGrab + k_ReachLets)
                m_ReachSince = -1f;
            else
                ReachDown(m_DorothyAnimator, m_ReachTo, ReachWeight(t, m_PickUpGrab));
        }

        const float k_ReachComes = 0.4f, k_ReachLets = 0.3f;

        bool m_PickingUp;
        float m_FeetDown;
        const float k_FeetDownSeconds = 0.35f;

        /// <summary>
        /// On her knees the clips stand her back foot on its toes, heel up and sole to the camera, through the skirt (N-85): a foot whose shin lies along the
        /// ground goes on in line with it, toes pointed and sole up, low under the cloth. A shin that stands, as on the foot she kneels from, leaves its foot alone.
        /// Runs before SkirtSpring, which lays the cloth over wherever the feet then are.
        /// </summary>
        public static void LayFeetDown(Animator animator, float weight)
        {
            foreach (var (shin, foot, toes) in new[]
            {
                (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes),
                (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes),
            })
            {
                Transform knee = animator.GetBoneTransform(shin), ankle = animator.GetBoneTransform(foot), toe = animator.GetBoneTransform(toes);
                if (knee == null || ankle == null || toe == null)
                    continue;
                var along = (ankle.position - knee.position).normalized;
                float lying = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.7f, Mathf.Abs(along.y)));
                if (lying <= 0f)
                    continue;
                var to = (along + Vector3.down * k_ToesDown).normalized;
                var turn = Quaternion.FromToRotation((toe.position - ankle.position).normalized, to);
                ankle.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight * lying) * ankle.rotation;
            }
        }

        /// <summary>
        /// The raised knee stands well out to her side in the clips, as high as her waist, and comes through the cloth there (N-85): it swings in towards the other,
        /// round the line from hip to ankle, so the foot stays where it is planted and the knee goes under the front of the skirt.
        /// </summary>
        public static void KneeIn(Animator animator, float weight)
        {
            Transform leftKnee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), rightKnee = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (leftKnee == null || rightKnee == null || Mathf.Abs(leftKnee.position.y - rightKnee.position.y) < k_KneeRaised)
                return;
            bool left = leftKnee.position.y > rightKnee.position.y;
            var knee = left ? leftKnee : rightKnee;
            var other = left ? rightKnee : leftKnee;
            var thigh = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            var foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            if (thigh == null || foot == null)
                return;
            var axis = (foot.position - thigh.position).normalized;
            var way = Vector3.Cross(axis, knee.position - thigh.position);
            float sign = Vector3.Dot(way, other.position - knee.position) >= 0f ? 1f : -1f;
            var footTurn = foot.rotation;
            thigh.rotation = Quaternion.AngleAxis(sign * k_KneeInDegrees * weight, axis) * thigh.rotation;
            foot.rotation = footTurn;
        }

        const float k_KneeRaised = 0.15f, k_KneeInDegrees = 45f;
        const float k_ToesDown = 0.15f;     // how far below the line of the shin the toes go, to rest on the ground

        public static float ReachWeight(float t, float grab) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(grab - k_ReachComes, grab, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(grab, grab + k_ReachLets, t)));

        /// <summary>The clip's hand stops 10 cm over the ground: her arm goes on down to the stick, and her back with it, as she takes it.</summary>
        public static void ReachDown(Animator animator, Vector3 to, float weight)
        {
            var arm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            var finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (finger == null)
                finger = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (arm == null || finger == null || weight <= 0f)
                return;
            // The arm alone is at its full length by then: she leans into it a little, a few rounds of each.
            for (int round = 0; round < 4; round++)
            {
                foreach (var bone in new[] { arm, spine })
                {
                    if (bone == null)
                        continue;
                    var turn = Quaternion.FromToRotation(finger.position - bone.position, to - bone.position);
                    bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
                }
            }
        }

        /// <summary>He does not sit where she is about to kneel.</summary>
        void TotoOutOfTheWay(Vector3 spot, Vector3 stick)
        {
            var middle = Vector3.Lerp(spot, stick, 0.5f);
            var away = Vector3.ProjectOnPlane(m_Toto.transform.position - middle, Vector3.up);
            if (away.magnitude > 1.1f)
                return;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.Cross(Vector3.up, stick - spot).normalized;
            if (NavMesh.SamplePosition(middle + away * 1.4f, out var hit, 1f, NavMesh.AllAreas))
            {
                if (m_TotoAnim != null)
                    m_TotoAnim.SetSitting(false);
                m_Toto.MoveTo(hit.position, run: false);
            }
        }

        void HoldStick(Transform holder, float settle = 0f)
        {
            SetStickPhysics(false);
            m_Stick.transform.SetParent(holder, settle > 0f);
            if (settle > 0f)
            {
                StartCoroutine(SettleStick(settle));
                return;
            }
            m_Stick.transform.localPosition = Vector3.zero;
            m_Stick.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        /// <summary>From where it lay to its place in her fist, as her hand closes: it never jumps.</summary>
        IEnumerator SettleStick(float seconds)
        {
            var stick = m_Stick.transform;
            var position = stick.localPosition;
            var rotation = stick.localRotation;
            var held = Quaternion.Euler(0f, 90f, 0f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                stick.SetLocalPositionAndRotation(Vector3.Lerp(position, Vector3.zero, k), Quaternion.Slerp(rotation, held, k));
                yield return null;
            }
            stick.SetLocalPositionAndRotation(Vector3.zero, held);
        }

        /// <summary>
        /// She turns to where the camera looks and throws: the stick stays in her hand through the wind-up
        /// and leaves it at the release moment, from wherever her hand is then. Without a throw clip it
        /// leaves at once.
        /// </summary>
        IEnumerator ThrowStick()
        {
            var view = Camera.main != null ? Camera.main.transform.forward : m_Player.transform.forward;
            var direction = Vector3.ProjectOnPlane(view, Vector3.up).normalized;
            bool animated = m_DorothyAnimator != null && HasTrigger(m_DorothyAnimator, "Throw");
            // In the throw the stick follows her hand's swing, not the steady carry (AimedHold).
            var aim = m_Hand.GetComponent<AimedHold>();
            if (aim != null)
                aim.enabled = false;
            if (animated)
            {
                HoldStill(true);
                yield return RotateTo(m_Player.transform, Quaternion.LookRotation(direction, Vector3.up), k_ThrowTurn);
                m_DorothyAnimator.SetTrigger("Throw");
                yield return new WaitForSeconds(m_ThrowRelease);
            }
            m_Stick.transform.SetParent(null, true);
            if (aim != null)
                aim.enabled = true;
            SetStickPhysics(true);
            m_Stick.linearVelocity = direction * 7.5f + Vector3.up * 4.5f;
            m_Stick.angularVelocity = Random.insideUnitSphere * 8f;
            AudioDirector.PlayAt("SFX-04", m_Stick.position, 0.8f);
            if (animated)
            {
                yield return new WaitForSeconds(Mathf.Max(0f, m_ThrowDuration - m_ThrowRelease));
                HoldStill(false);
            }
        }

        /// <summary>
        /// Holding the stick and waiting for F to throw. A secret: go on holding it with Toto by her and he looks up at her and starts to bark,
        /// more and more, and that is the prologue's achievement. The world answers her doing nothing, too.
        /// </summary>
        IEnumerator WaitToThrow()
        {
            yield return null;
            var toto = TalkFacing.Of(m_Toto.transform);
            float teased = 0f, nextBark = k_TeaseFirstBark;
            while (!(GameInput.Interact.WasPressedThisFrame() && PlayerCanAct))
            {
                if (PlanarDistance(m_Toto.transform.position, m_Player.transform.position) < k_TeaseNear)
                {
                    teased += Time.deltaTime;
                    if (teased >= nextBark)
                    {
                        nextBark = teased + Mathf.Lerp(k_TeaseBarkEvery, k_TeaseBarkEvery * 0.5f, teased / k_TeaseSeconds);
                        toto.Look(m_Player.transform, true);
                        m_TotoBark.Bark();
                        if (m_TotoAnim != null)
                            m_TotoAnim.WagFor(1.2f);
                    }
                    if (teased >= k_TeaseSeconds && GameSettings.UnlockAchievement("toto_waits"))
                        StartCoroutine(m_Hud.ShowAchievement(UI("ach_toto_waits")));
                }
                yield return null;
            }
            toto.Stop();
        }

        const float k_TeaseSeconds = 20f, k_TeaseFirstBark = 6f, k_TeaseBarkEvery = 4f, k_TeaseNear = 6f;
        const float k_TotoTakes = 0.25f, k_ThrowTurn = 0.22f;
        /// <summary>From Henry's front to the door behind him, degrees: Em herself is too far round for a neck (N-61).</summary>
        const float k_HenryCallsAcross = 115f;

        readonly System.Collections.Generic.Dictionary<Transform, Coroutine> m_Looks = new();

        /// <summary>
        /// A line called across the yard while everyone goes on with what they are doing (N-61): heads turn, for that long, and the body only if asked.
        /// This isn't a StoryDirector's Conversation since nobody here stops for a line, and Dorothy is the player's throughout.
        /// </summary>
        void LookFor(Transform who, Transform at, float seconds, bool turnBody = false)
        {
            if (m_Looks.TryGetValue(who, out var running) && running != null)
                StopCoroutine(running);
            m_Looks[who] = StartCoroutine(Looking(who, at, seconds, turnBody));
        }

        IEnumerator Looking(Transform who, Transform at, float seconds, bool turnBody)
        {
            var facing = TalkFacing.Of(who);
            facing.Look(at, turnBody);
            yield return new WaitForSeconds(seconds);
            facing.Stop();
        }

        void EndLook(Transform who)
        {
            if (m_Looks.TryGetValue(who, out var running) && running != null)
                StopCoroutine(running);
            TalkFacing.Of(who).Stop();
        }

        static bool HasTrigger(Animator animator, string name)
        {
            if (animator.runtimeAnimatorController == null)
                return false;
            foreach (var p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == name)
                    return true;
            return false;
        }

        void DropStickAt(Vector3 position)
        {
            m_Stick.transform.SetParent(null, true);
            m_Stick.transform.position = position;
            SetStickPhysics(true);
            m_Stick.linearVelocity = Vector3.zero;
        }

        /// <summary>
        /// While held, the stick must follow its holder's transform. An interpolated kinematic body keeps
        /// redrawing its last physics pose and leaves the stick floating behind, so held means no physics.
        /// </summary>
        void SetStickPhysics(bool simulated)
        {
            m_Stick.isKinematic = !simulated;
            m_Stick.detectCollisions = simulated;
            m_Stick.interpolation = simulated ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            if (simulated)
                Physics.SyncTransforms();
        }

        public const int k_LaughMotes = 80;
        public const float k_LaughGlow = 3.2f;

        /// <summary>Dorothy laughs: a chime, warm light, and in a gray Kansas color leaking through for a moment.</summary>
        void Celebrate(float saturationPeak)
        {
            AudioDirector.PlayFlat("SFX-25", 0.8f);
            if (m_LaughLight != null)
                m_LaughLight.Emit(k_LaughMotes);
            // Peaks were written for a fully gray Kansas (-100); keep the same share of the way to full color.
            if (ColorGrade.GrayKansas)
                m_Grade.Pulse(Mathf.Lerp(ColorGrade.KansasSaturation, 0f, (saturationPeak + 100f) / 100f));
            StartCoroutine(Glow());
        }

        IEnumerator Glow()
        {
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                m_WarmGlow.intensity = Mathf.Sin(Mathf.Clamp01(t / 2.5f) * Mathf.PI) * k_LaughGlow;
                yield return null;
            }
            m_WarmGlow.intensity = 0f;
        }

        // ---- Kansas extras ----

        /// <summary>"I'll go look after the stock": Henry runs round the house to the barn, opens the door, goes in and pulls it shut.</summary>
        /// <summary>Henry's and Em's speeds (m/s): an ordinary walk, a hurried run; how fast they get going.</summary>
        public const float k_WalkSpeed = 1.3f, k_RunSpeed = 3.5f;
        const float k_PeopleAccel = 3f;

        IEnumerator HenryToTheBarn()
        {
            if (m_HenryAnimator != null && m_HenryStandUp > 0f)
                yield return HenryStandsUp();
            // A grown man hurrying: from standing to a walk in about 0.4 s, a run (3.5 m/s) after about a
            // second, slowing to a walk for the barn door. His clips play at the rates that match these
            // speeds on his own legs (Ch0_Henry.controller), so his feet don't slide.
            yield return WalkTo(m_Henry, m_HenryRunTarget.position, k_RunSpeed, disableAtEnd: false, accel: k_PeopleAccel, startSpeed: 0f, endSpeed: k_WalkSpeed);
            if (m_ShedDoor != null)
            {
                AudioDirector.PlayAt("SFX-12", m_ShedDoor.position, 0.7f);
                yield return RotateLocal(m_ShedDoor, Quaternion.Euler(0f, 72f, 0f), 0.5f);
            }
            // Through the doorway in straight lines: the inside of the barn is off the NavMesh, and a
            // path to it would end at the nearest outside wall and then cut through it.
            if (m_HenryAtDoor != null)
                yield return WalkTo(m_Henry, m_HenryAtDoor.position, k_WalkSpeed, disableAtEnd: false, followNavMesh: false, accel: k_PeopleAccel, startSpeed: 0f, endSpeed: k_WalkSpeed);
            if (m_HenryInShed != null)
                yield return WalkTo(m_Henry, m_HenryInShed.position, k_WalkSpeed, disableAtEnd: false, followNavMesh: false, accel: k_PeopleAccel, startSpeed: k_WalkSpeed, endSpeed: 0f);
            m_Henry.gameObject.SetActive(false);
            if (m_ShedDoor != null)
            {
                yield return RotateLocal(m_ShedDoor, Quaternion.identity, 0.6f);
                AudioDirector.PlayAt("SFX-14", m_ShedDoor.position, 0.7f);
            }
        }

        /// <summary>
        /// He gets up off his chair by the door: the stand-up plays where he sat, then, on the frame it hands
        /// over to his standing clips, his root steps forward to where the clip left his hips, so he doesn't
        /// jump back. His capsule grows from sitting to standing height.
        /// </summary>
        IEnumerator HenryStandsUp()
        {
            m_HenryAnimator.Play("StandUp", 0, 0f);
            yield return new WaitForSeconds(m_HenryStandUp);
            // Blend into his standing clips over 0.4 s, his root stepping forward with the blend: the
            // stand-up leaves his hips m_HenryRise ahead, the standing clips put them over the root, so
            // moving the root by the blend's weight keeps his hips where they are.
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
            // Standing: the capsule centred on his root, which sits halfway up him (the ground here is y = 0).
            float height = 2f * m_Henry.position.y;
            if (m_Henry.TryGetComponent<CapsuleCollider>(out var capsule))
            {
                capsule.center = Vector3.zero;
                capsule.height = height;
            }
            if (m_Henry.TryGetComponent<NavMeshObstacle>(out var obstacle))
            {
                obstacle.center = Vector3.zero;
                obstacle.height = height;
            }
        }

        void OpenTrapdoor(float seconds)
        {
            StartCoroutine(RotateLocal(m_TrapdoorLid, Quaternion.Euler(m_LidOpenAngle, 0f, 0f), seconds));
            AudioDirector.PlayAt("SFX-12", m_TrapdoorLid.position);
            AudioDirector.PlayAt("SFX-13", m_TrapdoorLid.position);
            if (m_CellarLadder != null)
                StartCoroutine(SlideLadder(m_CellarLadder, LadderTuck, seconds, 0.5f, 1f));
        }

        /// <summary>How far the ladder sits down the hole under a shut lid (m along its rails): its top only stands proud with the lid up.</summary>
        public const float LadderTuck = 0.56f;

        /// <summary>Slides between `start` and `end` of `seconds` (fractions): the ladder keeps out of the way of the lid swinging over it.</summary>
        static IEnumerator SlideLadder(Transform ladder, float along, float seconds, float start, float end)
        {
            var from = ladder.position;
            var to = from + ladder.up * along;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ladder.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t / seconds)));
                yield return null;
            }
            ladder.position = to;
        }

        /// <summary>
        /// "Quick, Dorothy! Run for the cellar!" Em leaves the washstand for the trap door's free edge (the
        /// side away from its hinge), kneels and pulls the lid up as her hands rise (the kneeling "Pull Plant"), steps over
        /// the hole onto the ladder and climbs down it into the dark (A_Em_ClimbDown, driven backwards, her hands and feet on its rungs).
        /// Without her clips she walks onto the hole and sinks.
        /// </summary>
        IEnumerator EmClimbsDown()
        {
            if (m_EmAnimator == null)
            {
                yield return WalkTo(m_Em, m_TrapdoorHole.position, k_WalkSpeed, disableAtEnd: false, accel: k_PeopleAccel);
                var start = m_Em.position;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    m_Em.position = start + Vector3.down * (1.8f * t / 1.2f);
                    yield return null;
                }
                m_Em.gameObject.SetActive(false);
                yield break;
            }

            // The free edge: from the hinge, across the hole and a step beyond it.
            var hole = m_TrapdoorHole.position;
            var away = Vector3.ProjectOnPlane(hole - m_TrapdoorLid.position, Vector3.up).normalized;
            var edge = hole + away * m_EmHatchReach;
            m_EmAnimator.CrossFadeInFixedTime("Locomotion", 0.3f);
            yield return WalkTo(m_Em, edge, k_WalkSpeed, disableAtEnd: false, accel: k_PeopleAccel);
            yield return RotateTo(m_Em, Quaternion.LookRotation(-away, Vector3.up), 0.25f);

            // She kneels, takes the handle when her hand is lowest, and the lid rises with her pull.
            m_EmAnimator.CrossFadeInFixedTime("OpenHatch", 0.3f);
            yield return new WaitForSeconds(m_EmHatchLift);
            OpenTrapdoor(Mathf.Max(0.3f, m_EmOpenHatch - m_EmHatchLift));
            yield return new WaitForSeconds(Mathf.Max(0f, m_EmOpenHatch - m_EmHatchLift));

            // Up off her knee and a step down onto the ladder, facing it.
            m_EmAnimator.SetFloat(k_ClimbTime, 1f);
            m_EmAnimator.CrossFadeInFixedTime("ClimbDown", 0.55f);
            yield return new WaitForSeconds(0.2f);
            var ground = m_Em.position;
            var standing = m_Em.rotation;
            var climbing = standing * Quaternion.Euler(-EmClimbLean, 0f, 0f);
            var top = EmOnLadder(hole, away);
            for (float t = 0f; t < 0.55f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.55f);
                m_Em.SetPositionAndRotation(Vector3.Lerp(ground, top, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.06f), Quaternion.Slerp(standing, climbing, k));
                yield return null;
            }

            // Each cycle of the clip goes up one flight of its own, two rungs, hands, feet and all, so running it backwards
            // her limbs stay on their rungs and, when it comes round, she steps down exactly that much in the same frame.
            for (float phase = 0f; phase < k_EmClimbCycles; phase += Time.deltaTime / k_EmClimbSeconds)
            {
                m_EmAnimator.SetFloat(k_ClimbTime, 1f - Mathf.Repeat(phase, 1f));
                m_Em.position = top + Vector3.down * (EmClimbStep * Mathf.Floor(phase));
                yield return null;
            }
            m_Em.gameObject.SetActive(false);
        }

        static readonly int k_ClimbTime = Animator.StringToHash("ClimbTime");
        /// <summary>
        /// The clip climbs a ladder that leans 21 degrees (0.52 m up and 0.2 m on each cycle). The cellar's stands upright
        /// (the user, N-24), so she is tipped back by that much, all of her, which keeps every hand and foot where it was on the rungs.
        /// </summary>
        public const float EmClimbStep = 0.557f, EmClimbLean = 21f;
        const float k_EmClimbSeconds = 1.2f;
        const float k_EmClimbCycles = 4.4f;     // the top of her head through the black at the foot of the pit
        const float k_WeatherSeconds = 40f;     // gold to storm

        /// <summary>Em's root with her clip at its end, hands on the ladder's top rung. From the clip's measured hands and feet against Ch0GrayboxBuilder's ladder.</summary>
        public static Vector3 EmOnLadder(Vector3 hole, Vector3 away) => hole + Vector3.down * 0.539f - away * 0.122f + Vector3.left * 0.015f;

        static IEnumerator RotateTo(Transform target, Quaternion to, float seconds)
        {
            var from = target.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                target.rotation = Quaternion.Slerp(from, to, t / seconds);
                yield return null;
            }
            target.rotation = to;
        }

        // ---- Flying house ----

        void EnterFlyingHouse()
        {
            m_KansasRoot.SetActive(false);
            m_FlightRoot.SetActive(true);

            // The tornado cutscene hid them while the camera was outside.
            m_Player.gameObject.SetActive(true);
            m_Toto.gameObject.SetActive(true);
            m_Player.Teleport(m_FlightPlayerSpawn.position, m_FlightPlayerSpawn.rotation);
            m_Toto.Agent.enabled = true;
            m_Toto.Agent.Warp(m_FlightTotoSpawn.position);
            m_Toto.Stay();

            m_Look.SetYaw(m_FlightPlayerSpawn.eulerAngles.y);
            m_Look.SetRadius(m_IndoorCameraRadius);
            m_Look.SetMaxPitch(30f);       // stay under the ceiling of the flying house
            m_PlayerCamera.PreviousStateIsValid = false;
            m_CameraFx.SwayDegrees = 3.5f;
            m_Wind.SetCloudBase(m_FlightPlayerSpawn.position.y);
            m_Wind.SetImmediate(0.9f);
            Sound?.SetAmbience(AudioDirector.Ambience.Flight);
            Sound?.PlayMusic("MUS-05_floating", 3f);
            StartCoroutine(HouseCreaks());
        }

        /// <summary>The flying house rocks and creaks now and then; a chair or the bucket shifts more rarely.</summary>
        IEnumerator HouseCreaks()
        {
            while (m_FlightRoot.activeInHierarchy)
            {
                yield return new WaitForSeconds(Random.Range(5f, 11f));
                AudioDirector.PlayFlat("SFX-17", 0.55f);
                if (Random.value < 0.3f)
                    AudioDirector.PlayFlat(Random.value < 0.5f ? "SFX-18" : "SFX-19", 0.5f);
            }
        }

        IEnumerator TotoFallsThrough()
        {
            m_TotoBark.AutoInterval = 1.4f;
            m_TotoBark.AutoBark = true;
            foreach (var point in m_FlightTotoRunPoints)
            {
                m_Toto.MoveTo(point.position, run: true);
                yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 5f);
            }

            var edge = m_FlightTrapdoorHole.position + (m_Toto.transform.position - m_FlightTrapdoorHole.position).normalized * 0.9f;
            m_Toto.MoveTo(edge, run: true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 5f);

            // Off the NavMesh and into the hole, and he catches the ladder on the way: forepaws over its top rung, head above the floor, hind legs scrabbling.
            m_Toto.Agent.enabled = false;
            if (m_TotoAnim != null)
                m_TotoAnim.SetPaddling(true);
            var from = m_Toto.transform.position;
            var fromTurn = m_Toto.transform.rotation;
            TotoOnLadder(m_FlightLadder, out var rung, out var to, out var hanging);
            m_TotoCling.Grip(rung, m_FlightLadder.right, -m_FlightLadder.up, 0.25f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                m_Toto.transform.SetPositionAndRotation(Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f), Quaternion.Slerp(fromTurn, hanging, k));
                yield return null;
            }
            m_Toto.transform.SetPositionAndRotation(to, hanging);
            AudioDirector.PlayAt("SFX-20", to);
            m_CameraFx.Shake(0.12f, 0.4f);
        }

        /// <summary>Hanging on, he whimpers now and then (N-84); the sound picks a different one each time.</summary>
        IEnumerator TotoWhimpers()
        {
            while (true)
            {
                AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.5f);
                yield return new WaitForSeconds(Random.Range(2.5f, 4f));
            }
        }

        /// <summary>Toto on the ladder: the rung his forepaws hold, where his root goes for that, and how he hangs: nose up its rails, belly to them.</summary>
        public static void TotoOnLadder(Transform ladder, out Vector3 rung, out Vector3 root, out Quaternion hanging)
        {
            rung = ladder.TransformPoint(0f, k_TotoRung, 0f);
            hanging = Quaternion.LookRotation(ladder.up, -ladder.forward);
            root = rung - hanging * k_TotoPaw;
        }

        const float k_TotoRung = 0.2185f;       // the ladder's top rung (ladder_build.py), a little above the floor
        static readonly Vector3 k_TotoPaw = new(0f, 0.05f, 0.27f);

        IEnumerator PullTotoBack()
        {
            m_TotoBark.AutoBark = false;
            if (m_Kneeling)
                Story("PullUp", 0.15f);
            m_TotoCling.Release(0.15f);
            var from = m_Toto.transform.position;
            var fromTurn = m_Toto.transform.rotation;
            // Up beside her knee, not into her: she kneels right at the hole's edge.
            var away = Vector3.ProjectOnPlane(m_Player.transform.position - m_FlightTrapdoorHole.position, Vector3.up).normalized;
            var to = m_FlightTrapdoorHole.position + Quaternion.Euler(0f, 62f, 0f) * away * 1.05f;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f;
                m_Toto.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
                m_Toto.transform.rotation = Quaternion.Slerp(fromTurn, Quaternion.LookRotation(away), k);
                yield return null;
            }
            m_Toto.Agent.enabled = true;
            m_Toto.SnapToNavMesh();
            m_Toto.Follow(m_Player.transform);
            if (m_TotoAnim != null)
            {
                m_TotoAnim.SetPaddling(false);
                m_TotoAnim.WagFor(1.6f);
            }
            // The lid coming down sends the ladder back down the hole.
            StartCoroutine(SlideLadder(m_FlightLadder, -LadderTuck, 0.4f, 0f, 0.5f));
            yield return RotateLocal(m_FlightTrapdoorLid, Quaternion.identity, 0.4f);
            AudioDirector.PlayAt("SFX-14", m_FlightTrapdoorLid.position);
            m_TotoBark.Bark();
        }

        // ---- Her story moves ----

        // Lengths of Dorothy's clips, as imported (CharacterArt k_ClipFrames).
        const float k_KneelSeconds = 1.17f, k_GetUpSeconds = 1.33f, k_StumbleSits = 1.15f, k_NightSeconds = 2.2f;
        const float k_ReachWalkAtMost = 0.8f;

        bool m_Kneeling;

        void Story(string state, float blend)
        {
            if (m_DorothyAnimator != null)
                m_DorothyAnimator.CrossFadeInFixedTime(state, blend);
        }

        /// <summary>
        /// A Hold prompt from the first frame the key is down: she walks the last step to it on her legs (N-69: it used to slide her along on one knee),
        /// then goes down on one knee, her hand reaching. Let go, and she is up and free again. She stays down when the hold completes; <see cref="GetUp"/> follows.
        /// </summary>
        IEnumerator KneelWhileHeld(Interactable target, Vector3 at, float reach, string loop)
        {
            bool going = false, down = false, looping = false;
            m_Kneeling = false;
            float since = 0f, walked = 0f;
            while (true)
            {
                bool holding = m_Interactor.Current == target && m_Interactor.HoldProgress > 0f && GameInput.Interact.IsPressed() && !GamePause.IsPaused;
                var to = Vector3.ProjectOnPlane(at - m_Player.transform.position, Vector3.up);
                if (holding && !going)
                {
                    going = true;
                    walked = 0f;
                    m_Player.InputEnabled = false;
                }
                else if (!holding && going)
                {
                    going = false;
                    m_Player.StoryDirection = Vector3.zero;
                    m_Player.InputEnabled = true;
                    if (down)
                    {
                        down = m_Kneeling = false;
                        Story("Locomotion", 0.35f);
                    }
                }
                if (going && !down)
                {
                    walked += Time.deltaTime;
                    // Something in the way (the bed, Toto), and she kneels where she has got to.
                    if (to.magnitude > reach && walked < k_ReachWalkAtMost)
                        m_Player.StoryDirection = to.normalized;
                    else
                    {
                        m_Player.StoryDirection = Vector3.zero;
                        down = m_Kneeling = true;
                        looping = false;
                        since = 0f;
                        Story("KneelDown", 0.2f);
                    }
                }
                if (down)
                {
                    since += Time.deltaTime;
                    if (to.sqrMagnitude > 0.01f)
                        m_Player.transform.rotation = Quaternion.RotateTowards(m_Player.transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
                    if (!looping && since >= k_KneelSeconds - 0.15f)
                    {
                        looping = true;
                        Story(loop, 0.2f);
                    }
                }
                yield return null;
            }
        }

        /// <summary>
        /// The stumble's clip staggers about 1.2 m backwards, which in this room put her through the furniture: her root
        /// goes forward as her body goes back, so she sits down about where she stood. Through her controller, so it stops at a wall.
        /// </summary>
        IEnumerator StumbleOnTheSpot()
        {
            var body = m_Player.GetComponent<CharacterController>();
            var ahead = m_Player.transform.forward;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                if (body != null && body.enabled && t > 0.3f)
                    body.Move(ahead * (0.9f * Time.deltaTime));
                yield return null;
            }
        }

        /// <summary>Up off her knee and back to walking, the player's again.</summary>
        IEnumerator GetUp()
        {
            m_Player.StoryDirection = Vector3.zero;
            if (m_Kneeling)
            {
                m_Kneeling = false;
                Story("StandUpHolding", 0.25f);
                yield return new WaitForSeconds(k_GetUpSeconds * 0.85f);
                Story("Locomotion", 0.3f);
            }
            m_Player.InputEnabled = true;
        }

        /// <summary>
        /// She goes to the side of the bed and turns to it, and the light goes (N-280; the user: 「实在不行的话这个动作可以先取消」). She used to lie down here, but the
        /// clip lies down at seat height and swings her legs up late, so for a second she hung half off the edge with her legs in the air, and with the skirt hung by
        /// SkirtSpring her legs went through the mattress. Two tries at it (sitting on the edge first; a skirt laid along her legs) are in docs/reviews/n280-bed/.
        /// Chapter 8 does the same at the Emerald City (N-256). The narration that follows tells of the night.
        /// </summary>
        IEnumerator LieDown()
        {
            m_Player.InputEnabled = false;
            m_Interactor.enabled = false;
            var bed = m_FlightBedBody.bounds;
            bool alongX = bed.size.x > bed.size.z;
            var across = alongX ? Vector3.forward : Vector3.right;
            var player = m_Player.transform;
            var centre = new Vector3(bed.center.x, player.position.y, bed.center.z);
            float halfWidth = alongX ? bed.extents.z : bed.extents.x;
            if (Vector3.Dot(player.position - centre, across) < 0f)
                across = -across;
            var bedside = centre + across * (halfWidth + 0.3f);
            // To the bedside on her legs (N-69), up to 1.8 m of it: the last of the way and the turn are the settling below.
            for (float t = 0f; t < 2f && PlanarDistance(player.position, bedside) > 0.08f; t += Time.deltaTime)
            {
                m_Player.StoryDirection = Vector3.ProjectOnPlane(bedside - player.position, Vector3.up).normalized;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
            var fromTurn = player.rotation;
            var toBed = Quaternion.LookRotation(-across);
            StartCoroutine(m_Hud.FadeTo(1f, k_NightSeconds));
            float rock = m_CameraFx.SwayDegrees;
            for (float t = 0f; t < k_NightSeconds; t += Time.deltaTime)
            {
                player.rotation = Quaternion.Slerp(fromTurn, toBed, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                m_CameraFx.SwayDegrees = Mathf.Lerp(rock, rock * 0.45f, t / k_NightSeconds);
                yield return null;
            }
            player.rotation = toBed;
        }

        // ---- The cyclone seen ----

        /// <summary>Where it comes from and where it is when the house goes, in the farm's space: south of the farm, a little west, out in front of the yard.</summary>
        public static readonly Vector3 k_TwisterFrom = new(-50f, 0f, -165f), k_TwisterNear = new(-18f, 0f, -58f);

        bool m_TwisterTaken;

        /// <summary>
        /// The storm brings the cyclone (2026-11-10, the user: 「等风来的时候你真的搞一个龙卷风出来」): with the clouds closing in, a funnel comes
        /// down out of them far off to the south, touches down and walks slowly towards the farm, wandering a little. It stays out there,
        /// coming no nearer than k_TwisterNear, however long she takes under the bed; the great shot takes it over.
        /// </summary>
        IEnumerator TwisterComes()
        {
            if (m_Twister == null)
                yield break;
            m_Twister.gameObject.SetActive(true);
            for (float t = 0f; !m_TwisterTaken; t += Time.deltaTime)
            {
                TwisterAt(m_Twister, t);
                yield return null;
            }
        }

        /// <summary>The cyclone t seconds after the weather turned: coming down (8-28 s), touching down, walking in (20-110 s). Public for the fixed-time samples.</summary>
        public static void TwisterAt(Twister twister, float t)
        {
            twister.Opacity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 14f, t));
            twister.Reach = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 28f, t)));
            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 110f, t));
            var wander = new Vector3(Mathf.Sin(t * 0.05f) * 12f, 0f, Mathf.Sin(t * 0.031f + 1f) * 6f);
            twister.transform.localPosition = Vector3.Lerp(k_TwisterFrom, k_TwisterNear, near) + wander;
        }

        // ---- Tutorials ----

        IEnumerator MoveAndLookTutorial()
        {
            m_Hud.ShowTutorial(UI("ui_tut_move"));
            yield return WaitUntilOrTimeout(() => m_Player.DistanceMoved > 3f, 25f);
            m_Hud.ShowTutorial(UI("ui_tut_look"));
            yield return WaitUntilOrTimeout(() => m_Look.AccumulatedLook > 60f, 20f);
            m_Hud.HideTutorial();
        }

        IEnumerator SprintTutorial()
        {
            m_Hud.ShowTutorial(UI("ui_tut_sprint"));
            float sprinted = 0f;
            yield return WaitUntilOrTimeout(() =>
            {
                if (m_Player.IsSprinting)
                    sprinted += Time.deltaTime;
                return sprinted > 1f;
            }, 12f);
            m_Hud.HideTutorial();
        }

        // ---- Helpers ----

        /// <summary>Holds Dorothy still for a short action (a throw, a pick-up) while the player keeps looking round.</summary>
        void HoldStill(bool still)
        {
            m_Player.InputEnabled = !still;
            m_Interactor.enabled = !still;
        }

        void SetPlayerControl(bool enabled)
        {
            m_Player.InputEnabled = enabled;
            m_Interactor.enabled = enabled;
            m_Look.LookEnabled = enabled;
            m_Cursor.SetAllowLock(enabled);
        }

        static IEnumerator WaitForInteract(Interactable target)
        {
            bool done = false;
            void OnInteracted(Interactable _) => done = true;
            target.Interacted += OnInteracted;
            while (!done && !YBR.Core.DebugSkip.Pressed)
                yield return null;
            target.Interacted -= OnInteracted;
        }

        static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
                yield return null;
        }

        /// <summary>
        /// Walks a figure along a NavMesh path (Toto's mesh, so it goes round walls and furniture),
        /// at <paramref name="speed"/> m/s, turning smoothly into each leg. The last step to the
        /// destination is straight, for spots just off the mesh such as the trap door hole.
        /// </summary>
        /// <remarks>
        /// With <paramref name="accel"/> (m/s²) the walker eases in from <paramref name="startSpeed"/> and
        /// out to <paramref name="endSpeed"/> at the destination, like a person starting off and slowing,
        /// instead of jumping to full speed; without it the speed is constant, as before.
        /// </remarks>
        IEnumerator WalkTo(Transform walker, Vector3 destination, float speed, bool disableAtEnd, bool followNavMesh = true,
            float accel = 0f, float startSpeed = 0f, float endSpeed = 0f)
        {
            destination.y = walker.position.y;
            var points = new System.Collections.Generic.List<Vector3>();
            if (followNavMesh)
            {
                var filter = new NavMeshQueryFilter { agentTypeID = m_Toto.Agent.agentTypeID, areaMask = NavMesh.AllAreas };
                if (NavMesh.SamplePosition(walker.position, out var from, 2f, filter)
                    && NavMesh.SamplePosition(destination, out var to, 2f, filter))
                {
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(from.position, to.position, filter, path) && path.status != NavMeshPathStatus.PathInvalid)
                    {
                        // The figure's pivot is its middle, so keep its height above the mesh.
                        float lift = walker.position.y - from.position.y;
                        for (int i = 1; i < path.corners.Length; i++)
                            points.Add(path.corners[i] + Vector3.up * lift);
                    }
                }
            }
            points.Add(destination);

            float current = accel > 0f ? startSpeed : speed;
            for (int index = 0; index < points.Count; index++)
            {
                var point = points[index];
                while (true)
                {
                    var offset = point - walker.position;
                    var flat = new Vector3(offset.x, 0f, offset.z);
                    if (accel > 0f)
                    {
                        // What is left of the whole way, so it slows for the end and not for each corner.
                        float left = offset.magnitude;
                        for (int k = index + 1; k < points.Count; k++)
                            left += Vector3.Distance(points[k - 1], points[k]);
                        float wanted = Mathf.Min(speed, Mathf.Sqrt(endSpeed * endSpeed + 2f * accel * left));
                        current = Mathf.MoveTowards(current, wanted, accel * Time.deltaTime);
                    }
                    float step = Mathf.Max(current, 0.05f) * Time.deltaTime;
                    if (offset.magnitude <= step)
                    {
                        walker.position = point;
                        break;
                    }
                    walker.position += offset.normalized * step;
                    if (flat.sqrMagnitude > 0.0001f)
                        walker.rotation = Quaternion.RotateTowards(walker.rotation, Quaternion.LookRotation(flat), 540f * Time.deltaTime);
                    yield return null;
                }
            }
            if (disableAtEnd)
                walker.gameObject.SetActive(false);
        }

        /// <summary>The player has control and the game isn't paused: gate every "wait for a key" on this.</summary>
        bool PlayerCanAct => m_Player.InputEnabled && !GamePause.IsPaused;

        static IEnumerator RotateLocal(Transform target, Quaternion to, float seconds)
        {
            var from = target.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                target.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            target.localRotation = to;
        }

        static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
