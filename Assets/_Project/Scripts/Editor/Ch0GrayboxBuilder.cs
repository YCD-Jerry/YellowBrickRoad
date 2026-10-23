using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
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
    /// Generates the prologue graybox scene from code. Re-run after changing layout or wiring;
    /// the scene file is overwritten, so do not hand-edit it.
    /// </summary>
    public static class Ch0GrayboxBuilder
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
            public Renderer LidRenderer;
            public Transform UnderBedSpot;
            public Renderer DorothyBed;
            public Transform BedFocus;
            public List<Transform> Loose;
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
            Box("ShedRoof", shed.transform.parent, new Vector3(14f, 3.2f, 7f), new Vector3(5.4f, 0.4f, 4.4f), "Roof");
            var henryRunTarget = Marker("HenryRunTarget", kansas.transform, new Vector3(12.5f, 0.75f, 4.6f));
            var henry = Figure("Henry", kansas.transform, new Vector3(2.5f, 0.62f, -3.55f), 180f, "Henry", 0.62f);
            var em = Figure("Em", kansas.transform, new Vector3(2.6f, k_FloorTop + 0.8f, 0.4f), 90f, "Em", 0.8f);
            Box("Washbasin", house.Root, new Vector3(3.1f, k_FloorTop + 0.45f, 0.4f), new Vector3(0.5f, 0.9f, 1f), "Stove");

            var stick = BuildStick(kansas.transform, new Vector3(-4.5f, 0.2f, -4.5f));

            // ---- The house in the air ----
            var flight = new GameObject("FlyingHouse");
            flight.transform.SetParent(environment.transform);
            var flyingHouse = BuildHouse(flight.transform, k_FlightOrigin, flying: true);
            var flightPlayerSpawn = Marker("PlayerSpawn", flight.transform, k_FlightOrigin + new Vector3(1.6f, k_FloorTop, -2.1f), 0f);
            var flightTotoSpawn = Marker("TotoSpawn", flight.transform, k_FlightOrigin + new Vector3(0.6f, k_FloorTop, -0.2f));
            var runPoints = new[]
            {
                Marker("TotoRun1", flight.transform, k_FlightOrigin + new Vector3(2.4f, k_FloorTop, 1.2f)),
                Marker("TotoRun2", flight.transform, k_FlightOrigin + new Vector3(-0.2f, k_FloorTop, 2.2f)),
                Marker("TotoRun3", flight.transform, k_FlightOrigin + new Vector3(-2.6f, k_FloorTop, -0.4f)),
            };
            foreach (var loose in flyingHouse.Loose)
                loose.gameObject.AddComponent<Floaty>();
            flyingHouse.TrapdoorLid.localRotation = Quaternion.Euler(110f, 0f, 0f);
            var flightTrapdoor = flyingHouse.TrapdoorHole.gameObject.AddComponent<Interactable>();
            flightTrapdoor.Configure(Loc.Get(Loc.UI, "ui_prompt_grab"), InteractionKind.Hold, 1.9f, flyingHouse.LidRenderer, 1.5f);
            flightTrapdoor.enabled = false;
            var flightBed = flyingHouse.BedFocus.gameObject.AddComponent<Interactable>();
            flightBed.Configure(Loc.Get(Loc.UI, "ui_prompt_lie"), InteractionKind.Press, 1.8f, flyingHouse.DorothyBed);
            flightBed.enabled = false;
            Box("DoorShut", flyingHouse.Root, k_FlightOrigin + new Vector3(1.6f, 1.25f, -3f), new Vector3(1.4f, 2.2f, 0.12f), "Wood");

            // ---- Characters ----
            var player = BuildDorothy(new Vector3(-6f, 0f, -6f), 45f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(new Vector3(-5f, 0f, -6.5f), out var totoMouth, out var totoBark, out var totoUnderBed);

            // ---- Camera ----
            var mainCamera = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = mainCamera.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            mainCamera.AddComponent<AudioListener>();
            mainCamera.AddComponent<CinemachineBrain>();
            var cameraFx = mainCamera.AddComponent<CameraFx>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            mainCamera.transform.position = player.transform.position + new Vector3(-3f, 2.5f, -3f);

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
            playerCamGo.AddComponent<CinemachineDeoccluder>();
            var look = playerCamGo.AddComponent<CameraLookDriver>();
            Set(look, "m_Orbital", orbital);

            foreach (var root in new[] { house.Root, flyingHouse.Root })
            {
                var zone = new GameObject("CameraZone") { layer = k_IgnoreRaycastLayer };
                zone.transform.SetParent(root, false);
                zone.transform.position = root.position + new Vector3(0f, 1.3f, 0f);
                var trigger = zone.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(6.8f, 2.6f, 5.8f);
                var radiusZone = zone.AddComponent<CameraRadiusZone>();
                Set(radiusZone, "m_Driver", look);
            }

            // ---- Post: real colors, pulled to gray ----
            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile();
            var grade = volumeGo.AddComponent<ColorGrade>();

            // ---- Systems ----
            var systems = new GameObject("Systems");
            var cursor = systems.AddComponent<CursorController>();
            systems.AddComponent<DebugHotkeys>();
            var sfx = systems.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            var windLoopGo = new GameObject("WindLoop");
            windLoopGo.transform.SetParent(systems.transform);
            var windLoop = windLoopGo.AddComponent<AudioSource>();
            windLoop.playOnAwake = false;
            var wind = systems.AddComponent<WindController>();
            Set(wind, "m_Sun", sun);
            Set(wind, "m_Camera", camera);
            Set(wind, "m_Dust", BuildDust(player.transform));
            Set(wind, "m_WindLoop", windLoop);
            Set(wind, "m_Player", player.GetComponent<PlayerController>());

            var hud = BuildHud(player.GetComponent<PlayerInteractor>());

            var director = systems.AddComponent<Ch0Director>();
            Set(director, "m_Hud", hud);
            Set(director, "m_Cursor", cursor);
            Set(director, "m_Look", look);
            Set(director, "m_PlayerCamera", playerCam);
            Set(director, "m_CameraFx", cameraFx);
            Set(director, "m_Grade", grade);
            Set(director, "m_Wind", wind);
            Set(director, "m_Sfx", sfx);
            Set(director, "m_Player", player.GetComponent<PlayerController>());
            Set(director, "m_Interactor", player.GetComponent<PlayerInteractor>());
            Set(director, "m_Hand", hand);
            Set(director, "m_WarmGlow", glow);
            Set(director, "m_Toto", toto);
            Set(director, "m_TotoBark", totoBark);
            Set(director, "m_TotoMouth", totoMouth);
            Set(director, "m_TotoUnderBed", totoUnderBed);
            Set(director, "m_KansasRoot", kansas);
            Set(director, "m_Stick", stick);
            Set(director, "m_StickPickup", stick.GetComponent<Interactable>());
            Set(director, "m_Henry", henry);
            Set(director, "m_HenryRunTarget", henryRunTarget);
            Set(director, "m_Em", em);
            Set(director, "m_TrapdoorHole", house.TrapdoorHole);
            Set(director, "m_TrapdoorLid", house.TrapdoorLid);
            Set(director, "m_UnderBedSpot", house.UnderBedSpot);
            Set(director, "m_FlightRoot", flight);
            Set(director, "m_FlightPlayerSpawn", flightPlayerSpawn);
            Set(director, "m_FlightTotoSpawn", flightTotoSpawn);
            SetArray(director, "m_FlightTotoRunPoints", runPoints);
            Set(director, "m_FlightTrapdoorHole", flyingHouse.TrapdoorHole);
            Set(director, "m_FlightTrapdoorLid", flyingHouse.TrapdoorLid);
            Set(director, "m_FlightTrapdoor", flightTrapdoor);
            Set(director, "m_FlightBed", flightBed);

            EditorSceneManager.SaveScene(scene, k_ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(k_ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_ScenePath);
        }

        // ---------------------------------------------------------------- World

        static void SetupLighting(out Light sun)
        {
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

        static void BuildPrairie(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent);
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.GetComponent<Renderer>().sharedMaterial = Mat("Ground", new Color(0.46f, 0.41f, 0.3f));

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

            // Grass tufts: north of the house leans south, south of it leans north.
            var grass = new GameObject("Grass");
            grass.transform.SetParent(parent);
            var random = new System.Random(12);
            var grassMat = Mat("Grass", new Color(0.56f, 0.55f, 0.3f));
            for (int i = 0; i < 160; i++)
            {
                var position = new Vector3((float)(random.NextDouble() * 64 - 32), 0f, (float)(random.NextDouble() * 64 - 32));
                if (Mathf.Abs(position.x) < 5f && Mathf.Abs(position.z) < 4.5f)
                    continue;
                var tuft = new GameObject("Tuft");
                tuft.transform.SetParent(grass.transform);
                tuft.transform.position = position;
                tuft.transform.rotation = Quaternion.Euler(0f, (float)(random.NextDouble() * 360), 0f);
                for (int b = 0; b < 3; b++)
                {
                    float height = 0.4f + (float)random.NextDouble() * 0.4f;
                    var blade = Box("Blade", tuft.transform, Vector3.zero, new Vector3(0.05f, height, 0.05f), null, collider: false);
                    blade.transform.localPosition = new Vector3((b - 1) * 0.08f, height * 0.5f, (float)(random.NextDouble() * 0.1));
                    blade.GetComponent<Renderer>().sharedMaterial = grassMat;
                }
                tuft.AddComponent<WindSway>().Configure(position.z > 0f ? Vector3.back : Vector3.forward);
            }

            // A few fence posts to give the yard a shape.
            var fence = new GameObject("Fence");
            fence.transform.SetParent(parent);
            for (int i = 0; i < 14; i++)
                Box("Post", fence.transform, new Vector3(-12f + i * 2.4f, 0.55f, -12f), new Vector3(0.15f, 1.1f, 0.15f), "Wood");
        }

        static HouseParts BuildHouse(Transform parent, Vector3 origin, bool flying)
        {
            var parts = new HouseParts { Loose = new List<Transform>() };
            var root = new GameObject(flying ? "HouseInTheAir" : "House").transform;
            root.SetParent(parent);
            root.position = origin;
            parts.Root = root;

            Vector3 P(float x, float y, float z) => origin + new Vector3(x, y, z);

            // Floor in four pieces around the trap door hole at (-1.2, -1.6).
            const float hx = -1.2f, hz = -1.6f, half = 0.5f;
            Box("Floor_L", root, P((-3.4f + hx - half) / 2f, k_FloorTop / 2f, 0f), new Vector3(hx - half + 3.4f, k_FloorTop, 5.8f), "Floor");
            Box("Floor_R", root, P((hx + half + 3.4f) / 2f, k_FloorTop / 2f, 0f), new Vector3(3.4f - hx - half, k_FloorTop, 5.8f), "Floor");
            Box("Floor_F", root, P(hx, k_FloorTop / 2f, (-2.9f + hz - half) / 2f), new Vector3(1f, k_FloorTop, hz - half + 2.9f), "Floor");
            Box("Floor_B", root, P(hx, k_FloorTop / 2f, (hz + half + 2.9f) / 2f), new Vector3(1f, k_FloorTop, 2.9f - hz - half), "Floor");
            Box("CellarDark", root, P(hx, 0.02f, hz), new Vector3(1f, 0.02f, 1f), "Pit", collider: false);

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

            // Walls with a door gap in the front wall at x = 1.6.
            const float wallHeight = 2.6f;
            Box("Wall_Back", root, P(0f, wallHeight / 2f, 3f), new Vector3(7.2f, wallHeight, 0.2f), "House");
            Box("Wall_Left", root, P(-3.5f, wallHeight / 2f, 0f), new Vector3(0.2f, wallHeight, 6f), "House");
            Box("Wall_Right", root, P(3.5f, wallHeight / 2f, 0f), new Vector3(0.2f, wallHeight, 6f), "House");
            Box("Wall_Front_L", root, P(-1.3f, wallHeight / 2f, -3f), new Vector3(4.4f, wallHeight, 0.2f), "House");
            Box("Wall_Front_R", root, P(2.9f, wallHeight / 2f, -3f), new Vector3(1.2f, wallHeight, 0.2f), "House");
            Box("Lintel", root, P(1.6f, 2.5f, -3f), new Vector3(1.4f, 0.2f, 0.2f), "House");
            Box("Window_L", root, P(-3.41f, 1.5f, 0.5f), new Vector3(0.02f, 0.8f, 1f), "Window", collider: false);
            Box("Window_B", root, P(1.2f, 1.5f, 2.91f), new Vector3(1f, 0.8f, 0.02f), "Window", collider: false);
            var roofL = Box("Roof_L", root, P(-1.85f, 3.25f, 0f), new Vector3(4.3f, 0.15f, 6.6f), "Roof");
            roofL.transform.rotation = Quaternion.Euler(0f, 0f, 28f);
            var roofR = Box("Roof_R", root, P(1.85f, 3.25f, 0f), new Vector3(4.3f, 0.15f, 6.6f), "Roof");
            roofR.transform.rotation = Quaternion.Euler(0f, 0f, -28f);
            if (!flying)
                Box("Doorstep", root, P(1.6f, 0.06f, -3.45f), new Vector3(1.6f, 0.12f, 0.6f), "Wood");

            // Furniture from the book: a stove, a table, chairs, two beds.
            Box("Stove", root, P(2.8f, k_FloorTop + 0.5f, -2.2f), new Vector3(0.9f, 1f, 0.8f), "Stove");
            Box("Table", root, P(0.9f, k_FloorTop + 0.38f, 0.6f), new Vector3(1.4f, 0.08f, 0.9f), "Table");
            Box("TableLegs", root, P(0.9f, k_FloorTop + 0.17f, 0.6f), new Vector3(1.2f, 0.34f, 0.7f), "Table");
            var chairA = Box("Chair_A", root, P(0.9f, k_FloorTop + 0.25f, -0.2f), new Vector3(0.45f, 0.5f, 0.45f), "Wood", collider: !flying);
            var chairB = Box("Chair_B", root, P(1.9f, k_FloorTop + 0.25f, 0.6f), new Vector3(0.45f, 0.5f, 0.45f), "Wood", collider: !flying);
            var bucket = Box("Bucket", root, P(-2.9f, k_FloorTop + 0.2f, -2.4f), new Vector3(0.35f, 0.4f, 0.35f), "Stove", collider: !flying);
            if (flying)
            {
                parts.Loose.Add(chairA.transform);
                parts.Loose.Add(chairB.transform);
                parts.Loose.Add(bucket.transform);
            }

            // Dorothy's bed, raised so Toto can hide beside and under it.
            var bed = Box("Bed_Dorothy", root, P(-2.5f, k_FloorTop + 0.55f, 1.9f), new Vector3(1f, 0.25f, 1.9f), "Bed");
            Box("BedLegs_Dorothy", root, P(-2.5f, k_FloorTop + 0.22f, 1.9f), new Vector3(0.9f, 0.44f, 1.8f), "Wood", collider: false);
            Box("BedBlock_Dorothy", root, P(-2.7f, k_FloorTop + 0.3f, 1.9f), new Vector3(0.6f, 0.6f, 1.8f), null, collider: true, visible: false);
            Box("Bed_Em", root, P(2.6f, k_FloorTop + 0.55f, 1.9f), new Vector3(1.2f, 0.25f, 1.9f), "Bed");
            parts.DorothyBed = bed.GetComponent<Renderer>();
            parts.UnderBedSpot = Marker("UnderBedSpot", root, P(-1.75f, k_FloorTop, 1.7f));
            parts.BedFocus = Marker("BedFocus", root, P(-1.95f, k_FloorTop + 0.6f, 1.9f));

            var lamp = new GameObject("RoomLight").AddComponent<Light>();
            lamp.transform.SetParent(root);
            lamp.transform.position = P(0f, 2.2f, 0f);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = flying ? 0.8f : 1.2f;
            lamp.color = new Color(1f, 0.93f, 0.82f);

            return parts;
        }

        static Rigidbody BuildStick(Transform parent, Vector3 position)
        {
            var stick = Box("Stick", parent, position, new Vector3(0.06f, 0.06f, 0.7f), "Stick");
            stick.layer = k_IgnoreRaycastLayer;
            var body = stick.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var interactable = stick.AddComponent<Interactable>();
            interactable.Configure(Loc.Get(Loc.UI, "ui_prompt_pickup"), InteractionKind.Press, 1.6f, stick.GetComponent<Renderer>());
            interactable.enabled = false;
            return body;
        }

        // ---------------------------------------------------------------- Characters

        static GameObject BuildDorothy(Vector3 position, float yaw, out Transform hand, out Light glow, out Transform cameraTarget)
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

            hand = Marker("Hand", root.transform, Vector3.zero);
            hand.localPosition = new Vector3(0.32f, 1f, 0.35f);
            cameraTarget = Marker("CameraTarget", root.transform, Vector3.zero);
            cameraTarget.localPosition = new Vector3(0f, 1.35f, 0f);

            var glowGo = new GameObject("WarmGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.2f, 0.6f);
            glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.42f);
            glow.range = 6f;
            glow.intensity = 0f;
            return root;
        }

        static CompanionFollower BuildToto(Vector3 position, out Transform mouth, out Barker barker, out Interactable underBed)
        {
            var root = new GameObject("Toto") { layer = k_IgnoreRaycastLayer };
            root.transform.position = position;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.2f;
            agent.height = 0.45f;
            agent.speed = 2.6f;
            agent.acceleration = 24f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 1.2f;
            var follower = root.AddComponent<CompanionFollower>();

            var bodyRoot = new GameObject("Visual").transform;
            bodyRoot.SetParent(root.transform, false);
            var torso = Box("Torso", bodyRoot, Vector3.zero, new Vector3(0.3f, 0.26f, 0.5f), "Toto", collider: false);
            torso.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            Box("Head", bodyRoot, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), "Toto", collider: false).transform.localPosition = new Vector3(0f, 0.38f, 0.3f);
            Box("Ear_L", bodyRoot, Vector3.zero, new Vector3(0.06f, 0.1f, 0.04f), "Toto", collider: false).transform.localPosition = new Vector3(-0.08f, 0.52f, 0.28f);
            Box("Ear_R", bodyRoot, Vector3.zero, new Vector3(0.06f, 0.1f, 0.04f), "Toto", collider: false).transform.localPosition = new Vector3(0.08f, 0.52f, 0.28f);
            foreach (var child in bodyRoot.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            mouth = Marker("Mouth", root.transform, Vector3.zero);
            mouth.localPosition = new Vector3(0f, 0.32f, 0.45f);

            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 3f;
            source.maxDistance = 45f;
            barker = root.AddComponent<Barker>();
            Set(barker, "m_Body", bodyRoot);

            underBed = root.AddComponent<Interactable>();
            underBed.Configure(Loc.Get(Loc.UI, "ui_prompt_reach"), InteractionKind.Hold, 1.9f, torso.GetComponent<Renderer>());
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

        static VolumeProfile CreateVolumeProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(k_VolumePath);
            if (existing != null)
                AssetDatabase.DeleteAsset(k_VolumePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, k_VolumePath);

            var adjustments = profile.Add<ColorAdjustments>(true);
            adjustments.saturation.Override(-100f);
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
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ProjectSetup.FontAssetPath);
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
            Set(hud, "m_PromptText", Text("Text", prompt.transform, font, 32f, warmWhite, TextAlignmentOptions.Center));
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

            // Subtitles, bottom.
            var subtitle = Group("Subtitle", root, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1300f, 110f), new Vector2(0.5f, 0.5f));
            var subtitleBack = subtitle.gameObject.AddComponent<Image>();
            subtitleBack.color = new Color(0f, 0f, 0f, 0.35f);
            subtitleBack.raycastTarget = false;
            var speaker = Text("Speaker", subtitle.transform, font, 26f, new Color(0.95f, 0.82f, 0.55f), TextAlignmentOptions.Top);
            ((RectTransform)speaker.transform).offsetMin = new Vector2(20f, 52f);
            var line = Text("Line", subtitle.transform, font, 32f, warmWhite, TextAlignmentOptions.Top);
            ((RectTransform)line.transform).offsetMax = new Vector2(-20f, -40f);
            Set(hud, "m_SubtitleGroup", subtitle);
            Set(hud, "m_SpeakerText", speaker);
            Set(hud, "m_LineText", line);

            // Black fade under the narration page.
            var fade = FullScreen("Fade", root, Color.black);
            Set(hud, "m_Fade", fade);

            // Narration page.
            var narration = FullScreen("Narration", root, new Color(0.04f, 0.04f, 0.045f));
            var title = Text("Title", narration.transform, font, 60f, warmWhite, TextAlignmentOptions.Center);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0.1f, 0.62f);
            titleRect.anchorMax = new Vector2(0.9f, 0.8f);
            var bodyGroup = Group("BodyGroup", narration.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1300f, 300f), new Vector2(0.5f, 0.5f));
            var body = Text("Body", bodyGroup.transform, font, 38f, warmWhite, TextAlignmentOptions.Center);
            body.Text.lineSpacing = 30f;
            var continueGroup = Group("ContinueGroup", narration.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(800f, 40f), new Vector2(0.5f, 0.5f));
            var continueText = Text("Continue", continueGroup.transform, font, 24f, warmWhite, TextAlignmentOptions.Center);
            Set(hud, "m_NarrationGroup", narration);
            Set(hud, "m_NarrationTitle", title);
            Set(hud, "m_NarrationBodyGroup", bodyGroup);
            Set(hud, "m_NarrationBody", body);
            Set(hud, "m_ContinueGroup", continueGroup);
            Set(hud, "m_ContinueText", continueText);
            return hud;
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
            "Pit" => new Color(0.02f, 0.02f, 0.02f),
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
