using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 6, "The Emerald City" (docs/chapters/ch6_emerald_city.md; book chapters X, XI and the
    /// start of XII): the yellow brick road ends at the high green wall; the bell, the Guardian of the
    /// Gates and the spectacles; the street of green marble; the palace, the soldier with the green
    /// whiskers, the guest room; the four audiences with Oz (the great Head for Dorothy, the Lady, the
    /// Beast and the Ball of Fire for the others); the way west. The land outside is OzLand's meadow
    /// flattened at the wall (OzProps6); every building and figure is a box named after
    /// docs/EMERALD_CITY_ASSETS.md, for Tripo to replace at the same path.
    /// Built from code like the other chapters: run "YBR/Build/Chapter 6 (The Emerald City)", never
    /// hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch6ScenePath = "Assets/_Project/Scenes/Ch6_EmeraldCity.unity";
        const string k_Ch6VolumePath = "Assets/_Project/Art/Graybox/Ch6_Volume.asset";

        // The yellow brick road up to the gate, from far back behind the wall she stops at, at z -68.5 (the user, N-106).
        static readonly Vector2[] k_Ch6RoadBends = { new(1f, -198f), new(-2f, -178f), new(2f, -156f), new(-1f, -134f), new(1.5f, -112f), new(-1.5f, -90f), new(0.5f, -66f), new(-1f, -56f), new(1f, -46f), new(-0.5f, -36f), new(0.8f, -26f), new(0f, -16f), new(0f, -8f), new(0f, -3.2f) };
        static readonly Vector3 k_Ch6Start = new(0f, 0f, -34f);
        static readonly Vector2 k_Ch6End = new(-26f, -9f);

        static Vector2[] s_Ch6Road;

        [MenuItem("YBR/Build/Chapter 6 (The Emerald City)")]
        public static void BuildChapter6()
        {
            s_Materials.Clear();
            s_City2Materials = null;
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            Ch4Materials();         // the Lion's and the Tin Woodman's boxes are Chapter 4's
            Ch6Materials();
            s_Ch6Road = Curve(k_Ch6RoadBends);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);           // REFERENCE_SAC B16: a hard, near-white sun, thin blue haze, clear sky
            if (City2Ready)
                City2Sky(sun);      // the city's own: warm haze, a soft sky, a green tint with the spectacles

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 16, 220f, 72f, 14);     // fair-weather sky
            OzClouds.Build(environment.transform, 31, 120f, 118f, 6);     // and some overhead: from the square, the ring alone left the sky bare
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var land = new GameObject("Country").transform;
            land.SetParent(environment.transform);
            BuildCh6Ground(land, "Ch6_Meadow");
            var paths = new GameObject("Paths").transform;
            paths.SetParent(land);
            var ch6RoadArea = new Rect(-70f, -205f, 140f, 210f);
            var ch6RoadGround = new float[141 * 211];
            for (int j = 0; j < 211; j++)
                for (int i = 0; i < 141; i++)
                    ch6RoadGround[j * 141 + i] = Ch6Ground(ch6RoadArea.x + i, ch6RoadArea.y + j);
            BrickRoad("Yellow", paths, s_Ch6Road, 0.055f)?.BakeGround(ch6RoadArea, 1f, 141, ch6RoadGround);
            BuildCh6Woods(land, Ch6Bare, 61);
            BuildCh6Grass(land);
            HideEmerald(land, OnStreet6(12.2f, 64.4f, 0.2f), 6);      // N-90: on the ground behind the hat cart. Behind Oz's screen is a marker for now (N-118), for when he is found out

            // ---- The city (EMERALD_CITY_ASSETS.md section G: every placeholder under Environment/EmeraldCity) ----
            var city = new GameObject("EmeraldCity").transform;
            city.SetParent(environment.transform);
            BuildCh6Floors(city);
            var gate = BuildCityWalls(city);
            var gateRoom = BuildGateRoom(city);
            var street = BuildStreet(city, 62);
            var palace = BuildPalace(city);

            // The people of the city (section E).
            var people = new GameObject("People").transform;
            people.SetParent(city);
            var guardian = Person6("EC_GateGuardian", people, OnStreet6(0f, 3.2f), 180f, 1.75f, "Ch6_GreenCloth", true);
            // The Guardian of the Gates is the Tripo figure (ART-167, 1.95 m with his tall hat) when it is in.
            guardian = WithFigure6(guardian, "Guardian/SK_Guardian", 1.95f);
            var soldier = Person6("EC_Soldier", people, OnStreet6(2.6f, 68.4f), 180f, 1.8f, "Ch6_GreenClothDark", true, beard: true);
            soldier = WithFigure6(soldier, "Soldier/SK_Soldier", 1.8f);
            if (soldier.Root.Find("Figure") == null)
                Slab("Gun", soldier.Root, new Vector3(0.32f, 1.0f, 0f), new Vector3(0.06f, 1.6f, 0.06f), "EmeraldDark").layer = k_IgnoreRaycastLayer;
            var maid = WithFigure6(Person6("EC_Maid", people, OnStreet6(3f, 83f), 180f, 1.65f, "Ch6_GreenCloth", true), "Maid/SK_Maid", 1.65f);
            // When she is free she walks slowly about the hall (the commander, 2026-10-30), clear of its doors; all between the two rows of columns, so no leg of it crosses a bench or a column (review A2).
            SetFloat(maid.Root.GetComponent<CompanionFollower>(), "m_WalkSpeed", 1f);

            // Spots.
            var spots = new GameObject("Spots").transform;
            spots.SetParent(city);
            Transform Spot6(string name, Vector3 at, float yaw = 0f) => Marker(name, spots, at, yaw);
            // The north and west of the hall: the companions keep the south-east (N-144).
            var maidWalks = new[] { Spot6("MaidWalk", OnStreet6(-1f, 87.5f)), Spot6("MaidWalk", OnStreet6(-4f, 87f)), Spot6("MaidWalk", OnStreet6(-4.5f, 80f)),
                Spot6("MaidWalk", OnStreet6(-2f, 84.5f)), Spot6("MaidWalk", OnStreet6(4.5f, 87.5f)) };
            var streetStart = Spot6("StreetStart", OnStreet6(0f, 9.2f));
            var palaceGateSpot = Spot6("PalaceGateSpot", OnStreet6(0f, 69f));
            var hallSpot = Spot6("HallSpot", OnStreet6(-3f, 79f));
            // Apart from where she walks and turned to one another, a small group talking (the user, N-115).
            var hallWaits = new[] { Spot6("HallWaitScarecrow", OnStreet6(2.4f, 77.2f)), Spot6("HallWaitTin", OnStreet6(4.6f, 78.4f)), Spot6("HallWaitLion", OnStreet6(2.2f, 80.8f)) };
            var roomDoor = Spot6("RoomDoor", OnStreet6(-9f, 77f));
            var roomSpot = Spot6("RoomSpot", OnStreet6(k_GuestRoomCentre.x + 0.5f, k_GuestRoomCentre.z));
            var throneDoor = Spot6("ThroneDoor", OnStreet6(0f, k_ThroneRoomCentre.z - k_ThroneRoomRadius));
            var throneStand = Spot6("ThroneStand", OnStreet6(0f, k_ThroneRoomCentre.z + 3.5f));
            // The Guardian steps out just inside the shut leaves (they close against the frame's back, z 0.45-0.95).
            var guardianGate = Spot6("GuardianGate", OnStreet6(0f, 1.4f), 180f);
            // Where the companions wait in a row before the gate, facing it, while she rings and talks (the user,
            // 2026-10-30: they stand respectfully, they do not stroll, and they do not crowd the gate room).
            var gateWaits = new[] { Spot6("GateWaitScarecrow", OnGround6(0.2f, -3.6f)), Spot6("GateWaitTin", OnGround6(-1.3f, -3.6f)), Spot6("GateWaitLion", OnGround6(-3.2f, -4.2f)) };
            var guardianPost = Spot6("GuardianPost", OnStreet6(0f, 3.2f), 180f);
            var maidPost = Spot6("MaidPost", OnStreet6(-2f, 84.5f));
            var endSpot = Spot6("ChapterEnd", OnGround6(k_Ch6End.x, k_Ch6End.y));
            var bellStand = Spot6("BellStand", OnGround6(4.3f, -1.7f));
            var gateStand = Spot6("GateStand", OnGround6(1.6f, -3.5f));
            var askGuardian = Spot("AskGuardian", spots, OnStreet6(0f, 2.2f, 1f), Ch6("ch6_prompt_ask"), 3.5f, guardian.Body);

            // ---- Dorothy on the road, Toto, the Scarecrow with the basket, the Tin Woodman, the Lion ----
            var player = BuildDorothy(OnGround6(k_Ch6Start.x, k_Ch6Start.z), 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(OnGround6(k_Ch6Start.x + 0.9f, k_Ch6Start.z - 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var scarecrow = ScarecrowFigure(land, OnGround6(k_Ch6Start.x - 1.6f, k_Ch6Start.z - 1.6f), 0f, out var scarecrowParts);
            BasketProp(scarecrowParts.Hand);
            var tinMan = TinBoxFigure(land, OnGround6(k_Ch6Start.x + 1.8f, k_Ch6Start.z - 2.2f), 0f, out _);
            var lion = LionFigure(land, OnGround6(k_Ch6Start.x - 0.4f, k_Ch6Start.z - 4.2f), 0f, out var lionParts);
            lion.GetComponent<NavMeshAgent>().enabled = true;
            lion.GetComponent<CompanionFollower>().enabled = true;

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;
            // Rooms pull the camera in: the Guardian's room, the hall, the guest room, the corridor.
            RoomZone6("GateRoomZone", city, gateRoom.Room.position + new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f), rig.Look, 2.6f, 25f);
            RoomZone6("HallZone", city, new Vector3(0f, 2.5f, k_PalaceCentre.z), new Vector3(19f, 5f, 19f), rig.Look, 3.6f, 30f);
            RoomZone6("GuestRoomZone", city, new Vector3(k_GuestRoomCentre.x, 2f, k_GuestRoomCentre.z), new Vector3(6.5f, 3.6f, 5.5f), rig.Look, 2.4f, 20f);
            RoomZone6("CorridorZone", city, new Vector3(0f, 2.5f, k_PalaceCentre.z + 10.5f), new Vector3(3.6f, 5f, 3f), rig.Look, 2.6f, 25f);

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch6VolumePath, 0f);       // Oz, in full colour
            OzPost(volume.sharedProfile);
            if (City2Ready)
                City2Post(volume.sharedProfile);
            var grade = volumeGo.AddComponent<ColorGrade>();

            var systems = new GameObject("Systems");
            var cursor = systems.AddComponent<CursorController>();
            systems.AddComponent<DebugHotkeys>();
            var audioDirector = systems.AddComponent<AudioDirector>();
            SetArray(audioDirector, "m_Clips", AudioArt.Clips());

            var hud = BuildHud(player.GetComponent<PlayerInteractor>());
            MenuBuilder.BuildPauseMenu(hud, cursor);
            MenuUi.EventSystem();

            // ---- Director ----
            var director = systems.AddComponent<Ch6Director>();
            Set(director, "m_Hud", hud);
            Set(director, "m_Cursor", cursor);
            Set(director, "m_Look", rig.Look);
            Set(director, "m_PlayerCamera", rig.PlayerCam);
            Set(director, "m_CameraFx", rig.Fx);
            Set(director, "m_Grade", grade);
            Set(director, "m_Player", player.GetComponent<PlayerController>());
            Set(director, "m_Interactor", player.GetComponent<PlayerInteractor>());
            Set(director, "m_Hand", hand);
            Set(director, "m_WarmGlow", glow);
            Set(director, "m_Toto", toto);
            Set(director, "m_TotoBark", totoBark);
            if (toto.TryGetComponent<CompanionAnimator>(out var totoAnim))
                Set(director, "m_TotoAnim", totoAnim);

            Set(director, "m_StreetStart", streetStart);
            Set(director, "m_PalaceGateSpot", palaceGateSpot);
            Set(director, "m_HallSpot", hallSpot);
            SetArray(director, "m_HallWaits", hallWaits.Cast<Object>().ToArray());
            SetArray(director, "m_GateWaits", gateWaits.Cast<Object>().ToArray());
            Set(director, "m_RoomDoor", roomDoor);
            Set(director, "m_RoomSpot", roomSpot);
            Set(director, "m_ThroneDoor", throneDoor);
            Set(director, "m_ThroneStand", throneStand);
            Set(director, "m_GuardianGate", guardianGate);
            Set(director, "m_GuardianPost", guardianPost);
            Set(director, "m_MaidPost", maidPost);
            Set(director, "m_ChapterEnd", endSpot);
            SetArray(director, "m_GateLeaves", gate.Leaves.Cast<Object>().ToArray());
            SetArray(director, "m_InnerLeaves", gateRoom.InnerLeaves.Cast<Object>().ToArray());
            SetArray(director, "m_PalaceLeaves", palace.GateLeaves.Cast<Object>().ToArray());
            Set(director, "m_RingBell", gate.Bell);
            Set(director, "m_PassCurtain", gateRoom.PassCurtain);
            Set(director, "m_CurtainBar", gateRoom.CurtainBar);
            SetArray(director, "m_CurtainHalves", gateRoom.CurtainHalves.Cast<Object>().ToArray());
            Set(director, "m_BellSwing", gate.BellSwing);
            Set(director, "m_BellRope", gate.BellRope);
            Set(director, "m_BellStand", bellStand);
            Set(director, "m_GateStand", gateStand);
            SetArray(director, "m_ThroneLeaves", palace.ThroneLeaves.Cast<Object>().ToArray());
            Set(director, "m_AskThrone", palace.AskThrone);
            Set(director, "m_ThroneBar", palace.ThroneBar);
            Set(director, "m_GoToBed", palace.GoToBed);
            Set(director, "m_OzFire", palace.OzFire);
            Set(director, "m_OzFireLight", palace.OzFireLight);
            Set(director, "m_OzSmoke", palace.OzSmoke);
            Set(director, "m_ScreenWall", palace.ScreenWall);
            // The second of this chapter, only to be had once Oz is found out (the user, N-118): within the wall, out of F's reach till then.
            var screenEmerald = HideEmerald(palace.ThroneRoom, palace.EmeraldBehindScreen.position, 6, suffix: "screen", order: 8);
            Set(director, "m_ScreenEmerald", screenEmerald.gameObject);
            Set(director, "m_OzChair", palace.OzChair);
            Set(director, "m_LieClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_LieDown.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_AskGuardian", askGuardian);
            Set(director, "m_Guardian", guardian.Root);
            Set(director, "m_GuardianFollower", guardian.Root.GetComponent<CompanionFollower>());
            Set(director, "m_Soldier", soldier.Root);
            Set(director, "m_SoldierFollower", soldier.Root.GetComponent<CompanionFollower>());
            Set(director, "m_Maid", maid.Root);
            Set(director, "m_MaidFollower", maid.Root.GetComponent<CompanionFollower>());
            SetArray(director, "m_MaidWalks", maidWalks.Cast<Object>().ToArray());
            Set(director, "m_Child", street.Child.Root);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_ScarecrowAgent", scarecrow.GetComponent<NavMeshAgent>());
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_TinAgent", tinMan.GetComponent<NavMeshAgent>());
            Set(director, "m_Lion", lion);
            Set(director, "m_LionFollower", lion.GetComponent<CompanionFollower>());
            Set(director, "m_LionAgent", lion.GetComponent<NavMeshAgent>());
            Set(director, "m_GreatHead", palace.GreatHead);
            Set(director, "m_OzEyes", palace.OzEyes);
            Set(director, "m_OzJaw", palace.OzJaw);
            Set(director, "m_OzLight", palace.OzLight);
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N6_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N6_End1"), Art("N6_End2") });
            SetArray(director, "m_AudienceArt", new Object[] { Art("N6_Lady1"), Art("N6_Beast1"), Art("N6_Fire1") });
            SetArray(director, "m_Standers", street.Standers.Cast<Object>().ToArray());
            SetArray(director, "m_Hellos", street.Hellos.Cast<Object>().ToArray());
            Set(director, "m_Lemonade", street.Lemonade);

            RoadClearance.Apply(scene);       // nothing stands on the yellow brick road (TEAM §9)
            BakeCity2Probes(environment.transform);
            EditorSceneManager.SaveScene(scene, k_Ch6ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Built {k_Ch6ScenePath}");
        }


        /// <summary>Where nothing grows outside: the road, the start, the gate's approach, the chapter's end.</summary>
        static bool Ch6Bare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            return OzLand.DistanceToPolyline(flat, s_Ch6Road, out _) < 3.2f
                || Vector2.Distance(flat, new Vector2(k_Ch6Start.x, k_Ch6Start.z)) < 5f
                || (p.z > -14f && Mathf.Abs(p.x) < 12f)
                || Vector2.Distance(flat, k_Ch6End) < 3f
                || p.z > -4f;
        }

        /// <summary>The meadow's shader grass (GrassField, OzGrass) over the country outside the walls, kept off the road.</summary>
        static void BuildCh6Grass(Transform parent)
        {
            const string materialPath = k_MaterialDir + "/OzGrass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Debug.LogWarning($"[YBR] Missing {materialPath}: build Chapter 1 once for the grass material.");
                return;
            }
            var field = new GameObject("Grass").AddComponent<GrassField>();
            field.transform.SetParent(parent);
            // Thick everywhere she can walk, thin past the boundary as far as she can see it from there (it used to stop at a circle short of the corners).
            field.Shape(new Vector2(0f, -36f), 68f, 125f, 7f, 2.5f, new[] { new Rect(-125f, -135f, 250f, 132f) }, 0.08f, 0.05f, 26);
            // The ground before the gate is laid flat (Ch6Ground); on OzLand's own height the grass there hung in the air or lay buried.
            var groundArea = new Rect(-126f, -136f, 252f, 136f);
            var groundAt = new float[253 * 137];
            for (int j = 0; j < 137; j++)
                for (int i = 0; i < 253; i++)
                    groundAt[j * 253 + i] = Ch6Ground(groundArea.x + i, groundArea.y + j);
            field.BakeGround(groundArea, 1f, 253, groundAt);
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            field.Configure(material,
                new[] { Lane(s_Ch6Road, 1.4f) },
                new[] { new Vector3(k_Ch6Start.x, k_Ch6Start.z, 2f) },
                System.Array.Empty<Rect>(),
                new[] { new Vector3(-14f, -20f, 5f), new Vector3(16f, -24f, 5f), new Vector3(-30f, -42f, 7f), new Vector3(34f, -36f, 6f), new Vector3(12f, -56f, 6f), new Vector3(-16f, -60f, 5f), new Vector3(46f, -16f, 6f), new Vector3(-48f, -18f, 6f) });
        }
    }
}
