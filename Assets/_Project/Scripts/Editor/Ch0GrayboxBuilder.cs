using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.UI;

namespace YBR.EditorTools
{
    /// <summary>
    /// Generates the story scenes from code. Re-run after changing layout or wiring; the scene file is
    /// overwritten, so do not hand-edit it. This file builds the prologue and holds the shared pieces
    /// (house, Dorothy, Toto, camera, HUD); each later chapter lives in its own file of this partial
    /// class (Ch1Builder.cs …) and reuses them.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_ScenePath = "Assets/_Project/Scenes/Ch0_Prologue.unity";
        const string k_MaterialDir = "Assets/_Project/Art/Graybox/Materials";
        const string k_VolumePath = "Assets/_Project/Art/Graybox/Ch0_Volume.asset";
        const int k_IgnoreRaycastLayer = 2;
        const float k_FloorTop = 0.25f;
        static readonly Vector3 k_FlightOrigin = new(0f, 300f, 0f);

        static readonly Dictionary<string, Material> s_Materials = new();

        /// <summary>Everything the director needs from one copy of the house.</summary>
        struct HouseParts
        {
            public Transform Root;
            public Transform TrapdoorHole;
            public Transform TrapdoorLid;
            public Transform Ladder;
            public GameObject Cellar;
            public Renderer LidRenderer;
            public Transform UnderBedSpot;
            public Renderer DorothyBed;
            public Transform BedFocus;
            /// <summary>The front door leaf (the Blender model's HS_Door), hinged at its left edge; null in graybox.</summary>
            public Transform Door;
            public List<Transform> Loose;
            public List<Renderer> Roof;
            public List<Renderer> Walls;
        }

        /// <summary>Layer of the house walls and roof: the only things the player camera's deoccluder
        /// collides with, so indoors it stays inside the room instead of seeing through walls.</summary>
        const int k_HouseLayer = 1;
        const float k_IndoorCameraRadius = 2.3f;

        static void AddHousePart(List<Renderer> list, GameObject go)
        {
            go.layer = k_HouseLayer;
            list.Add(go.GetComponent<Renderer>());
        }

        const string k_EarliestFlightMenu = "YBR/Dev/Prologue: Earliest House Flight (off = the fixed camera)";

        /// <summary>Which version of the house being taken plays (N-86). It can be changed during Play; the shot reads it as it starts.</summary>
        [MenuItem(k_EarliestFlightMenu)]
        static void ToggleEarliestFlight() => TornadoCutscene.Earliest = !TornadoCutscene.Earliest;

        [MenuItem(k_EarliestFlightMenu, true)]
        static bool ValidateEarliestFlight()
        {
            Menu.SetChecked(k_EarliestFlightMenu, TornadoCutscene.Earliest);
            return true;
        }

        [MenuItem("YBR/Build/Prologue (Ch0) Graybox")]
        public static void Build()
        {
            // No save prompt: a modal dialog would block automation, and this scene is generated anyway.
            s_Materials.Clear();
            ProjectSetup.EnsureFolder(k_MaterialDir);
            ProjectSetup.EnsureFolder("Assets/_Project/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);

            var environment = new GameObject("Environment");
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();   // Toto is the only agent; Humanoid is too wide for the door
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            // ---- Kansas ----
            var kansas = new GameObject("Kansas");
            kansas.transform.SetParent(environment.transform);
            BuildPrairie(kansas.transform);
            var house = BuildHouse(kansas.transform, Vector3.zero, flying: false);
            var shed = Box("Shed", kansas.transform, new Vector3(14f, 1.5f, 7f), new Vector3(5f, 3f, 4f), "Barn");
            // The prologue's hidden emerald (N-90): behind the barn, where only someone wandering off from the game with Toto would look. Not solid.
            HideEmerald(kansas.transform, new Vector3(15.2f, 0.2f, 10.1f), 0);
            var shedRoof = Box("ShedRoof", shed.transform.parent, new Vector3(14f, 3.2f, 7f), new Vector3(5.4f, 0.4f, 4.4f), "Roof");
            // Henry runs to the barn door (beside it, clear of its swing), opens it and goes in.
            var henryRunTarget = Marker("HenryRunTarget", kansas.transform, new Vector3(13.4f, 0.75f, 4.2f));
            // Then straight through the 1.2 m doorway (x 11.9-13.1, front face z 5): just in front, then inside.
            var henryAtDoor = Marker("HenryAtDoor", kansas.transform, new Vector3(12.55f, 0.75f, 4.5f));
            var henryInShed = Marker("HenryInShed", kansas.transform, new Vector3(12.55f, 0.75f, 6.6f));
            // Henry sits on the doorstep watching the sky; Em washes dishes at the washstand, back to the room.
            // Henry: the Tripo model (ART-191, 1.85 m with his hat) as a story figure (solid kinematic capsule,
            // NavMesh obstacle, Idle/Walk/Run from how fast the director moves him). He stands just right of the
            // door looking out at the sky (no sitting clip yet; standing on the doorstep would block the door).
            // His height comes from the model itself (1.85 m first, 1.78 m once re-delivered), so the root and
            // the capsule follow whatever lands at the path.
            float henryHalf = ModelHalfHeight(k_HenryModelPath);
            var henry = henryHalf > 0f
                ? StoryFigure("Henry", kansas.transform, new Vector3(1.7f, henryHalf, -3.75f), 180f, Color.gray, henryHalf, Color.gray, "Henry/SK_Henry", 1f, out _)
                : Figure("Henry", kansas.transform, new Vector3(0.4f, 0.62f, -3.6f), 180f, "Henry", 0.62f);
            // "Uncle Henry sat upon the doorstep": on a kitchen chair carried out beside the door, when his sitting clips are in.
            Animator henryAnimator = null;
            float henryStandUp = 0f, henryRise = 0f;
            if (henryHalf > 0f)
                henryAnimator = SeatHenry(henry, kansas.transform, out henryStandUp, out henryRise);
            // Em: the Tripo model (ART-192) as a story figure like Henry, height from the model (1.65 m with her
            // bun), solid. At the washstand with her back to the room, her capsule just clear of it (x 2.8).
            float emHalf = ModelHalfHeight(k_EmModelPath);
            var em = emHalf > 0f
                ? StoryFigure("Em", kansas.transform, new Vector3(2.45f, k_FloorTop + emHalf, 0.3f), 90f, Color.gray, emHalf, Color.gray, "Em/SK_Em", 1f, out _)
                : Figure("Em", kansas.transform, new Vector3(2.55f, k_FloorTop + 0.8f, 0.3f), 90f, "Em", 0.8f);
            Animator emAnimator = null;
            float emOpenHatch = 0f, emHatchLift = 0f;
            if (emHalf > 0f)
                emAnimator = RigEm(em, out emOpenHatch, out emHatchLift);

            var stick = BuildStick(kansas.transform, new Vector3(-4.5f, 0.2f, -4.5f));
            var shedDoor = ApplyYardModels(kansas.transform, shed, shedRoof, stick);

            // ---- The house in the air ----
            var flight = new GameObject("FlyingHouse");
            flight.transform.SetParent(environment.transform);
            var flyingHouse = BuildHouse(flight.transform, k_FlightOrigin, flying: true);
            var flightPlayerSpawn = Marker("PlayerSpawn", flight.transform, k_FlightOrigin + new Vector3(-0.6f, k_FloorTop, -1.9f), 0f);
            var flightTotoSpawn = Marker("TotoSpawn", flight.transform, k_FlightOrigin + new Vector3(0.9f, k_FloorTop, 1.0f));
            var runPoints = new[]
            {
                Marker("TotoRun1", flight.transform, k_FlightOrigin + new Vector3(1.6f, k_FloorTop, 1.3f)),
                Marker("TotoRun2", flight.transform, k_FlightOrigin + new Vector3(-0.7f, k_FloorTop, 1.5f)),
                Marker("TotoRun3", flight.transform, k_FlightOrigin + new Vector3(-0.6f, k_FloorTop, -2.0f)),
            };
            foreach (var loose in flyingHouse.Loose)
                loose.gameObject.AddComponent<Floaty>();
            flyingHouse.TrapdoorLid.localRotation = Quaternion.Euler(110f, 0f, 0f);
            var flightTrapdoor = flyingHouse.TrapdoorHole.gameObject.AddComponent<Interactable>();
            flightTrapdoor.Configure(Loc.Get(Loc.UI, "ui_prompt_grab"), InteractionKind.Hold, 1.9f, flyingHouse.LidRenderer, 2.2f);
            flightTrapdoor.enabled = false;
            var flightBed = flyingHouse.BedFocus.gameObject.AddComponent<Interactable>();
            flightBed.Configure(Loc.Get(Loc.UI, "ui_prompt_lie"), InteractionKind.Press, 1.8f, flyingHouse.DorothyBed);
            flightBed.enabled = false;
            var doorShut = Box("DoorShut", flyingHouse.Root, k_FlightOrigin + new Vector3(0f, 1.25f, -3f), new Vector3(1.2f, 2.2f, 0.12f), "Wood");
            if (ModelsAvailable)
                StripRenderer(doorShut);   // the model's closed door shows instead; the collider keeps her in

            if (s_FurnitureTemplate != null)
            {
                Object.DestroyImmediate(s_FurnitureTemplate);
                s_FurnitureTemplate = null;
            }

            // ---- Characters ----
            // Kansas Dorothy (ART-189): the gingham and the sunbonnet come in the Munchkin country.
            // Facing along the yard with the house on her left and the low sun on her right, as in ART-004.
            var player = BuildDorothy(new Vector3(-6f, 0f, -6f), 80f, out var hand, out var glow, out var cameraTarget, CharacterArt.DorothyKansasModelPath);
            var toto = BuildToto(new Vector3(-4.7f, 0f, -5.9f), out var totoMouth, out var totoBark, out var totoUnderBed);
            // A small dog's run in the prologue, not the companions' 6 m/s: 3.5 m/s, which his run cycle
            // (matched to 1.8 m/s, sped up to 2.2x by CompanionAnimator) keeps pace with (user, 2026-10-30:
            // "Toto runs far too fast").
            SetFloat(toto, "m_RunSpeed", 3.5f);
            player.AddComponent<YBR.Audio.Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f);
            // Toto's paw patter clips hold several steps each, so one plays every few strides.
            toto.gameObject.AddComponent<YBR.Audio.Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);

            // ---- Camera ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            var camera = rig.Camera;
            var cameraFx = rig.Fx;
            var playerCam = rig.PlayerCam;
            var look = rig.Look;
            var roomZones = new List<Collider> { BuildRoomZone(house.Root, look), BuildRoomZone(flyingHouse.Root, look) };

            // ---- Post: real colors, pulled to gray if Kansas is gray (ColorGrade.GrayKansas) ----
            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile();
            var grade = volumeGo.AddComponent<ColorGrade>();
            SetBool(grade, "m_TrueColors", ColorGrade.k_ShowTrueColors);
            if (!ColorGrade.GrayKansas)
                camera.clearFlags = CameraClearFlags.Skybox;

            // ---- Systems ----
            var systems = new GameObject("Systems");
            var cursor = systems.AddComponent<CursorController>();
            systems.AddComponent<DebugHotkeys>();
            var windLoopGo = new GameObject("WindLoop");
            windLoopGo.transform.SetParent(systems.transform);
            var windLoop = windLoopGo.AddComponent<AudioSource>();
            windLoop.playOnAwake = false;
            windLoop.clip = AudioArt.Clip("AMB-02");          // the rising wind (AUD-001); WindController sets its level

            // Music, ambience beds and one-shots (SourceArt AUD-001).
            var audioDirector = systems.AddComponent<YBR.Audio.AudioDirector>();
            SetArray(audioDirector, "m_Clips", AudioArt.Clips());
            Set(audioDirector, "m_OutdoorWind", windLoop);
            var wind = systems.AddComponent<WindController>();
            Set(wind, "m_Sun", sun);
            Set(wind, "m_Camera", camera);
            if (!ColorGrade.GrayKansas)
            {
                SetBool(wind, "m_StormLook", true);
                SetFloat(wind, "m_StormSunIntensity", 1.3f);
                BuildStormClouds(wind, environment.transform);
                Set(wind, "m_Grade", grade);
            }
            var dust = BuildDust(player.transform);
            // No storm dust inside the rooms.
            var dustTrigger = dust.trigger;
            dustTrigger.enabled = true;
            foreach (var zone in roomZones)
                dustTrigger.AddCollider(zone);
            dustTrigger.inside = ParticleSystemOverlapAction.Kill;
            dustTrigger.enter = ParticleSystemOverlapAction.Kill;
            dustTrigger.outside = ParticleSystemOverlapAction.Ignore;
            dustTrigger.exit = ParticleSystemOverlapAction.Ignore;
            Set(wind, "m_Dust", dust);
            Set(wind, "m_WindLoop", windLoop);
            Set(wind, "m_Player", player.GetComponent<PlayerController>());

            var hud = BuildHud(player.GetComponent<PlayerInteractor>());
            // The Esc menu (Resume, Settings, Back to the Map) and the event system its buttons need.
            MenuBuilder.BuildPauseMenu(hud, cursor);
            MenuUi.EventSystem();

            // ---- Tornado lift-off cutscene ----
            var tornadoCamGo = new GameObject("TornadoCamera");
            // One place, one way, the whole shot (N-27): far enough back and tipped up enough for the house to start low in the frame and take its time leaving the top.
            tornadoCamGo.transform.SetPositionAndRotation(k_TornadoCamera, Quaternion.Euler(-18f, 47.8f, 0f));
            var tornadoCam = tornadoCamGo.AddComponent<CinemachineCamera>();
            var lens = tornadoCam.Lens;
            lens.FieldOfView = 50f;
            tornadoCam.Lens = lens;
            // No composer, no follow: nothing moves this camera.
            tornadoCamGo.SetActive(false);
            // The earliest version's camera (N-86), as it was: on the ground, turning to the house with little damping, for it is flung fast.
            var earliestCamGo = new GameObject("TornadoCameraEarliest");
            earliestCamGo.transform.position = new Vector3(-11f, 1.5f, -10f);
            var earliestCam = earliestCamGo.AddComponent<CinemachineCamera>();
            earliestCam.LookAt = Marker("CutsceneLookTarget", house.Root, new Vector3(0f, 2f, 0f));
            var earliestLens = earliestCam.Lens;
            earliestLens.FieldOfView = 52f;
            earliestCam.Lens = earliestLens;
            earliestCamGo.AddComponent<CinemachineRotationComposer>().Damping = new Vector2(0.15f, 0.15f);
            earliestCamGo.SetActive(false);

            var funnel = BuildFunnel(kansas.transform);
            var tornado = systems.AddComponent<TornadoCutscene>();
            Set(tornado, "m_House", house.Root);
            Set(tornado, "m_Camera", tornadoCamGo);
            Set(tornado, "m_EarliestCamera", earliestCamGo);
            Set(tornado, "m_Funnel", funnel);
            Set(tornado, "m_CameraFx", cameraFx);
            Set(tornado, "m_Wind", wind);
            // The shaft and its ladder stay in the ground under the house: gone before the shot, whose camera is outside.
            SetArray(tornado, "m_HideDuring", new Object[] { player, toto.gameObject, house.Cellar });
            BuildCyclone(tornado, kansas.transform, house.Root, sun);
            // The cyclone seen, from the storm's coming to the great shot (2026-11-10).
            var twister = BuildTwister(kansas.transform, funnel.GetComponent<ParticleSystemRenderer>().sharedMaterial);
            Set(tornado, "m_Twister", twister);

