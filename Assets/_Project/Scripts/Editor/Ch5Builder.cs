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
    /// Chapter 5, "The Poppy Field" (docs/chapters/ch5_poppy_field.md; book chapters VIII and IX): the
    /// party wakes at the forest's edge on the south bank of the broad river; the Tin Woodman fells
    /// trees for a raft; midstream the current takes it and leaves the Scarecrow clinging to his pole;
    /// the Lion swims and tows the raft to the north bank far downstream; walking back along the bank
    /// a stork brings the Scarecrow, the scarlet poppies thicken until Toto and Dorothy sleep, and the
    /// Lion with them; on the green bank the Tin Woodman saves the Queen of the Field Mice from a
    /// wildcat, and her thousands of mice haul the Lion out of the poppies on his little truck.
    /// Same land as the earlier chapters (OzLand), with its own ground mesh with the river cut into it
    /// (OzProps5). Every creature and prop is the plainest box until Tripo (ART-171 to 173).
    /// Built from code like the other chapters: run "YBR/Build/Chapter 5 (The Poppy Field)", never
    /// hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch5ScenePath = "Assets/_Project/Scenes/Ch5_PoppyField.unity";
        const string k_Ch5VolumePath = "Assets/_Project/Art/Graybox/Ch5_Volume.asset";
        /// <summary>The whole chapter at a golden evening (the commander, 2026-11-03, for the user to confirm). False and a rebuild: the old midday of the other chapters.</summary>
        const bool k_Ch5Evening = true;

        // The yellow brick road: out of the forest to the south bank, and on north from the north bank.
        static readonly Vector2[] k_Ch5RoadSouthBends = { new(0.5f, -58f), new(0f, -48f), new(1f, -38f), new(0f, -28f), new(0.5f, -18f), new(0.3f, -10f), new(0.2f, -7.2f) };
        static readonly Vector2[] k_Ch5RoadNorthBends = { new(0.2f, 17.2f), new(0.5f, 24f), new(0f, 32f), new(0.8f, 40f), new(0f, 50f), new(0.5f, 58f) };
        static readonly Vector3 k_Ch5Start = new(1f, 0f, -16f);
        // Three small trees on the south bank for the raft, and where the raft is lashed together at the water's edge.
        static readonly Vector3[] k_RaftTrees = { new(-6.5f, 0f, -9f), new(7f, 0f, -10f), new(-4f, 0f, -13.5f) };
        static readonly Vector3 k_RaftAt = new(3.5f, -1.05f, -2.0f);
        // The crossing: pushed north, caught by the current where the Scarecrow's pole sticks, carried east, towed in.
        static readonly Vector3[] k_RaftRoute = { new(4.5f, -1.05f, 1.5f), new(7f, -1.05f, 4.2f), new(10f, -1.05f, 5.5f) };
        static readonly Vector3 k_PoleStuck = new(10f, -2.4f, 6.3f);
        static readonly Vector3[] k_RaftDrift = { new(16f, -1.05f, 6.2f), new(26f, -1.05f, 6.8f), new(36f, -1.05f, 6.5f) };
        static readonly Vector3[] k_RaftTow = { new(40f, -1.05f, 9.5f), new(42f, -1.05f, 11.9f) };
        static readonly Vector2 k_Landing = new(42f, 15.6f);
        /// <summary>West of here, walking back along the bank, the stork is seen; the Scarecrow is set down at k_StorkDrop.</summary>
        static readonly Vector2 k_StorkSpot = new(28f, 16.5f);
        static readonly Vector2 k_StorkDrop = new(13f, 16.2f);
        /// <summary>The drowsiness grows between these two x along the bank, and she falls at the second.</summary>
        const float k_DrowsyFrom = 23f, k_DrowsyTo = 12f;
        static readonly Vector2 k_TotoSleeps = new(17.5f, 18f);
        static readonly Vector2 k_LionSleeps = new(13f, 22.5f);
        // The green meadow by the road where she wakes and the mice come.
        static readonly Vector2 k_WakeSpot = new(2.2f, 18.2f);
        static readonly Vector2 k_WakeToto = new(1.2f, 17.2f);
        static readonly Vector2 k_WakeScarecrow = new(3.8f, 19.8f);
        static readonly Vector2 k_WakeTin = new(0.6f, 20.4f);
        static readonly Vector2 k_QueenFrom = new(9f, 23f);
        static readonly Vector2 k_QueenTo = new(1.8f, 21.4f);
        static readonly Vector2 k_WildcatFrom = new(13f, 25f);
        static readonly Vector2 k_WildcatFlee = new(24f, 40f);
        static readonly Vector2 k_TruckAt = new(4.5f, 22.5f);
        static readonly Vector2 k_LionSetDown = new(5.5f, 19.5f);
        static readonly Vector2 k_Ch5End = new(0.4f, 42f);

        static Vector2[] s_Ch5RoadSouth, s_Ch5RoadNorth;

        [MenuItem("YBR/Build/Chapter 5 (The Poppy Field)")]
        public static void BuildChapter5()
        {
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            Ch4Materials();         // the Lion's and the Tin Woodman's boxes are Chapter 4's
            Ch5Materials();
            s_Ch5RoadSouth = Curve(k_Ch5RoadSouthBends);
            s_Ch5RoadNorth = Curve(k_Ch5RoadNorthBends);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);           // REFERENCE_SAC B16: a hard, near-white sun, thin blue haze, clear sky

            var environment = new GameObject("Environment");
            // The evening's clouds are lower and farther than the other chapters': along the horizon (ART-085).
            var clouds = k_Ch5Evening ? OzClouds.Build(environment.transform, 15, 260f, 34f, 16) : OzClouds.Build(environment.transform, 15, 200f, 70f, 14);
            Ch5FarCountry(environment.transform, k_Ch5Evening);
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var land = new GameObject("Riverside").transform;
            land.SetParent(environment.transform);
            BuildCh5Ground(land, "Ch5_Meadow");
            var paths = new GameObject("Paths").transform;
            paths.SetParent(land);
            BrickRoad("Yellow", paths, s_Ch5RoadSouth, 0.055f);
            BrickRoad("Yellow", paths, s_Ch5RoadNorth, 0.055f);
            Transform Spot5(string name, Vector2 at) => Marker(name, paths, OnGround5(at.x, at.y));
            var landing = Spot5("Landing", k_Landing);
            var storkSpot = Spot5("StorkSpot", k_StorkSpot);
            var storkDrop = Spot5("StorkDrop", k_StorkDrop);
            var totoSleeps = Spot5("TotoSleeps", k_TotoSleeps);
            var lionSleeps = Spot5("LionSleeps", k_LionSleeps);
            var wakeSpot = Spot5("WakeSpot", k_WakeSpot);
            var wakeToto = Spot5("WakeToto", k_WakeToto);
            var wakeScarecrow = Spot5("WakeScarecrow", k_WakeScarecrow);
            var wakeTin = Spot5("WakeTin", k_WakeTin);
            var queenFrom = Spot5("QueenFrom", k_QueenFrom);
            var queenTo = Spot5("QueenTo", k_QueenTo);
            var wildcatFlee = Spot5("WildcatFlee", k_WildcatFlee);
            var lionSetDown = Spot5("LionSetDown", k_LionSetDown);
            var endSpot = Spot5("ChapterEnd", k_Ch5End);
            var drowsyFrom = Marker("DrowsyFrom", paths, OnGround5(k_DrowsyFrom, 17f));
            var drowsyTo = Marker("DrowsyTo", paths, OnGround5(k_DrowsyTo, 17f));

            var river = BuildCh5River(land);
            var raftTrees = new List<RaftTree>();
            for (int i = 0; i < k_RaftTrees.Length; i++)
                raftTrees.Add(BuildRaftTree(land, "RaftTree" + (i + 1), k_RaftTrees[i], 5.5f + i * 0.4f, Ch5("ch5_prompt_chop"), 3100 + i * 13));
            var raft = BuildRaft(land, k_RaftAt, Ch5("ch5_prompt_board"));
            var routeMarkers = new GameObject("RaftRoute").transform;
            routeMarkers.SetParent(land);
            Transform[] Route(string prefix, Vector3[] points) => points.Select((p, i) => Marker(prefix + (i + 1), routeMarkers, p)).ToArray();
            var raftRoute = Route("Push", k_RaftRoute);
            var raftDrift = Route("Drift", k_RaftDrift);
            var raftTow = Route("Tow", k_RaftTow);
            var poleStuck = Marker("PoleStuck", routeMarkers, k_PoleStuck);
            var poleScarecrow = BuildPole(land, "SM_Pole_Scarecrow");
            var poleTin = BuildPole(land, "SM_Pole_Tin");
            var stork = BuildStork(land, out var storkGrip, out var storkFlight);
            var wildcat = BuildWildcat(land, OnGround5(k_WildcatFrom.x, k_WildcatFrom.y));
            // The big bloom by the bank, a head taller than the field: F to smell it (not asked for; hidden achievement). Not solid.
            var sniffAt = OnGround5(k_StorkDrop.x + 3f, k_StorkDrop.y + 0.6f);
            var bloom = (GameObject)PrefabUtility.InstantiatePrefab(PropModel("Assets/_Project/Art/Environment/Ch5/SM_Poppy.fbx"), land);
            bloom.name = "BigBloom";
            bloom.transform.SetPositionAndRotation(sniffAt, Quaternion.Euler(0f, 30f, 0f));
            bloom.transform.localScale *= 2.4f;
            foreach (var part in bloom.GetComponentsInChildren<Transform>())
                part.gameObject.layer = k_IgnoreRaycastLayer;
            foreach (var part in bloom.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(part);
            var bloomLook = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            bloomLook.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch5/T_Poppy_BaseColor.png"));
            AssetDatabase.DeleteAsset("Assets/_Project/Art/Environment/Ch5/BigBloom.mat");
            AssetDatabase.CreateAsset(bloomLook, "Assets/_Project/Art/Environment/Ch5/BigBloom.mat");
            foreach (var look in bloom.GetComponentsInChildren<Renderer>())
                look.sharedMaterial = bloomLook;
            var sniffPoppy = Spot("SniffPoppy", land, sniffAt + Vector3.up * 1.1f, Ch5("ch5_prompt_sniff"), 2.2f, bloom.GetComponentInChildren<Renderer>());
            var mouseTemplate = BuildMouse(land, "SM_FieldMouse", OnGround5(k_QueenFrom.x + 1f, k_QueenFrom.y + 1f), false);
            mouseTemplate.gameObject.SetActive(false);
            var queen = BuildMouse(land, "SM_MouseQueen", OnGround5(k_QueenFrom.x, k_QueenFrom.y), true);
            queen.gameObject.SetActive(false);
            var truck = BuildMouseTruck(land, OnGround5(k_TruckAt.x, k_TruckAt.y), out var truckBed);
            int poppies = BuildPoppies(land, Ch5Bare, 51);
            BuildCh5Woods(land, Ch5Bare, Ch5SouthBank - 3f, 23);
            BuildCh5Banks(land, 29);
            BuildCh5Grass(land);

            // ---- Dorothy on the bank, Toto, the Scarecrow with the basket, the Tin Woodman, the Lion ----
            var player = BuildDorothy(OnGround5(k_Ch5Start.x, k_Ch5Start.z), 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(OnGround5(k_Ch5Start.x + 0.9f, k_Ch5Start.z - 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var scarecrow = ScarecrowFigure(land, OnGround5(k_Ch5Start.x - 1.6f, k_Ch5Start.z - 1.6f), 0f, out var scarecrowParts);
            BasketProp(scarecrowParts.Hand);
            scarecrow.gameObject.AddComponent<HangFromGrip>().enabled = false;
            var tinMan = TinBoxFigure(land, OnGround5(k_Ch5Start.x + 1.8f, k_Ch5Start.z - 2.2f), 0f, out _);
            var lion = LionFigure(land, OnGround5(k_Ch5Start.x - 0.4f, k_Ch5Start.z - 4.2f), 0f, out var lionParts);
            lion.GetComponent<NavMeshAgent>().enabled = true;
            lion.GetComponent<CompanionFollower>().enabled = true;
            var tail = Marker("Tail", lionParts.Visual, Vector3.zero);
            tail.localPosition = new Vector3(0f, 0.9f, -1.25f);
            var grabTail = Spot("GrabTail", lion, tail.position, Ch5("ch5_prompt_tail"), 4.5f, lionParts.BodyRenderer);
            var tinBody = TinBodyForPlayer(tinMan, player.transform);
            var whistle = BuildWhistle(hand);
            var driveWildcat = Spot("DriveWildcat", paths, OnGround5(k_QueenTo.x + 1.2f, k_QueenTo.y + 0.6f, 0.8f), Ch5("ch5_prompt_wildcat"), 4.5f, null);

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;
            rig.Camera.farClipPlane = 520f;      // the far hills stand at 400 m

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch5VolumePath, 0f);       // Oz, in full colour
            OzPost(volume.sharedProfile);
            if (k_Ch5Evening)
                Ch5Evening(sun, volume.sharedProfile, clouds);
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
            var director = systems.AddComponent<Ch5Director>();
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

            Set(director, "m_Landing", landing);
            Set(director, "m_StorkSpot", storkSpot);
            Set(director, "m_StorkDrop", storkDrop);
            Set(director, "m_DrowsyFrom", drowsyFrom);
            Set(director, "m_DrowsyTo", drowsyTo);
            Set(director, "m_TotoSleeps", totoSleeps);
            Set(director, "m_LionSleeps", lionSleeps);
            Set(director, "m_WakeSpot", wakeSpot);
            Set(director, "m_WakeToto", wakeToto);
            Set(director, "m_WakeScarecrow", wakeScarecrow);
            Set(director, "m_WakeTin", wakeTin);
            Set(director, "m_QueenFrom", queenFrom);
            Set(director, "m_QueenTo", queenTo);
            Set(director, "m_WildcatFlee", wildcatFlee);
            Set(director, "m_LionSetDown", lionSetDown);
            Set(director, "m_ChapterEnd", endSpot);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_ScarecrowAgent", scarecrow.GetComponent<NavMeshAgent>());
            Set(director, "m_ScarecrowHand", scarecrowParts.Hand);
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_TinAgent", tinMan.GetComponent<NavMeshAgent>());
            Set(director, "m_TinBody", tinBody);
            if (tinBody != null)
                Set(director, "m_ChopClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/TinWoodman/Animations/A_TinWoodman_Chop.fbx")
                    .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_Lion", lion);
            Set(director, "m_LionFollower", lion.GetComponent<CompanionFollower>());
            Set(director, "m_LionAgent", lion.GetComponent<NavMeshAgent>());
            Set(director, "m_LionVisual", lionParts.Visual);
            Set(director, "m_GrabTail", grabTail);
            SetArray(director, "m_RaftTrees", raftTrees.Select(t => (Object)t.Tree).ToArray());
            SetArray(director, "m_RaftTreeTrunks", raftTrees.Select(t => (Object)t.Trunk).ToArray());
            SetArray(director, "m_ChopTrees", raftTrees.Select(t => (Object)t.Chop).ToArray());
            SetArray(director, "m_ChopStands", raftTrees.Select(t => (Object)t.Stand).ToArray());
            Set(director, "m_Raft", raft.Root);
            SetArray(director, "m_RaftLogs", raft.Logs.Cast<Object>().ToArray());
            SetArray(director, "m_RaftSeats", raft.Seats.Cast<Object>().ToArray());
            Set(director, "m_BoardRaft", raft.Board);
            SetArray(director, "m_RaftRoute", raftRoute.Cast<Object>().ToArray());
            SetArray(director, "m_RaftDrift", raftDrift.Cast<Object>().ToArray());
            SetArray(director, "m_RaftTow", raftTow.Cast<Object>().ToArray());
            Set(director, "m_PoleStuck", poleStuck);
            Set(director, "m_PoleScarecrow", poleScarecrow);
            Set(director, "m_PoleTin", poleTin);
            Set(director, "m_RiverWallSouth", river.SouthWall);
            Set(director, "m_RiverWallNorth", river.NorthWall);
            Set(director, "m_DeepWater", river.DeepWater);
            Set(director, "m_Water", river.Water.GetComponent<Renderer>());
            Set(director, "m_Stork", stork);
            Set(director, "m_StorkGrip", storkGrip);
            Set(director, "m_StorkFlight", storkFlight);
            Set(director, "m_Wildcat", wildcat);
            Set(director, "m_DriveWildcat", driveWildcat);
            Set(director, "m_SniffPoppy", sniffPoppy);
            Set(director, "m_MouseTemplate", mouseTemplate);
            Set(director, "m_Queen", queen);
            Set(director, "m_Truck", truck);
            Set(director, "m_TruckBed", truckBed);
            Set(director, "m_Whistle", whistle);
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N5_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N5_End1"), Art("N5_End2") });

            RoadClearance.Apply(scene);       // nothing stands on the yellow brick road (TEAM §9)
            EditorSceneManager.SaveScene(scene, k_Ch5ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Built {k_Ch5ScenePath} ({poppies} poppies)");
        }

        static UnityEngine.Localization.LocalizedString Ch5(string key) => Loc.Get("Ch5", key);

        /// <summary>
        /// The player is the Tin Woodman while the raft's trees come down (the user, 2026-10-28: "we are the
        /// Tin Woodman, let us chop"): a copy of his Tripo model, axe and all, under Dorothy's controller as
        /// "BodyTin", off until the director swaps it in. Only its Animator, skin and FootGrounder are kept
        /// (no colliders, no posing scripts: her CharacterController is the solid). Null with the box Tin
        /// Woodman, and the director keeps the old way (he chops at her word).
        /// </summary>
        static GameObject TinBodyForPlayer(Transform tinMan, Transform player)
        {
            var animator = tinMan.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || animator.transform == tinMan)
                return null;
            var copy = Object.Instantiate(animator.gameObject, player, false);
            copy.name = "BodyTin";
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is not FootGrounder)
                    Object.DestroyImmediate(behaviour);
            foreach (var collider in copy.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            copy.SetActive(false);
            return copy;
        }

        /// <summary>Chapter 5's own colours (sRGB), named so they never overwrite another chapter's materials.</summary>
        static void Ch5Materials()
        {
            // The river meadow: Chapter 1's meadow texture, a fresh bright green under the clear sky.
            var meadow = Mat("Ch5_Meadow", new Color(0.42f, 0.62f, 0.3f));
            if (s_Materials.TryGetValue("OzGround", out var oz) && oz.GetTexture("_BaseMap") != null)
            {
                meadow.SetTexture("_BaseMap", oz.GetTexture("_BaseMap"));
                meadow.SetTextureScale("_BaseMap", new Vector2((OzLand.GroundEast - OzLand.GroundWest) / 6f, (OzLand.GroundNorth + 60f) / 6f));
                // Look round one: the meadow read neon against ART-142/B16; a calmer green.
                meadow.SetColor("_BaseColor", new Color(0.82f, 0.88f, 0.76f));
                EditorUtility.SetDirty(meadow);
            }
            // The river (YBR/OzRiver): by world metres, the depth's own colour, and a mirror of this evening and these banks.
            var river = Mat("Ch5_River", new Color(0.14f, 0.3f, 0.46f));
            river.shader = Shader.Find("YBR/OzRiver");
            river.SetFloat("_Centre", k_Ch5RiverCentre);
            river.SetFloat("_BankOff", k_Ch5RiverHalf - 0.4f);
            // Set here, not left to the shader's defaults: a saved material keeps its old numbers.
            river.SetColor("_Shallow", new Color(0.42f, 0.66f, 0.58f));
            river.SetColor("_Deep", new Color(0.2f, 0.42f, 0.52f));
            river.SetColor("_BankNorth", new Color(0.86f, 0.38f, 0.26f));
            river.SetColor("_BankSouth", new Color(0.46f, 0.54f, 0.3f));
            river.SetColor("_Trees", new Color(0.42f, 0.46f, 0.36f));
            river.SetFloat("_RippleStrength", 0.2f);
            EditorUtility.SetDirty(river);
            Mat("Ch5_Bark", new Color(0.36f, 0.26f, 0.16f));
            Mat("Ch5_Leaves", new Color(0.24f, 0.46f, 0.18f));
            // The raft's logs and the truck's limbs: the Quaternius bark, so they read as the trees they were cut from.
            var bark = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/ThirdParty/Quaternius_StylizedNature/Textures/Bark_NormalTree.png");
            foreach (var (wood, colour) in new[] { ("Ch5_Raft", new Color(0.92f, 0.82f, 0.68f)), ("Ch5_Truck", new Color(0.86f, 0.76f, 0.62f)) })
            {
                var look = Mat(wood, colour);
                if (bark == null)
                    continue;
                look.SetTexture("_BaseMap", bark);
                look.SetTextureScale("_BaseMap", new Vector2(1.5f, 2f));
                look.SetFloat("_Smoothness", 0.15f);
                EditorUtility.SetDirty(look);
            }
            Mat("Ch5_Rope", new Color(0.7f, 0.6f, 0.4f));
            Mat("Ch5_Pole", new Color(0.62f, 0.5f, 0.32f));
            Mat("Ch5_Stork", new Color(0.95f, 0.95f, 0.93f));
            Mat("Ch5_Beak", new Color(0.9f, 0.45f, 0.2f));
            Mat("Ch5_Wildcat", new Color(0.66f, 0.56f, 0.36f));
            Mat("Ch5_WildcatDark", new Color(0.36f, 0.3f, 0.2f));
            Mat("Ch5_Mouse", new Color(0.5f, 0.48f, 0.46f));
            Mat("Ch5_QueenFur", new Color(0.7f, 0.66f, 0.62f));
            Mat("Ch5_MouseEar", new Color(0.85f, 0.6f, 0.6f));
            Metal("Ch5_Crown", new Color(0.95f, 0.78f, 0.25f), 0.8f, 0.9f);
            Mat("Ch5_TruckDark", new Color(0.3f, 0.22f, 0.14f));
            Metal("Ch5_Whistle", new Color(0.85f, 0.87f, 0.9f), 0.85f, 0.95f);
            // Scarlet, saturated: "so bright in colour they almost dazzled Dorothy's eyes" (book VIII).
            var poppy = Mat("Ch5_Poppy", new Color(0.92f, 0.08f, 0.06f));
            poppy.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(poppy);
            Mat("Ch5_PoppyStem", new Color(0.25f, 0.5f, 0.2f));
        }

        /// <summary>Where nothing may grow: the roads, the start, the river and its banks' paths, the raft trees, the meadow where she wakes.</summary>
        static bool Ch5Bare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(flat, line, out _);
            return Off(s_Ch5RoadSouth) < 2.9f || Off(s_Ch5RoadNorth) < 2.9f
                || Vector2.Distance(flat, new Vector2(k_Ch5Start.x, k_Ch5Start.z)) < 5f
                || Mathf.Abs(p.z - RiverCentre5(p.x)) < k_Ch5RiverHalf + 1.2f
                || k_RaftTrees.Any(t => Vector2.Distance(flat, new Vector2(t.x, t.z)) < 2.5f)
                || Vector2.Distance(flat, k_WakeSpot) < 4.5f
                || Vector2.Distance(flat, k_TruckAt) < 2.2f
                || Vector2.Distance(flat, k_Landing) < 2.5f;
        }

        /// <summary>The meadow's shader grass (GrassField, OzGrass) over the whole bank, kept off the roads, the river and the poppy bed.</summary>
        static void BuildCh5Grass(Transform parent)
        {
            const string materialPath = k_MaterialDir + "/OzGrass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Debug.LogWarning($"[YBR] Missing {materialPath}: build Chapter 1 once for the grass material.");
                return;
            }
            // Where poppies stand the meadow would hide them: there a short grass of its own instead (below).
            const int across = 140, deep = 130;
            var meadow = new byte[across * deep];
            var underPoppies = new byte[across * deep];
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    bool poppies = PoppyDensity(i - 70f + 0.5f, j - 70f + 0.5f) > 0.22f;
                    meadow[j * across + i] = (byte)(poppies ? 0 : 1);
                    underPoppies[j * across + i] = (byte)(poppies ? 1 : 0);
                }
            var area = new Rect(-70f, -70f, across, deep);
            var field = new GameObject("Grass").AddComponent<GrassField>();
            field.transform.SetParent(parent);
            field.Shape(new Vector2(10f, 5f), 30f, 56f, 7f, 2.5f, null, 0.1f, 0.05f, 25);
            field.Mask(area, 1f, across, meadow);
            var under = new GameObject("GrassUnderPoppies").AddComponent<GrassField>();
            under.transform.SetParent(parent);
            under.Shape(new Vector2(0f, 33f), 70f, 74f, 4f, 4f, null, 0.04f, 0.02f, 26);
            under.Mask(area, 1f, across, underPoppies);
            under.ScaleTufts(0.72f);
            // A scatter of white daisies among the flowers (ART-085).
            var daisies = new GameObject("DaisiesInThePoppies").AddComponent<GrassField>();
            daisies.transform.SetParent(parent);
            daisies.Shape(new Vector2(0f, 33f), 70f, 74f, 0.28f, 0.28f, null, 3f, 0f, 27);
            daisies.Mask(area, 1f, across, underPoppies);
            daisies.ScaleTufts(0.95f);
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            // The river as a lane too: GrassField samples OzLand, which knows nothing of the cut.
            under.Configure(material, new[] { Lane(s_Ch5RoadNorth, 1.4f), Lane(RiverLine5(), k_Ch5RiverHalf + 0.6f) }, new Vector3[0], new Rect[0], new Vector3[0]);
            daisies.Configure(material, new[] { Lane(s_Ch5RoadNorth, 1.4f), Lane(RiverLine5(), k_Ch5RiverHalf + 0.6f) }, new Vector3[0], new Rect[0], new Vector3[0]);
            field.Configure(material,
                new[] { Lane(s_Ch5RoadSouth, 1.4f), Lane(s_Ch5RoadNorth, 1.4f), Lane(RiverLine5(), k_Ch5RiverHalf + 0.6f) },
                new[] { new Vector3(k_Ch5Start.x, k_Ch5Start.z, 2f), new Vector3(k_RaftAt.x, k_RaftAt.z - 1.5f, 2.5f) },
                new Rect[0],
                new[] { new Vector3(k_WakeSpot.x, k_WakeSpot.y, 5f), new Vector3(-8f, 24f, 5f) });
        }
    }
}
