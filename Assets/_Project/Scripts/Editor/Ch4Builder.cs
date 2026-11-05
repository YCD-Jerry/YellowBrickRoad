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
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 4, "The Cowardly Lion" (docs/chapters/ch4_cowardly_lion.md; book chapters VI and VII): the
    /// yellow brick road runs north through a forest deeper and darker than Chapter 3's, its bricks under
    /// dead branches, to where the Lion bounds out of the trees; on past a great gulf he leaps with each
    /// of them on his back, through the Kalidahs' gloomy woods to a second, wider gulf bridged by a tree
    /// the Tin Woodman fells, and out of the thinning trees to a broad river and a far green glint.
    /// Same land as Chapters 1 to 3 (OzLand), but with its own ground mesh that has the two gulfs and the
    /// river cut into it (OzProps4). The Lion, the Tin Woodman and the Kalidahs are the plainest boxes
    /// until Tripo (ART-140, 134, 141). Built from code like the other chapters: run
    /// "YBR/Build/Chapter 4 (The Cowardly Lion)", never hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch4ScenePath = "Assets/_Project/Scenes/Ch4_CowardlyLion.unity";
        const string k_Ch4VolumePath = "Assets/_Project/Art/Graybox/Ch4_Volume.asset";

        // The road in three pieces, each running right to the rim of its gulf and, at the north, to the river's bank. The whole modules stop short
        // of each end and the last stretch goes to pieces (BuildRoadEnds): the chasm cut this road, and nobody copied it till it ran out (the user, 2026-11-03).
        static readonly Vector2[] k_Ch4RoadSouthBends = { new(1f, -58f), new(0f, -50f), new(1f, -43f), new(0f, -36f), new(1f, -29f), new(0f, -22f), new(0.9f, -15.8f), new(0.9f, -13.65f) };
        static readonly Vector2[] k_Ch4RoadMidBends = { new(0.7f, -6.35f), new(0.5f, -4.6f), new(1f, 2f), new(0f, 6f), new(0.5f, 9.5f), new(0.5f, 12.85f) };
        static readonly Vector2[] k_Ch4RoadNorthBends = { new(1f, 23.15f), new(1f, 27f), new(0f, 32f), new(1f, 37f), new(0.5f, 40.5f), new(0.5f, 43.4f) };
        static readonly Vector3 k_Ch4Start = new(1f, 0f, -52f);
        /// <summary>Past here the roar is heard; the Lion waits in the trees west of the road and lands on it ahead of her.</summary>
        static readonly Vector2 k_RoarSpot = new(1f, -38f);
        static readonly Vector2 k_LionHide = new(-5f, -28.5f);    // ahead and to the left of the roar spot, in the view down the road
        static readonly Vector2 k_AmbushLanding = new(1f, -33.5f);
        // The first gulf (k_Gulf1, centre z -10): where she stops, where he jumps from and to, where the others wait and get down.
        static readonly Vector2 k_DitchEdge1 = new(1f, -16f);
        static readonly Vector2 k_LionStand1 = new(1f, -14.6f);
        static readonly Vector2 k_LionLand1 = new(1f, -5.2f);
        static readonly Vector2 k_WaitScarecrow1 = new(-1.8f, -17.5f);
        static readonly Vector2 k_WaitTin1 = new(3.2f, -17.8f);
        static readonly Vector2 k_DismountScarecrow = new(-1.6f, -3.6f);
        static readonly Vector2 k_DismountTin = new(3.2f, -3.4f);
        // The Kalidahs' woods and the second gulf (k_Gulf2, centre z 18): the bridge tree on its south bank.
        static readonly Vector2 k_GrowlSpot = new(0.5f, 2f);
        static readonly Vector2 k_DitchEdge2 = new(1.2f, 11f);
        static readonly Vector3 k_BridgeTreeBase = new(3.2f, 0f, 12.2f);
        const float k_BridgeTreeLength = 16f;
        static readonly Vector2[] k_KalidahStarts = { new(-6.5f, 3f), new(7f, 5.5f) };
        /// <summary>Past here the trees thin out; past k_Ch4ForestEnd + 8 there are none, and the river lies ahead.</summary>
        const float k_Ch4ForestEnd = 32f;
        static readonly Vector2 k_Ch4ForestExit = new(0.5f, 41.5f);
        static readonly Vector3 k_Ch4EmeraldSpot = new(-4f, 0f, 230f);

        static Vector2[] s_Ch4RoadSouth, s_Ch4RoadMid, s_Ch4RoadNorth;

        /// <summary>Building the tile with Chapter 5 on the map (N-100): past the seam everything is Chapter 5's, and N-65's stand-ins for it are not made.</summary>
        static bool Ch4Joined => TileExport.IsBuilding && WorldLayout.FifthOnMap;

        [MenuItem("YBR/Build/Chapter 4 (The Cowardly Lion)")]
        public static void BuildChapter4() => BuildChapter4(false);

        /// <summary>Chapter 4 as a tile of the big map (docs/BIGMAP_C_STEP.md): YBR/Build/World calls it by reflection.</summary>
        [MenuItem("YBR/Build/Tiles/Chapter 4")]
        public static void BuildChapter4Tile() => BuildChapter4(true);

        static void BuildChapter4(bool asTile)
        {
            using var tile = TileExport.Begin(4, asTile);   // as a tile the land flattens towards its seam; else nothing
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();         // the notch's heartwood is Chapter 3's material
            Ch4Materials();
            s_Ch4RoadSouth = Curve(TileExport.SeamRoad(k_Ch4RoadSouthBends, toExit: false));   // the road over the south seam (Chapter 3's)
            s_Ch4RoadMid = Curve(k_Ch4RoadMidBends);
            s_Ch4RoadNorth = Curve(TileExport.SeamRoad(k_Ch4RoadNorthBends, toEntry: false));  // on the map it goes on over the north seam (Chapter 5's)

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            ForestLight(sun);
            DeepForestLight(sun);

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 14, 200f, 70f, 14);     // fair-weather sky
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var forest = new GameObject("Forest").transform;
            forest.SetParent(environment.transform);
            BuildCh4Ground(forest, "Ch4_ForestFloor");
            var paths = new GameObject("Paths").transform;
            paths.SetParent(forest);
            s_Ch4RoadEnds.Clear();
            s_RoadEndKind = BrickRoad("Yellow", paths, WholeModules(s_Ch4RoadSouth, false, true), 0.055f);
            BrickRoad("Yellow", paths, WholeModules(s_Ch4RoadMid, true, true), 0.055f);
            BrickRoad("Yellow", paths, WholeModules(s_Ch4RoadNorth, true, !Ch4Joined), 0.055f);
            BuildDeadBranches(paths, s_Ch4RoadSouth, 90, 61);
            BuildDeadBranches(paths, s_Ch4RoadMid, 24, 62);
            Transform Spot4(string name, Vector2 at) => Marker(name, paths, OnGround4(at.x, at.y));
            var roarSpot = Spot4("RoarSpot", k_RoarSpot);
            var ambushLanding = Spot4("AmbushLanding", k_AmbushLanding);
            var ditchEdge1 = Spot4("DitchEdge1", k_DitchEdge1);
            var lionStand1 = Spot4("LionStand1", k_LionStand1);
            var lionLand1 = Spot4("LionLand1", k_LionLand1);
            var waitScarecrow1 = Spot4("WaitScarecrow1", k_WaitScarecrow1);
            var waitTin1 = Spot4("WaitTin1", k_WaitTin1);
            var dismountScarecrow = Spot4("DismountScarecrow", k_DismountScarecrow);
            var dismountTin = Spot4("DismountTin", k_DismountTin);
            var growlSpot = Spot4("GrowlSpot", k_GrowlSpot);
            var ditchEdge2 = Spot4("DitchEdge2", k_DitchEdge2);
            var forestExit = Spot4("ForestExit", k_Ch4ForestExit);

            BuildGulf(forest, "Gulf1", k_Gulf1, 0f, 0f, 31);
            var gates = BuildGulf(forest, "Gulf2", k_Gulf2, k_BridgeTreeBase.x, 2.8f, 32);
            // The hidden emerald (N-90): among the roots of the great tree, on the side away from the road; still there when the tree has gone. No collider.
            HideEmerald(forest, OnGround4(6.7f, 10.8f, 0.2f), 4);
            var bridge = BuildBridgeTree(forest, k_BridgeTreeBase, k_BridgeTreeLength, k_Gulf2, Ch4("ch4_prompt_chop_tree"), Ch4("ch4_prompt_chop_root"));
            // Joined to Chapter 5 (N-100) the river and the city are its own, real ones.
            if (!Ch4Joined)
                BuildRiver(forest);
            var glint = Ch4Joined ? new List<Renderer>() : BuildFarEmeraldCity(forest, k_Ch4EmeraldSpot);
            BuildDeepSunShafts(forest);
            BuildDarkWoods(environment.transform);
            BuildDeepForest(forest, Ch4Bare, -60f, k_Ch4ForestEnd, s_Ch4RoadMid, 23);
            BuildDeepForestGrass(forest);
            BuildRoadsideDressing(forest, new[] { s_Ch4RoadSouth, s_Ch4RoadMid, s_Ch4RoadNorth }, Ch4KeepClear, 24);
            BuildCh4Landscape(forest);
            BuildCh4Motes(forest);

            // ---- Dorothy on the road, Toto at her heels, the Scarecrow with the basket, the Tin Woodman ----
            var player = BuildDorothy(OnGround4(k_Ch4Start.x, k_Ch4Start.z), 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(OnGround4(k_Ch4Start.x + 0.9f, k_Ch4Start.z - 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var scarecrow = ScarecrowFigure(forest, OnGround4(k_Ch4Start.x - 1.4f, k_Ch4Start.z - 1.4f), 0f, out var scarecrowParts);
            BasketProp(scarecrowParts.Hand);
            var tinMan = TinBoxFigure(forest, OnGround4(k_Ch4Start.x + 1.6f, k_Ch4Start.z - 2.2f), 0f, out _);
            TileExport.Cast(scarecrow.gameObject, CastRole.Scarecrow);
            TileExport.Cast(tinMan.gameObject, CastRole.TinWoodman);

            // ---- The Lion in the trees, the Kalidahs hidden in theirs ----
            var lion = LionFigure(forest, OnGround4(k_LionHide.x, k_LionHide.y), 90f, out var lionParts);
            TileExport.Cast(lion.gameObject, CastRole.Lion);
            var slap = Spot("SlapLion", lion, lionParts.Nose.position, Ch4("ch4_prompt_slap"), 3.0f, lionParts.HeadRenderer);
            var rideScarecrow = Spot("RideScarecrow", lion, lionParts.Saddle.position, Ch4("ch4_prompt_ride_sc"), 3.6f, lionParts.BodyRenderer);
            var rideDorothy = Spot("RideDorothy", lion, lionParts.Saddle.position, Ch4("ch4_prompt_ride_me"), 3.6f, lionParts.BodyRenderer);
            var callLion = Spot("CallLion", paths, OnGround4(k_LionLand1.x, k_LionLand1.y - 0.4f, 1.0f), Ch4("ch4_prompt_ride_tin"), 3.6f, null);
            var kalidahs = new List<Transform>();
            for (int i = 0; i < k_KalidahStarts.Length; i++)
                kalidahs.Add(KalidahFigure(forest, "Kalidah" + (i + 1), OnGround4(k_KalidahStarts[i].x, k_KalidahStarts[i].y), i == 0 ? 60f : -60f));

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            // The dark woods' local volume sits on the ignored layer (raycasts for the ground must never hit its
            // big trigger), so the camera reads volumes on that layer too.
            {
                var cameraData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(rig.Camera);
                cameraData.volumeLayerMask |= 1 << k_IgnoreRaycastLayer;
            }
            rig.Camera.backgroundColor = new Color(0.35f, 0.45f, 0.38f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch4VolumePath, 0f);       // Oz, in full colour
            OzPost(volume.sharedProfile);
            ForestPost(volume.sharedProfile);
            DeepForestPost(volume.sharedProfile);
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
            var director = systems.AddComponent<Ch4Director>();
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

            Set(director, "m_RoarSpot", roarSpot);
            Set(director, "m_AmbushLanding", ambushLanding);
            Set(director, "m_DitchEdge1", ditchEdge1);
            Set(director, "m_LionStand1", lionStand1);
            Set(director, "m_LionLand1", lionLand1);
            Set(director, "m_WaitScarecrow1", waitScarecrow1);
            Set(director, "m_WaitTin1", waitTin1);
            Set(director, "m_DismountScarecrow", dismountScarecrow);
            Set(director, "m_DismountTin", dismountTin);
            Set(director, "m_GrowlSpot", growlSpot);
            Set(director, "m_DitchEdge2", ditchEdge2);
            Set(director, "m_ForestExit", forestExit);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_ScarecrowAgent", scarecrow.GetComponent<NavMeshAgent>());
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_TinAgent", tinMan.GetComponent<NavMeshAgent>());
            // His chop (A_TinWoodman_Chop) only when the Tripo model carries him; the boxes bow.
            if (tinMan.GetComponentInChildren<Animator>() != null)
                Set(director, "m_ChopClip", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/TinWoodman/Animations/A_TinWoodman_Chop.fbx")
                    .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));
            Set(director, "m_RideClip", Ch4RideClip.Build());
            Set(director, "m_EyesInTheDark", s_Ch4Eyes);
            Set(director, "m_Lion", lion);
            Set(director, "m_LionFollower", lion.GetComponent<CompanionFollower>());
            Set(director, "m_LionAgent", lion.GetComponent<NavMeshAgent>());
            Set(director, "m_LionVisual", lionParts.Visual);
            Set(director, "m_LionHead", lionParts.Head);
            Set(director, "m_LionSaddle", lionParts.Saddle);
            Set(director, "m_SlapLion", slap);
            Set(director, "m_RideScarecrow", rideScarecrow);
            Set(director, "m_RideDorothy", rideDorothy);
            Set(director, "m_CallLion", callLion);
            Set(director, "m_BridgeTree", bridge.Tree);
            Set(director, "m_TrunkCollider", bridge.TrunkCollider);
            Set(director, "m_TreeLandsAt", bridge.LandsAt);
            Set(director, "m_BridgeDeck", bridge.Deck);
            Set(director, "m_TreeNear", bridge.TreeNear);
            Set(director, "m_TreeLying", bridge.TreeLying);
            SetArray(director, "m_Gates", gates.Cast<Object>().ToArray());
            Set(director, "m_BridgeSouth", bridge.SouthEnd);
            Set(director, "m_BridgeNorth", bridge.NorthEnd);
            Set(director, "m_ChopStand", bridge.ChopStand);
            Set(director, "m_PushStand", bridge.PushStand);
            Set(director, "m_RootStand", bridge.RootStand);
            Set(director, "m_ChopTree", bridge.ChopTree);
            Set(director, "m_ChopRoot", bridge.ChopRoot);
            Set(director, "m_TinChopTree", bridge.TinChopTree);
            Set(director, "m_WoodChips", Burst("WoodChips", forest, Mat("Ch3_HeartWood", new Color(0.82f, 0.7f, 0.46f)), Color.white, 0.03f, 0.08f, 0.6f, 1.2f, 2.4f, 1f));
            SetArray(director, "m_Kalidahs", kalidahs.Cast<Object>().ToArray());
            SetArray(director, "m_Glint", glint.Cast<Object>().ToArray());
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N4_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N4_End1"), Art("N4_End2") });

            if (asTile)
            {
                // The south boundary crosses the road 7 m from the seam with Chapter 3: on the big map the
                // road goes on there. (Its renderer is only switched off, so the export's own seam-wall
                // rule, which wants no renderer at all, keeps it; the user, 2026-10-28, met it as a wall.)
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (t.name == "SouthWall")
                        TileExport.Drop(t.gameObject);
                TileExport.SaveTile(scene, 4);
                MeshRefChecks.Ch4AfterBuild();
                return;
            }
            // Nothing stands on the yellow brick road (the user, 2026-10-28; TEAM decision log): trees, rocks,
            // plants, props and the fallen branches and leaves within 0.5 m of its bricks are moved off or taken out.
            RoadClearance.Apply(scene);
            EditorSceneManager.SaveScene(scene, k_Ch4ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_Ch4ScenePath);
            MeshRefChecks.Ch4AfterBuild();
        }

        static UnityEngine.Localization.LocalizedString Ch4(string key) => Loc.Get("Ch4", key);

        /// <summary>Chapter 4's own colours (sRGB), named so they never overwrite another chapter's materials.</summary>
        static void Ch4Materials()
        {
            // The forest floor: the meadow's texture, darker and browner than Chapter 3's under the deeper trees.
            var floor = Mat("Ch4_ForestFloor", new Color(0.44f, 0.48f, 0.36f));
            if (s_Materials.TryGetValue("OzGround", out var meadow) && meadow.GetTexture("_BaseMap") != null)
            {
                floor.SetTexture("_BaseMap", meadow.GetTexture("_BaseMap"));
                floor.SetTextureScale("_BaseMap", meadow.GetTextureScale("_BaseMap"));
                floor.SetColor("_BaseColor", new Color(0.54f, 0.58f, 0.44f));
                EditorUtility.SetDirty(floor);
            }
            // The Emerald City far off on the horizon: glowing green (the director pulses it when they first see it).
            var emerald = Mat("Ch4_Emerald", new Color(0.2f, 0.9f, 0.45f));
            emerald.EnableKeyword("_EMISSION");
            emerald.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            emerald.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.5f) * 1.4f);
            EditorUtility.SetDirty(emerald);
            Mat("Ch4_LionFur", new Color(0.8f, 0.58f, 0.28f));
            Mat("Ch4_Mane", new Color(0.5f, 0.3f, 0.12f));
            Metal("Ch4_Tin", new Color(0.8f, 0.82f, 0.85f), 0.8f, 0.9f);
            Metal("Ch4_TinDark", new Color(0.52f, 0.55f, 0.58f), 0.6f, 0.9f);
            Mat("Ch4_KalidahFur", new Color(0.28f, 0.19f, 0.12f));
            Mat("Ch4_KalidahHead", new Color(0.85f, 0.5f, 0.16f));
            // Dead branches and leaves pale and dry against the darker floor, so they read on the bricks.
            Mat("Ch4_DeadWood", new Color(0.52f, 0.42f, 0.3f));
            Mat("Ch4_DeadLeaf", new Color(0.78f, 0.5f, 0.22f));
            Mat("Ch4_DeadLeafRed", new Color(0.74f, 0.4f, 0.2f));
            Mat("Ch4_DeadLeafGold", new Color(0.86f, 0.68f, 0.28f));
            Mat("Ch4_Bark", new Color(0.3f, 0.22f, 0.14f));
            Mat("Ch4_Leaves", new Color(0.18f, 0.36f, 0.13f));
            Mat("Ch4_Rock", new Color(0.26f, 0.27f, 0.3f));
            // Round two (ART-142): the gulfs' stone, warm grey with a darker share, and mossy roadside boulders.
            // Flat colours read as grey boxes (the user's playtest, 2026-10-30): the stone carries T_Ch4_CliffStone,
            // the pack's own rock texture (Quaternius, CC0) turned grey with moss in its hollows, and the colour tints it.
            var stone = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch4/T_Ch4_CliffStone.png");
            // The broad river: running water as Chapter 5's, a little brighter for the sun on the open view.
            var river = Mat("Ch4_River", new Color(0.16f, 0.36f, 0.5f));
            river.shader = Shader.Find("YBR/OzWater");
            river.SetColor("_ScatterColor", new Color(0.16f, 0.46f, 0.58f));
            river.SetVector("_Absorption", new Vector4(2.2f, 0.8f, 0.4f, 0f));
            river.SetFloat("_FlowSpeed", 1.1f);
            river.SetFloat("_RippleStrength", 0.45f);
            river.SetFloat("_FoamDepth", 0.05f);
            EditorUtility.SetDirty(river);
            // The road on across the river in brick, not a yellow strip.
            var farRoad = Mat("Ch4_FarRoad", new Color(1f, 0.95f, 0.8f));
            farRoad.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch4/T_Ch4_FarBrick.png"));
            EditorUtility.SetDirty(farRoad);
            Mat("Ch4_GlowEyes", k_EyeAmber);     // other chapters' builds come through here too, and with white here they left the file white: the eyes the user saw (BuildCh4Motes)
            // The bridge tree's own bark (ART-234).
            foreach (var (name, texture) in new[] { ("Ch4_DeadTree", "T_DeadTree"), ("Ch4_DeadStump", "T_DeadTreeStump") })
            {
                var bark = Mat(name, Color.white);
                bark.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Environment/Ch4/{texture}_BaseColor.png"));
                bark.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Environment/Ch4/{texture}_Normal.png"));
                bark.EnableKeyword("_NORMALMAP");
                bark.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(bark);
            }
            // The gulf's own boulders are the cliff's stone (Ch4Landscape), so they look fallen from it.
            var strata = AssetDatabase.LoadAssetAtPath<Texture2D>(k_CliffStrata);
            foreach (var (name, tint, texture, tiling) in new[] { ("Ch4_Cliff", new Color(0.9f, 0.9f, 0.87f), strata, 1.5f), ("Ch4_CliffDark", new Color(0.66f, 0.66f, 0.63f), strata, 1.5f), ("Ch4_MossyRock", new Color(0.92f, 1f, 0.82f), stone, 2.5f) })
            {
                var rock = Mat(name, tint);
                rock.SetTexture("_BaseMap", texture);
                rock.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));    // once over a 3 m rock read as a smooth face (the commander, 2026-10-30)
                EditorUtility.SetDirty(rock);
            }
        }

        /// <summary>
        /// Deeper than Chapter 3's forest, but "dark and clear" (look round one, REFERENCE_SAC B16): the
        /// same hard near-white sun, the shade a step darker than Chapter 3's yet never black (shadow
        /// strength 0.85), no grey haze: only Chapter 1's thin blue distance fog. The darkness comes from
        /// the crowns; what gets through them is bright.
        /// </summary>
        static void DeepForestLight(Light sun)
        {
            // Dark under the trees is right; dull is not (quality audit, 2026-11-03: 「光要有魔力」). What gets through the crowns
            // is a hard gold, brighter than Chapter 1's sun, so the flecks burn against the shade; the shade itself stays
            // coloured, blue from above and green from the sides. Thick woods as in the book, by the crowns and not by a grey film.
            sun.intensity = 3.4f;
            sun.color = new Color(1f, 0.84f, 0.55f);
            sun.transform.rotation = Quaternion.Euler(50f, 24f, 0f);
            sun.shadowStrength = 0.9f;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.6f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.54f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.12f);
            // A blue distance among the trees, as Chapter 1's (a green one turned the horizon green, D2); the director thins it on the way to the river.
            RenderSettings.fogColor = new Color(0.68f, 0.8f, 0.86f);
            RenderSettings.fogDensity = 0.0085f;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>On top of ForestPost: a touch darker still.</summary>
        static void DeepForestPost(VolumeProfile profile)
        {
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
                adjustments.postExposure.Override(0.2f);     // outside the dark woods it is Oz in the sun
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        const string k_DarkWoodsPath = "Assets/_Project/Art/Graybox/Ch4_DarkWoods.asset";

        /// <summary>
        /// The dark woods (the commander, 2026-10-29, back towards the book's gloomy forest): a local volume from
        /// the south seam through the Kalidahs' woods, darker and cooler green, fading out over 10 m before the
        /// bridge, so the walk goes dark, then lighter at the bridge, then open at the river (the global look
        /// there is unchanged). A trigger on the ignored layer: not solid, not in the NavMesh.
        /// </summary>
        static void BuildDarkWoods(Transform parent)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(k_DarkWoodsPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, k_DarkWoodsPath);     // kept, so its GUID stays put
            }
            // One ColorAdjustments, kept and set in place: removing and re-adding it each build left the old
            // one behind in the file as an orphan sub-asset (two blocks, the profile pointing at either).
            if (!profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(adjustments, profile);
            }
            foreach (var orphan in AssetDatabase.LoadAllAssetsAtPath(k_DarkWoodsPath).OfType<VolumeComponent>().ToArray())
                if (!profile.components.Contains(orphan))
                {
                    AssetDatabase.RemoveObjectFromAsset(orphan);
                    Object.DestroyImmediate(orphan, true);
                }
            adjustments.active = true;
            adjustments.postExposure.Override(-0.15f);      // -0.6 until RoadClearance pulled the low crowns off the road, then -0.85; at -0.85 Toto was a black blot in the shade (the user, 2026-10-30)
            adjustments.colorFilter.Override(new Color(1f, 0.97f, 0.88f));
            adjustments.saturation.Override(10f);
            adjustments.contrast.Override(14f);
            EditorUtility.SetDirty(adjustments);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("DarkWoods") { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            const float south = -75f, north = 4f;
            go.transform.position = new Vector3(0f, 10f, (south + north) / 2f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(160f, 60f, north - south);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 10f;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        /// <summary>Pools of sunlight along the road (spot lights pointing down the sun), fewer than Chapter 3's: the crowns are closer here.</summary>
        static void BuildDeepSunShafts(Transform parent)
        {
            var root = new GameObject("SunShafts").transform;
            root.SetParent(parent);
            var sunDirection = Quaternion.Euler(50f, 24f, 0f) * Vector3.forward;
            // Round one: more pools, so the road walks from light to shade to light (ART-142's shafts).
            foreach (var (x, z, strength) in new[] { (1f, -52f, 0.9f), (1f, -46f, 1f), (-4f, -38f, 0.8f), (0f, -24f, 0.9f), (-6f, -31f, 0.7f), (1f, -2f, 1f),
                (0.5f, 7f, 0.8f), (2f, 19f, 0.9f), (1f, 28f, 1f), (k_BridgeTreeBase.x + 2f, k_BridgeTreeBase.z - 3f, 0.8f),
                // Dappled pools on the floor among the trees, off the road (the dark woods, 2026-10-29).
                (-12f, -44f, 0.7f), (10f, -36f, 0.7f), (-9f, -20f, 0.75f), (13f, -14f, 0.7f), (-14f, -2f, 0.7f), (9f, 4f, 0.75f) })
            {
                var ground = OnGround4(x, z);
                var shaft = new GameObject("SunShaft");
                shaft.transform.SetParent(root);
                shaft.transform.SetPositionAndRotation(ground - sunDirection * 16f, Quaternion.LookRotation(sunDirection));
                var light = shaft.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.86f, 0.56f);
                light.intensity = 9f * strength;
                light.range = 24f;
                light.spotAngle = 26f;
                light.innerSpotAngle = 10f;
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>
        /// Every tree in the chapter's scene and on its tile, whoever planted it (the chapter, its shells, the big map's seam fill), against the gulfs
        /// and the bridge (N-130, the user, 2026-11-05: one grew beside the tree the Tin Woodman chops, one in mid-air over the gulf). Opens the scenes; nothing saved.
        /// </summary>
        [MenuItem("YBR/Check/Chapter 4 Trees Kept Out")]
        public static void CheckCh4TreesKeptOut()
        {
            foreach (var path in new[] { k_Ch4ScenePath, "Assets/_Project/Scenes/World/Ch4_Tile.unity" })
            {
                var roots = EditorSceneManager.OpenScene(path, OpenSceneMode.Single).GetRootGameObjects();
                var chunk = roots.Select(r => r.GetComponent<YBR.WorldMap.ChunkRoot>()).FirstOrDefault(c => c != null);
                var off = chunk != null ? new Vector2(chunk.transform.position.x, chunk.transform.position.z) : Vector2.zero;
                var wrong = Positions(roots, "SM_Tree_").Select(p => p - off).Where(p =>
                    InGulf(p.x, p.y, 0f)
                    || Vector2.Distance(p, new Vector2(k_BridgeTreeBase.x, k_BridgeTreeBase.z)) < 4.5f
                    || (Mathf.Abs(p.x - k_BridgeTreeBase.x) < 5f && p.y > k_BridgeTreeBase.z && p.y < k_BridgeTreeBase.z + 21f)).ToList();
                string line = $"[YBR] Ch4 trees in a gulf or at the bridge, {path}: {wrong.Count}" + string.Concat(wrong.Take(8).Select(p => $" ({p.x:F1}, {p.y:F1})"));
                if (wrong.Count > 0)
                    Debug.LogError(line);
                else
                    Debug.Log(line);
            }
        }

        /// <summary>Where no tree may stand: the roads, the start, both gulfs and their banks, the bridge tree, the hiding places, the river.</summary>
        static bool Ch4Bare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(flat, line, out _);
            return Off(s_Ch4RoadSouth) < 2.9f || Off(s_Ch4RoadMid) < 2.9f || Off(s_Ch4RoadNorth) < 2.9f
                || Vector2.Distance(flat, new Vector2(k_Ch4Start.x, k_Ch4Start.z)) < 4f
                || InGulf(p.x, p.z, 2.2f)
                || Vector2.Distance(flat, new Vector2(k_BridgeTreeBase.x, k_BridgeTreeBase.z)) < 4.5f
                || Vector2.Distance(flat, new Vector2(k_BridgeTreeBase.x + k_StumpAside.x, k_BridgeTreeBase.z + k_StumpAside.y)) < 3.4f
                || Vector2.Distance(flat, new Vector2(k_BridgeTreeBase.x + 3.3f, k_BridgeTreeBase.z - 3.5f)) < 3.2f   // where the friends stand back to watch her cross
                || (Mathf.Abs(p.x - k_BridgeTreeBase.x) < 5f && p.z > k_BridgeTreeBase.z && p.z < k_BridgeTreeBase.z + 21f)   // where it falls
                || Vector2.Distance(flat, k_LionHide) < 2.2f
                || Vector2.Distance(flat, k_AmbushLanding) < 3f
                || k_KalidahStarts.Any(k => Vector2.Distance(flat, k) < 2.2f)
                || p.z > k_RiverNear - 2f;
        }

        /// <summary>Where the roadside dressing may not go: the start, the gulfs and their banks, the bridge tree, the Lion's and the Kalidahs' spots, the river.</summary>
        static bool Ch4KeepClear(Vector2 at)
        {
            return Vector2.Distance(at, new Vector2(k_Ch4Start.x, k_Ch4Start.z)) < 3f
                || InGulf(at.x, at.y, 1.5f)
                || Vector2.Distance(at, new Vector2(k_BridgeTreeBase.x, k_BridgeTreeBase.z)) < 4f
                || Vector2.Distance(at, new Vector2(k_BridgeTreeBase.x + k_StumpAside.x, k_BridgeTreeBase.z + k_StumpAside.y)) < 3f
                || Vector2.Distance(at, new Vector2(k_BridgeTreeBase.x + 3.3f, k_BridgeTreeBase.z - 3.5f)) < 2.8f
                || Vector2.Distance(at, k_LionHide) < 2.5f
                || Vector2.Distance(at, k_AmbushLanding) < 3f
                || k_KalidahStarts.Any(k => Vector2.Distance(at, k) < 2.5f)
                || at.y > k_RiverNear - 3f;
        }

        /// <summary>The forest floor's shader grass (GrassField, OzGrass), kept off the roads, the gulfs and the river.</summary>
        static void BuildDeepForestGrass(Transform parent)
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
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            // The gulfs and the river as lanes too: GrassField samples OzLand, which knows nothing of the cuts.
            Vector2[] Across(float z) => Enumerable.Range(-14, 29).Select(i => new Vector2(i * 5f, z + GulfShift(i * 5f))).ToArray();
            field.Configure(material,
                new[] {
                    Lane(s_Ch4RoadSouth, 1.4f), Lane(s_Ch4RoadMid, 1.4f), Lane(s_Ch4RoadNorth, 1.4f),
                    Lane(Across(k_Gulf1.Centre), k_Gulf1.HalfWidth + 0.5f), Lane(Across(k_Gulf2.Centre), k_Gulf2.HalfWidth + 0.5f),
                    new GrassField.Lane { Points = new[] { new Vector2(-70f, 52.4f), new Vector2(70f, 52.4f) }, HalfWidth = 8f } },
                // The brick modules overhang each piece's ends, so no grass there either (look round two).
                new[] { new Vector3(k_Ch4Start.x, k_Ch4Start.z, 2f), new Vector3(k_BridgeTreeBase.x, k_BridgeTreeBase.z, 1.6f) }
                    .Concat(new[] { s_Ch4RoadSouth, s_Ch4RoadMid, s_Ch4RoadNorth }.SelectMany(r => new[] { r[0], r[r.Length - 1] }).Select(e => new Vector3(e.x, e.y, 2.4f))).ToArray(),
                new Rect[0],
                new[] { new Vector3(-10f, -24f, 4f), new Vector3(8f, 30f, 4f) });
        }
    }
}
