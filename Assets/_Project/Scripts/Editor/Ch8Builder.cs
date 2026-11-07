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
    /// Chapter 8, "Home Again" (docs/chapters/ch8_outline.md). The Emerald City is Chapter 6's, built by the same calls, so what changes there comes here at the next rebuild; far off, Glinda's castle on the edge of the desert and the new farmhouse on the prairie, graybox for 建模 (docs/chapters/ch8_assets.md).
    /// Colliders: as Chapter 6 in the city. Solid: the Quadling and Kansas ground, the castle's walls and the terrace rail, the ruby throne, the farmhouse, the barn, the fence, the cow, the milking stool, all invisible edges. Solid on the ignored layer (kinematic, not in the NavMesh): Oz, Glinda, the soldier girl, Henry, Em, the crowd, the basket and the wood pile. Not solid: the balloon's bag and ropes, the fire, the silk on the table, the cotton ball, the kitten, the cabbages, the watering can, pins and patch, the gifts; the screen once it is flat.
    /// Built from code: run "YBR/Build/Chapter 8", never hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch8ScenePath = "Assets/_Project/Scenes/Ch8_HomeAgain.unity";
        const string k_Ch8VolumePath = "Assets/_Project/Art/Graybox/Ch8_Volume.asset";

        static UnityEngine.Localization.LocalizedString Ch8(string key) => Loc.Get("Ch8", key);

        [MenuItem("YBR/Build/Chapter 8")]
        public static void BuildChapter8()
        {
            s_Materials.Clear();
            s_City2Materials = null;
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            Ch4Materials();
            Ch6Materials();
            s_Ch6Road = Curve(k_Ch6RoadBends);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);
            if (City2Ready)
                City2Sky(sun);

            var environment = new GameObject("Environment");
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            // ---- The country and the city, Chapter 6's own ----
            var land = new GameObject("Country").transform;
            land.SetParent(environment.transform);
            OzClouds.Build(land, 16, 220f, 72f, 14);
            OzClouds.Build(land, 31, 120f, 118f, 6);
            BuildCh6Ground(land, "Ch6_Meadow");
            var paths = new GameObject("Paths").transform;
            paths.SetParent(land);
            var roadArea = new Rect(-70f, -205f, 140f, 210f);
            var roadGround = new float[141 * 211];
            for (int j = 0; j < 211; j++)
                for (int i = 0; i < 141; i++)
                    roadGround[j * 141 + i] = Ch6Ground(roadArea.x + i, roadArea.y + j);
            BrickRoad("Yellow", paths, s_Ch6Road, 0.055f)?.BakeGround(roadArea, 1f, 141, roadGround);
            BuildCh6Woods(land, Ch6Bare, 61);
            BuildCh6Grass(land);
            HideEmerald(land, OnStreet6(12.2f, 64.4f, 0.2f), 6);

            var city = new GameObject("EmeraldCity").transform;
            city.SetParent(environment.transform);
            BuildCh6Floors(city);
            var gate = BuildCityWalls(city);
            var gateRoom = BuildGateRoom(city);
            var street = BuildStreet(city, 62);
            var palace = BuildPalace(city);

            var people = new GameObject("People").transform;
            people.SetParent(city);
            var guardian = WithFigure6(Person6("EC_GateGuardian", people, OnStreet6(0f, 3.2f), 180f, 1.75f, "Ch6_GreenCloth", true), "Guardian/SK_Guardian", 1.95f);
            var soldier = Person6("EC_Soldier", people, OnStreet6(2.6f, 68.4f), 180f, 1.8f, "Ch6_GreenClothDark", true, beard: true);
            soldier = WithFigure6(soldier, "Soldier/SK_Soldier", 1.8f);
            var maid = WithFigure6(Person6("EC_Maid", people, OnStreet6(3f, 83f), 180f, 1.65f, "Ch6_GreenCloth", true), "Maid/SK_Maid", 1.65f);
            SetFloat(maid.Root.GetComponent<CompanionFollower>(), "m_WalkSpeed", 1f);

            var spots = new GameObject("Spots").transform;
            spots.SetParent(city);
            Transform Spot8(string name, Vector3 at, float yaw = 0f) => Marker(name, spots, at, yaw);
            var streetStart = Spot8("StreetStart", OnStreet6(0f, 9.2f));
            var palaceGateSpot = Spot8("PalaceGateSpot", OnStreet6(0f, 69f));
            var hallWaits = new[] { Spot8("HallWaitScarecrow", OnStreet6(2.4f, 77.2f)), Spot8("HallWaitTin", OnStreet6(4.6f, 78.4f)), Spot8("HallWaitLion", OnStreet6(2.2f, 80.8f)) };
            var roomSpot = Spot8("RoomSpot", OnStreet6(k_GuestRoomCentre.x + 0.5f, k_GuestRoomCentre.z));
            var throneDoor = Spot8("ThroneDoor", OnStreet6(0f, k_ThroneRoomCentre.z - k_ThroneRoomRadius));
            var throneStand = Spot8("ThroneStand", OnStreet6(0f, k_ThroneRoomCentre.z + 3.5f));
            // Before the throne's dais, where the new ruler stands (he has no sitting clip yet).
            var throneFront = Spot8("ThroneFront", OnStreet6(0f, k_ThroneRoomCentre.z + 6.2f));
            var guardianGate = Spot8("GuardianGate", OnStreet6(0f, 1.4f), 180f);
            var gateWaits = new[] { Spot8("GateWaitScarecrow", OnGround6(0.2f, -3.6f)), Spot8("GateWaitTin", OnGround6(-1.3f, -3.6f)), Spot8("GateWaitLion", OnGround6(-3.2f, -4.2f)) };
            var guardianPost = Spot8("GuardianPost", OnStreet6(0f, 3.2f), 180f);
            var bellStand = Spot8("BellStand", OnGround6(4.3f, -1.7f));
            var gateStand = Spot8("GateStand", OnGround6(1.6f, -3.5f));
            var returnStart = Spot8("ReturnStart", OnGround6(0f, -16f));
            var soldierPost = Spot8("SoldierPost", OnStreet6(2.6f, 68.4f), 180f);

            // The people who come out and follow her (book XV), for good now on their own legs: all Chapter 6's kinds of person, walking.
            var crowdRoot = new GameObject("Crowd").transform;
            crowdRoot.SetParent(city);
            // One of each kind of citizen in the whole city (N-242, the user's iron rule): Chapter 6's city has one of every kind already but these two, so they are the crowd. Few is fine.
            var kinds = new[] { ("SK_CitizenM", 1.75f), ("SK_Child", 1.2f) };
            var crowd = new List<CompanionFollower>();
            var crowdHomes = new List<Transform>();
            var crowdSquare = new List<Transform>();
            for (int i = 0; i < kinds.Length; i++)
            {
                var (model, high) = kinds[i];
                float side = i % 2 == 0 ? -1f : 1f;
                float z = 13f + i * 2.5f;
                var home = OnStreet6(side * 3.6f, z);
                var person = Person6("CrowdPerson", crowdRoot, home, side < 0f ? 90f : -90f, high, i % 3 == 0 ? "Ch6_GreenClothDark" : "Ch6_GreenCloth", true);
                person = WithFigure6(person, "Citizen/" + model, high);
                var follower = person.Root.GetComponent<CompanionFollower>();
                SetFloat(follower, "m_FollowDistance", 4.5f + (i % 5));
                SetFloat(follower, "m_CatchUpDistance", 14f);
                SetFloat(follower, "m_WalkSpeed", 1.5f);
                SetFloat(follower, "m_RunSpeed", 2.8f);
                crowd.Add(follower);
                crowdHomes.Add(Spot8("CrowdHome", home));
                // A ring about the balloon's place, a gap toward the east for her to come and go by; its palace side pulled back onto the square, well short of the palace door (N-177).
                float angle = Mathf.Lerp(150f, 210f, i / Mathf.Max(1f, kinds.Length - 1f)) * Mathf.Deg2Rad;     // west of the balloon, facing it
                var standAt = Ch8Layout.BalloonAt + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (8f + (i % 3) * 1.1f);
                standAt.z = Mathf.Min(standAt.z, palaceGateSpot.position.z - 4f);
                crowdSquare.Add(Spot8("CrowdSquare", standAt));
            }

            // Dorothy, Toto, the three, each with what the Winkies gave them.
            var player = BuildDorothy(returnStart.position, 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(returnStart.position + new Vector3(0.9f, 0f, -0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var cast = new GameObject("Cast").transform;
            cast.SetParent(environment.transform);
            var scarecrow = ScarecrowFigure(cast, returnStart.position + new Vector3(-1.6f, 0f, -1.6f), 0f, out _);
            var tinMan = TinBoxFigure(cast, returnStart.position + new Vector3(1.8f, 0f, -2.2f), 0f, out _);
            var lion = LionFigure(cast, returnStart.position + new Vector3(-0.4f, 0f, -4.2f), 0f, out _);
            lion.GetComponent<NavMeshAgent>().enabled = true;
            lion.GetComponent<CompanionFollower>().enabled = true;

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;
            RoomZone6("GateRoomZone", city, gateRoom.Room.position + new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f), rig.Look, 2.6f, 25f);
            RoomZone6("HallZone", city, new Vector3(0f, 2.5f, k_PalaceCentre.z), new Vector3(19f, 5f, 19f), rig.Look, 3.6f, 30f);
            RoomZone6("GuestRoomZone", city, new Vector3(k_GuestRoomCentre.x, 2f, k_GuestRoomCentre.z), new Vector3(6.5f, 3.6f, 5.5f), rig.Look, 2.4f, 20f);
            RoomZone6("CorridorZone", city, new Vector3(0f, 2.5f, k_PalaceCentre.z + 10.5f), new Vector3(3.6f, 5f, 3f), rig.Look, 2.6f, 25f);

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch8VolumePath, 0f);
            OzPost(volume.sharedProfile);
            if (City2Ready)
                City2Post(volume.sharedProfile);
            Ch8Glow(volume.sharedProfile);
            BuildCh8PalaceLight(city);
            Ch8GlowMaterials(city);
            BuildCh8Beams(city);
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
            var director = systems.AddComponent<Ch8Director>();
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
            Set(director, "m_Sun", sun);
            Set(director, "m_City", city.gameObject);
            Set(director, "m_Country", land.gameObject);

            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_Lion", lion);
            Set(director, "m_LionFollower", lion.GetComponent<CompanionFollower>());
            Set(director, "m_Guardian", guardian.Root);
            Set(director, "m_GuardianFollower", guardian.Root.GetComponent<CompanionFollower>());
            Set(director, "m_Soldier", soldier.Root);
            Set(director, "m_SoldierFollower", soldier.Root.GetComponent<CompanionFollower>());
            Set(director, "m_Maid", maid.Root);
            Set(director, "m_MaidFollower", maid.Root.GetComponent<CompanionFollower>());
            SetArray(director, "m_Crowd", crowd.Cast<Object>().ToArray());
            SetArray(director, "m_CrowdHomes", crowdHomes.Cast<Object>().ToArray());
            SetArray(director, "m_CrowdOnSquare", crowdSquare.Cast<Object>().ToArray());
            SetArray(director, "m_Standers", street.Standers.Cast<Object>().ToArray());
            SetArray(director, "m_Hellos", street.Hellos.Cast<Object>().ToArray());
            Object.DestroyImmediate(street.Lemonade.gameObject);     // the lemonade is Chapter 6's story

            Set(director, "m_ReturnStart", returnStart);
            Set(director, "m_RingBell", gate.Bell);
            Set(director, "m_BellSwing", gate.BellSwing);
            Set(director, "m_BellStand", bellStand);
            Set(director, "m_GateStand", gateStand);
            SetArray(director, "m_GateWaits", gateWaits.Cast<Object>().ToArray());
            SetArray(director, "m_GateLeaves", gate.Leaves.Cast<Object>().ToArray());
            SetArray(director, "m_InnerLeaves", gateRoom.InnerLeaves.Cast<Object>().ToArray());
            SetArray(director, "m_CurtainHalves", gateRoom.CurtainHalves.Cast<Object>().ToArray());
            Set(director, "m_CurtainBar", gateRoom.CurtainBar);
            Set(director, "m_CurtainAt", gateRoom.PassCurtain.transform);
            Object.DestroyImmediate(gateRoom.PassCurtain.GetComponent<Interactable>());     // he draws it himself this time
            Set(director, "m_GuardianGate", guardianGate);
            Set(director, "m_GuardianPost", guardianPost);
            Set(director, "m_StreetStart", streetStart);
            Set(director, "m_PalaceGateSpot", palaceGateSpot);
            SetArray(director, "m_PalaceLeaves", palace.GateLeaves.Cast<Object>().ToArray());
            Set(director, "m_SoldierPost", soldierPost);
            SetArray(director, "m_HallWaits", hallWaits.Cast<Object>().ToArray());
            Set(director, "m_RoomSpot", roomSpot);
            Set(director, "m_GoToBed", palace.GoToBed);
            Set(director, "m_ThroneDoor", throneDoor);
            Set(director, "m_ThroneStand", throneStand);
            Set(director, "m_ThroneFront", throneFront);
            SetArray(director, "m_ThroneLeaves", palace.ThroneLeaves.Cast<Object>().ToArray());
            Set(director, "m_ThroneBar", palace.ThroneBar);
            Set(director, "m_AskThrone", palace.AskThrone);
            Set(director, "m_LeaveThrone", Spot("LeaveThrone", palace.ThroneRoom, OnStreet6(0f, k_ThroneRoomCentre.z - k_ThroneRoomRadius + 1.3f, 1f), Ch8("ch8_prompt_door"), 3f, null));
            Set(director, "m_LieClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_LieDown.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_StandUpClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_StandUpHolding.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));

            // N-167: the same emerald as in Chapter 6 (one id), in the same place; the wall comes down with the screen.
            HideEmerald(palace.ThroneRoom, palace.EmeraldBehindScreen.position, 6, suffix: "screen", order: 8);
            Set(director, "m_ScreenWall", palace.ScreenWall);
            var screenParts = palace.ThroneRoom.GetComponentsInChildren<Transform>(true).Where(t => t.parent == palace.ThroneRoom && (t.name == "EC_Screen" || t.name == "EC_ScreenWing")).OrderBy(t => t.name == "EC_Screen" ? 0 : 1).ToArray();
            if (screenParts.Length != 3)
                throw new System.Exception($"Chapter 8: {screenParts.Length} screen parts, not 3");
            SetArray(director, "m_ScreenParts", screenParts.Cast<Object>().ToArray());
            palace.OzChair.gameObject.SetActive(true);
            // The great Head stays hidden: he doesn't appear in any of his shapes this time.
            palace.GreatHead.gameObject.SetActive(false);

            BuildCh8Oz(director, palace, people, screenParts[0]);
            BuildCh8Balloon(director, city, people, toto.transform);
            BuildCh8Gifts(director, player.transform, toto.transform, scarecrow, tinMan, lion);
            BuildCh8Sky(director, environment.transform, player.transform, tinMan);
            BuildCh8Quadling(director, environment.transform, player.transform, toto.transform, scarecrow, tinMan, lion);
            BuildCh8Art(director);
            BuildCh8Stockings(director, player.transform);
            BuildCh8BareHead(director, player.transform);
            DressCh8(director);

            RoadClearance.Apply(scene);
            BakeCity2Probes(environment.transform);
            EditorSceneManager.SaveScene(scene, k_Ch8ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Built {k_Ch8ScenePath}");
        }

        /// <summary>Open the chapter in the editor at its checkpoint, ready for Play.</summary>
        [MenuItem("YBR/Dev/Open Chapter 8 at its checkpoint")]
        public static void OpenChapter8()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(k_Ch8ScenePath);
            Debug.Log($"[YBR] Chapter 8 will start at {(Ch8Director.Stage)PlayerPrefs.GetInt(Ch8Director.k_StageKey, 0)}");
        }

        static void Ch8StartAt(Ch8Director.Stage stage)
        {
            PlayerPrefs.SetInt(Ch8Director.k_StageKey, (int)stage);
            PlayerPrefs.Save();
            OpenChapter8();
        }

        [MenuItem("YBR/Dev/Chapter 8 from/0 Return")] static void Ch8From0() => Ch8StartAt(Ch8Director.Stage.Return);
        [MenuItem("YBR/Dev/Chapter 8 from/1 Humbug")] static void Ch8From1() => Ch8StartAt(Ch8Director.Stage.Humbug);
        [MenuItem("YBR/Dev/Chapter 8 from/2 Gifts")] static void Ch8From2() => Ch8StartAt(Ch8Director.Stage.Gifts);
        [MenuItem("YBR/Dev/Chapter 8 from/3 Balloon")] static void Ch8From3() => Ch8StartAt(Ch8Director.Stage.Balloon);
        [MenuItem("YBR/Dev/Chapter 8 from/4 Throne")] static void Ch8From4() => Ch8StartAt(Ch8Director.Stage.Throne);
        [MenuItem("YBR/Dev/Chapter 8 from/5 Glinda")] static void Ch8From5() => Ch8StartAt(Ch8Director.Stage.Glinda);
        [MenuItem("YBR/Dev/Chapter 8 from/6 Farewell")] static void Ch8From6() => Ch8StartAt(Ch8Director.Stage.Farewell);
        [MenuItem("YBR/Dev/Chapter 8 from/7 Home")] static void Ch8From7() => Ch8StartAt(Ch8Director.Stage.Home);

        /// <summary>The little old man behind the screen (ART-166), and his tricks in the corner behind him. All hidden until the screen goes over; solid, the Head and the Beast; the cotton ball hangs, not solid.</summary>
        static void BuildCh8Oz(Ch8Director director, PalaceParts palace, Transform people, Transform screen)
        {
            var away = -screen.forward;     // toward the wall
            var oz = WithFigure6(Person6("OZ_LittleOldMan", people, screen.position + away * 0.5f + screen.right * 1.0f, screen.eulerAngles.y, 1.55f, "Ch6_Wood", true), "LittleOldMan/SK_LittleOldMan", 1.55f);
            oz.Root.gameObject.SetActive(false);
            Set(director, "m_Oz", oz.Root);
            Set(director, "m_OzFollower", oz.Root.GetComponent<CompanionFollower>());

            Mat("Ch8_Paper", new Color(0.85f, 0.78f, 0.62f));
            Mat("Ch8_Skin", new Color(0.36f, 0.26f, 0.16f));
            Mat("Ch8_Cotton", new Color(0.92f, 0.9f, 0.84f));
            Mat("Ch8_LadyDress", new Color(0.62f, 0.86f, 0.66f));
            var tricks = new GameObject("Tricks").transform;
            tricks.SetParent(palace.ThroneRoom);
            var middle = palace.OzChair.position + away * 1.7f;
            tricks.position = middle;
            // Each of 建模's four (docs/reviews/ch8-tricks) in place of its box when it is in: fronts to the room, on the floor. The boxes stay as the colliders where they fit.
            var facing = Quaternion.LookRotation(screen.forward);
            GameObject Trick(string model, Vector3 at, Quaternion turn)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch8PropArt.Dir}/{model}.fbx");
                if (asset == null)
                    return null;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, tricks);
                instance.transform.SetPositionAndRotation(at, turn);
                foreach (var c in instance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                return instance;
            }
            GameObject Solid(string name, Vector3 floorAt, Quaternion turn, Vector3 size, Vector3 centre, string material)
            {
                var box = Box(name, tricks, floorAt, size, material);
                box.transform.rotation = turn;
                box.transform.position = floorAt + turn * centre;
                box.layer = k_HouseLayer;
                return box;
            }

            // The paper Head on its cart (the cart's own model, the Head Chapter 6's at a third of its size), the Lady's dress and mask, the Beast of skins and slats side on, the cotton ball hung up.
            var cartAt = middle - screen.right * 1.3f;
            var head = Solid("TrickHead", cartAt, facing, new Vector3(1.3f, 1.6f, 1.2f), new Vector3(0f, 0.8f, 0f), "Ch8_Paper");
            if (Trick("SM_TrickHead", cartAt, facing) is { } cart)
            {
                head.GetComponent<Renderer>().enabled = false;
                var bigHead = palace.GreatHead.Find("SM_OZ_GreatHead2") ?? palace.GreatHead.Find("SM_OZ_GreatHead");
                if (bigHead != null)
                {
                    var paper = Object.Instantiate(bigHead.gameObject, cart.transform);
                    paper.name = "PaperHead";
                    paper.SetActive(true);
                    paper.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.335f, 0f), Quaternion.identity);
                    paper.transform.localScale = Vector3.one * 0.32f;
                    foreach (var c in paper.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(c);
                }
            }
            Set(director, "m_TrickHead", head.transform);
            var ladyAt = middle - screen.right * 0.1f;
            var lady = Solid("TrickLady", ladyAt, facing, new Vector3(0.9f, 1.75f, 0.75f), new Vector3(0f, 0.875f, 0f), "Ch8_LadyDress");
            if (Trick("SM_TrickLady", ladyAt, facing) != null)
                lady.GetComponent<Renderer>().enabled = false;
            var beastAt = middle + screen.right * 1.5f;
            var beastTurn = Quaternion.LookRotation(screen.right);     // its long side to the room
            var beast = Solid("TrickBeast", beastAt, beastTurn, new Vector3(0.85f, 1.75f, 2.25f), new Vector3(0f, 0.875f, 0.22f), "Ch8_Skin");
            if (Trick("SM_TrickBeast", beastAt, beastTurn) != null)
                beast.GetComponent<Renderer>().enabled = false;
            var cottonAt = middle + screen.right * 0.75f + Vector3.up * 2.1f;
            var cotton = Box("TrickCotton", tricks, cottonAt, new Vector3(0.65f, 0.65f, 0.65f), "Ch8_Cotton", false);
            if (Trick("SM_TrickFire", cottonAt, facing) != null)
                cotton.GetComponent<Renderer>().enabled = false;
            Set(director, "m_Tricks", tricks);
        }

        /// <summary>The balloon and all that goes with it (the Throne Room's sewing table too); graybox for 建模's SM_Balloon.</summary>
        static void BuildCh8Balloon(Ch8Director director, Transform city, Transform people, Transform toto)
        {
            Mat("Ch8_SilkLight", new Color(0.56f, 0.82f, 0.52f));
            Mat("Ch8_SilkDark", new Color(0.12f, 0.42f, 0.26f));
            Mat("Ch8_SilkEmerald", new Color(0.05f, 0.62f, 0.42f));
            Mat("Ch8_Basket", new Color(0.62f, 0.5f, 0.3f));
            Mat("Ch8_Rope", new Color(0.72f, 0.66f, 0.5f));
            Mat("Ch8_Wood", new Color(0.4f, 0.27f, 0.16f));
            var fireLook = Mat("Ch8_Fire", new Color(1f, 0.5f, 0.1f));
            fireLook.EnableKeyword("_EMISSION");
            fireLook.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.1f) * 4f);
            EditorUtility.SetDirty(fireLook);

            // On the sewing table, in the Throne Room, west of the throne.
            var tableAt = OnStreet6(-5.4f, k_ThroneRoomCentre.z + 1.5f);
            var table = Box("SewTable", city, tableAt + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 0.8f), "Ch6_Wood");
            table.layer = k_HouseLayer;
            var silk = new List<GameObject>();
            foreach (var (name, x) in new[] { ("Ch8_SilkLight", -0.5f), ("Ch8_SilkDark", 0f), ("Ch8_SilkEmerald", 0.5f) })
            {
                var strip = Box("Silk", city, tableAt + new Vector3(x, 0.82f, 0f), new Vector3(0.45f, 0.03f, 0.7f), name, false);
                strip.layer = k_IgnoreRaycastLayer;
                silk.Add(strip);
            }
            // 建模's table and its three strips (docs/reviews/ch8-sewing) in place of the boxes when they are in; the table's box stays as its collider.
            var tableModel = Ch8Prop("SM_SewTable", city);
            if (tableModel != null)
            {
                tableModel.transform.SetPositionAndRotation(tableAt, Quaternion.identity);
                table.GetComponent<Renderer>().enabled = false;
            }
            var strips = Ch8Prop("SM_SilkStrips", city);
            if (strips != null)
            {
                strips.transform.SetPositionAndRotation(tableAt, Quaternion.identity);
                var parts = new[] { "SilkLight", "SilkDark", "SilkEmerald" }.Select(n => strips.transform.Find(n)?.gameObject).ToArray();
                if (parts.All(p => p != null))
                {
                    foreach (var box in silk)
                        Object.DestroyImmediate(box);
                    silk = parts.ToList();
                }
            }
            SetArray(director, "m_SilkOnTable", silk.Cast<Object>().ToArray());
            Set(director, "m_SewSpot", Spot("SewSpot", city, tableAt + Vector3.up, Ch8("ch8_prompt_sew"), 2.6f, table.GetComponent<Renderer>()));
            Set(director, "m_SewTableSide", Marker("SewSide", city, tableAt + new Vector3(0f, 0f, 1.15f)));

            var root = new GameObject("Balloon") { layer = k_IgnoreRaycastLayer }.transform;
            root.SetParent(city);
            root.position = Ch8Layout.BalloonAt;
            var bag = new GameObject("Bag").transform;
            bag.SetParent(root, false);
            bag.localPosition = new Vector3(0f, 6.2f, 0f);
            void Ball(string material, Vector3 size, float yaw)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.name = "Silk";
                Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.transform.SetParent(bag, false);
                ball.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                ball.transform.localScale = size;
                ball.GetComponent<Renderer>().sharedMaterial = Mat(material, Color.white);
                ball.layer = k_IgnoreRaycastLayer;
            }
            Ball("Ch8_SilkEmerald", new Vector3(6.5f, 7.6f, 6.5f), 0f);
            // Long stripes of the other two greens over it, until the real gores are modelled.
            for (int i = 0; i < 8; i++)
                Ball(i % 2 == 0 ? "Ch8_SilkLight" : "Ch8_SilkDark", new Vector3(6.56f, 7.66f, 0.9f), i * 22.5f);

            var basket = Box("Basket", root, root.position + Vector3.up * 0.45f, new Vector3(1.4f, 0.9f, 1.1f), "Ch8_Basket");
            basket.layer = k_IgnoreRaycastLayer;
            foreach (var (x, z) in new[] { (-0.65f, -0.5f), (0.65f, -0.5f), (-0.65f, 0.5f), (0.65f, 0.5f) })
            {
                var rope = Box("Rope", root, root.position + new Vector3(x * 1.2f, 1.75f, z * 1.2f), new Vector3(0.03f, 1.8f, 0.03f), "Ch8_Rope", false);
                rope.layer = k_IgnoreRaycastLayer;
            }
            var tether = Box("Tether", city, root.position + new Vector3(1.5f, 0.3f, 0f), new Vector3(2f, 0.04f, 0.04f), "Ch8_Rope", false);
            tether.layer = k_IgnoreRaycastLayer;
            Set(director, "m_BalloonTether", tether);
            var pileAt = root.position + new Vector3(-2.6f, 0f, 1.6f);
            var pile = Box("WoodPile", city, pileAt + Vector3.up * 0.35f, new Vector3(1.6f, 0.7f, 1f), "Ch8_Wood");
            pile.layer = k_IgnoreRaycastLayer;
            if (Ch8Prop("SM_WoodPile", city) is { } woodPile)
            {
                woodPile.transform.SetPositionAndRotation(pileAt, Quaternion.identity);
                pile.GetComponent<Renderer>().enabled = false;
                pile.transform.position = pileAt + Vector3.up * 0.3f;
                pile.transform.localScale = new Vector3(1.6f, 0.6f, 1f);
                var block = Box("ChoppingBlock", city, pileAt + new Vector3(-1.15f, 0.16f, -0.2f), new Vector3(0.4f, 0.32f, 0.4f), "Ch8_Wood");
                block.GetComponent<Renderer>().enabled = false;
                block.layer = k_IgnoreRaycastLayer;
            }
            Set(director, "m_Balloon", root);
            Set(director, "m_BalloonBag", bag);
            Set(director, "m_BasketFloor", Marker("BasketFloor", root, root.position + Vector3.up * 0.14f));

            var fire = Box("Fire", city, root.position + new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.7f, 0.7f), "Ch8_Fire", false);
            fire.layer = k_IgnoreRaycastLayer;
            var flame = new GameObject("Glow").AddComponent<Light>();
            flame.transform.SetParent(fire.transform, false);
            flame.type = LightType.Point;
            flame.color = new Color(1f, 0.6f, 0.25f);
            flame.intensity = 4f;
            flame.range = 9f;
            if (Ch8Prop("SM_Bonfire", fire.transform) is { } bonfire)
            {
                // The fire under the bag (book XVII), its logs solid so nobody stands in it: a box on the ignored layer, there only while the fire is.
                bonfire.transform.SetPositionAndRotation(root.position, Quaternion.identity);
                bonfire.transform.localScale = Vector3.one / 0.7f;
                fire.GetComponent<Renderer>().enabled = false;
                var logs = bonfire.AddComponent<BoxCollider>();
                logs.center = new Vector3(0f, 0.2f, 0f);
                logs.size = new Vector3(0.8f, 0.4f, 0.8f);
            }
            Set(director, "m_Fire", fire);

            // The kitten at the far side of the crowd, and Toto's way to her. Press F on him, wherever he is.
            var kittenSpot = Marker("KittenSpot", city, OnStreet6(-6f, 69f));
            Set(director, "m_KittenSpot", kittenSpot);
            Mat("Ch8_Kitten", new Color(0.86f, 0.74f, 0.52f));
            var kitten = Box("Kitten", city, kittenSpot.position + new Vector3(0.8f, 0.12f, 0.7f), new Vector3(0.14f, 0.2f, 0.32f), "Ch8_Kitten", false);
            kitten.layer = k_IgnoreRaycastLayer;
            // 美术流水线's Tripo kitten (f39d2d44, Generic, 0.32 m long, head along its +z): on her feet inside the box, which carries her. Not solid, like the box.
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{k_CharacterArt}/Kitten/SK_Kitten.fbx") is { } kittenModel)
            {
                var cat = (GameObject)PrefabUtility.InstantiatePrefab(kittenModel, city);
                cat.name = "SK_Kitten";
                cat.transform.SetPositionAndRotation(kitten.transform.position + Vector3.down * 0.1f, kitten.transform.rotation);
                var fur = FigureMaterial("Kitten/SK_Kitten");
                foreach (var renderer in cat.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = fur;
                foreach (var part in cat.GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer = k_IgnoreRaycastLayer;
                cat.transform.SetParent(kitten.transform, true);
                kitten.GetComponent<Renderer>().enabled = false;
            }
            Set(director, "m_Kitten", kitten);
            var pick = Spot("PickToto", toto, toto.position + Vector3.up * 0.3f, Ch8("ch8_prompt_toto"), 2f, null);
            pick.transform.SetParent(toto, true);
            Set(director, "m_PickToto", pick);
        }

        /// <summary>What they all came to carry: Chapter 7's gifts and cap on their bones as that chapter hangs them; the pins and the patch from Oz, for later. Not solid.</summary>
        static void BuildCh8Gifts(Ch8Director director, Transform player, Transform toto, Transform scarecrow, Transform tin, Transform lion)
        {
            var gifts = new List<Object>();
            Animator Rig(Transform figure) => figure.GetComponentInChildren<Animator>(true);
            Transform Named(Transform figure, string part) => figure.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.ToLowerInvariant().Contains(part) && !t.name.ToLowerInvariant().EndsWith("_end"))
                .OrderBy(t => t.GetComponentsInParent<Transform>(true).Length).FirstOrDefault() ?? throw new System.Exception($"Chapter 8: {figure.name} has no bone {part}");
            void On(string model, Transform bone, Vector3 world, Quaternion rotation)
            {
                var mount = BoneMount(model + "Mount", bone, world, rotation);
                Ch7Model(model, mount);
                gifts.Add(mount.gameObject);
            }
            var lionHead = Named(lion, "head_1");
            On("SM_GiftCollarLion", lionHead, lionHead.position, Rig(lion).transform.rotation);
            var totoNeck = Named(toto, "neck");
            On("SM_GiftCollarToto", totoNeck, totoNeck.position, Rig(toto).transform.rotation);
            totoNeck.Find("SM_GiftCollarTotoMount").localPosition = new Vector3(0f, -0.0107f, -0.016f);
            var wrist = Rig(player).GetBoneTransform(HumanBodyBones.LeftHand);
            On("SM_GiftBracelet", wrist, wrist.position, wrist.rotation);
            wrist.Find("SM_GiftBraceletMount").SetLocalPositionAndRotation(new Vector3(0.0624f, -2.1475f, -0.1169f), Quaternion.Euler(359.18f, 270.51f, 177.92f));

            var grip = Named(tin, "axegrip");
            var oldAxe = grip.Find("SM_TinAxe") ?? throw new System.Exception("Chapter 8: no SM_TinAxe in his fist");
            var newAxe = Ch7Model("SM_GiftAxe", grip);
            newAxe.transform.SetLocalPositionAndRotation(oldAxe.localPosition, oldAxe.localRotation * Quaternion.Euler(0f, 180f, 0f));
            gifts.Add(newAxe);
            Set(director, "m_OldAxe", oldAxe.gameObject);
            var canHand = Rig(tin).GetBoneTransform(HumanBodyBones.LeftHand);
            var fist = canHand.position + (canHand.position - Rig(tin).GetBoneTransform(HumanBodyBones.LeftLowerArm).position).normalized * 0.08f;
            On("SM_GiftOilCan", canHand, fist + tin.rotation * new Vector3(0.09f, -0.12f, 0f), tin.rotation);
            var stick = Ch7Model("SM_GiftStick", scarecrow);
            stick.AddComponent<Ch7HeldUpright>().Configure(Rig(scarecrow).GetBoneTransform(HumanBodyBones.RightHand), scarecrow);
            gifts.Add(stick);
            SetArray(director, "m_Gifts", gifts.ToArray());

            var capHead = Rig(player).GetBoneTransform(HumanBodyBones.Head);
            var capMount = BoneMount("CapOnHead", capHead, capHead.position, capHead.rotation);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(k_DorothyBareHeadPath) != null)
            {
                // On her hair, the sunbonnet off (N-175; 建模's numbers, e8562fbc): 0.64 of the old size, tipped back 6 degrees, the brim on her hair.
                capMount.SetLocalPositionAndRotation(new Vector3(1.4008f, 9.9816f, 0.3023f), Quaternion.Euler(341.91f, 257.91f, 0f));
                capMount.localScale *= 0.64f;
            }
            else
                capMount.SetLocalPositionAndRotation(new Vector3(4.4052f, 8.3434f, 0.932f), Quaternion.Euler(327.91f, 257.91f, 0f));
            var cap = Ch7Model("SM_GoldenCap", capMount);
            cap.SetActive(false);      // carried, not worn, in this chapter (the director keeps it off): one hat, the bonnet
            Set(director, "m_Cap", cap);

            // A prickle of pins and needles out of his crown (book XVI), a square of new tin on the left of the breast.
            Mat("Ch8_Pin", new Color(0.82f, 0.84f, 0.88f));
            var crown = Rig(scarecrow).GetBoneTransform(HumanBodyBones.Head);
            var pins = BoneMount("Pins", crown, crown.position + Vector3.up * 0.2f, scarecrow.rotation);
            if (Ch8Prop("SM_Pins", pins) == null)     // 建模's 56 pins, or 16 graybox needles
            {
                var pinRandom = new System.Random(81);
                for (int i = 0; i < 16; i++)
                {
                    var needle = Box("Pin", pins, Vector3.zero, new Vector3(0.006f, 0.1f, 0.006f), "Ch8_Pin", false);
                    needle.layer = k_IgnoreRaycastLayer;
                    needle.transform.localPosition = new Vector3((float)pinRandom.NextDouble() * 0.16f - 0.08f, (float)pinRandom.NextDouble() * 0.04f, (float)pinRandom.NextDouble() * 0.16f - 0.08f);
                    needle.transform.localRotation = Quaternion.Euler((float)pinRandom.NextDouble() * 50f - 25f, 0f, (float)pinRandom.NextDouble() * 50f - 25f);
                }
            }
            Set(director, "m_Pins", pins.gameObject);
            var chest = Rig(tin).GetBoneTransform(HumanBodyBones.Chest) ?? Rig(tin).GetBoneTransform(HumanBodyBones.Spine);
            // On the left of his breast, his own left (book XVI), against the tin: measured by 建模 from Spine1, or from Spine2 when that is what Chest maps to.
            var onChest = chest.name.Contains("Spine2") ? new Vector3(-0.0615f, 0.001f, 0.1255f) : new Vector3(-0.0615f, 0.1134f, 0.1185f);
            var patch = BoneMount("Patch", chest, chest.position + tin.rotation * onChest, tin.rotation);
            if (Ch8Prop("SM_TinPatch", patch) == null)
            {
                var square = Box("Tin", patch, Vector3.zero, new Vector3(0.09f, 0.09f, 0.008f), "Ch8_Pin", false);
                square.layer = k_IgnoreRaycastLayer;
                square.transform.localPosition = Vector3.zero;
            }
            Set(director, "m_Patch", patch.gameObject);

            // On Glinda's lap until the Monkeys are free: set in BuildCh8Quadling.
        }

        /// <summary>One of 建模's small Chapter 8 pieces (docs/reviews/ch8-gifts) at its mount's origin, no colliders, ignored layer; null when it isn't in.</summary>
        static GameObject Ch8Prop(string model, Transform mount)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch8PropArt.Dir}/{model}.fbx");
            if (asset == null)
                return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, mount);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var c in t.GetComponents<Collider>())
                    Object.DestroyImmediate(c);
            }
            return instance;
        }

        /// <summary>
        /// The Monkeys and their King as Chapter 7 has them (N-219): Tripo's SK_WingedMonkey, its wings beating by themselves, its body leaning and rising with them (Ch7Flyer).
        /// High above, off until wanted. Solid like every character: a capsule, kinematic, on the ignored layer (Ch7Figure), not that anyone meets them.
        /// </summary>
        static void BuildCh8Sky(Ch8Director director, Transform parent, Transform player, Transform tin)
        {
            var flock = new GameObject("Monkeys").transform;
            flock.SetParent(parent);
            Transform Monkey(string name, float height)
            {
                var monkey = Ch7Figure(name, flock, new Vector3(0f, 30f, -30f), 180f, height, k_MonkeyHeight, "WingedMonkey/SK_WingedMonkey");
                var rig = monkey.GetComponentInChildren<Animator>();
                Object.DestroyImmediate(monkey.GetComponent<HumanoidAnimator>());
                if (rig.TryGetComponent<FootGrounder>(out var grounder))
                    Object.DestroyImmediate(grounder);
                monkey.gameObject.AddComponent<Ch7Flyer>().Configure(monkey.Find("Visual"), height * 0.55f);
                monkey.gameObject.SetActive(false);
                return monkey;
            }
            var monkeys = new List<Transform>();
            for (int i = 0; i < 4; i++)
                monkeys.Add(Monkey($"Monkey{i:00}", k_MonkeyHeight));
            SetArray(director, "m_Monkeys", monkeys.Cast<Object>().ToArray());
            var king = Monkey("MonkeyKing", 1.5f);
            // His chain and ruff, as in Chapter 7 (建模's numbers for a 1.5 m King).
            var kingRig = king.GetComponentInChildren<Animator>();
            var kingChest = kingRig.GetBoneTransform(HumanBodyBones.UpperChest) ?? kingRig.GetBoneTransform(HumanBodyBones.Chest);
            foreach (var thing in new[] { "SM_MonkeyKingChain", "SM_MonkeyKingRuff" })
                Ch7Model(thing, BoneMount(thing + "Mount", kingChest, king.position + king.rotation * new Vector3(-0.003f, 1.14f, 0.09f), king.rotation));
            Set(director, "m_King", king);

            // The Tin Woodman's tears: F on him, for the one time it is asked.
            var wipe = Spot("WipeTin", tin, tin.position + Vector3.up * 1f, Ch8("ch8_prompt_towel"), 2.4f, null);
            wipe.transform.SetParent(tin, true);
            Set(director, "m_WipeTin", wipe);
        }

        /// <summary>
        /// Glinda's castle on the edge of the desert, everything red (book XIX, XXIII), all boxes for 建模: a road, the castle with the ruby throne in its hall, an open arch west to the terrace, the desert beyond with the sun over it.
        /// </summary>
        static void BuildCh8Quadling(Ch8Director director, Transform parent, Transform player, Transform toto, Transform scarecrow, Transform tinMan, Transform lion)
        {
            Mat("Ch8_RedLand", new Color(0.62f, 0.27f, 0.22f));
            Mat("Ch8_RedStone", new Color(0.72f, 0.26f, 0.22f));
            Mat("Ch8_RedDark", new Color(0.45f, 0.14f, 0.14f));
            Mat("Ch8_Ruby", new Color(0.8f, 0.05f, 0.12f));
            Mat("Ch8_Sand", new Color(0.84f, 0.72f, 0.5f));
            Mat("Ch8_Road", new Color(0.58f, 0.32f, 0.28f));
            Mat("Ch8_White", new Color(0.95f, 0.94f, 0.92f));
            Mat("Ch8_RedHair", new Color(0.6f, 0.18f, 0.08f));
            var root = new GameObject("Quadling").transform;
            root.SetParent(parent);
            Vector3 Q(float x, float z, float y = 0f) => Ch8Layout.Q(x, z) + Vector3.up * y;
            GameObject Solid(string name, Vector3 at, Vector3 size, string material) => Ch7Solid(name, root, at, size, material);

            Solid("Ground", Q(45f, 0f, -1f), new Vector3(104f, 1f, 160f), "Ch8_RedLand").layer = k_HouseLayer;
            Solid("TerraceFloor", Q(-15f, 7f, -1f), new Vector3(16f, 1f, 22f), "Ch8_RedStone").layer = k_HouseLayer;
            // The desert: a long way off and below, nobody walks on it. The rail keeps her from it.
            Box("Desert", root, Q(-413.5f, 0f, -3f), new Vector3(813f, 1f, 900f), "Ch8_Sand", false);     // right up under the terrace's walls, so nothing shows through beside it

            // The castle: x -8..8, z 0..16, 8 high, the door south, the arch west.
            const float wallHigh = 8f;
            Solid("WallSouthL", Q(-5f, 0f), new Vector3(6f, wallHigh, 0.6f), "Ch8_RedStone");
            Solid("WallSouthR", Q(5f, 0f), new Vector3(6f, wallHigh, 0.6f), "Ch8_RedStone");
            Solid("OverDoor", Q(0f, 0f, 4f), new Vector3(4f, wallHigh - 4f, 0.6f), "Ch8_RedStone");
            Solid("WallNorth", Q(0f, 16f), new Vector3(16.6f, wallHigh, 0.6f), "Ch8_RedStone");
            Solid("WallEast", Q(8f, 8f), new Vector3(0.6f, wallHigh, 16.6f), "Ch8_RedStone");
            Solid("WallWestS", Q(-8f, 2.2f), new Vector3(0.6f, wallHigh, 4.4f), "Ch8_RedStone");
            Solid("WallWestN", Q(-8f, 12.2f), new Vector3(0.6f, wallHigh, 7.6f), "Ch8_RedStone");
            Solid("OverArch", Q(-8f, 6.9f, 4.5f), new Vector3(0.6f, wallHigh - 4.5f, 5f), "Ch8_RedStone");
            Solid("Roof", Q(0f, 8f, wallHigh), new Vector3(17f, 0.5f, 17f), "Ch8_RedDark");
            Solid("TowerS", Q(-9f, -1f), new Vector3(3f, 13f, 3f), "Ch8_RedDark");
            Solid("TowerE", Q(9f, -1f), new Vector3(3f, 13f, 3f), "Ch8_RedDark");
            // The rail along the terrace's three open sides.
            Solid("RailWest", Q(-22.6f, 7f), new Vector3(0.4f, 1f, 22f), "Ch8_RedDark");
            Solid("RailSouth", Q(-15f, -3.8f), new Vector3(15f, 1f, 0.4f), "Ch8_RedDark");
            Solid("RailNorth", Q(-15f, 17.8f), new Vector3(15f, 1f, 0.4f), "Ch8_RedDark");
            // Invisible edges: she stays on the road's land.
            foreach (var (name, at, size) in new[] { ("EdgeE", Q(30f, 0f), new Vector3(0.4f, 6f, 160f)), ("EdgeW", Q(-6.5f, -28f), new Vector3(0.4f, 6f, 58f)), ("EdgeNW", Q(-6.5f, 28f), new Vector3(0.4f, 6f, 24f)), ("EdgeS", Q(10f, -60f), new Vector3(60f, 6f, 0.4f)), ("EdgeN", Q(10f, 40f), new Vector3(60f, 6f, 0.4f)) })
                Solid(name, at, size, "Ch8_RedDark").GetComponent<Renderer>().enabled = false;

            // The ruby throne, at the hall's north end, and Glinda on it (standing before it until she has a sitting clip).
            Solid("RubyThrone", Q(0f, 14.6f), new Vector3(2f, 3.2f, 1.2f), "Ch8_Ruby").layer = k_HouseLayer;
            // Glinda comes to the Emerald City (N-201): she belongs to no place, and the director puts her where she is.
            var glinda = Ch7Person("Glinda", parent, Q(0f, 13.4f), 180f, 1.72f, "Ch8_White", "Ch8_RedHair");
            Object.DestroyImmediate(glinda.GetComponent<Ch7Stride>());
            var glindaModel = FigureModel($"{k_CharacterArt}/Glinda/SK_Glinda.fbx");
            if (glindaModel != null)
            {
                var figure = (GameObject)PrefabUtility.InstantiatePrefab(glindaModel, glinda);
                figure.name = "Figure";
                figure.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                ConfigureStoryFigureAnimation(glinda.gameObject, figure);
                var skin = FigureMaterial("Glinda/SK_Glinda");
                foreach (var renderer in figure.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = skin;
                foreach (var child in figure.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                Object.DestroyImmediate(glinda.Find("Visual").gameObject);
                if (SeatGlinda(figure, glindaModel) is { } seated)
                {
                    // "She sat upon a throne of rubies" (book XXIII): on 建模's throne, its seat 0.75 m up on the dais (0.33 + 0.42), so her root 0.30 up and 0.275 m in from the seat's front edge (z 14.02): 2.5 cm further out than first, so the front of her skirt clears the seat's edge.
                    glinda.SetPositionAndRotation(Q(0f, 14.295f, 0.3f), Quaternion.Euler(0f, 180f, 0f));
                    Set(director, "m_GlindaAnimator", seated);
                }
            }
            Set(director, "m_Glinda", glinda);
            var heldCap = Ch7Model("SM_GoldenCap", glinda);
            heldCap.transform.localPosition = new Vector3(0.28f, 1f, 0.2f);
            heldCap.SetActive(false);
            Set(director, "m_GlindasCap", heldCap);
            // The soldier girl keeps the hall's door, inside it (N-180: nobody walks up the road now).
            var guard = Ch7Person("SoldierGirl", root, Q(-2.6f, 1.3f), 0f, 1.62f, "Ch8_RedStone", "Ch8_RedHair");
            Object.DestroyImmediate(guard.GetComponent<Ch7Stride>());
            Set(director, "m_GuardGirl", guard);
            Set(director, "m_CastleDoor", Marker("CastleDoor", root, Q(0f, -1f)));
            Set(director, "m_GlindaStand", Marker("GlindaStand", root, Q(0f, 12.4f)));     // at the foot of her dais

            // The good-byes: F on each as the player chooses. Lion, Tin Woodman, Scarecrow, Glinda (the Director keeps that order). Toto and the heels last.
            // On each of them, so they go where the director stands them (N-201: the good-byes are in the throne room now).
            Interactable Bye(string name, Transform who, string prompt)
            {
                var bye = Spot(name, who, who.position + Vector3.up * 0.2f, Ch8(prompt), 2.6f, null);
                bye.transform.SetParent(who, true);
                return bye;
            }
            SetArray(director, "m_Byes", new Object[]
            {
                Bye("ByeLion", lion, "ch8_prompt_bye_lion"),
                Bye("ByeTin", tinMan, "ch8_prompt_bye_tin"),
                Bye("ByeScarecrow", scarecrow, "ch8_prompt_bye_sc"),
                Bye("ByeGlinda", glinda, "ch8_prompt_bye_glinda"),
            });
            var lift = Spot("LiftToto", toto, toto.position + Vector3.up * 0.4f, Ch8("ch8_prompt_toto_up"), 2.4f, null);
            lift.transform.SetParent(toto, true);
            Set(director, "m_LiftToto", lift);
            var heels = Spot("Heels", player, player.position + Vector3.up * 0.1f, Ch8("ch8_prompt_heels"), 3f, null);
            heels.transform.SetParent(player, true);
            Set(director, "m_Heels", heels);
            Set(director, "m_QuadlingPlace", root.gameObject);
        }

        /// <summary>
        /// Chapter 8's homecoming, built onto the prologue's own farm (N-184, the user: reuse the scene; the new farmhouse, the old red shed).
        /// Called by the prologue's builder. Off until Chapter 8 asks for it (Ch8HomeAgain): the prologue's house, Em and Henry at the door,
        /// his chair and the stick go; the new farmhouse at the old one's place, Henry at the milking by the shed, the cow, Aunt Em's
        /// cabbages west of the house, her watering can on the ground, and a Ch8Director with its home-only switch.
        /// She wakes inside the yard's fence, the new house before her (book XXIV), and walks to Em with the cabbages beside her way, not in it (N-186).
        /// Colliders: the farmhouse (its box), the door stone, the rain barrel, the cow (box), the milking stool, Em and Henry (capsules, kinematic) solid;
        /// the cabbages, the can, the pail and the milk not.
        /// </summary>
        static void BuildCh8HomeAgain(MonoBehaviour prologue, Transform kansas, Transform systems, Light sun, GameObject player, Transform toto, GameObject[] prologueOnly)
        {
            Mat("Ch8_NewBoards", new Color(0.72f, 0.66f, 0.54f));
            Mat("Ch8_Shingles", new Color(0.36f, 0.32f, 0.28f));
            Mat("Ch8_Barn", new Color(0.46f, 0.3f, 0.22f));
            Mat("Ch8_Fence", new Color(0.5f, 0.42f, 0.32f));
            Mat("Ch8_Cow", new Color(0.62f, 0.56f, 0.48f));
            Mat("Ch8_Cabbage", new Color(0.4f, 0.52f, 0.3f));
            Mat("Ch8_Can", new Color(0.5f, 0.52f, 0.54f));
            var lit = Mat("Ch8_LitWindow", new Color(1f, 0.82f, 0.5f));
            lit.EnableKeyword("_EMISSION");
            lit.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.36f) * 2.2f);
            EditorUtility.SetDirty(lit);
            Mat("Ch8_DarkWindow", new Color(0.2f, 0.22f, 0.24f));

            var root = new GameObject("HomeAgain").transform;
            root.SetParent(kansas);
            // The farm's own ground is y 0, the house's place the origin, its door south.
            Vector3 K(float x, float z, float y = 0f) => new(x, y, z);
            GameObject Solid(string name, Vector3 at, Vector3 size, string material) => Ch7Solid(name, root, at, size, material);
            var director = new GameObject("HomeAgainDirector").AddComponent<Ch8Director>();
            director.transform.SetParent(systems);

            // The new farmhouse, 8 x 7 (建模's SM_NewFarmhouse, its own frame the house's place): the box stays as its collider.
            var houseBox = Solid("House", K(0f, 0f), new Vector3(8f, 3.2f, 7f), "Ch8_NewBoards");
            houseBox.layer = k_HouseLayer;
            var houseAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch8PropArt.Dir}/SM_NewFarmhouse.fbx");
            if (houseAsset != null)
            {
                var house = (GameObject)PrefabUtility.InstantiatePrefab(houseAsset, root);
                house.transform.SetPositionAndRotation(K(0f, 0f), Quaternion.identity);
                foreach (var c in house.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                houseBox.GetComponent<Renderer>().enabled = false;
                // v2 (0f866953): a flat stone before the door, 0.27 high, out to z -4.0; a rain barrel off the south-west corner. Both solid, unseen boxes.
                Solid("DoorStone", K(0f, -3.75f), new Vector3(1.7f, 0.27f, 0.5f), "Ch8_NewBoards").GetComponent<Renderer>().enabled = false;
                Solid("RainBarrel", K(-4.48f, -2.75f), new Vector3(0.66f, 0.9f, 0.66f), "Ch8_NewBoards").GetComponent<Renderer>().enabled = false;
                Set(director, "m_HomeDoorLeaf", house.transform.Find("Door"));
                if (house.transform.Find("WindowGlass") is { } glass)
                    Set(director, "m_WindowGlass", glass.GetComponent<Renderer>());
                Set(director, "m_GlassLit", AssetDatabase.LoadAssetAtPath<Material>($"{Ch8PropArt.Dir}/Materials/K8_GlassLit.mat"));
            }
            else
            {
                Box("Roof", root, K(0f, 0f, 3.9f), new Vector3(9f, 1.4f, 8f), "Ch8_Shingles", false).layer = k_HouseLayer;
                Box("Door", root, K(0f, -3.52f, 1.05f), new Vector3(1.1f, 2.1f, 0.06f), "Ch8_Barn", false);
            }
            // The lamp lit in the window at the end.
            var windowOn = new GameObject("WindowLit");
            windowOn.transform.SetParent(root);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(windowOn.transform, false);
            glow.transform.position = K(0f, -5f, 1.6f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.74f, 0.42f);
            glow.intensity = 2.2f;
            glow.range = 8f;
            windowOn.SetActive(false);
            Set(director, "m_WindowLight", windowOn);
            Set(director, "m_HomeDoor", Marker("HomeDoor", root, K(0f, -4.3f)));     // just off the flat stone before the door
            Set(director, "m_GoIn", Spot("GoIn", root, K(0f, -4.3f, 1f), Ch8("ch8_prompt_home"), 2.2f, null));

            // The cow by the old red shed (x 11.5-16.5, z 5-9, its door south), side-on, head east; her box stays as her collider, solid.
            var cowAt = K(18.2f, 2f);
            var cow = Solid("Cow", cowAt, new Vector3(2.3f, 1.45f, 0.8f), "Ch8_Cow");
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{k_CharacterArt}/Cow/SK_Cow.fbx") is { } cowModel)
            {
                var standing = (GameObject)PrefabUtility.InstantiatePrefab(cowModel, root);
                standing.name = "SK_Cow";
                standing.transform.SetPositionAndRotation(cowAt, Quaternion.Euler(0f, 90f, 0f));
                var coat = FigureMaterial("Cow/SK_Cow");
                foreach (var renderer in standing.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = coat;
                cow.GetComponent<Renderer>().enabled = false;
            }
            // Henry on the milking stool at her flank, facing her, in the prologue's sitting clip (seat 0.45 m: the stool raised to it); the pail by the cow.
            var seatAt = cowAt + new Vector3(-0.4f, 0f, -1.25f);
            var stool = Solid("Stool", seatAt, new Vector3(0.36f, 0.45f, 0.36f), "Ch8_Fence");
            if (Ch8Prop("SM_Milking", root) is { } milking)
            {
                milking.transform.SetPositionAndRotation(seatAt, Quaternion.identity);
                stool.GetComponent<Renderer>().enabled = false;
                if (milking.transform.Find("Stool") is { } seat)
                {
                    seat.position = seatAt + Vector3.up * (seat.position.y - milking.transform.position.y);
                    seat.localScale *= 1.45f;
                }
                foreach (var name in new[] { "Pail", "Milk" })
                    if (milking.transform.Find(name) is { } thing)
                        thing.position = cowAt + new Vector3(0.15f, 0f, -0.85f) + Vector3.up * (thing.position.y - milking.transform.position.y);
            }
            float henryHalf = ModelHalfHeight(k_HenryModelPath), emHalf = ModelHalfHeight(k_EmModelPath);
            var henry = StoryFigure("HomeHenry", root, seatAt + Vector3.up * henryHalf, 0f, Color.gray, henryHalf, Color.gray, "Henry/SK_Henry", 1f, out _);
            var henryAnimator = SeatHenry(henry, root, out float henryStandUp, out float henryRise);
            if (root.Find("HenryChair") is { } chair)
                Object.DestroyImmediate(chair.gameObject);
            if (henryAnimator != null)
            {
                Set(director, "m_HenryAnimator", henryAnimator);
                SetFloat(director, "m_HenryStandUp", henryStandUp);
                SetFloat(director, "m_HenryRise", henryRise);
            }
            Set(director, "m_BarnSpot", Marker("BarnSpot", root, K(12.5f, 2.5f)));

            // Her cabbages, west of the house (six by four, 建模's three kinds, each turned its own way), and Em at their east edge, facing them.
            var cabbageRandom = new System.Random(84);
            for (int x = 0; x < 6; x++)
                for (int z = 0; z < 4; z++)
                {
                    var at = K(-11f + x * 0.95f, -5f + z * 1f);
                    var cabbage = Ch8Prop("SM_Cabbage", root);
                    if (cabbage == null)
                    {
                        Box("Cabbage", root, at + Vector3.up * 0.16f, new Vector3(0.5f, 0.32f, 0.5f), "Ch8_Cabbage", false);
                        continue;
                    }
                    cabbage.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (float)cabbageRandom.NextDouble() * 360f, 0f));
                    int keep = cabbageRandom.Next(3);
                    for (int k = 0; k < cabbage.transform.childCount; k++)
                        cabbage.transform.GetChild(k).gameObject.SetActive(k == keep);
                }
            Set(director, "m_EmDoor", Marker("EmDoor", root, K(0f, -4.4f)));     // just off the stone, in the doorway's line
            Set(director, "m_EmCabbages", Marker("EmCabbages", root, K(-5.3f, -3.5f)));
            var em = StoryFigure("HomeEm", root, K(-1f, -2.4f, emHalf), 180f, Color.gray, emHalf, Color.gray, "Em/SK_Em", 1f, out _);
            // The can stands on the ground by her place, between it and the rain barrel, touching nothing (N-186).
            if (Ch8Prop("SM_WateringCan", root) is { } wateringCan)
                wateringCan.transform.SetPositionAndRotation(K(-5.2f, -2.7f), Quaternion.Euler(0f, 200f, 0f));
            else
                Box("WateringCan", root, K(-5.2f, -2.7f, 0.13f), new Vector3(0.2f, 0.25f, 0.3f), "Ch8_Can", false);
            Set(director, "m_Henry", henry);
            Set(director, "m_Em", em);
            Interactable Talk(string name, Transform who, string prompt)
            {
                var talk = Spot(name, who, who.position, Ch8(prompt), 2.4f, null);
                talk.transform.SetParent(who, true);
                return talk;
            }
            Set(director, "m_TalkEm", Talk("TalkEm", em, "ch8_prompt_em"));
            Set(director, "m_TalkHenry", Talk("TalkHenry", henry, "ch8_prompt_henry"));
            // On Toto, so off unless the homecoming turns it on: the prologue never offers it.
            var pat = Spot("PatToto", toto, toto.position + Vector3.up * 0.3f, Ch8("ch8_prompt_toto_pat"), 1.8f, null);
            pat.transform.SetParent(toto, true);
            pat.enabled = false;
            Set(director, "m_PatToto", pat);
            Set(director, "m_KansasPlace", root.gameObject);
            // She wakes inside the fence, the new house before her.
            // She lands outside the yard's fence (N-247: z -12, x -12 to 19.2), off its west end, the house before her (yaw 41 is toward it).
            Set(director, "m_WakeSpot", Marker("WakeSpot", root, K(-14f, -16f), 41f));
            // Where the hug is, before the house west of the door (the picture's place): her mark across the grass (N-249).
            Set(director, "m_HugSpot", Marker("HugSpot", root, K(-1.6f, -7.2f)));

            // Her body for it: SK_DorothyStockings in its look (Chapter 8's), beside the prologue's Kansas one, off. Not solid (her controller is).
            var stockings = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyFolder + "/SK_DorothyStockings.fbx");
            var stockingsLook = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Graybox/Materials/Ch8_DorothyStockings.mat");
            if (stockings != null && stockingsLook != null)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(stockings, player.transform);
                body.name = "BodyOz";
                body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = body.GetComponent<Animator>() ?? body.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterArt.DorothyControllerPath);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterial = stockingsLook;
                foreach (var child in body.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                body.SetActive(false);
                Set(director, "m_HomeBody", body);
            }

            // The director: the prologue's rig, HUD, Dorothy and Toto; Chapter 8's lying-down, pages and last word.
            var theirs = new SerializedObject(prologue);
            var ours = new SerializedObject(director);
            foreach (var field in new[] { "m_Hud", "m_Cursor", "m_Look", "m_PlayerCamera", "m_CameraFx", "m_Grade", "m_Player", "m_Interactor", "m_Hand", "m_WarmGlow", "m_Toto", "m_TotoBark", "m_TotoAnim" })
                if (theirs.FindProperty(field) is { } from && ours.FindProperty(field) is { } to)
                    to.objectReferenceValue = from.objectReferenceValue;
            ours.ApplyModifiedPropertiesWithoutUndo();
            SetBool(director, "m_HomeOnly", true);
            Set(director, "m_Sun", sun);
            Set(director, "m_LieClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_LieDown.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_StandUpClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_StandUpHolding.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_TheEndZh", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_zh.png"));
            Set(director, "m_TheEndEn", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_en.png"));
            BuildCh8Art(director);

            root.gameObject.SetActive(false);
            director.gameObject.SetActive(false);
            var homeAgain = systems.gameObject.AddComponent<Ch8HomeAgain>();
            SetArray(homeAgain, "m_Prologue", prologueOnly.Where(one => one != null).Cast<Object>().ToArray());
            SetArray(homeAgain, "m_Home", new Object[] { root.gameObject, director.gameObject });
        }

        /// <summary>
        /// 建模's models in place of the boxes when they are in (docs/reviews/ch8-models/README.md): the farmhouse, the barn and its fence at the boxes' places, the balloon on its root with BalloonFill.
        /// The boxes keep their colliders (the NavMesh is baked from them) and lose their looks; the door stone and the rain barrel get solid boxes of their own. The models carry no colliders.
        /// </summary>
        static void DressCh8(Ch8Director director)
        {
            GameObject Place(string model, Transform under, Vector3 at)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch8PropArt.Dir}/{model}.fbx");
                if (asset == null)
                    return null;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                instance.transform.SetPositionAndRotation(at, Quaternion.identity);
                foreach (var c in instance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                return instance;
            }
            void Hide(Transform under, params string[] names)
            {
                foreach (var t in under.GetComponentsInChildren<Transform>(true))
                    if (names.Contains(t.name) && t.TryGetComponent<Renderer>(out var r) && !t.GetComponentsInParent<Transform>(true).Any(p => p.name.StartsWith("SM_")))     // never the model's own parts of the same name
                        r.enabled = false;
            }

            // Glinda's castle, hall, ruby throne and terrace (docs/reviews/ch8-glinda): the walls' boxes stay as their colliders.
            var quadling = GameObject.Find("Environment/Quadling")?.transform;
            if (quadling != null)
            {
                var castle = Place("SM_GlindaCastle", quadling, Ch8Layout.Q(0f, 0f));
                if (castle != null)
                {
                    Hide(quadling, "WallSouthL", "WallSouthR", "OverDoor", "WallNorth", "WallEast", "WallWestS", "WallWestN", "OverArch", "Roof", "TowerS", "TowerE");
                    // The doors open into the hall: solid open or shut, a box on each that turns with it (ignored layer, so the NavMesh keeps the doorway).
                    var leaves = new List<Object>();
                    foreach (var (name, side) in new[] { ("DoorL", 1f), ("DoorR", -1f) })
                    {
                        var leaf = castle.transform.Find(name);
                        if (leaf == null)
                            continue;
                        var box = leaf.gameObject.AddComponent<BoxCollider>();
                        box.center = new Vector3(side * 0.99f, 1.97f, 0f);
                        box.size = new Vector3(1.975f, 3.94f, 0.1f);
                        leaf.gameObject.layer = k_IgnoreRaycastLayer;
                        leaves.Add(leaf);
                    }
                    SetArray(director, "m_CastleDoors", leaves.ToArray());
                }
                if (Place("SM_GlindaHall", quadling, Ch8Layout.Q(0f, 0f)) is { } hall)
                {
                    foreach (var flame in new[] { "FlameW", "FlameE" })
                        if (hall.transform.Find(flame) is { } fire)
                        {
                            var glow = new GameObject("Glow").AddComponent<Light>();
                            glow.transform.SetParent(fire, false);
                            glow.type = LightType.Point;
                            glow.color = new Color(1f, 0.68f, 0.4f);
                            glow.intensity = 3f;
                            glow.range = 11f;
                        }
                    foreach (float x in new[] { -4.6f, 4.6f })
                        Ch7Solid("TorchStand", quadling, Ch8Layout.Q(x, 14.85f), new Vector3(0.6f, 1.15f, 0.6f), "Ch8_RedDark").GetComponent<Renderer>().enabled = false;
                }
                if (Place("SM_GlindaThrone", quadling, Ch8Layout.Q(0f, 0f)) != null)     // modelled in the hall's frame, like the hall
                {
                    Hide(quadling, "RubyThrone");
                    Ch7Solid("DaisLow", quadling, Ch8Layout.Q(0f, 14.775f), new Vector3(5f, 0.175f, 2.45f), "Ch8_RedDark").GetComponent<Renderer>().enabled = false;
                    Ch7Solid("DaisHigh", quadling, Ch8Layout.Q(0f, 14.925f), new Vector3(4f, 0.325f, 2.15f), "Ch8_RedDark").GetComponent<Renderer>().enabled = false;
                }
                if (Place("SM_GlindaTerrace", quadling, Ch8Layout.Q(0f, 0f)) != null)
                    Hide(quadling, "TerraceFloor", "RailWest", "RailSouth", "RailNorth");
            }

            var balloon = GameObject.Find("Environment/EmeraldCity/Balloon")?.transform;
            if (balloon != null)
            {
                var model = Place("SM_Balloon", balloon, balloon.position);
                if (model != null)
                {
                    Hide(balloon, "Silk", "Basket", "Rope");
                    // The book's fire is on the ground (the director's Fire), not in a brazier under the bag.
                    foreach (var part in new[] { "Brazier", "Flame" })
                        if (model.transform.Find(part) is { } brazier)
                            brazier.gameObject.SetActive(false);
                    var fill = balloon.gameObject.AddComponent<BalloonFill>();
                    Set(director, "m_BalloonFill", fill);
                    balloon.Find("BasketFloor").position = balloon.position + Vector3.up * 0.035f;
                    foreach (var t in model.GetComponentsInChildren<Transform>(true))
                        t.gameObject.layer = k_IgnoreRaycastLayer;
                }
            }
        }

        const string k_Ch8GlindaControllerPath = "Assets/_Project/Art/Graybox/Ch8_Glinda.controller";

        /// <summary>
        /// Glinda's own controller: Mixamo "Sitting Idle" (the prologue's A_Henry_SitIdle, Humanoid, so it fits her: hips 0.54 m up, a 0.45 m seat) to start, and the shared Idle/Walk/Run fitted to her legs for the terrace, which the director plays by name. Null (she stands) when the clip is not in.
        /// </summary>
        static Animator SeatGlinda(GameObject figure, GameObject model)
        {
            var sit = AssetDatabase.LoadAllAssetsAtPath($"{k_HenryAnimations}/A_Henry_SitIdle.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var animator = figure.GetComponentInChildren<Animator>();
            if (sit == null || animator == null)
                return null;
            AnimationClip Shared(string file, string name) => AssetDatabase.LoadAllAssetsAtPath($"{CharacterArt.DorothyFolder}/Animations/{file}.fbx")
                .OfType<AnimationClip>().First(c => c.name == name);
            var controller = Locomotion(k_Ch8GlindaControllerPath, Shared("A_Dorothy_Idle", "Idle"), Shared("A_Dorothy_Walk", "Walk"), Shared("A_Dorothy_Run", "Run"));
            var machine = controller.layers[0].stateMachine;
            var seated = machine.AddState("SitIdle");
            seated.motion = sit;
            machine.defaultState = seated;
            EditorUtility.SetDirty(controller);
            FitLocomotion(controller, model);
            AssetDatabase.SaveAssets();
            animator.runtimeAnimatorController = controller;
            return animator;
        }

        /// <summary>SK_DorothyStockings (美术流水线, 20bf2a93), when it is skinned to the same bones as the body she wears: the director swaps the mesh at home.</summary>
        static void BuildCh8Stockings(Ch8Director director, Transform player)
        {
            var body = player.Find("Body");
            var skin = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyFolder + "/SK_DorothyStockings.fbx");
            var theirs = asset != null ? asset.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (skin == null || theirs == null)
            {
                Debug.LogWarning("[YBR] Chapter 8: no stockings (model or body missing)");
                return;
            }
            var hers = skin.bones.Select(b => b.name).ToArray();
            var its = theirs.bones.Select(b => b.name).ToArray();
            if (!hers.SequenceEqual(its) || skin.sharedMesh.vertexCount == 0)
            {
                Debug.LogWarning($"[YBR] Chapter 8: stockings not used, bones differ ({hers.Length} vs {its.Length})");
                return;
            }
            Set(director, "m_StockingMesh", theirs.sharedMesh);
            var look = new Material(skin.sharedMaterial) { name = "M_DorothyStockings" };
            look.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CharacterArt.DorothyFolder + "/Textures/T_DorothyStockings_BaseColor.jpg"));
            const string path = "Assets/_Project/Art/Graybox/Materials/Ch8_DorothyStockings.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(look, path);
            Set(director, "m_StockingLook", look);
            Debug.Log("[YBR] Chapter 8: stockings ready");
        }

        const string k_DorothyBareHeadPath = CharacterArt.DorothyFolder + "/SK_DorothyBareHead.fbx";

        /// <summary>
        /// One hat at a time (N-175): while she wears the Golden Cap the sunbonnet is off, and her body is 建模's SK_DorothyBareHead (same 129 bones, sub-mesh 0 the body, 1 the hair, M_DorothyHairCap); given to Glinda, the bonnet goes back on. Only when its bones are hers.
        /// </summary>
        static void BuildCh8BareHead(Ch8Director director, Transform player)
        {
            var body = player.Find("Body");
            var skin = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(k_DorothyBareHeadPath);
            var bare = asset != null ? asset.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            var hair = AssetDatabase.LoadAssetAtPath<Material>(CharacterArt.DorothyFolder + "/Materials/M_DorothyHairCap.mat");
            if (skin == null || bare == null || hair == null)
            {
                Debug.LogWarning("[YBR] Chapter 8: no bare head (model, hair or body missing); the cap sits over the bonnet");
                return;
            }
            if (!skin.bones.Select(b => b.name).SequenceEqual(bare.bones.Select(b => b.name)))
            {
                Debug.LogWarning("[YBR] Chapter 8: bare head not used, bones differ");
                return;
            }
            Set(director, "m_BonnetMesh", skin.sharedMesh);
            Set(director, "m_BareHeadMesh", bare.sharedMesh);
            Set(director, "m_HairLook", hair);
            Debug.Log("[YBR] Chapter 8: bare head ready");
        }

        /// <summary>
        /// Chapter 8's own touch over Chapter 6's city look (N-245, docs/REFERENCE_SAC.md: the look is the light and the post): the contrast pulled apart, cool green shadows
        /// and warm gold lights, and a bloom that only what glows reaches (threshold over the lit walls; the gems, lamps and glass glow of their own, Ch8GlowMaterials).
        /// </summary>
        static void Ch8Glow(VolumeProfile profile)
        {
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments.contrast.Override(30f);
                adjustments.postExposure.Override(-0.05f);
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom))
            {
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(1.1f);
                bloom.scatter.Override(0.72f);
                bloom.tint.Override(new Color(1f, 0.9f, 0.7f));
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.SplitToning>(out var split))
            {
                split.shadows.Override(new Color(0.38f, 0.6f, 0.56f));
                split.highlights.Override(new Color(0.82f, 0.62f, 0.36f));
                split.balance.Override(-10f);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        const string k_Ch8GlowFolder = "Assets/_Project/Art/Graybox/Ch8Glow";

        /// <summary>
        /// The emeralds, crystals, coloured glass, lamp globes and gold edges glow (N-245), the walls don't: Chapter 8's own copies of those materials with their
        /// HDR emission (or grazing glow, for the gold) up, put on this scene's renderers only, so Chapter 6's city keeps its own.
        /// </summary>
        static void Ch8GlowMaterials(Transform city)
        {
            if (!AssetDatabase.IsValidFolder(k_Ch8GlowFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Graybox", "Ch8Glow");
            var glow = new Dictionary<string, (string property, Color colour)>
            {
                ["City_EC_Emerald"] = ("_Emission", new Color(0.02f, 0.3f, 0.12f) * 1.2f),
                ["City_EC_Crystal"] = ("_Emission", new Color(0.12f, 0.9f, 0.45f) * 1.8f),
                ["City_EC_Mosaic"] = ("_Emission", new Color(0.02f, 0.18f, 0.08f)),
                ["City_EC_Glass"] = ("_Emission", new Color(0.01f, 0.12f, 0.05f)),     // a little only: more and the glass went milky
                ["WorldEmerald"] = ("_Emission", new Color(0.1f, 0.8f, 0.4f) * 1.6f),
                ["Ch6_LampGlow"] = ("_EmissionColor", new Color(1f, 0.82f, 0.5f) * 4f),
                ["City_EC_Gold"] = ("_Glow", new Color(0.55f, 0.38f, 0.12f)),
            };
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in city.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !glow.TryGetValue(m.name, out var how))
                        continue;
                    if (!copies.TryGetValue(m, out var copy))
                    {
                        string path = $"{k_Ch8GlowFolder}/{m.name}_Ch8.mat";
                        AssetDatabase.DeleteAsset(path);
                        copy = new Material(m) { name = m.name + "_Ch8" };
                        if (copy.HasProperty(how.property))
                            copy.SetColor(how.property, how.colour);
                        if (how.property == "_EmissionColor")
                        {
                            copy.EnableKeyword("_EMISSION");
                            copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        }
                        AssetDatabase.CreateAsset(copy, path);
                        copies[m] = copy;
                    }
                    mats[i] = copy;
                    changed = true;
                }
                if (changed)
                    renderer.sharedMaterials = mats;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Chapter 8: {copies.Count} glowing materials");
        }

        /// <summary>
        /// Beams of the low sun through the high windows onto the floor (N-245; a stand-in for volumetric light, which URP has not): long crossed quads, additive,
        /// warm, soft at their edges and fading toward the floor. Seen, not solid; nothing stands in them that minds.
        /// </summary>
        static void BuildCh8Beams(Transform city)
        {
            const string texPath = k_Ch8GlowFolder + "/Ch8_Beam.asset", matPath = k_Ch8GlowFolder + "/Ch8_Beam.mat";
            AssetDatabase.DeleteAsset(texPath);
            AssetDatabase.DeleteAsset(matPath);
            var tex = new Texture2D(64, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Ch8_Beam" };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 64; x++)
                {
                    float across = 1f - Mathf.Abs(x / 63f * 2f - 1f);
                    float along = y / 127f;     // 1 at the window, 0 at the floor
                    float a = Mathf.SmoothStep(0f, 1f, across) * Mathf.Lerp(0.15f, 1f, along) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - along) * 6f + 0.2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, texPath);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = new Material(shader) { name = "Ch8_Beam" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.5f, 0.42f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);     // additive
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            AssetDatabase.CreateAsset(mat, matPath);
            var root = new GameObject("Ch8Beams").transform;
            root.SetParent(city);
            void Beam(string name, Vector3 window, Vector3 floor, float wide)
            {
                var beam = new GameObject(name).transform;
                beam.SetParent(root);
                beam.position = (window + floor) * 0.5f;
                beam.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(floor - window, Vector3.up).normalized, window - floor);
                float length = Vector3.Distance(window, floor);
                for (int i = 0; i < 2; i++)
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.name = "Plane";
                    quad.transform.SetParent(beam, false);
                    quad.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f) * Quaternion.Euler(0f, 0f, 0f);
                    quad.transform.localScale = new Vector3(wide, length, 1f);
                    var r = quad.GetComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    quad.layer = k_IgnoreRaycastLayer;
                }
            }
            // The throne room: from its high windows on the south-west, down across the floor toward the throne.
            var c = k_ThroneRoomCentre;
            Beam("ThroneBeamA", c + new Vector3(-10.5f, 9f, -3f), c + new Vector3(-3f, 0.05f, 1.5f), 1.6f);
            Beam("ThroneBeamB", c + new Vector3(-9f, 9.5f, 2.5f), c + new Vector3(-1.5f, 0.05f, 4.5f), 1.3f);
            Beam("ThroneBeamC", c + new Vector3(-11f, 8.5f, -7f), c + new Vector3(-4f, 0.05f, -2.5f), 1.2f);
            // The hall: two from the west windows.
            var h = k_PalaceCentre;
            Beam("HallBeamA", h + new Vector3(-8.5f, 7f, -2f), h + new Vector3(-2.5f, 0.05f, 0.5f), 1.5f);
            Beam("HallBeamB", h + new Vector3(-8.5f, 7f, 3f), h + new Vector3(-2.5f, 0.05f, 5f), 1.3f);
        }

        /// <summary>
        /// Warm light inside the palace (N-245): under the hall's chandelier, a gold key before the throne, and a green glow at each emerald pillar either side of it.
        /// Lights only: nothing to stand in the way. No shadows (cheap on the web).
        /// </summary>
        static void BuildCh8PalaceLight(Transform city)
        {
            var root = new GameObject("Ch8PalaceLight").transform;
            root.SetParent(city);
            void Glow(string name, Vector3 at, Color colour, float intensity, float range)
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(root);
                light.transform.position = at;
                light.type = LightType.Point;
                light.color = colour;
                light.intensity = intensity;
                light.range = range;
                light.shadows = LightShadows.None;
            }
            var warm = new Color(1f, 0.8f, 0.55f);
            var emerald = new Color(0.35f, 1f, 0.6f);
            Glow("HallChandelier", new Vector3(0f, 4.4f, k_PalaceCentre.z), warm, 5f, 13f);
            Glow("HallWest", new Vector3(-6f, 3.2f, k_PalaceCentre.z), warm, 2.5f, 8f);
            Glow("HallEast", new Vector3(6f, 3.2f, k_PalaceCentre.z), warm, 2.5f, 8f);
            Glow("ThroneKey", k_ThroneRoomCentre + new Vector3(0f, 5f, 3f), warm, 8f, 12f);
            Glow("ThroneFill", k_ThroneRoomCentre + new Vector3(0f, 3f, -5f), warm, 3f, 10f);
            // High against the wall behind the crystal pillars, so the screen standing near them doesn't catch a hot spot.
            Glow("EmeraldWest", k_ThroneRoomCentre + new Vector3(-4.6f, 3.6f, 8.6f), emerald, 1.4f, 4f);
            Glow("EmeraldEast", k_ThroneRoomCentre + new Vector3(4.6f, 3.6f, 8.6f), emerald, 1.4f, 4f);
        }

        /// <summary>Pictures that have come in (N8_*): the page takes each by name; a missing one is words on black.</summary>
        static void BuildCh8Art(Ch8Director director)
        {
            var names = new[] { "N8_Waiting", "N8_Brains", "N8_Heart", "N8_Courage", "N8_Trees", "N8_China", "N8_LionKing", "N8_HammerHeads", "N8_Scarecrow", "N8_Tin", "N8_Lion", "N8_Free", "N8_Shoes", "N8_ByeLion", "N8_ByeTin", "N8_ByeScarecrow", "N8_ByeGlinda", "N8_TotoUp", "N8_HugEm", "N8_Heels" };
            var art = names.Select(n => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{n}.png")).Where(t => t != null).Cast<Object>().ToArray();
            SetArray(director, "m_PageArt", art);
            Set(director, "m_LastPageTall", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Narration/N8_Shoes_Tall.png"));
            Set(director, "m_NextDayZh", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_next_day_zh.png"));
            Set(director, "m_NextDayEn", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_next_day_en.png"));
            Set(director, "m_TheEndZh", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_zh.png"));
            Set(director, "m_TheEndEn", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_en.png"));
        }
    }
}