            var director = systems.AddComponent<Ch0Director>();
            Set(director, "m_Hud", hud);
            Set(director, "m_Cursor", cursor);
            Set(director, "m_Look", look);
            Set(director, "m_PlayerCamera", playerCam);
            Set(director, "m_CameraFx", cameraFx);
            Set(director, "m_Grade", grade);
            Set(director, "m_Wind", wind);
            Set(director, "m_Player", player.GetComponent<PlayerController>());
            Set(director, "m_Interactor", player.GetComponent<PlayerInteractor>());
            // With the model in, the stick is held in her real right hand and leaves it mid-throw.
            // Held by one end: the stick is centred on StickHold, out along the grip from her fist.
            var grip = player.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "StickHold");
            Set(director, "m_Hand", grip != null ? grip : hand);
            var dorothyAnimator = player.transform.Find("Body")?.GetComponent<Animator>();
            if (dorothyAnimator != null)
            {
                Set(director, "m_DorothyAnimator", dorothyAnimator);
                // The prologue's own copy of her controller, with the crouching pick-up added when its clip is in.
                var ch0Controller = Ch0DorothyController(out float grab, out float pickUpLength);
                if (ch0Controller != null)
                {
                    dorothyAnimator.runtimeAnimatorController = ch0Controller;
                    SetFloat(director, "m_PickUpGrab", grab);
                    SetFloat(director, "m_PickUpDuration", pickUpLength);
                }
            }
            Set(director, "m_WarmGlow", glow);
            Set(director, "m_LaughLight", BuildLaughLight(player.transform));
            Set(director, "m_Toto", toto);
            Set(director, "m_TotoBark", totoBark);
            Texture2D[] Art(params string[] names) =>
                names.Select(n => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{n}.png")).ToArray();
            SetArray(director, "m_IntroArt", Art("N_Intro1", "N_Intro2", "N_Intro3"));
            SetArray(director, "m_FlightArt", Art("N_Flight"));
            SetArray(director, "m_EndArt", Art("N_End1", "N_End2"));
            if (toto.TryGetComponent<CompanionAnimator>(out var totoAnim))
                Set(director, "m_TotoAnim", totoAnim);
            Set(director, "m_TotoMouth", totoMouth);
            Set(director, "m_TotoUnderBed", totoUnderBed);
            Set(director, "m_KansasRoot", kansas);
            Set(director, "m_Stick", stick);
            Set(director, "m_StickPickup", stick.GetComponent<Interactable>());
            Set(director, "m_StickGlow", stick.GetComponentInChildren<Light>(true));
            Set(director, "m_Henry", henry);
            if (henryAnimator != null)
            {
                Set(director, "m_HenryAnimator", henryAnimator);
                SetFloat(director, "m_HenryStandUp", henryStandUp);
                SetFloat(director, "m_HenryRise", henryRise);
            }
            Set(director, "m_HenryRunTarget", henryRunTarget);
            Set(director, "m_HenryAtDoor", henryAtDoor);
            Set(director, "m_HenryInShed", henryInShed);
            Set(director, "m_ShedDoor", shedDoor);
            Set(director, "m_Em", em);
            if (emAnimator != null)
            {
                Set(director, "m_EmAnimator", emAnimator);
                SetFloat(director, "m_EmOpenHatch", emOpenHatch);
                SetFloat(director, "m_EmHatchLift", emHatchLift);
            }
            Set(director, "m_TrapdoorHole", house.TrapdoorHole);
            Set(director, "m_TrapdoorLid", house.TrapdoorLid);
            Set(director, "m_CellarLadder", house.Ladder);
            Set(director, "m_UnderBedSpot", house.UnderBedSpot);
            Set(director, "m_Tornado", tornado);
            Set(director, "m_Twister", twister);
            Set(director, "m_FlightRoot", flight);
            Set(director, "m_FlightPlayerSpawn", flightPlayerSpawn);
            Set(director, "m_FlightTotoSpawn", flightTotoSpawn);
            SetArray(director, "m_FlightTotoRunPoints", runPoints);
            Set(director, "m_FlightTrapdoorHole", flyingHouse.TrapdoorHole);
            Set(director, "m_FlightTrapdoorLid", flyingHouse.TrapdoorLid);
            Set(director, "m_FlightLadder", flyingHouse.Ladder);
            Set(director, "m_TotoCling", RigTotoCling(toto.transform));
            Set(director, "m_FlightTrapdoor", flightTrapdoor);
            Set(director, "m_FlightBed", flightBed);
            Set(director, "m_FlightBedBody", flyingHouse.DorothyBed);

            // Chapter 8's homecoming plays on this farm (N-184): Ch8Builder builds it here, off until Chapter 8 asks for it.
            BuildCh8HomeAgain(director, kansas.transform, systems.transform, sun, player, toto.transform,
                new[] { house.Root.gameObject, stick.gameObject, em.gameObject, henry.gameObject, kansas.transform.Find("HenryChair")?.gameObject });

            EditorSceneManager.SaveScene(scene, k_ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_ScenePath);
        }

        // ---------------------------------------------------------------- Camera

        struct CameraRig
        {
            public Camera Camera;
            public CameraFx Fx;
            public CinemachineCamera PlayerCam;
            public CameraLookDriver Look;
        }

        /// <summary>The main camera and the player's third-person orbit camera around <paramref name="cameraTarget"/>.</summary>
        static CameraRig BuildCameraRig(Transform cameraTarget, Vector3 playerPosition)
        {
            var mainCamera = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = mainCamera.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            mainCamera.AddComponent<AudioListener>();
            var brain = mainCamera.AddComponent<CinemachineBrain>();
            // Story cameras cut; nothing blends between cameras.
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            var cameraFx = mainCamera.AddComponent<CameraFx>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            // Leaf edges shimmered with no anti-aliasing (the commander approved FXAA, 2026-10-30; CameraFx sets it too).
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            mainCamera.transform.position = playerPosition + new Vector3(-3f, 2.5f, -3f);

            var playerCamGo = new GameObject("PlayerCamera");
            var playerCam = playerCamGo.AddComponent<CinemachineCamera>();
            playerCam.Follow = cameraTarget;
            playerCam.LookAt = cameraTarget;
            var orbital = playerCamGo.AddComponent<CinemachineOrbitalFollow>();
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = 5.5f;
            orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            var vertical = orbital.VerticalAxis;
            vertical.Range = new Vector2(-15f, 65f);
            vertical.Value = 14f;
            vertical.Center = 14f;
            orbital.VerticalAxis = vertical;
            playerCamGo.AddComponent<CinemachineRotationComposer>();
            // Indoors the camera stays inside the room: the house walls and roof (on the house layer) push
            // it in front of them, so they never need hiding. The ground is on that layer too, so the
            // camera never sinks below it. Furniture does not move the camera.
            var deoccluder = playerCamGo.AddComponent<CinemachineDeoccluder>();
            deoccluder.CollideAgainst = 1 << k_HouseLayer;
            deoccluder.AvoidObstacles.Enabled = true;
            deoccluder.AvoidObstacles.CameraRadius = 0.25f;
            deoccluder.AvoidObstacles.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            // How it gets out from behind walls without snapping in and out on a fast swing: the runtime sets the same (CameraLookDriver.TuneDeoccluder).
            CameraLookDriver.TuneDeoccluder(deoccluder);
            var look = playerCamGo.AddComponent<CameraLookDriver>();
            Set(look, "m_Orbital", orbital);
            return new CameraRig { Camera = camera, Fx = cameraFx, PlayerCam = playerCam, Look = look };
        }

        /// <summary>A trigger filling the house's room that pulls the camera in close and keeps it under the ceiling.</summary>
        static Collider BuildRoomZone(Transform houseRoot, CameraLookDriver look)
        {
            var zone = new GameObject("CameraZone") { layer = k_IgnoreRaycastLayer };
            zone.transform.SetParent(houseRoot, false);
            zone.transform.position = houseRoot.position + new Vector3(0f, 1.3f, 0f);
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(6.8f, 2.6f, 5.8f);
            var radiusZone = zone.AddComponent<CameraRadiusZone>();
            Set(radiusZone, "m_Driver", look);
            SetFloat(radiusZone, "m_Radius", k_IndoorCameraRadius);
            SetFloat(radiusZone, "m_MaxPitch", 30f);
            return trigger;
        }

        // ---------------------------------------------------------------- World

        static void SetupLighting(out Light sun)
        {
            if (!ColorGrade.GrayKansas)
            {
                GoldenLighting(out sun);
                return;
            }
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.52f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.fogColor = new Color(0.68f, 0.68f, 0.66f);
        }

        /// <summary>
        /// The hour before sunset, after ART-004: a warm, low sun from the west along the front of the house, long shadows over the yard, a
        /// deep sky over a glowing horizon. WindController takes it all away as the cyclone comes.
        /// </summary>
        static void GoldenLighting(out Light sun)
        {
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.72f);
            sun.intensity = 2.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            // Low over the prairie to the south-east, raking along the door's wall: long shadows, the gable in mauve shade.
            sunGo.transform.rotation = Quaternion.Euler(10f, -59.5f, 0f);
            RenderSettings.sun = sun;

            const string skyPath = k_MaterialDir + "/Ch0_PrairieSky_Warm.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("YBR/GoldenSky"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.shader = Shader.Find("YBR/GoldenSky");
            sky.SetColor("_SkyTint", Color.white);
            sky.SetFloat("_Exposure", 1f);
            // The storm's own sky, under its clouds (WindController): dark and still coloured, never gray.
            sky.SetFloat("_Storm", 0f);
            sky.SetColor("_StormHorizon", new Color(0.6f, 0.56f, 0.52f));
            sky.SetColor("_StormMiddle", new Color(0.52f, 0.52f, 0.52f));
            sky.SetColor("_StormZenith", new Color(0.45f, 0.45f, 0.46f));
            sky.SetColor("_StormBelow", new Color(0.25f, 0.25f, 0.25f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.58f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.8f, 0.72f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.003f;
            RenderSettings.fogColor = new Color(0.98f, 0.77f, 0.57f);
        }

        /// <summary>The sage bushes' pale leaves in a sun-burnt straw, so they don't glow white in the golden light.</summary>
        static void WarmBush(GameObject bush)
        {
            if (ColorGrade.GrayKansas || bush == null)
                return;
            foreach (var renderer in bush.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || !source.HasProperty("_BaseMap") || source.GetTexture("_BaseMap")?.name != "T_BushKansas")
                        continue;
                    string path = k_MaterialDir + "/Ch0_Bush_Warm.mat";
                    var warm = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (warm == null)
                    {
                        warm = new Material(source);
                        AssetDatabase.CreateAsset(warm, path);
                    }
                    warm.CopyPropertiesFromMaterial(source);
                    warm.SetColor("_BaseColor", new Color(0.82f, 0.66f, 0.42f));
                    EditorUtility.SetDirty(warm);
                    materials[i] = warm;
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>
        /// The storm's sky (N-25, N-70): the whole sky of gray cloud, sheet over sheet, low overhead and out to the horizon, from
        /// the same clouds as every chapter in the storm's colours. WindController brings them in and presses them down. Under
        /// the environment, as the flying house has them too. The house's flight (N-71) stays under them all but the horizon's ring: those of
        /// the ring between the great shot's camera and the flight are left out, so the speck stays in sight. Seen only.
        /// </summary>
        static readonly Vector3 k_TornadoCamera = new(-16.3f, 1.7f, -14.8f);

        static void BuildStormClouds(WindController wind, Transform parent)
        {
            var root = new GameObject("StormClouds").transform;
            root.SetParent(parent, false);
            // The low ring on the horizon only: its overhead clouds would hang 15 m over the yard, in front of the house as it rises.
            var low = OzClouds.Build(root, 29, 300f, 6f, 36);
            foreach (var cloud in low.Cast<Transform>().Where(c => new Vector2(c.localPosition.x, c.localPosition.z).magnitude < 200f).ToList())
                Object.DestroyImmediate(cloud.gameObject);
            OzClouds.Build(root, 3, 270f, 36f, 34);
            OzClouds.Build(root, 11, 170f, 44f, 30);
            OzClouds.Build(root, 17, 90f, 34f, 26);
            int cleared = 0;
            foreach (var cloud in low.GetComponentsInChildren<Renderer>(true))
            {
                var bounds = cloud.bounds;
                bounds.Expand(4f);
                for (float fling = 0f; fling <= 1f; fling += 0.02f)
                {
                    var along = TornadoCutscene.FlightAt(fling) - k_TornadoCamera;
                    if (bounds.IntersectRay(new Ray(k_TornadoCamera, along), out float hit) && hit < along.magnitude)
                    {
                        Object.DestroyImmediate(cloud.gameObject);
                        cleared++;
                        break;
                    }
                }
            }
            Debug.Log($"Storm clouds: {cleared} left out of the house's flight, {root.GetComponentsInChildren<Renderer>(true).Length} stay");

            const string path = k_MaterialDir + "/Ch0_StormCloud.mat";
            var source = root.GetComponentInChildren<Renderer>().sharedMaterial;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(source);
            material.shader = Shader.Find("YBR/StormCloud");
            material.SetColor("_LitColor", new Color(0.76f, 0.76f, 0.75f));
            material.SetColor("_ShadeColor", new Color(0.52f, 0.52f, 0.53f));
            material.SetFloat("_ShadeFloor", 0.18f);
            material.SetFloat("_Brightness", 0.9f);
            material.SetFloat("_Silver", 0.03f);     // no sun behind this: a bright rim drew a ring round every puff
            material.SetFloat("_Opacity", 1f);
            material.SetFloat("_FogScale", 0.12f);
            material.SetVector("_Wind", new Vector4(1.5f, 0f, 0.6f, 0f));
            material.SetFloat("_Morph", 0.16f);
            EditorUtility.SetDirty(material);
            foreach (var cloud in root.GetComponentsInChildren<Renderer>(true))
                cloud.sharedMaterial = material;
            root.gameObject.SetActive(false);
            Set(wind, "m_Clouds", root);
        }

        /// <summary>The hole for the shaft in a ground plane: its own four pieces, same UVs. Its collider keeps the whole plane; the hole's plug is what stops anyone.</summary>
        static void CutCellarHole(GameObject plane)
        {
            var filter = plane.GetComponent<MeshFilter>();
            var source = filter.sharedMesh;
            var world = plane.transform;
            var low = source.bounds.min;
            var high = source.bounds.max;
            // The plane's UVs run straight along its axes: read them off two corners.
            Vector2 cornerLow = Vector2.zero, cornerHigh = Vector2.zero;
            var verts = source.vertices;
            var uvs = source.uv;
            for (int i = 0; i < verts.Length; i++)
            {
                if (Mathf.Approximately(verts[i].x, low.x) && Mathf.Approximately(verts[i].z, low.z))
                    cornerLow = uvs[i];
                if (Mathf.Approximately(verts[i].x, high.x) && Mathf.Approximately(verts[i].z, high.z))
                    cornerHigh = uvs[i];
            }
            float x0 = world.InverseTransformPoint(new Vector3(k_CellarCut.xMin, 0f, 0f)).x, x1 = world.InverseTransformPoint(new Vector3(k_CellarCut.xMax, 0f, 0f)).x;
            float z0 = world.InverseTransformPoint(new Vector3(0f, 0f, k_CellarCut.yMin)).z, z1 = world.InverseTransformPoint(new Vector3(0f, 0f, k_CellarCut.yMax)).z;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Piece(float xa, float xb, float za, float zb)
            {
                int n = vertices.Count;
                foreach (var (x, z) in new[] { (xa, za), (xa, zb), (xb, zb), (xb, za) })
                {
                    vertices.Add(new Vector3(x, 0f, z));
                    uv.Add(new Vector2(Mathf.Lerp(cornerLow.x, cornerHigh.x, Mathf.InverseLerp(low.x, high.x, x)), Mathf.Lerp(cornerLow.y, cornerHigh.y, Mathf.InverseLerp(low.z, high.z, z))));
                }
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            Piece(low.x, x0, low.z, high.z);
            Piece(x1, high.x, low.z, high.z);
            Piece(x0, x1, low.z, z0);
            Piece(x0, x1, z1, high.z);
            var mesh = new Mesh { name = plane.name + "_CellarHole" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        /// <summary>The ground cut for the cellar, x and z: a little wider than the hole.</summary>
        static readonly Rect k_CellarCut = new(-0.34f, -0.64f, 1.28f, 1.28f);

        /// <summary>
        /// The pit under the trap door (N-28), in the air as on the ground: black walls and a black floor that nothing lights, and thin black veils
        /// from below Toto's reach down, so whatever goes down it, the ladder, Em, goes into the dark by degrees. A little space that looks bottomless. Seen only: the hole's plug stops anyone.
        /// </summary>
        static GameObject BuildCellar(Transform parent, Vector3 origin)
        {
            var cellar = new GameObject("Cellar").transform;
            cellar.SetParent(parent);
            cellar.position = origin;
            var black = PitMaterial("Ch0_PitBlack", 1f, BlendMode.One, BlendMode.Zero, 1f, (int)RenderQueue.Geometry);
            var veil = PitMaterial("Ch0_PitVeil", 0.42f, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 0f, (int)RenderQueue.Transparent);
            const float top = k_FloorTop - 0.005f, thick = 0.15f;
            float bottom = k_FloorTop - 1.75f, high = (top + bottom) / 2f, tall = top - bottom;
            float cx = k_CellarCut.center.x, cz = k_CellarCut.center.y, wx = k_CellarCut.width - 0.04f, wz = k_CellarCut.height - 0.04f;
            void Part(string name, Vector3 at, Vector3 size, Material material)
            {
                var part = Box(name, cellar, origin + at, size, "Pit", collider: false).GetComponent<Renderer>();
                part.sharedMaterial = material;
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
                part.lightProbeUsage = LightProbeUsage.Off;
                part.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            Part("Wall_N", new Vector3(cx, high, cz + (wz + thick) / 2f), new Vector3(wx + thick * 2f, tall, thick), black);
            Part("Wall_S", new Vector3(cx, high, cz - (wz + thick) / 2f), new Vector3(wx + thick * 2f, tall, thick), black);
            Part("Wall_E", new Vector3(cx + (wx + thick) / 2f, high, cz), new Vector3(thick, tall, wz), black);
            Part("Wall_W", new Vector3(cx - (wx + thick) / 2f, high, cz), new Vector3(thick, tall, wz), black);
            Part("CellarDark", new Vector3(cx, bottom, cz), new Vector3(wx + thick, 0.02f, wz + thick), black);
            for (int i = 0; i < 7; i++)
                Part("Veil" + i, new Vector3(cx, k_FloorTop - 0.4f - i * 0.14f, cz), new Vector3(wx, 0.001f, wz), veil);
            return cellar.gameObject;
        }

        static Material PitMaterial(string name, float alpha, BlendMode source, BlendMode destination, float depthWrite, int queue)
        {
            // Both houses share these: saved once, not over each other.
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/{name}.mat");
            if (material == null)
                material = SaveMaterial(name, new Material(Shader.Find("YBR/PureBlack")));
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_SrcBlend", (float)source);
            material.SetFloat("_DstBlend", (float)destination);
            material.SetFloat("_ZWrite", depthWrite);
            material.renderQueue = queue;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// What the house has under it when it goes up without any earth (N-29): floorboards and joists over the shell's flat underside, just
        /// below ground level so nothing shows while it stands, and clear of the cellar's cut so nothing shows down the pit. Rough lengths of the house's dark wood. Seen only.
        /// </summary>
        static void BuildUnderfloor(Transform root, Vector3 origin)
        {
            var under = new GameObject("Underfloor").transform;
            under.SetParent(root);
            under.position = origin;
            var wood = AssetDatabase.LoadAssetAtPath<Material>(EnvironmentArt.Folder + "/Materials/M_WoodDark.mat");
            void Board(string name, float x0, float x1, float z, float wide, float y, float deep)
            {
                var board = Box(name, under, origin + new Vector3((x0 + x1) / 2f, y, z), new Vector3(x1 - x0, deep, wide), "Wood", collider: false);
                board.GetComponent<Renderer>().sharedMaterial = wood;
            }
            const float halfX = 3.48f, halfZ = 2.98f, wide = 0.44f, gap = 0.012f;
            int n = Mathf.FloorToInt(2f * halfZ / (wide + gap));
            for (int i = 0; i < n; i++)
            {
                float z = -halfZ + (i + 0.5f) * (wide + gap);
                if (z + wide / 2f > k_CellarCut.yMin && z - wide / 2f < k_CellarCut.yMax)
                {
                    Board("Board" + i + "a", -halfX, k_CellarCut.xMin, z, wide, -0.045f, 0.03f);
                    Board("Board" + i + "b", k_CellarCut.xMax, halfX, z, wide, -0.045f, 0.03f);
                }
                else
                    Board("Board" + i, -halfX, halfX, z, wide, -0.045f, 0.03f);
            }
            foreach (float z in new[] { -2.6f, -1.3f, 1.3f, 2.6f })
                Board("Joist" + z, -halfX, halfX, z, 0.12f, -0.095f, 0.07f);
        }

        /// <summary>
        /// The cellar ladder (SourceArt/blender/build/ladder_build.py; the user asked for this one to be modelled, N-24), a plain
        /// single ladder, upright, against the hinge side of the hole. On the ignored layer, as it moves. Solid where it stands above the floor; below, the hole's plug does it.
        /// </summary>
        static Transform BuildLadder(Transform parent, Vector3 floorCrossing, bool tucked)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.Folder + "/SM_CellarLadder.fbx");
            var ladder = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            ladder.name = "CellarLadder";
            ladder.SetPositionAndRotation(floorCrossing, Quaternion.identity);
            if (tucked)
                ladder.position -= ladder.up * Ch0Director.LadderTuck;
            var material = AssetDatabase.LoadAssetAtPath<Material>(EnvironmentArt.Folder + "/Materials/M_WoodWeathered.mat");
            foreach (var renderer in ladder.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = material;
                renderer.gameObject.layer = 2;
            }
            ladder.gameObject.layer = 2;
            var top = ladder.gameObject.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, 0.24f, 0f);
            top.size = new Vector3(0.5f, 0.48f, 0.06f);
            return ladder;
        }

        /// <summary>Toto's reach for the ladder's rung, on his own forelegs.</summary>
        static LadderCling RigTotoCling(Transform toto)
        {
            var bones = toto.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name) => bones.First(b => b.name == name);
            var cling = toto.gameObject.AddComponent<LadderCling>();
            cling.Configure(Bone("upperarm.L"), Bone("forearm.L"), Bone("frontpaw.L"), Bone("upperarm.R"), Bone("forearm.R"), Bone("frontpaw.R"));
            return cling;
        }

        /// <summary>
        /// The cast of the great shot (TornadoCutscene), all switched off until it plays: the boards,
        /// shingles and clods going round, the earth under the house and the scar it leaves, the lamp in its windows and the
        /// dust at the wall's foot. Seen only, no colliders: nobody can walk here while they exist.
        /// </summary>
        static void BuildCyclone(TornadoCutscene tornado, Transform kansas, Transform house, Light sun)
        {
            var root = new GameObject("Cyclone").transform;
            root.SetParent(kansas);

            MeshFilter SeenOnly(string name, Transform parent, Material material, ShadowCastingMode shadows)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                go.GetComponent<MeshRenderer>().shadowCastingMode = shadows;
                go.SetActive(false);
                return go.AddComponent<MeshFilter>();
            }

            var bounceGo = new GameObject("DustBounce");
            bounceGo.transform.SetParent(root, false);
            bounceGo.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var bounce = bounceGo.AddComponent<Light>();
            bounce.type = LightType.Directional;
            bounce.color = new Color(1f, 0.88f, 0.74f);
            bounce.intensity = 0f;
            bounce.shadows = LightShadows.None;
            bounceGo.SetActive(false);
            Set(tornado, "m_Bounce", bounce);

            // The raw ground it leaves: the prairie's own earth, darker.
            var earth = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/Textures/T_PrairieEarth.png");
            var scarSoil = SaveMaterial("Ch0_SoilScar", new Material(Shader.Find("Universal Render Pipeline/Lit")));
            scarSoil.SetTexture("_BaseMap", earth);
            scarSoil.SetTextureScale("_BaseMap", new Vector2(30f, 30f));
            scarSoil.SetColor("_BaseColor", new Color(0.72f, 0.62f, 0.52f));
            scarSoil.SetFloat("_Smoothness", 0.05f);
            var scar = SeenOnly("HouseScar", root, scarSoil, ShadowCastingMode.Off);
            scar.transform.position = new Vector3(0f, 0.05f, 0f);
            scar.transform.localScale = new Vector3(1f, 0.001f, 1f);
            Set(tornado, "m_Scar", scar);

            // Pieces of the farm: fence rails and boards, shingles. Posed by the cutscene.
            var debris = new GameObject("CycloneDebris").transform;
            debris.SetParent(root);
            void Pieces(int count, string prefix, string material, System.Func<int, Vector3> size)
            {
                for (int i = 0; i < count; i++)
                    Box(prefix + i, debris, Vector3.zero, size(i), material, collider: false);
            }
            Pieces(34, "Board", "Wood", i => new Vector3(0.2f, 0.035f, 1.1f + (i * 7 % 10) * 0.16f));
            Pieces(40, "Shingle", "Roof", i => new Vector3(0.42f, 0.03f, 0.3f));
            Pieces(16, "Rail", "Wood", i => new Vector3(0.1f, 0.1f, 2.4f));
            foreach (Transform piece in debris)
            {
                piece.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                piece.gameObject.isStatic = false;
            }
            debris.gameObject.SetActive(false);
            Set(tornado, "m_Debris", debris);

            // The lamp in the windows, just inside the glass (AddWindowGlass); the cutscene brings it up.
            var lampMaterial = SaveMaterial("Ch0_WindowLamp", new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            lampMaterial.SetColor("_BaseColor", new Color(2.6f, 1.75f, 0.85f));
            var lamps = new List<Object>();
            foreach (var (side, z0, z1, h0, h1) in new[] { (1f, -0.2f, 1.65f, 0.95f, 2.35f), (-1f, -0.3f, 1.55f, 0.95f, 2.35f) })
            {
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                lamp.name = side > 0f ? "WindowLamp_R" : "WindowLamp_L";
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(house, false);
                lamp.transform.localPosition = new Vector3(side * 3.27f, (h0 + h1) / 2f, (z0 + z1) / 2f);
                lamp.transform.localRotation = Quaternion.LookRotation(new Vector3(-side, 0f, 0f));
                lamp.transform.localScale = new Vector3(z1 - z0, h1 - h0, 1f);
                var renderer = lamp.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = lampMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                lamp.SetActive(false);
                lamps.Add(renderer);
            }
            SetArray(tornado, "m_Lamps", lamps.ToArray());
            Set(tornado, "m_Sun", sun);
        }

        /// <summary>The light in Dorothy's laugh: warm motes rising and going out round her. World space, so they stay where the laugh was. Seen only.</summary>
        static ParticleSystem BuildLaughLight(Transform dorothy)
        {
            var go = new GameObject("LaughLight");
            go.transform.SetParent(dorothy, false);
            go.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new Color(2.6f, 1.7f, 0.65f, 1f);
            main.gravityModifier = -0.04f;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.25f;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetColor("_BaseColor", Color.white);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = SaveMaterial("LaughLight", material);
            return particles;
        }

        static void BuildPrairie(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent);
            // On the camera's collision layer too: looking up from low down, the camera slides along
            // the ground instead of dipping under it (the plane is one-sided, so from below it vanishes).
            ground.layer = k_HouseLayer;
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            var groundMat = Mat(ColorGrade.GrayKansas ? "Ground" : "Ground_Warm", new Color(0.46f, 0.41f, 0.3f));
            // Codex's sun-baked prairie earth (ART-073), one tile every 4 m across the 120 m plane.
            var earth = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/Textures/T_PrairieEarth.png");
            if (earth != null)
            {
                groundMat.SetTexture("_BaseMap", earth);
                groundMat.SetTextureScale("_BaseMap", new Vector2(30f, 30f));
                // In the golden evening the baked earth reads pale tan, as in ART-004, not chocolate.
                groundMat.SetColor("_BaseColor", ColorGrade.GrayKansas ? Color.Lerp(new Color(0.46f, 0.41f, 0.3f), Color.white, 0.7f) : new Color(1.2f, 1.17f, 1.1f));
            }
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            CutCellarHole(ground);

            // The same earth on out to the horizon, 600 m across, a hair below the yard's plane. Seen only,
            // no collider: Toto's NavMesh is baked at load from physics colliders, so it stays the yard's size.
            var farGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            farGround.name = "FarGround";
            farGround.transform.SetParent(parent);
            farGround.transform.position = new Vector3(0f, -0.02f, 0f);
            farGround.transform.localScale = new Vector3(60f, 1f, 60f);
            Object.DestroyImmediate(farGround.GetComponent<Collider>());
            // Straw rather than earth: out there the ground between the tufts is more dead grass, and it
            // closes the gaps the sparse far tufts leave.
            var farMat = Mat(ColorGrade.GrayKansas ? "GroundFar" : "GroundFar_Warm", new Color(0.62f, 0.54f, 0.36f));
            if (earth != null)
            {
                farMat.SetTexture("_BaseMap", earth);
                farMat.SetTextureScale("_BaseMap", new Vector2(150f, 150f));
                farMat.SetColor("_BaseColor", ColorGrade.GrayKansas ? Color.Lerp(new Color(0.62f, 0.54f, 0.36f), Color.white, 0.55f) : new Color(1.25f, 1.05f, 0.7f));
            }
            farGround.GetComponent<Renderer>().sharedMaterial = farMat;
            farGround.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            CutCellarHole(farGround);

            BuildPrairieGrass(parent);

            // Invisible ring so the prairie feels endless but has an edge.
            var boundary = new GameObject("Boundary");
            boundary.transform.SetParent(parent);
            const int segments = 24;
            const float radius = 38f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var wall = new GameObject("Wall" + i);
                wall.transform.SetParent(boundary.transform);
                var inward = new Vector3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
                wall.transform.position = -inward * radius + Vector3.up * 2f;
                wall.transform.rotation = Quaternion.LookRotation(inward);
                wall.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * radius / segments + 0.5f, 4f, 0.5f);
            }

            BuildPrairiePlants(parent);

            // A few fence posts to give the yard a shape.
            var fence = new GameObject("Fence");
            fence.transform.SetParent(parent);
            const int fencePosts = 14;
            for (int i = 0; i < fencePosts; i++)
                Box("Post", fence.transform, new Vector3(-12f + i * 2.4f, 0.55f, -12f), new Vector3(0.15f, 1.1f, 0.15f), "Wood");
            // One wall along the whole run, so nobody slips between the rails.
            var fenceWall = fence.AddComponent<BoxCollider>();
            float fenceLength = (fencePosts - 1) * 2.4f;
            fenceWall.center = new Vector3(-12f + fenceLength / 2f, 0.6f, -12f);
            fenceWall.size = new Vector3(fenceLength + 0.15f, 1.2f, 0.2f);
        }

        /// <summary>
        /// The sea of sun-burnt grass to the horizon (PrairieGrass + the OzGrass shader, the prairie atlas
        /// from SourceArt/tools/prairie_atlas.py), after ART-025. Thin in the trodden yard, none under the
        /// house, the barn and the pump; thick where Dorothy can walk (inside the 38 m ring); then bigger,
        /// sparser tufts out to 280 m, where the fog has it. Not solid.
        /// </summary>
        static void BuildPrairieGrass(Transform parent)
        {
            const string atlasPath = EnvironmentArt.Folder + "/Textures/T_PrairieGrassAtlas.png";
            if (AssetImporter.GetAtPath(atlasPath) is not TextureImporter importer)
            {
                Debug.LogWarning($"[YBR] Missing {atlasPath}: run SourceArt/tools/prairie_atlas.py.");
                return;
            }
            if (!importer.alphaIsTransparency || !importer.mipMapsPreserveCoverage || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;      // far tufts keep their body instead of thinning to nothing
                importer.alphaTestReferenceValue = 0.45f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            const string materialPath = k_MaterialDir + "/Ch0_PrairieGrass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("YBR/OzGrass"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = Shader.Find("YBR/OzGrass");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
            material.SetFloat("_FadeStart", 230f);
            material.SetFloat("_FadeEnd", 275f);
            material.SetFloat("_WindStrength", 0.16f);    // the prairie wind is stronger than Oz's breeze
            material.SetFloat("_Translucency", 0.8f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            var field = new GameObject("PrairieGrass").AddComponent<PrairieGrass>();
            field.transform.SetParent(parent);
            PrairieGrass.Ring Ring(float inner, float outer, float density, float scaleIn, float scaleOut, float chunk) =>
                new() { Inner = inner, Outer = outer, Density = density, ScaleInner = scaleIn, ScaleOuter = scaleOut, ChunkSize = chunk, Fade = 12f };
            field.Configure(material,
                new[]
                {
                    // Neighbouring rings overlap by 12 m and cross-fade there, so no edge shows.
                    Ring(0f, 50f, 9f, 1.0f, 1.3f, 12f),
                    Ring(38f, 118f, 1.25f, 2.2f, 3.0f, 24f),
                    Ring(106f, 280f, 0.16f, 3.4f, 4.6f, 40f),
                },
                new[]
                {
                    new Rect(-3.8f, -3.4f, 7.6f, 6.8f),       // the house
                    new Rect(-0.8f, -4.2f, 1.6f, 1f),         // its doorstep
                    new Rect(11.3f, 4.8f, 5.4f, 4.4f),        // the barn
                    new Rect(-7.2f, -0.2f, 3.1f, 3.1f),       // the pump
                },
                new[] { new Vector3(0f, -1f, 6.5f), new Vector3(13.5f, 4f, 3f) });   // the yard, the barn door
        }

        /// <summary>
        /// The prairie's plants (Quaternius' Stylized Nature MegaKit, CC0, recoloured sun-burnt; see
        /// NatureArt): grass in patches out to the horizon, weeds and pebbles between, a few low sage
        /// bushes and stones, and tumbleweeds blowing through. Still no trees: "not a tree nor a house
        /// broke the broad sweep of flat country". The yard around the house and shed is trodden bare.
        /// North of the house the wind blows south, south of it north: the book's two winds meeting.
        /// </summary>
        static void BuildPrairiePlants(Transform parent)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(12);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];
            Vector3 WindAt(Vector3 p) => p.z > 0f ? Vector3.back : Vector3.forward;

            bool Bare(Vector3 p) =>
                (Mathf.Abs(p.x) < 6.5f && Mathf.Abs(p.z) < 6f)                 // the yard round the house
                || (p.x > 10f && p.x < 18.5f && p.z > 3.5f && p.z < 10.5f)     // the barn
                || (p.x > -7.5f && p.x < -3.8f && p.z > -0.5f && p.z < 3.2f)    // the pump
                || (Mathf.Abs(p.z + 12f) < 0.5f && p.x > -12.5f && p.x < 19.5f);  // under the fence

            GameObject Place(string model, Transform parent, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                go.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                return go;
            }

            Vector3 OnPlain(float radius)
            {
                for (int tries = 0; tries < 20; tries++)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    float distance = Mathf.Sqrt(R()) * radius;
                    var p = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                    if (!Bare(p))
                        return p;
                }
                return new Vector3(radius, 0f, 0f);
            }

            // Grass: patches with a few loners between, all swaying, round the yard. The sea of grass
            // round them and on to the horizon is PrairieGrass (BuildPrairieGrass); these paler 3D clumps
            // only break up the trodden yard's edge (further out they read as specks among the cards).
            var grass = new GameObject("Grass").transform;
            grass.SetParent(root);
            string[] farGrasses = { "Grass_Common_Short", "Grass_Common_Tall" };
            void Tuft(Vector3 p)
            {
                if (Bare(p))
                    return;
                float distance = p.magnitude;
                bool far = distance > 22f;
                if (far && R() > Mathf.Lerp(0.6f, 0.3f, (distance - 22f) / 36f))
                    return;
                string model = Pick(far ? farGrasses : NatureArt.Grasses);
                float scale = model.EndsWith("Tall") ? Range(0.28f, 0.42f) : Range(0.32f, 0.5f);
                var tuft = Place(model, grass, p, scale);
                if (tuft != null && p.magnitude < 30f)
                    tuft.AddComponent<WindSway>().Configure(WindAt(p));
            }
            for (int patch = 0; patch < 25; patch++)
            {
                var centre = OnPlain(16f);
                int count = random.Next(5, 14);
                for (int i = 0; i < count; i++)
                    Tuft(centre + new Vector3(Range(-2.6f, 2.6f), 0f, Range(-2.6f, 2.6f)));
            }
            for (int i = 0; i < 60; i++)
                Tuft(OnPlain(16f));

            var ground = new GameObject("GroundCover").transform;
            ground.SetParent(root);
            for (int i = 0; i < 130; i++)
            {
                var p = OnPlain(50f);
                if (p.magnitude > 30f && R() > 0.4f)
                    continue;
                var weed = Place(Pick(NatureArt.Weeds), ground, p, Range(0.3f, 0.55f));
                if (weed != null && p.magnitude < 30f)
                    weed.AddComponent<WindSway>().Configure(WindAt(p));
            }
            // Colliders: pebbles (a few cm high) are walked over; stones and bushes are solid, so they
            // block Dorothy and carve Toto's NavMesh. Grass and weeds never collide.
            for (int i = 0; i < 220; i++)
                Place(Pick(NatureArt.Stones), ground, OnPlain(45f), Range(0.4f, 0.9f));
            for (int i = 0; i < 14; i++)
            {
                var rock = Place(Pick(NatureArt.Rocks), ground, OnPlain(45f), Range(0.12f, 0.25f));
                if (rock == null)
                    continue;
                foreach (var filter in rock.GetComponentsInChildren<MeshFilter>())
                    filter.gameObject.AddComponent<MeshCollider>().convex = true;
            }
            for (int i = 0; i < 40; i++)
            {
                var bush = Place(NatureArt.Bush, ground, OnPlain(55f), Range(0.28f, 0.45f));
                WarmBush(bush);
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }

            // Tumbleweeds: the pack has none, so a bush in tumbleweed colours stands in for now.
            var tumbleweedMaterial = NatureArt.TumbleweedMaterial();
            for (int i = 0; i < 7; i++)
            {
                var p = OnPlain(40f);
                if (p.magnitude < 9f)
                    p = p.normalized * 12f;
                var weed = new GameObject("Tumbleweed");
                weed.transform.SetParent(root);
                weed.transform.position = p;
                var spin = new GameObject("Spin").transform;
                spin.SetParent(weed.transform, false);
                var model = Place(NatureArt.Bush, spin, p, Range(0.24f, 0.32f));
                if (model == null)
                    continue;
                var renderers = model.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                    r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, _ => tumbleweedMaterial);
                }
                model.transform.position -= bounds.center - p;      // centre it on the spin pivot
                weed.AddComponent<Tumbleweed>().Configure(spin, WindAt(p), bounds.extents.y);
            }
        }

        /// <summary>An upright capsule on a placed model, its width a share of the model's footprint (a bush is airy at the edges).</summary>
        /// <summary>For CompanionChecks: what a tree's collider will be once its scene is rebuilt, as a share of what it is.</summary>
        internal static float TreeSolidGrowth(string treeName) => Forest.SolidGrowth(treeName);

        /// <summary>
        /// A rock made solid (the companions check found these with none), then moved straight off any road its collider
        /// would come within half a metre of the bricks.
        /// </summary>
        static void SolidRock(GameObject rock, Vector2[][] roads, System.Func<float, float, float> ground)
        {
            AddBoundsCapsule(rock, 0.9f);
            var capsule = rock.GetComponent<CapsuleCollider>();
            if (capsule == null)
                return;
            float need = Forest.RoadHalfWidth + Forest.RoadClear + capsule.radius * rock.transform.lossyScale.x;
            var at = new Vector2(rock.transform.position.x, rock.transform.position.z);
            float FromRoads(Vector2 p)
            {
                float best = float.MaxValue;
                foreach (var road in roads)
                    if (road != null && road.Length > 1)
                        best = Mathf.Min(best, OzLand.DistanceToPolyline(p, road, out _));
                return best;
            }
            float off = FromRoads(at);
            if (off >= need)
                return;
            var away = new Vector2(FromRoads(at + Vector2.right * 0.1f) - off, FromRoads(at + Vector2.up * 0.1f) - off);
            if (away.sqrMagnitude < 1e-6f)
                return;
            var moved = at + away.normalized * (need - off);
            rock.transform.position += new Vector3(moved.x - at.x, ground(moved.x, moved.y) - ground(at.x, at.y), moved.y - at.y);
        }

        static void AddBoundsCapsule(GameObject model, float widthShare)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            var capsule = model.AddComponent<CapsuleCollider>();
            var scale = model.transform.lossyScale.x;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * widthShare;
            capsule.radius = radius / scale;
            capsule.height = Mathf.Max(bounds.size.y, radius * 2f) / scale;
            capsule.center = model.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y + bounds.size.y / 2f, bounds.center.z));
        }

        static HouseParts BuildHouse(Transform parent, Vector3 origin, bool flying)
        {
            var parts = new HouseParts { Loose = new List<Transform>(), Roof = new List<Renderer>(), Walls = new List<Renderer>() };
            var root = new GameObject(flying ? "HouseInTheAir" : "House").transform;
            root.SetParent(parent);
            root.position = origin;
            parts.Root = root;

            Vector3 P(float x, float y, float z) => origin + new Vector3(x, y, z);

            // Layout follows the approved interior plan (SourceArt ART-022 v2, STYLE_GUIDE "小屋结构"):
            // door centered on the front long wall (z = -3), a window in each gable wall (x = ±3.5),
            // the trap door in the middle of the floor, and the two beds in opposite corners.
            // Floor in four pieces around the trap door hole.
            const float hx = 0.3f, hz = 0f, half = 0.5f;
            Box("Floor_L", root, P((-3.4f + hx - half) / 2f, k_FloorTop / 2f, 0f), new Vector3(hx - half + 3.4f, k_FloorTop, 5.8f), "Floor");
            Box("Floor_R", root, P((hx + half + 3.4f) / 2f, k_FloorTop / 2f, 0f), new Vector3(3.4f - hx - half, k_FloorTop, 5.8f), "Floor");
            Box("Floor_F", root, P(hx, k_FloorTop / 2f, (-2.9f + hz - half) / 2f), new Vector3(1f, k_FloorTop, hz - half + 2.9f), "Floor");
            Box("Floor_B", root, P(hx, k_FloorTop / 2f, (hz + half + 2.9f) / 2f), new Vector3(1f, k_FloorTop, 2.9f - hz - half), "Floor");

            // Invisible plug so nobody walks into the hole; the story moves people through it by script.
            var hole = new GameObject("TrapdoorHole").transform;
            hole.SetParent(root);
            hole.position = P(hx, k_FloorTop, hz);
            var plug = new GameObject("Plug");
            plug.transform.SetParent(hole, false);
            plug.transform.localPosition = new Vector3(0f, -k_FloorTop / 2f, 0f);
            plug.AddComponent<BoxCollider>().size = new Vector3(1f, k_FloorTop, 1f);
            parts.TrapdoorHole = hole;

            var hinge = new GameObject("TrapdoorHinge").transform;
            hinge.SetParent(root);
            hinge.position = P(hx, k_FloorTop, hz + half);
            var lid = Box("TrapdoorLid", hinge, Vector3.zero, new Vector3(1f, 0.05f, 1f), "Wood", collider: false);
            lid.transform.localPosition = new Vector3(0f, 0.025f, -half);
            parts.TrapdoorLid = hinge;
            parts.LidRenderer = lid.GetComponent<Renderer>();

            // The ladder and the black pit under it, in the air too: the user wants a hole that looks bottomless, not a view of the storm.
            parts.Ladder = BuildLadder(flying ? root : parent, P(hx, k_FloorTop, hz + 0.42f), tucked: !flying);
            parts.Cellar = BuildCellar(flying ? root : parent, origin);
            if (!flying)
            {
                parts.Ladder.SetParent(parts.Cellar.transform, true);
                BuildUnderfloor(root, origin);
            }

            // Walls with a door gap centered in the front wall.
            const float wallHeight = 2.6f;
            AddHousePart(parts.Walls, Box("Wall_Back", root, P(0f, wallHeight / 2f, 3f), new Vector3(7.2f, wallHeight, 0.2f), "House"));
            AddHousePart(parts.Walls, Box("Wall_Left", root, P(-3.5f, wallHeight / 2f, 0f), new Vector3(0.2f, wallHeight, 6f), "House"));
            AddHousePart(parts.Walls, Box("Wall_Right", root, P(3.5f, wallHeight / 2f, 0f), new Vector3(0.2f, wallHeight, 6f), "House"));
            AddHousePart(parts.Walls, Box("Wall_Front_L", root, P(-2.1f, wallHeight / 2f, -3f), new Vector3(3f, wallHeight, 0.2f), "House"));
            AddHousePart(parts.Walls, Box("Wall_Front_R", root, P(2.1f, wallHeight / 2f, -3f), new Vector3(3f, wallHeight, 0.2f), "House"));
            AddHousePart(parts.Walls, Box("Lintel", root, P(0f, 2.5f, -3f), new Vector3(1.2f, 0.2f, 0.2f), "House"));
            AddHousePart(parts.Walls, Box("Window_L", root, P(-3.41f, 1.5f, 0.3f), new Vector3(0.02f, 0.8f, 1f), "Window", collider: false));
            AddHousePart(parts.Walls, Box("Window_R", root, P(3.41f, 1.5f, 0.3f), new Vector3(0.02f, 0.8f, 1f), "Window", collider: false));

            // Ridge runs parallel to the door wall, so the gables are the left and right walls.
            var roofFront = Box("Roof_Front", root, P(0f, 3.25f, -1.6f), new Vector3(7.6f, 0.15f, 3.7f), "Roof");
            roofFront.transform.rotation = Quaternion.Euler(-28f, 0f, 0f);
            AddHousePart(parts.Roof, roofFront);
            var roofBack = Box("Roof_Back", root, P(0f, 3.25f, 1.6f), new Vector3(7.6f, 0.15f, 3.7f), "Roof");
            roofBack.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            AddHousePart(parts.Roof, roofBack);
            if (!flying)
            {
                Box("Doorstep", root, P(0f, 0.06f, -3.45f), new Vector3(1.4f, 0.12f, 0.6f), "Wood");
                // Tripo's doorstep (0.25 to 0.32 m, tripo_house_shell.py keeps it whole): solid at its height, so feet stay on top of it.
                Box("DoorstepTop", root, P(0f, 0.135f, -3.365f), new Vector3(1.4f, 0.27f, 0.53f), "Wood", visible: false);
            }

            // Furniture from the book: a rusty stove, a cupboard for the dishes, a table, chairs, two beds.
            Box("Stove", root, P(2.75f, k_FloorTop + 0.5f, 2.35f), new Vector3(0.9f, 1f, 0.8f), "Stove");
            Box("Stovepipe", root, P(2.9f, k_FloorTop + 1.8f, 2.55f), new Vector3(0.18f, 1.6f, 0.18f), "Stove", collider: false);
            Box("Cupboard", root, P(0.3f, k_FloorTop + 0.9f, 2.7f), new Vector3(1.4f, 1.8f, 0.45f), "Wood");
            Box("Washstand", root, P(3.05f, k_FloorTop + 0.45f, 0.3f), new Vector3(0.5f, 0.9f, 0.9f), "Wood");
            Box("Table", root, P(-1.8f, k_FloorTop + 0.38f, -0.3f), new Vector3(1f, 0.08f, 1.4f), "Table");
            Box("TableLegs", root, P(-1.8f, k_FloorTop + 0.17f, -0.3f), new Vector3(0.85f, 0.34f, 1.25f), "Table");

            var chairPositions = new[] { new Vector3(-1.8f, 0f, 0.75f), new Vector3(-1.8f, 0f, -1.35f), new Vector3(-2.6f, 0f, -0.3f), new Vector3(-1f, 0f, -0.3f) };
            for (int i = 0; i < chairPositions.Length; i++)
            {
                var c = chairPositions[i];
                var chair = Box("Chair_" + i, root, P(c.x, k_FloorTop + 0.25f, c.z), new Vector3(0.45f, 0.5f, 0.45f), "Wood", collider: !flying);
                if (flying)
                    parts.Loose.Add(chair.transform);
            }
            var bucket = Box("Bucket", root, P(1.6f, k_FloorTop + 0.2f, 2.5f), new Vector3(0.35f, 0.4f, 0.35f), "Stove", collider: !flying);
            if (flying)
                parts.Loose.Add(bucket.transform);

            // Henry and Em's bed in the back-left corner.
            Box("Bed_Em", root, P(-2.35f, k_FloorTop + 0.55f, 2.2f), new Vector3(2f, 0.25f, 1.35f), "Bed");
            Box("BedLegs_Em", root, P(-2.35f, k_FloorTop + 0.22f, 2.2f), new Vector3(1.9f, 0.44f, 1.25f), "Wood", collider: false);
            Box("BedBlock_Em", root, P(-2.35f, k_FloorTop + 0.3f, 2.2f), new Vector3(1.8f, 0.6f, 1.2f), null, collider: true, visible: false);

            // Dorothy's small bed along the right wall near the door, raised 0.56 m so Toto can hide right
            // under it: only the bed top collides (the player can't walk through it), the space below stays
            // open on Toto's NavMesh (agent height 0.5).
            var bed = Box("Bed_Dorothy", root, P(2.9f, k_FloorTop + 0.73f, -1.95f), new Vector3(1f, 0.34f, 1.9f), "Bed");
            Box("BedLegs_Dorothy", root, P(2.9f, k_FloorTop + 0.28f, -1.95f), new Vector3(0.9f, 0.56f, 1.8f), "Wood", collider: false);
            parts.DorothyBed = bed.GetComponent<Renderer>();
            parts.UnderBedSpot = Marker("UnderBedSpot", root, P(2.8f, k_FloorTop, -1.95f));
            parts.BedFocus = Marker("BedFocus", root, P(2.2f, k_FloorTop + 0.6f, -1.95f));

            var lamp = new GameObject("RoomLight").AddComponent<Light>();
            lamp.transform.SetParent(root);
            lamp.transform.position = P(0f, 2.2f, 0f);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = ColorGrade.GrayKansas ? (flying ? 0.8f : 1.2f) : (flying ? 2.6f : 2.4f);
            lamp.color = new Color(1f, 0.93f, 0.82f);

            return ApplyModels(parts, flying);
        }

        // ---------------------------------------------------------------- Blender models

        static GameObject s_FurnitureTemplate;

        static bool ModelsAvailable =>
            AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.HousePath) != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.FurniturePath) != null;

        static readonly string[] k_GrayboxFurniture =
        {
            "Stove", "Stovepipe", "Cupboard", "Washstand", "Table", "TableLegs", "Bucket",
            "Bed_Em", "BedLegs_Em", "BedLegs_Dorothy",     // Bed_Dorothy keeps its collider: the bed top Toto hides under
        };

        /// <summary>
        /// Swaps the graybox look for the Blender models (SourceArt/blender/build/*.py) when they exist.
        /// Graybox colliders stay, so walking, NavMesh and the cutaway behave exactly as before.
        /// </summary>
        static HouseParts ApplyModels(HouseParts parts, bool flying)
        {
            if (!ModelsAvailable)
                return parts;

            var root = parts.Root;
            var origin = root.position;

            // Graybox furniture goes away entirely; the shell keeps its colliders but loses its renderers.
            foreach (var child in root.Cast<Transform>().ToList())
            {
                if (k_GrayboxFurniture.Contains(child.name) || child.name.StartsWith("Chair_"))
                    Object.DestroyImmediate(child.gameObject);
                else if (child.name != "CellarLadder" && child.name != "Cellar" && child.name != "Underfloor")
                    StripRenderer(child.gameObject);
            }

            var house = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.HousePath), root);
            // Unpacked: the trap door lid is moved onto the graybox hinge, which a prefab instance forbids.
            PrefabUtility.UnpackPrefabInstance(house, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            house.name = "HouseModel";
            house.transform.localPosition = Vector3.zero;
            parts.Walls = new List<Renderer>();
            parts.Roof = new List<Renderer>();
            foreach (var renderer in house.GetComponentsInChildren<MeshRenderer>())
            {
                // The door cuts away with the front wall; open, it stands right where the indoor camera sits.
                if (renderer.name.StartsWith("HS_Wall_") || renderer.name == "HS_Door")
                {
                    renderer.gameObject.layer = k_HouseLayer;
                    parts.Walls.Add(renderer);
                }
                else if (renderer.name == "HS_Roof")
                {
                    renderer.gameObject.layer = k_HouseLayer;
                    parts.Roof.Add(renderer);
                }
            }

            ApplyHouseExterior(root, parts);

            // Kansas: the door stands open outward, flat against the front wall, so it never blocks the room view.
            // In the air it stays shut.
            var door = house.transform.Find("HS_Door");
            // The leaf to the opening's real size, one door for every house (docs/reviews/door-fit-20261103): the model's
            // was 1.17 m in the 1.2 m hole, a 3 cm slit down the latch side (the user, 2026-10-30 and 2026-11-03).
            var modelled = door.GetComponent<MeshFilter>().sharedMesh.bounds;
            door.localScale = new Vector3(k_DoorLeafWidth / modelled.max.x, k_DoorLeafHeight / modelled.max.y, 1f);
            door.localPosition += Vector3.down * 0.008f;
            SealDoorway(root);
            if (!flying)
                door.localRotation = Quaternion.Euler(0f, 100f, 0f);
            AddDoorFaces(door);
            parts.Door = door;
            // The door leaf is solid however it stands (open, Dorothy walks round it, not through it). On
            // its own child on the ignored layer, so the camera, which keeps off the house layer, isn't
            // pushed about by it and the NavMesh isn't baked round it.
            var leaf = door.GetComponent<MeshFilter>().sharedMesh.bounds;
            var leafCollider = new GameObject("DoorLeafCollider") { layer = k_IgnoreRaycastLayer };
            leafCollider.transform.SetParent(door, false);
            var leafBox = leafCollider.AddComponent<BoxCollider>();
            leafBox.center = leaf.center;
            leafBox.size = leaf.size;
            // Toto's NavMesh is baked without the ignored layer, so he would trot through the leaf: a carving
            // obstacle of the same box cuts it out of his mesh, open or shut, and follows the door as it swings
            // (door-navmesh-audit-20261030).
            var leafCarve = leafCollider.AddComponent<NavMeshObstacle>();
            leafCarve.shape = NavMeshObstacleShape.Box;
            leafCarve.center = leaf.center;
            leafCarve.size = leaf.size;
            leafCarve.carving = true;
            leafCarve.carveOnlyStationary = false;

            // The trap door lid rides on the graybox hinge, which the director rotates.
            var trap = house.transform.Find("HS_Trapdoor");
            trap.SetParent(parts.TrapdoorLid, true);
            Object.DestroyImmediate(parts.LidRenderer.gameObject);
            parts.LidRenderer = trap.GetComponent<Renderer>();

            if (s_FurnitureTemplate == null)
            {
                s_FurnitureTemplate = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.FurniturePath));
                s_FurnitureTemplate.SetActive(false);
            }

            GameObject Piece(string name, float x, float y, float z, float yaw, bool collider)
            {
                var piece = Object.Instantiate(s_FurnitureTemplate.transform.Find(name).gameObject, root);
                piece.name = name;
                piece.SetActive(true);
                piece.transform.SetPositionAndRotation(origin + new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
                if (collider)
                    piece.AddComponent<BoxCollider>();
                return piece;
            }

            const float f = k_FloorTop;
            Piece("PR_Stove", 2.75f, f, 2.4f, 0f, true);
            Piece("PR_Cupboard", 0.3f, f, 2.67f, 0f, true);
            Piece("PR_Washstand", 3.1f, f, 0.3f, 0f, true);
            Piece("PR_Table", -1.8f, f, -0.3f, 0f, true);
            Piece("PR_OilLamp", -1.8f, f + 0.75f, 0.05f, 0f, false);
            Piece("PR_Bed_Em", -2.35f, f, 2.2f, 0f, false);
            parts.DorothyBed = Piece("PR_Bed_Dorothy", 2.9f, f, -1.95f, 0f, false).GetComponent<Renderer>();

            // Facing the table; in the flying house they drift, so no colliders there.
            var chairs = new[] { (-1.8f, 0.75f, 0f), (-1.8f, -1.35f, 180f), (-2.6f, -0.3f, -90f), (-1f, -0.3f, 90f) };
            parts.Loose = new List<Transform>();
            foreach (var (x, z, yaw) in chairs)
            {
                var chair = Piece("PR_Chair", x, f, z, yaw, !flying);
                if (flying)
                    parts.Loose.Add(chair.transform);
            }
            var bucket = Piece("PR_Bucket", 1.6f, f, 2.55f, 0f, !flying);
            if (flying)
                parts.Loose.Add(bucket.transform);

            return parts;
        }

        const string k_HouseExteriorPath = EnvironmentArt.Folder + "/SM_HouseExterior.fbx";
        const string k_HenryModelPath = "Assets/_Project/Art/Characters/Henry/SK_Henry.fbx";
        const string k_EmModelPath = "Assets/_Project/Art/Characters/Em/SK_Em.fbx";

        const string k_EmAnimations = "Assets/_Project/Art/Characters/Em/Animations";
        const string k_Ch0EmControllerPath = "Assets/_Project/Art/Graybox/Ch0_Em.controller";
        // The trap door is in the floor, so Em kneels and pulls it up with Dorothy's kneeling "Pull Plant"
        // (A_Dorothy_PickUpGround2, 3.47 s), at 1.25x. A_Em_OpenHatch ("Opening A Lid") lifts at waist
        // height, her hand never below 0.65 m: a chest lid, not a floor hatch.
        const string k_EmHatchClip = CharacterArt.DorothyFolder + "/Animations/A_Dorothy_PickUpGround2.fbx";
        const float k_EmHatchRate = 1.25f;

        /// <summary>
        /// Em's own controller (the prologue's, rebuilt each build): WashIdle to start (Mixamo "Looking Down":
        /// head bowed over the basin, her back to the room), OpenHatch (kneeling pull, k_EmHatchClip), ClimbDown (Mixamo has only
        /// climbing up, so the director runs it backwards) and the shared
        /// Idle/Walk/Run, which the director plays by name. Out: how long the hatch-opening takes at that
        /// speed and when her hands start lifting (her right hand lowest: she has hold of the handle).
        /// Null (she stands and sinks as before) when the clips are not in.
        /// </summary>
        static Animator RigEm(Transform em, out float openHatch, out float hatchLift)
        {
            openHatch = hatchLift = 0f;
            AnimationClip Clip(string file) => AssetDatabase.LoadAllAssetsAtPath($"{k_EmAnimations}/{file}.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var wash = Clip("A_Em_WashIdle");
            var hatch = AssetDatabase.LoadAllAssetsAtPath(k_EmHatchClip).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var climb = Clip("A_Em_ClimbDown");
            var animator = em.GetComponentInChildren<Animator>();
            if (wash == null || hatch == null || climb == null || animator == null)
                return null;

            AnimationClip Shared(string file, string name) => AssetDatabase.LoadAllAssetsAtPath($"{CharacterArt.DorothyFolder}/Animations/{file}.fbx")
                .OfType<AnimationClip>().First(c => c.name == name);
            var controller = Locomotion(k_Ch0EmControllerPath, Shared("A_Dorothy_Idle", "Idle"), Shared("A_Dorothy_Walk", "Walk"), Shared("A_Dorothy_Run", "Run"));
            var machine = controller.layers[0].stateMachine;
            var washing = machine.AddState("WashIdle");
            washing.motion = wash;
            var opening = machine.AddState("OpenHatch");
            opening.motion = hatch;
            opening.speed = k_EmHatchRate;
            // The director runs this one by hand, backwards, and moves her down a flight each time it comes round.
            controller.AddParameter("ClimbTime", AnimatorControllerParameterType.Float);
            var down = machine.AddState("ClimbDown");
            down.motion = climb;
            down.timeParameterActive = true;
            down.timeParameter = "ClimbTime";
            machine.defaultState = washing;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            animator.runtimeAnimatorController = controller;

            var model = PrefabUtility.GetCorrespondingObjectFromSource(animator.gameObject);
            FitLocomotion(controller, model);
            AssetDatabase.SaveAssets();
            openHatch = hatch.length / k_EmHatchRate;
            hatchLift = LowestRightHandTime(hatch, model) / k_EmHatchRate;
            return animator;
        }

        const string k_HenryAnimations = "Assets/_Project/Art/Characters/Henry/Animations";
        const string k_Ch0HenryControllerPath = "Assets/_Project/Art/Graybox/Ch0_Henry.controller";

        /// <summary>
        /// Henry sits by the door until the cyclone (A_Henry_SitIdle, Mixamo "Sitting Idle": hips 0.54 m up,
        /// feet flat 0.33 m ahead, so a seat about 0.45 m high). The doorstep is 0.12 m, too low for that,
        /// so he sits on one of the kitchen chairs (PR_Chair, seat 0.45-0.47 m) set out right of the door,
        /// facing the prairie, clear of the doorway. His own controller (the prologue's, rebuilt each
        /// build): SitIdle to start, StandUp (A_Henry_StandUp) and the shared Idle/Walk/Run, which the
        /// director plays by name. Seated, his capsule is short and reaches forward over his knees.
        /// Returns his Animator, or null (he stands) when the clips are not in.
        /// </summary>
        static Animator SeatHenry(Transform henry, Transform kansas, out float standUp, out float rise)
        {
            standUp = rise = 0f;
            AnimationClip Clip(string file) => AssetDatabase.LoadAllAssetsAtPath($"{k_HenryAnimations}/{file}.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var sit = Clip("A_Henry_SitIdle");
            var stand = Clip("A_Henry_StandUp");
            var animator = henry.GetComponentInChildren<Animator>();
            if (sit == null || stand == null || animator == null)
                return null;

            AnimationClip Shared(string file, string name) => AssetDatabase.LoadAllAssetsAtPath($"{CharacterArt.DorothyFolder}/Animations/{file}.fbx")
                .OfType<AnimationClip>().First(c => c.name == name);
            var controller = Locomotion(k_Ch0HenryControllerPath, Shared("A_Dorothy_Idle", "Idle"), Shared("A_Dorothy_Walk", "Walk"), Shared("A_Dorothy_Run", "Run"));
            var machine = controller.layers[0].stateMachine;
            var seated = machine.AddState("SitIdle");
            seated.motion = sit;
            machine.AddState("StandUp").motion = stand;
            machine.defaultState = seated;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            animator.runtimeAnimatorController = controller;

            // How far forward his hips travel standing up (the root steps that far when the clip hands over).
            var model = PrefabUtility.GetCorrespondingObjectFromSource(animator.gameObject);
            FitLocomotion(controller, model);
            AssetDatabase.SaveAssets();
            float sitZ = HipsAt(model, sit, 0f).z, upZ = HipsAt(model, stand, stand.length).z;
            rise = Mathf.Max(0f, upZ - sitZ);
            standUp = stand.length;

            var furniture = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.FurniturePath);
            var chairAsset = furniture != null ? furniture.transform.Find("PR_Chair") : null;
            if (chairAsset != null)
            {
                // Under his hips (his root), seat facing the way he does; solid like every chair.
                var chair = Object.Instantiate(chairAsset.gameObject, kansas);
                chair.name = "HenryChair";
                chair.transform.SetPositionAndRotation(new Vector3(henry.position.x, 0f, henry.position.z), henry.rotation * Quaternion.Euler(0f, 180f, 0f));
                chair.AddComponent<BoxCollider>();
            }

            // Seated: a short capsule from the ground to above his hat, reaching forward over his knees.
            float half = henry.position.y;
            const float seatedHeight = 1.3f;
            var seatedCentre = new Vector3(0f, -half + seatedHeight / 2f, 0.15f);
            if (henry.TryGetComponent<CapsuleCollider>(out var capsule))
            {
                capsule.height = seatedHeight;
                capsule.radius = 0.32f;
                capsule.center = seatedCentre;
            }
            if (henry.TryGetComponent<NavMeshObstacle>(out var obstacle))
            {
                obstacle.height = seatedHeight;
                obstacle.center = seatedCentre;
            }
            return animator;
        }

        /// <summary>
        /// Retunes a figure's Locomotion blend (Ch0_Henry / Ch0_Em) for ordinary people's speeds on that
        /// figure's own legs: Walk at Ch0Director.k_WalkSpeed, Run at k_RunSpeed, each played at the rate
        /// that makes its planted foot keep pace with the ground (TravelSpeed on this model), so feet don't
        /// slide. The shared StoryFigure blend (1.1 / 3.0 m/s at 1x) was measured on Dorothy's legs.
        /// </summary>
        static void FitLocomotion(AnimatorController controller, GameObject model)
        {
            var state = controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
            if (state?.motion is not BlendTree tree)
                return;
            var children = tree.children;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].motion is not AnimationClip clip || children[i].threshold <= 0f)
                    continue;
                bool run = clip.name.StartsWith("Run");
                float target = run ? Ch0Director.k_RunSpeed : Ch0Director.k_WalkSpeed;
                float natural = TravelSpeed(model, clip);
                children[i].threshold = target;
                children[i].timeScale = natural > 0.1f ? target / natural : 1f;
            }
            tree.children = children;
            EditorUtility.SetDirty(tree);
        }

        /// <summary>
        /// How fast an in-place walk or run carries this model (m/s at 1x): while a foot is planted (within
        /// 3 cm of its lowest) it slides back under the hips at the travel speed. Both feet, the whole
        /// cycle, sampled every 1/120 s.
        /// </summary>
        static float TravelSpeed(GameObject model, AnimationClip clip)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)Object.Instantiate(model);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = go.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var graph = UnityEngine.Playables.PlayableGraph.Create("stride");
                var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                play.SetApplyFootIK(false);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
                const float dt = 1f / 120f;
                int n = Mathf.CeilToInt(clip.length / dt);
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                var y = new float[2, n + 1];
                var z = new float[2, n + 1];
                for (int i = 0; i <= n; i++)
                {
                    UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(i * dt));
                    graph.Evaluate(0f);
                    float hips = animator.GetBoneTransform(HumanBodyBones.Hips).position.z;
                    for (int f = 0; f < 2; f++)
                    {
                        var p = animator.GetBoneTransform(feet[f]).position;
                        y[f, i] = p.y;
                        z[f, i] = p.z - hips;
                    }
                }
                graph.Destroy();
                double sum = 0;
                int count = 0;
                for (int f = 0; f < 2; f++)
                {
                    float low = float.MaxValue;
                    for (int i = 0; i <= n; i++)
                        low = Mathf.Min(low, y[f, i]);
                    for (int i = 1; i <= n; i++)
                        if (y[f, i] < low + 0.03f && y[f, i - 1] < low + 0.03f)
                        {
                            sum += -(z[f, i] - z[f, i - 1]) / dt;
                            count++;
                        }
                }
                return count > 0 ? (float)(sum / count) : 0f;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>A bone's rotation in model space when a clip poses the model at time t (the model at the origin facing +z).</summary>
        static Quaternion BoneRotationAt(GameObject model, AnimationClip clip, float t, HumanBodyBones bone)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)Object.Instantiate(model);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = go.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var graph = UnityEngine.Playables.PlayableGraph.Create("bone");
                var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
                UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t);
                graph.Evaluate(0f);
                var rotation = animator.GetBoneTransform(bone).rotation;
                graph.Destroy();
                return rotation;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>Where a clip puts a model's hips at time t (model space, the model at the origin facing +z).</summary>
        static Vector3 HipsAt(GameObject model, AnimationClip clip, float t)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)Object.Instantiate(model);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = go.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var graph = UnityEngine.Playables.PlayableGraph.Create("hips");
                var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
                UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t);
                graph.Evaluate(0f);
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                graph.Destroy();
                return hips;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>
        /// Half a rigged model's standing height (its bind-pose skin, hat included), where a story figure's
        /// root sits and how tall its capsule is; 0 if there is no such model.
        /// </summary>
        static float ModelHalfHeight(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                return 0f;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var skin in asset.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var v in skin.sharedMesh.vertices)
                {
                    float y = asset.transform.InverseTransformPoint(skin.transform.TransformPoint(v)).y;
                    min = Mathf.Min(min, y);
                    max = Mathf.Max(max, y);
                }
            return max > min ? (max - min) / 2f : 0f;
        }

        /// <summary>
        /// The Tripo farmhouse shell (ART-187 v2, SM_HouseExterior) over the house parts, at the house's
        /// origin, in Kansas and in the air. Its wall faces (±2.99 m front and back, ±3.47 m gables, measured)
        /// lie inside the HS_ walls' thickness and it covers HS_Roof, so
        /// HouseShellSwap shows the shell while the camera is outdoors and the HS_ walls and roof (the
        /// room's inner faces) while it is in the room. The door leaf, the trap door, the floor and the
        /// windows' glass stay HS_ parts. No collider: the graybox walls and roof keep theirs.
        /// </summary>
        /// <summary>The leaf: from its hinge at x -0.6 to just short of the far jamb, from the floor (0.25 m) to just under the top jamb.</summary>
        const float k_DoorLeafWidth = 1.198f, k_DoorLeafHeight = 1.878f;

        /// <summary>
        /// Lines the doorway so it can't be seen through. Measured straight on (docs/reviews/door-fit-20261103): the Tripo
        /// shell's hole is x +-0.6, y 0.325 to 2.13, but its own posts stand at x +-0.645, and between hole and post it is
        /// painted black, which read as a gap either side of the door. Jambs cover those strips and run back past the leaf,
        /// with a stop on the room side behind each edge, as on a real door; the leaf swings clear of them, out through
        /// the frame. From the room a plain casing, one plank wide, stands over the shell's back where it is painted black beside
        /// the hole (N-87: a black slit either side of the door, and it crept like the trees as she walked). They wear one plank of the door's own wood. No
        /// colliders: the graybox walls keep theirs and the leaf has its own. On the house layer, as the walls are.
        /// </summary>
        static void SealDoorway(Transform root)
        {
            var wood = Mat("DoorJamb", new Color(0.74f, 0.67f, 0.58f));     // light enough beside the posts: darker, in their shade it still read as a gap
            wood.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/T_HouseDoor.png"));
            wood.SetTextureScale("_BaseMap", new Vector2(0.12f, 0.42f));      // a stretch of plank with no iron, no gap and no crack on it
            wood.SetTextureOffset("_BaseMap", new Vector2(0.64f, 0.5f));
            EditorUtility.SetDirty(wood);
            void Part(string name, Vector3 centre, Vector3 size, Material material)
            {
                var part = Box(name, root, root.position + centre, size, "House", collider: false);      // Box takes world space; the flying house is high up
                part.layer = k_HouseLayer;
                part.GetComponent<Renderer>().sharedMaterial = material;
            }
            const float front = -3.14f, back = -2.9f, depth = back - front, mid = (front + back) / 2f;
            foreach (float side in new[] { -1f, 1f })
            {
                Part(side < 0f ? "DoorJambHinge" : "DoorJambLatch", new Vector3(side * 0.624f, 1.2325f, mid), new Vector3(0.048f, 1.815f, depth), wood);
                Part(side < 0f ? "DoorJambStopHinge" : "DoorJambStopLatch", new Vector3(side * 0.5875f, 1.19f, -2.948f), new Vector3(0.025f, 1.88f, 0.036f), wood);
            }
            Part("DoorJambTop", new Vector3(0f, 2.1425f, mid), new Vector3(1.296f, 0.035f, depth), wood);
            Part("DoorJambStopTop", new Vector3(0f, 2.11f, -2.948f), new Vector3(1.2f, 0.03f, 0.036f), wood);
            Part("DoorJambSill", new Vector3(0f, 0.2875f, -3.0685f), new Vector3(1.296f, 0.075f, 0.063f), wood);
            foreach (float side in new[] { -1f, 1f })
                Part(side < 0f ? "DoorCasingHinge" : "DoorCasingLatch", new Vector3(side * 0.695f, 1.195f, -2.93f), new Vector3(0.18f, 1.89f, 0.08f), wood);     // up to the top board, not into it: the same face over the same place flickers
            Part("DoorCasingTop", new Vector3(0f, 2.195f, -2.93f), new Vector3(1.57f, 0.11f, 0.08f), wood);
        }

        /// <summary>
        /// The door leaf wears the door Tripo painted on the house (T_HouseDoor.png, tripo_house_shell.py bake_door), under
        /// the same material as the house, so it weathers and darkens with it: a slab for its thickness and a
        /// painted face each side, hinge straps at the hinge. HS_Door's own mesh, with its 3D latch, stays for its bounds only.
        /// </summary>
        static void AddDoorFaces(Transform door)
        {
            var painted = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/T_HouseDoor.png");
            var house = AssetDatabase.LoadAssetAtPath<Material>(k_MaterialDir + "/Ch0_HouseExterior.mat");
            if (painted == null || house == null)
                return;
            Material Face(string name, Vector2 scale, Vector2 offset)
            {
                string path = k_MaterialDir + "/" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(house);
                    AssetDatabase.CreateAsset(material, path);
                }
                material.CopyPropertiesFromMaterial(house);
                material.SetTexture("_BaseMap", painted);
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
                material.SetTextureScale("_BaseMap", scale);
                material.SetTextureOffset("_BaseMap", offset);
                EditorUtility.SetDirty(material);
                return material;
            }
            var outside = Face("Ch0_DoorLeaf", Vector2.one, Vector2.zero);
            var inside = Face("Ch0_DoorLeafInside", new Vector2(-1f, 1f), Vector2.right);

            var renderer = door.GetComponent<MeshRenderer>();
            var size = door.GetComponent<MeshFilter>().sharedMesh.bounds;
            renderer.enabled = false;
            const float thickness = 0.06f;
            var width = size.size.x;
            var height = size.size.y;
            var centre = new Vector3(size.center.x, size.center.y, 0f);

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "DoorSlab";
            slab.layer = door.gameObject.layer;     // the indoor camera leaves the house layer out
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            slab.transform.SetParent(door, false);
            slab.transform.localPosition = centre;
            slab.transform.localScale = new Vector3(width, height, thickness);
            slab.GetComponent<MeshRenderer>().sharedMaterial = outside;

            foreach (var (name, material, z, turn) in new[] { ("DoorFaceOutside", outside, -1f, 0f), ("DoorFaceInside", inside, 1f, 180f) })
            {
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                face.name = name;
                face.layer = door.gameObject.layer;
                Object.DestroyImmediate(face.GetComponent<Collider>());
                face.transform.SetParent(door, false);
                face.transform.localPosition = centre + new Vector3(0f, 0f, z * (thickness / 2f + 0.002f));
                face.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                face.transform.localScale = new Vector3(width, height, 1f);
                var faceRenderer = face.GetComponent<MeshRenderer>();
                faceRenderer.sharedMaterial = material;
                faceRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// A pane of faint dark glass behind each gable window's glazing bars (the holes are the Tripo window's own
        /// panes, tripo_house_shell.py GABLE_PANES), seen from outside only, so the room shows dimly through it as
        /// through a real window. No collider: the graybox walls keep theirs.
        /// </summary>
        static void AddWindowGlass(Transform shell)
        {
            const string path = k_MaterialDir + "/Ch0_WindowGlass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetColor("_BaseColor", new Color(0.11f, 0.14f, 0.16f, 0.55f));
            material.SetFloat("_Smoothness", 0.9f);
            EditorUtility.SetDirty(material);

            // x of the shell's gable faces (measured, ApplyHouseExterior's summary), well inside and larger than the opening, so its edge stays hidden behind the wall from any angle.
            foreach (var (side, z0, z1, h0, h1) in new[] { (1f, -0.2f, 1.65f, 0.95f, 2.35f), (-1f, -0.3f, 1.55f, 0.95f, 2.35f) })
            {
                var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
                glass.name = side > 0f ? "WindowGlass_R" : "WindowGlass_L";
                Object.DestroyImmediate(glass.GetComponent<Collider>());
                glass.transform.SetParent(shell, false);
                glass.transform.localPosition = new Vector3(side * 3.3f, (h0 + h1) / 2f, (z0 + z1) / 2f);
                glass.transform.localRotation = Quaternion.LookRotation(new Vector3(-side, 0f, 0f));     // its face looks outward
                glass.transform.localScale = new Vector3(z1 - z0, h1 - h0, 1f);
                var renderer = glass.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void ApplyHouseExterior(Transform root, HouseParts parts)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(k_HouseExteriorPath);
            if (asset == null)
                return;
            const string materialPath = k_MaterialDir + "/Ch0_HouseExterior.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/T_HouseExterior_BaseColor.png"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvironmentArt.Folder + "/T_HouseExterior_Normal.png");
            material.SetTexture("_BumpMap", normal);
            if (normal != null)
                material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.12f);      // weathered boards and shingles, dull
            // Both faces: from the yard, through the open door and the windows, the far walls show their
            // planks from behind instead of the sky (the HS_ room walls are hidden while the camera is out).
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);

            var shell = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            shell.name = "HouseExterior";
            shell.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var shellRenderers = shell.GetComponentsInChildren<Renderer>();
            foreach (var r in shellRenderers)
                r.sharedMaterial = material;

            AddWindowGlass(shell.transform);

            var room = parts.Walls.Where(r => r.name.StartsWith("HS_Wall_")).Concat(parts.Roof).ToArray();
            root.gameObject.AddComponent<HouseShellSwap>().Configure(shellRenderers, room,
                new Bounds(new Vector3(0f, 2.15f, 0f), new Vector3(6.8f, 4.3f, 5.8f)));
        }

        /// <summary>
        /// Swaps the yard's graybox look (shed, fence posts, stick) for the Blender models
        /// (SourceArt/blender/build/yard_build.py) and adds the hand pump. Graybox colliders stay.
        /// </summary>
        static Transform ApplyYardModels(Transform kansas, GameObject shed, GameObject shedRoof, Rigidbody stick)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentArt.YardPath);
            if (asset == null)
                return null;
            var template = Object.Instantiate(asset);
            template.SetActive(false);

            GameObject Piece(string name, Transform parent, Vector3 position, float yaw)
            {
                var piece = Object.Instantiate(template.transform.Find(name).gameObject, parent);
                piece.name = name;
                piece.SetActive(true);
                piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                return piece;
            }

            StripRenderer(shed);
            StripRenderer(shedRoof);
            Piece("PR_Shed", kansas, new Vector3(14f, 0f, 7f), 0f);
            // The door is its own piece, hinged on the left jamb (yard_build.py SHED_DOOR_HINGE), closed
            // and solid; the director swings it open for Henry.
            var shedDoor = Piece("PR_ShedDoor", kansas, new Vector3(14f - 2.1f, 0.1f, 7f - 2.06f), 0f);
            shedDoor.AddComponent<BoxCollider>();

            // Each post starts a segment whose rails reach the next post; the last post stands alone.
            var posts = kansas.Find("Fence").Cast<Transform>().ToList();
            for (int i = 0; i < posts.Count; i++)
            {
                StripRenderer(posts[i].gameObject);
                string name = i == posts.Count - 1 ? "PR_FencePost" : i % 2 == 0 ? "PR_FenceA" : "PR_FenceB";
                var p = posts[i].position;
                Piece(name, posts[i].parent, new Vector3(p.x, 0f, p.z), 0f);
            }

            // The pump in the side yard by the west gable (ART-042).
            Piece("PR_Pump", kansas, new Vector3(-5.6f, 0f, 1.4f), 25f).AddComponent<BoxCollider>();

            // The stick keeps its graybox rigidbody and box collider; only the look changes.
            StripRenderer(stick.gameObject);
            var stickModel = Piece("PR_Stick", stick.transform, stick.position, 0f);
            stickModel.transform.localRotation = Quaternion.identity;
            // The graybox box is sized by its scale; undo it so the model keeps its real size.
            var boxScale = stick.transform.localScale;
            stickModel.transform.localScale = new Vector3(1f / boxScale.x, 1f / boxScale.y, 1f / boxScale.z);
            stickModel.layer = k_IgnoreRaycastLayer;
            Set(stick.GetComponent<Interactable>(), "m_Highlight", stickModel.GetComponent<Renderer>());

            Object.DestroyImmediate(template);
            return shedDoor.transform;
        }

        static void StripRenderer(GameObject go)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null)
                return;
            Object.DestroyImmediate(renderer);
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }

        static Rigidbody BuildStick(Transform parent, Vector3 position)
        {
            var stick = Box("Stick", parent, position, new Vector3(0.045f, 0.045f, 0.5f), "Stick");     // smaller (the user, N-69)
            stick.layer = k_IgnoreRaycastLayer;
            var body = stick.AddComponent<Rigidbody>();
            stick.AddComponent<YBR.Audio.ImpactSound>();
            body.mass = 0.3f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var interactable = stick.AddComponent<Interactable>();
            interactable.Configure(Loc.Get(Loc.UI, "ui_prompt_pickup"), InteractionKind.Press, 1.6f, stick.GetComponent<Renderer>());
            interactable.enabled = false;
            // The waiting stick's flash and glow (Ch0Director.StickBeacon): off until then. A light, not a
            // shader glow, so it also warms the grass round it and still reads through the gray grade.
            var glowGo = new GameObject("StickGlow");
            glowGo.transform.SetParent(stick.transform, false);
            glowGo.transform.position = stick.transform.position + Vector3.up * 0.35f;
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.45f);
            glow.range = 1.8f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            return body;
        }

        const string k_Ch0DorothyControllerPath = "Assets/_Project/Art/Graybox/Ch0_Dorothy.controller";
        // Down on one knee from standing and up again (the user, N-69: A_Dorothy_PickUpGround2 has both knees down: 0.03 m, 0.03 m; this one 0.03 m, 0.40 m).
        const string k_PickUpClipPath = CharacterArt.DorothyFolder + "/Animations/A_Dorothy_PickUpGround.fbx";
        const float k_PickUpGrabSeconds = 0.9f;     // her right hand's first reach, its lowest (measured)

        /// <summary>
        /// The prologue's copy of Dorothy's controller (CharacterArt rebuilds the shared one in place, so
        /// this is copied fresh each build) with a crouching pick-up from the ground (Mixamo, ANI-0-6 in
        /// docs/chapters/ch0_asset_needs.md) on a "PickUp" trigger, and the moment her hand reaches the stick.
        /// Null if there is no such clip yet: the scene keeps the shared controller and the stick jumps to her hand.
        /// </summary>
        static RuntimeAnimatorController Ch0DorothyController(out float grab, out float length)
        {
            grab = length = 0f;
            var clip = AssetDatabase.LoadAllAssetsAtPath(k_PickUpClipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (clip == null || AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterArt.DorothyControllerPath) == null)
                return null;
            AssetDatabase.DeleteAsset(k_Ch0DorothyControllerPath);
            AssetDatabase.CopyAsset(CharacterArt.DorothyControllerPath, k_Ch0DorothyControllerPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(k_Ch0DorothyControllerPath);
            var machine = controller.layers[0].stateMachine;
            controller.AddParameter("PickUp", AnimatorControllerParameterType.Trigger);
            var state = machine.AddState("PickUp");
            state.motion = clip;
            // Her other story moves (ANI-0-1..5): the director crossfades to these by name.
            foreach (var move in new[] { "KneelDown", "ReachLoop", "KneelReachDown", "PullUp", "StandUpHolding", "Stumble", "LieDown" })
            {
                var moveClip = AssetDatabase.LoadAllAssetsAtPath($"{CharacterArt.DorothyFolder}/Animations/A_Dorothy_{move}.fbx")
                    .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (moveClip != null)
                    machine.AddState(move).motion = moveClip;
            }
            var into = machine.AddAnyStateTransition(state);
            into.AddCondition(AnimatorConditionMode.If, 0f, "PickUp");
            into.duration = 0.2f;
            into.canTransitionToSelf = false;
            var back = state.AddTransition(machine.defaultState);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.45f;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            grab = k_PickUpGrabSeconds;
            length = clip.length * 0.9f + 0.1f;
            return controller;
        }

        /// <summary>
        /// Seconds into the clip when the right hand is lowest (sampled every 0.05 s), on the given model, else
        /// on the prologue's own Dorothy (Kansas), falling back to the Oz one.
        /// </summary>
        static float LowestRightHandTime(AnimationClip clip, GameObject model = null)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)Object.Instantiate(model
                    ?? AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyKansasModelPath)
                    ?? AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyModelPath));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                var animator = go.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var graph = UnityEngine.Playables.PlayableGraph.Create("pickup");
                var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
                float lowest = float.MaxValue, when = clip.length * 0.4f;
                for (float t = 0f; t <= clip.length; t += 0.05f)
                {
                    UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t);
                    graph.Evaluate(0f);
                    float y = animator.GetBoneTransform(HumanBodyBones.RightHand).position.y;
                    if (y < lowest)
                    {
                        lowest = y;
                        when = t;
                    }
                }
                graph.Destroy();
                return when;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // ---------------------------------------------------------------- Characters

        /// <param name="modelPath">Which Dorothy: the Oz one (SK_Dorothy) unless a chapter asks for another,
        /// as the prologue does for Kansas (SK_DorothyKansas: the faded old frock, no sunbonnet, as in the book).</param>
        static GameObject BuildDorothy(Vector3 position, float yaw, out Transform hand, out Light glow, out Transform cameraTarget, string modelPath = null)
        {
            var root = new GameObject("Dorothy") { tag = "Player", layer = k_IgnoreRaycastLayer };
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var controller = root.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.8f, 0f);
            controller.height = 1.6f;
            controller.radius = 0.28f;
            controller.stepOffset = 0.3f;
            root.AddComponent<PlayerController>();
            root.AddComponent<PlayerInteractor>();

            var model = (modelPath != null ? AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) : null)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyModelPath);
            if (model != null)
            {
                // The Tripo Dorothy (SourceArt/tripo/dorothy), Humanoid, animated from her CharacterController.
                // Kept under the name "Body" for the chapter directors; the skinned mesh is its child.
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                visual.name = "Body";
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterArt.DorothyControllerPath);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                root.AddComponent<HumanoidAnimator>().Configure(animator);
                foreach (var child in visual.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                // A grip in her right palm for things she holds in that hand (the prologue's stick). Her
                // bones carry the rig's centimetre scale (0.0145), so the grip undoes it: what it holds keeps
                // its real size (a held stick used to shrink to 1.5 % and vanish). Placed in the palm, between
                // the wrist and the index knuckle, turned so a held stick (long along the grip's x once
                // HoldStick turns it) lies across the fist, pointing forward from her hanging hand.
                var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand != null)
                {
                    var grip = new GameObject("StickGrip").transform;
                    grip.SetParent(rightHand, false);
                    var knuckle = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
                    grip.position = knuckle != null ? Vector3.Lerp(rightHand.position, knuckle.position, 0.6f) : rightHand.position;
                    // Carried like a child carries a stick: by one end, pointing ahead of her hanging hand, turned
                    // 20 deg out from her side and 15 deg down, so it swings past the outside of her skirt. Held
                    // by its middle across the fist, its ends went through her apron as her arm swung (2026-10-30).
                    // The direction is set for her hand as it hangs in her Idle (the model's bind pose is a T-pose,
                    // and a direction set there swings round with the arm as it comes down): in model space,
                    // ahead turned out and down; then made relative to the hand's Idle rotation.
                    var ahead = Quaternion.AngleAxis(20f, Vector3.up) * Vector3.forward;
                    ahead = Quaternion.AngleAxis(15f, Vector3.Cross(Vector3.up, ahead)) * ahead;
                    var wanted = Quaternion.FromToRotation(Vector3.forward, ahead) * Quaternion.LookRotation(Vector3.left, Vector3.up);
                    var idleClip = AssetDatabase.LoadAllAssetsAtPath($"{CharacterArt.DorothyFolder}/Animations/A_Dorothy_Idle.fbx")
                        .OfType<AnimationClip>().FirstOrDefault(c => c.name == "Idle");
                    if (idleClip != null)
                        grip.localRotation = Quaternion.Inverse(BoneRotationAt(model, idleClip, 0f, HumanBodyBones.RightHand)) * wanted;
                    else
                        grip.rotation = root.transform.rotation * wanted;
                    var boneScale = rightHand.lossyScale;
                    grip.localScale = new Vector3(1f / boneScale.x, 1f / boneScale.y, 1f / boneScale.z);
                    // Where a held stick's middle goes (HoldStick centres it on this): 0.17 m out along the
                    // grip's x, the stick's length, so her fist is 8 cm from its back end.
                    var hold = new GameObject("StickHold").transform;
                    hold.SetParent(grip, false);
                    hold.localPosition = new Vector3(0.17f, 0f, 0f);
                    // The walk turns her wrist as the arm swings, and a stick turning with it crossed her apron
                    // and dipped into the ground: AimedHold keeps that same direction against her body
                    // instead, following only where her fist goes (off while she throws).
                    hold.gameObject.AddComponent<AimedHold>().Configure(grip, root.transform, wanted, 0.17f);
                }
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                body.transform.localScale = new Vector3(0.55f, 0.8f, 0.55f);
                body.GetComponent<Renderer>().sharedMaterial = Mat("Dorothy", new Color(0.35f, 0.5f, 0.82f));
                body.layer = k_IgnoreRaycastLayer;
                Box("Facing", root.transform, Vector3.zero, new Vector3(0.18f, 0.12f, 0.18f), "Skin", collider: false)
                    .transform.localPosition = new Vector3(0f, 1.35f, 0.25f);
            }

            hand = Marker("Hand", root.transform, Vector3.zero);
            hand.localPosition = new Vector3(0.32f, 1f, 0.35f);
            cameraTarget = Marker("CameraTarget", root.transform, Vector3.zero);
            cameraTarget.localPosition = new Vector3(0f, 1.35f, 0f);

            var glowGo = new GameObject("WarmGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 2.3f, 0.2f);
            glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.42f);
            glow.range = 8f;
            glow.intensity = 0f;
            return root;
        }

        static CompanionFollower BuildToto(Vector3 position, out Transform mouth, out Barker barker, out Interactable underBed)
        {
            var root = new GameObject("Toto") { layer = k_IgnoreRaycastLayer };
            root.transform.position = position;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();
            agent.radius = 0.2f;
            agent.height = 0.45f;
            agent.speed = 2.6f;
            agent.acceleration = 24f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 1.2f;
            var follower = root.AddComponent<CompanionFollower>();
            // Solid: Dorothy and the story figures bump into him instead of walking through. Kinematic, as
            // his agent moves him; on the ignored layer, so the NavMesh isn't baked round him.
            var body = root.AddComponent<CapsuleCollider>();
            body.direction = 2;
            body.radius = 0.17f;
            body.height = 0.62f;
            body.center = new Vector3(0f, 0.24f, 0.04f);
            root.AddComponent<Rigidbody>().isKinematic = true;

            Transform bodyRoot;
            Renderer highlight;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.TotoModelPath);
            if (model != null)
            {
                // The rigged Toto (SourceArt/blender/build/toto_tripo.py), animated from his agent.
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                visual.name = "Visual";
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterArt.TotoControllerPath);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                root.AddComponent<CompanionAnimator>().Configure(animator);
                bodyRoot = visual.transform;
                highlight = visual.GetComponentInChildren<SkinnedMeshRenderer>();

                // The mouth rides on the head bone, so a held stick follows every nod and bounce.
                var head = visual.GetComponentsInChildren<Transform>().First(t => t.name == "head");
                mouth = Marker("Mouth", head, Vector3.zero);
                mouth.position = root.transform.TransformPoint(new Vector3(0f, 0.305f, 0.3f));
                mouth.rotation = root.transform.rotation;
            }
            else
            {
                bodyRoot = new GameObject("Visual").transform;
                bodyRoot.SetParent(root.transform, false);
                var torso = Box("Torso", bodyRoot, Vector3.zero, new Vector3(0.3f, 0.26f, 0.5f), "Toto", collider: false);
                torso.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                Box("Head", bodyRoot, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), "Toto", collider: false).transform.localPosition = new Vector3(0f, 0.38f, 0.3f);
                Box("Ear_L", bodyRoot, Vector3.zero, new Vector3(0.06f, 0.1f, 0.04f), "Toto", collider: false).transform.localPosition = new Vector3(-0.08f, 0.52f, 0.28f);
                Box("Ear_R", bodyRoot, Vector3.zero, new Vector3(0.06f, 0.1f, 0.04f), "Toto", collider: false).transform.localPosition = new Vector3(0.08f, 0.52f, 0.28f);
                highlight = torso.GetComponent<Renderer>();
                mouth = Marker("Mouth", root.transform, Vector3.zero);
                mouth.localPosition = new Vector3(0f, 0.32f, 0.45f);
            }
            foreach (var child in bodyRoot.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 3f;
            source.maxDistance = 45f;
            barker = root.AddComponent<Barker>();
            Set(barker, "m_Body", bodyRoot);
            SetArray(barker, "m_Barks", AudioArt.Clips().Where(c => c.name.StartsWith("SFX-07")).ToArray());

            underBed = root.AddComponent<Interactable>();
            underBed.Configure(Loc.Get(Loc.UI, "ui_prompt_reach"), InteractionKind.Hold, 1.9f, highlight, 2f);   // long enough for the last step and the knee: KneelWhileHeld
            underBed.enabled = false;
            return follower;
        }

        static Transform Figure(string name, Transform parent, Vector3 position, float yaw, string material, float halfHeight)
        {
            var figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            figure.name = name;
            Object.DestroyImmediate(figure.GetComponent<Collider>());
            figure.transform.SetParent(parent);
            figure.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            figure.transform.localScale = new Vector3(0.55f, halfHeight, 0.55f);
            figure.GetComponent<Renderer>().sharedMaterial = Mat(material, material == "Henry" ? new Color(0.3f, 0.32f, 0.36f) : new Color(0.46f, 0.42f, 0.5f));
            return figure.transform;
        }

        // ---------------------------------------------------------------- Effects

        static ParticleSystem BuildDust(Transform follow)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(follow, false);
            go.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.startLifetime = 3f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            main.startColor = new Color(0.75f, 0.72f, 0.66f, 1f);
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 0f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 6f, 24f);

            // The book's two winds, north and south, meeting at the house.
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1f, 1f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.3f, 1.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetColor("_BaseColor", new Color(0.75f, 0.72f, 0.66f));
            renderer.sharedMaterial = SaveMaterial("Dust", material);
            particles.Play();
            return particles;
        }

        /// <summary>
        /// The cyclone seen (Twister, YBR/Twister): its three layers made at run time, a skirt of dust at its foot and specks of debris going
        /// round it, all in its own space so they walk with it. Off until the storm brings it down; the great shot stands it round the house.
        /// Seen only, no colliders: it is never near enough to touch until it takes the house, and then nobody walks.
        /// </summary>
        static Twister BuildTwister(Transform parent, Material dust)
        {
            var go = new GameObject("Twister");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Ch0Director.k_TwisterFrom;

            var material = new Material(Shader.Find("YBR/Twister"));
            material.SetColor("_DustColor", new Color(0.3f, 0.27f, 0.24f));
            material.SetColor("_CloudColor", new Color(0.38f, 0.38f, 0.4f));
            material.SetFloat("_FogScale", 0.07f);
            material.renderQueue = (int)RenderQueue.Transparent - 40;

            ParticleSystem Dust(string name, float lifetime, float size, Color color, float rise, float orbit, int max)
            {
                var child = new GameObject(name);
                child.transform.SetParent(go.transform, false);
                child.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var particles = child.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime * 1.3f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = color;
                main.maxParticles = max;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var emission = particles.emission;
                emission.rateOverTime = 0f;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 6f;
                shape.radiusThickness = 0.6f;
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                // Every velocity curve one plain constant: Unity refuses the module when x, y and z differ in mode. The spread comes from the
                // start sizes and lifetimes and the ring's thickness.
                velocity.x = new ParticleSystem.MinMaxCurve(0f);
                velocity.y = new ParticleSystem.MinMaxCurve(0f);
                velocity.z = new ParticleSystem.MinMaxCurve(rise);
                velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f);
                velocity.orbitalY = new ParticleSystem.MinMaxCurve(0f);
                velocity.orbitalZ = new ParticleSystem.MinMaxCurve(orbit);
                velocity.radial = new ParticleSystem.MinMaxCurve(0.4f);
                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                var grow = particles.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.6f));
                var renderer = child.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = dust;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return particles;
            }

            // The skirt: big, slow, low, the prairie's dust. The debris: small dark specks, fast, flung high.
            var skirt = Dust("TwisterSkirt", 3.5f, 7f, new Color(0.45f, 0.38f, 0.3f, 0.32f), 2.5f, 1.1f, 600);
            var debris = Dust("TwisterDebris", 4f, 0.35f, new Color(0.18f, 0.15f, 0.12f, 0.9f), 6f, 1.8f, 300);
            var twister = go.AddComponent<Twister>();
            Set(twister, "m_Material", SaveMaterial("Ch0_Twister", material));
            Set(twister, "m_Skirt", skirt);
            Set(twister, "m_Debris", debris);
            go.SetActive(false);
            return twister;
        }

        /// <summary>A swirling dust column around the house; the house sits where the two winds meet.</summary>
        static ParticleSystem BuildFunnel(Transform parent)
        {
            var go = new GameObject("TornadoFunnel");
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(5f, 12f);
            main.startColor = ColorGrade.GrayKansas ? new Color(0.32f, 0.31f, 0.3f, 0.22f) : new Color(0.46f, 0.38f, 0.29f, 0.24f);
            main.maxParticles = 1500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 180f;

            // The dust round the yard's edge (TornadoCutscene), rising and going round: well clear
            // of the middle, so the house is seen and the camera comes through only the edge of it.
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 40f;
            shape.radiusThickness = 0.08f;

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.orbitalZ = new ParticleSystem.MinMaxCurve(1.1f);
            velocity.radial = new ParticleSystem.MinMaxCurve(-0.2f);

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetColor("_BaseColor", Color.white);
            renderer.sharedMaterial = SaveMaterial("TornadoDust", material);

            go.SetActive(false);
            return particles;
        }

        static VolumeProfile CreateVolumeProfile()
        {
            var profile = CreateVolumeProfile(k_VolumePath, ColorGrade.k_ShowTrueColors ? 0f : ColorGrade.KansasSaturation);
            if (!ColorGrade.GrayKansas)
                GoldenPost(profile);
            return profile;
        }

        /// <summary>Chapter 1's filmic post, warmed: the shadows lean mauve rather than blue, and the evening glows.</summary>
        static void GoldenPost(VolumeProfile profile)
        {
            OzPost(profile);
            if (profile.TryGet<ColorAdjustments>(out var adjustments))
                { adjustments.postExposure.Override(0.15f); adjustments.contrast.Override(12f); }
            if (profile.TryGet<SplitToning>(out var split))
            {
                split.shadows.Override(new Color(0.54f, 0.52f, 0.6f));
                split.highlights.Override(new Color(0.62f, 0.58f, 0.52f));
            }
            if (profile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.55f);
                bloom.tint.Override(new Color(1f, 0.86f, 0.66f));
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        /// <summary>A chapter's own post profile (each scene gets its own asset, so rebuilding one never breaks another).</summary>
        static VolumeProfile CreateVolumeProfile(string path, float saturation)
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var adjustments = profile.Add<ColorAdjustments>(true);
            adjustments.saturation.Override(saturation);
            adjustments.contrast.Override(8f);
            adjustments.name = "ColorAdjustments";
            AssetDatabase.AddObjectToAsset(adjustments, profile);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.5f);
            vignette.name = "Vignette";
            AssetDatabase.AddObjectToAsset(vignette, profile);

            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------------------------------------------------------------- HUD

        static Hud BuildHud(PlayerInteractor interactor)
        {
            var font = MenuUi.Font;      // storybook face: Libre Baskerville + LXGW WenKai
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;
            var hud = canvasGo.AddComponent<Hud>();
            Set(hud, "m_Interactor", interactor);

            var warmWhite = new Color(0.96f, 0.94f, 0.88f);

            // Objective, top left.
            var objective = Group("Objective", root, new Vector2(0f, 1f), new Vector2(60f, -56f), new Vector2(900f, 60f), new Vector2(0f, 1f));
            var objectiveText = Text("Text", objective.transform, font, 34f, warmWhite, TextAlignmentOptions.TopLeft);
            Set(hud, "m_ObjectiveGroup", objective);
            Set(hud, "m_ObjectiveText", objectiveText);

            // Tutorial, lower middle.
            var tutorial = Group("Tutorial", root, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(1200f, 50f), new Vector2(0.5f, 0.5f));
            Set(hud, "m_TutorialGroup", tutorial);
            Set(hud, "m_TutorialText", Text("Text", tutorial.transform, font, 30f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center));

            // Interact prompt with a ring that fills while holding.
            var prompt = Group("Prompt", root, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(900f, 56f), new Vector2(0.5f, 0.5f));
            Set(hud, "m_PromptGroup", prompt);
            var promptText = Text("Text", prompt.transform, font, 32f, warmWhite, TextAlignmentOptions.Center);
            promptText.Text.spriteAsset = UiArt.KeySprites();      // the F keycap drawn inline (ART-063)
            Set(hud, "m_PromptText", promptText);
            var ringGo = new GameObject("HoldRing", typeof(RectTransform));
            ringGo.transform.SetParent(prompt.transform, false);
            var ringRect = (RectTransform)ringGo.transform;
            ringRect.anchoredPosition = new Vector2(0f, 64f);
            ringRect.sizeDelta = new Vector2(44f, 44f);
            var ring = ringGo.AddComponent<Image>();
            ring.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.color = new Color(1f, 0.85f, 0.55f, 0.9f);
            ring.raycastTarget = false;
            Set(hud, "m_HoldFill", ring);

            // Objective markers: under the text and the fade, over the world (so they show through walls).
            var markerLayer = new GameObject("Markers", typeof(RectTransform));
            markerLayer.transform.SetParent(root, false);
            var markerRect = (RectTransform)markerLayer.transform;
            markerRect.anchorMin = Vector2.zero;
            markerRect.anchorMax = Vector2.one;
            markerRect.offsetMin = markerRect.offsetMax = Vector2.zero;
            var markers = markerLayer.AddComponent<ObjectiveMarkers>();
            Set(markers, "m_Glow", AssetDatabase.LoadAssetAtPath<Texture2D>(MenuUi.ArtFolder + "/UI_Glow.png"));
            Set(markers, "m_Dot", AssetDatabase.LoadAssetAtPath<Texture2D>(MenuUi.ArtFolder + "/UI_Dot.png"));
            Set(hud, "m_Markers", markers);

            // Achievement toast, top right, under the Skip button's spot.
            var achievement = Group("Achievement", root, Vector2.one, new Vector2(-56f, -150f), new Vector2(560f, 130f), Vector2.one);
            UiPicture("Band", achievement.transform, "UI_SubtitleBand", Vector2.zero, Vector2.one);
            var achievementTitle = Text("Title", achievement.transform, font, 26f, new Color(0.95f, 0.8f, 0.45f), TextAlignmentOptions.Center);
            var achievementName = Text("Name", achievement.transform, font, 40f, warmWhite, TextAlignmentOptions.Center);
            Hud.LayOutNotice(achievementTitle.Text, achievementName.Text);
            Set(hud, "m_AchievementGroup", achievement);
            Set(hud, "m_AchievementTitle", achievementTitle);
            Set(hud, "m_AchievementName", achievementName);

            // Subtitles, bottom: a soft warm-dark band that fades out at every edge (no hard box).
            UiArt.ConfigureTextures();
            var subtitle = Group("Subtitle", root, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(1500f, 150f), new Vector2(0.5f, 0.5f));
            UiPicture("Band", subtitle.transform, "UI_SubtitleBand", Vector2.zero, Vector2.one);
            var speaker = Text("Speaker", subtitle.transform, font, 26f, new Color(0.95f, 0.82f, 0.55f), TextAlignmentOptions.Top);
            var speakerRect = (RectTransform)speaker.transform;
            speakerRect.offsetMin = new Vector2(120f, 72f);
            speakerRect.offsetMax = new Vector2(-120f, -22f);
            var line = Text("Line", subtitle.transform, font, 32f, warmWhite, TextAlignmentOptions.Top);
            var lineRect = (RectTransform)line.transform;
            lineRect.offsetMin = new Vector2(160f, 10f);
            lineRect.offsetMax = new Vector2(-160f, -60f);
            Set(hud, "m_SubtitleGroup", subtitle);
            Set(hud, "m_SpeakerText", speaker);
            Set(hud, "m_LineText", line);

            // Black fade under the narration page.
            var fade = FullScreen("Fade", root, Color.black);
            Set(hud, "m_Fade", fade);

            // Narration page.
            var narration = FullScreen("Narration", root, new Color(0.04f, 0.04f, 0.045f));
            // Old paper behind text-only pages (ART-060).
            var paper = UiPicture("Paper", narration.transform, "UI_NarrationPaper", Vector2.zero, Vector2.one);
            // Illustrated pages: the painting fills the whole screen (cropped to cover, never letterboxed),
            // a dark scrim rises from the bottom, and the divider and text sit over it.
            var illustration = Group("IllustrationGroup", narration.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1280f), new Vector2(0.5f, 0.5f));
            var illustrationImage = illustration.gameObject.AddComponent<RawImage>();
            illustrationImage.raycastTarget = false;
            var cover = illustration.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 1.5f;      // ART-050..055 are 1536 x 1024
            var scrim = UiPicture("Scrim", narration.transform, "UI_Scrim", Vector2.zero, new Vector2(1f, 0.5f));
            Set(hud, "m_IllustrationGroup", illustration);
            Set(hud, "m_IllustrationImage", illustrationImage);
            Set(hud, "m_Paper", paper);
            Set(hud, "m_Scrim", scrim);
            var title = Text("Title", narration.transform, font, 60f, warmWhite, TextAlignmentOptions.Center);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0.1f, 0.62f);
            titleRect.anchorMax = new Vector2(0.9f, 0.8f);
            var bodyGroup = Group("BodyGroup", narration.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1300f, 300f), new Vector2(0.5f, 0.5f));
            var body = Text("Body", bodyGroup.transform, font, 38f, warmWhite, TextAlignmentOptions.Center);
            body.Text.lineSpacing = 30f;
            Hud.FitStoryText(objective, tutorial, line.Text, body.Text);
            // Codex's divider (ART-061) above the text on illustrated pages; it fades in with the text.
            var divider = UiPicture("Divider", bodyGroup.transform, "UI_Ornament", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            var dividerRect = (RectTransform)divider.transform;
            dividerRect.sizeDelta = new Vector2(760f, 98f);
            dividerRect.anchoredPosition = new Vector2(0f, 30f);
            Set(hud, "m_BodyDivider", divider);
            var continueGroup = Group("ContinueGroup", narration.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(800f, 40f), new Vector2(0.5f, 0.5f));
            var continueText = Text("Continue", continueGroup.transform, font, 24f, warmWhite, TextAlignmentOptions.Center);
            var ornament = UiPicture("Ornament", title.transform, "UI_Ornament", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            var ornamentRect = (RectTransform)ornament.transform;
            ornamentRect.sizeDelta = new Vector2(560f, 72f);
            ornamentRect.anchoredPosition = new Vector2(0f, -18f);
            Set(hud, "m_TitleOrnament", ornament);
            Set(hud, "m_NarrationGroup", narration);
            Set(hud, "m_NarrationTitle", title);
            Set(hud, "m_NarrationBodyGroup", bodyGroup);
            Set(hud, "m_NarrationBody", body);
            Set(hud, "m_ContinueGroup", continueGroup);
            Set(hud, "m_ContinueText", continueText);

            // Chapter title card (ART-062): the farmhouse alone on the prairie at dusk, the name below.
            var card = FullScreen("TitleCard", root, Color.black);
            var painting = UiPicture("Painting", card.transform, "UI_PrologueCard", Vector2.zero, Vector2.one);
            // Each chapter's own card painting (UI_Card_ChN, ordered from GPT as ART-175 on) when it is in.
            Set(hud, "m_CardPainting", painting.GetComponent<RawImage>());
            SetArray(hud, "m_CardPaintings", Enumerable.Range(0, GameSettings.ChapterCount)
                .Select(n => (Object)AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/UI/UI_Card_Ch{n}.png")).ToArray());
            var cardTitle = Text("Title", card.transform, font, 78f, warmWhite, TextAlignmentOptions.Center);
            var cardTitleRect = (RectTransform)cardTitle.transform;
            cardTitleRect.anchorMin = new Vector2(0.1f, 0.14f);
            cardTitleRect.anchorMax = new Vector2(0.9f, 0.3f);
            // Only the painting, the lettering and Skip: no ornament, blurb or "Chapter N of 8" (the user, 2026-10-31).
            Set(hud, "m_CardGroup", card);
            Set(hud, "m_CardTitle", cardTitle);
            // Codex's lettering on the card: the number above the name (or the chapter's own title
            // painting, ch_title_N: the prologue's weathered pewter 灰色的家 from ART-101/102).
            MenuUi.ConfigureTextures();
            var numberHost = (RectTransform)new GameObject("NumberLettering", typeof(RectTransform)).transform;
            numberHost.SetParent(cardTitle.transform, false);
            numberHost.anchoredPosition = new Vector2(0f, 150f);
            var nameHost = (RectTransform)new GameObject("NameLettering", typeof(RectTransform)).transform;
            nameHost.SetParent(cardTitle.transform, false);
            nameHost.anchoredPosition = new Vector2(0f, -10f);
            Set(hud, "m_CardNumber", MenuUi.ChoiceLettering(cardTitle.Text, numberHost, StoryLayout.CardNumberHeight, MenuUi.ChapterKeys("ch_number_"), StoryLayout.CardNumberWidth, cropToInk: true));
            var nameKeys = MenuUi.ChapterKeys("ch_title_").Concat(MenuUi.ChapterKeys("ch_name_")).ToArray();
            Set(hud, "m_CardName", MenuUi.ChoiceLettering(cardTitle.Text, nameHost, StoryLayout.CardNameHeight, nameKeys, StoryLayout.CardNameWidth, cropToInk: true));

            // Skip, top right over every narration page and the title card: click it or press Esc. Words only, no plate.
            var skipGroup = Group("SkipGroup", root, Vector2.one, new Vector2(-56f, -44f), new Vector2(260f, 84f), Vector2.one);
            var skipText = Text("Skip", skipGroup.transform, font, 36f, warmWhite, TextAlignmentOptions.Center);
            MenuUi.AttachLettering(skipText, "ui_skip", 36f, TextAlignmentOptions.Center);      // Codex's lettering (ART-110)
            Set(hud, "m_SkipGroup", skipGroup);
            Set(hud, "m_SkipText", skipText);
            return hud;
        }

        /// <summary>A UI picture from Assets/_Project/Art/UI, stretched between two anchors.</summary>
        static GameObject UiPicture(string name, Transform parent, string texture, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/UI/{texture}.png");
            image.raycastTarget = false;
            return go;
        }

        static CanvasGroup Group(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        static CanvasGroup FullScreen(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            return group;
        }

        static LocalizedTMP Text(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return go.AddComponent<LocalizedTMP>();
        }

        // ---------------------------------------------------------------- Helpers

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, string material, bool collider = true, bool visible = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = size;
            if (!collider)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            if (!visible)
                Object.DestroyImmediate(box.GetComponent<MeshRenderer>());
            else if (material != null)
                box.GetComponent<Renderer>().sharedMaterial = Mat(material, DefaultColor(material));
            return box;
        }

        static Transform Marker(string name, Transform parent, Vector3 position, float yaw = 0f)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent);
            marker.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return marker;
        }

        static Color DefaultColor(string material) => material switch
        {
            "House" => new Color(0.6f, 0.52f, 0.42f),
            "Floor" => new Color(0.5f, 0.38f, 0.27f),
            "Roof" => new Color(0.36f, 0.3f, 0.27f),
            "Wood" => new Color(0.45f, 0.33f, 0.22f),
            "Barn" => new Color(0.55f, 0.28f, 0.22f),
            "Stove" => new Color(0.16f, 0.16f, 0.17f),
            "Table" => new Color(0.52f, 0.36f, 0.22f),
            "Bed" => new Color(0.86f, 0.83f, 0.76f),
            "Window" => new Color(0.75f, 0.8f, 0.85f),
            "Pit" => new Color(0.005f, 0.005f, 0.005f),
            "Stick" => new Color(0.45f, 0.32f, 0.2f),
            "Toto" => new Color(0.07f, 0.07f, 0.07f),
            "Skin" => new Color(0.95f, 0.8f, 0.68f),
            _ => new Color(0.5f, 0.5f, 0.5f),
        };

        static Material Mat(string name, Color color)
        {
            if (s_Materials.TryGetValue(name, out var cached))
                return cached;
            string path = $"{k_MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            s_Materials[name] = material;
            return material;
        }

        static Material SaveMaterial(string name, Material material)
        {
            string path = $"{k_MaterialDir}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[YBR] {target.GetType().Name} has no field {field}");
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
