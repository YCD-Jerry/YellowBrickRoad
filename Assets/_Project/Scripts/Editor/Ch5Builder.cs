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
    /// Chapter 5, "The Poppy Field" (docs/chapters/ch5_poppy_field.md; book chapters VIII and IX): the
    /// party wakes at the forest's edge on the south bank of the broad river; the Tin Woodman fells
    /// trees for a raft; midstream the current takes it and leaves the Scarecrow clinging to his pole;
    /// the Lion swims and tows the raft to the north bank far downstream; walking back along the bank
    /// a stork brings the Scarecrow, the scarlet poppies thicken until Toto and Dorothy sleep, and the
    /// Lion with them; on the green bank the Tin Woodman saves the Queen of the Field Mice from a
    /// wildcat, and her thousands of mice haul the Lion out of the poppies on his little truck. [Set aside 2026-11-04: docs/chapters/ch5_poppy_field.md.]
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

        // The yellow brick road: out of the forest to the south bank, and on north from the north bank, through the field and the wood beyond it, past the wall she stops at (N-105).
        static readonly Vector2[] k_Ch5RoadSouthBends = { new(0.5f, -58f), new(0f, -48f), new(1f, -38f), new(0f, -28f), new(0.5f, -18f), new(0.3f, -10f), new(0.2f, -7.2f), new(0.2f, -3.4f) };
        static readonly Vector2[] k_Ch5RoadNorthBends = { new(0.2f, 13.2f), new(0.2f, 17.2f), new(0.5f, 24f), new(0f, 32f), new(0.8f, 40f), new(0f, 50f), new(0.5f, 58f), new(-1f, 70f), new(1.5f, 82f), new(0f, 94f), new(-2f, 108f), new(1f, 122f), new(3f, 138f), new(0f, 156f), new(-3f, 176f), new(-1f, 196f), new(2f, 218f), new(0f, 240f) };
        static readonly Vector3 k_Ch5Start = new(1f, 0f, -12f);
        // Three small trees on the south bank for the raft, and where the raft is lashed together at the water's edge.
        static readonly Vector3[] k_RaftTrees = { new(-6.5f, 0f, -9f), new(7f, 0f, -10f), new(-4f, 0f, -13.5f) };
        static readonly Vector3 k_RaftAt = new(1.6f, -1.42f, 0.1f);
        // The crossing: pushed north, caught by the current where the Scarecrow's pole sticks, carried east, towed in.
        static readonly Vector3[] k_RaftRoute = { new(3f, -1.42f, 2.2f), new(6.5f, -1.42f, 4.6f), new(10f, -1.42f, 5.5f) };
        static readonly Vector3 k_PoleStuck = new(11.5f, -3f, 8.9f);
        // Carried a long way down (the user, N-64): she can't get back to the road on foot before the poppies have her.
        static readonly Vector3[] k_RaftDrift = { new(16f, -1.42f, 6.2f), new(26f, -1.42f, 6.8f), new(36f, -1.42f, 6.5f), new(46f, -1.42f, 6.4f), new(55f, -1.42f, 6.5f) };
        static readonly Vector3[] k_RaftTow = { new(58f, -1.42f, 7f), new(60.5f, -1.42f, 8.2f), new(61.5f, -1.42f, 10.2f) };
        static readonly Vector2 k_Landing = new(62f, 14.8f);
        /// <summary>West of here, walking back along the bank, the stork is seen; the Scarecrow is set down at k_StorkDrop.</summary>
        static readonly Vector2 k_StorkSpot = new(50f, 16.5f);
        static readonly Vector2 k_StorkDrop = new(42f, 16.2f);
        /// <summary>The drowsiness grows between these two x along the bank, and she falls at the second, 25 m short of the road.</summary>
        const float k_DrowsyFrom = 37f, k_DrowsyTo = 26f;
        static readonly Vector2 k_TotoSleeps = new(31f, 18f);
        /// <summary>The field's emerald (N-90, N-137): over the heads and in a thin patch, in sight from the road on the walk after she wakes.</summary>
        static readonly Vector2 k_PoppyEmerald = new(-8f, 29f);
        // The green meadow by the road where she wakes and the mice come.
        static readonly Vector2 k_WakeSpot = new(2.2f, 18.2f);
        static readonly Vector2 k_WakeToto = new(1.2f, 17.2f);
        static readonly Vector2 k_WakeScarecrow = new(3.8f, 19.8f);
        static readonly Vector2 k_WakeTin = new(0.6f, 20.4f);
        static readonly Vector2 k_WakeLion = new(4.6f, 16.6f);
        static readonly Vector2 k_Ch5End = new(0.4f, 42f);

        static Vector2[] s_Ch5RoadSouth, s_Ch5RoadNorth;

        [MenuItem("YBR/Build/Chapter 5 (The Poppy Field)")]
        public static void BuildChapter5() => BuildChapter5(false);

        /// <summary>Chapter 5 as a tile of the big map (docs/BIGMAP_TWO_MAPS.md): only what lies north of the seam at z -17.</summary>
        [MenuItem("YBR/Build/Tiles/Chapter 5")]
        public static void BuildChapter5Tile() => BuildChapter5(true);

        static void BuildChapter5(bool asTile)
        {
            using var tile = TileExport.Begin(5, asTile);   // as a tile the land flattens towards its seam; else nothing
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            Ch4Materials();         // the Lion's and the Tin Woodman's boxes are Chapter 4's
            Ch5Materials();
            s_Ch5RoadSouth = Curve(TileExport.SeamRoad(k_Ch5RoadSouthBends));     // the road over the south seam (Chapter 4's)
            s_Ch5RoadNorth = Curve(k_Ch5RoadNorthBends);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);           // REFERENCE_SAC B16: a hard, near-white sun, thin blue haze, clear sky

            var environment = new GameObject("Environment");
            // The evening's clouds are lower and farther than the other chapters': along the horizon (ART-085).
            var clouds = k_Ch5Evening ? OzClouds.Build(environment.transform, 15, 260f, 34f, 16) : OzClouds.Build(environment.transform, 15, 200f, 70f, 14);
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var land = new GameObject("Riverside").transform;
            land.SetParent(environment.transform);
            BuildCh5Ground(land, "Ch5_Meadow");
            BuildCh5FarGround(land, "Ch5_Meadow");
            var paths = new GameObject("Paths").transform;
            paths.SetParent(land);
            // On Ch5Ground, not OzLand: on OzLand's height the bricks by the river lay under the ground (the user, N-41, N-47).
            var roadGroundArea = new Rect(-70f, -70f, 140f, 315f);
            var roadGround = new float[141 * 316];
            for (int j = 0; j < 316; j++)
                for (int i = 0; i < 141; i++)
                    roadGround[j * 141 + i] = Ch5Ground(roadGroundArea.x + i, roadGroundArea.y + j);
            // The road runs up to the river on either side and goes to pieces there (the user, N-41; Chapter 4's broken ends).
            var roadTails = new List<Vector2[]>();
            var roadKind = BrickRoad("Yellow", paths, WholeModules(s_Ch5RoadSouth, false, true, roadTails), 0.055f);
            roadKind?.BakeGround(roadGroundArea, 1f, 141, roadGround);
            BrickRoad("Yellow", paths, WholeModules(s_Ch5RoadNorth, true, false, roadTails), 0.055f)?.BakeGround(roadGroundArea, 1f, 141, roadGround);
            if (roadKind != null)
            {
                var roadEnds = new List<Object>();
                BuildRoadEnds(paths, roadKind.GetComponent<MeshRenderer>().sharedMaterials, RoadModule($"{k_RoadModels}/SM_RoadYellow.fbx"),
                    AssetDatabase.LoadAssetAtPath<GameObject>($"{k_RoadModels}/SM_RoadYellow.fbx").GetComponentInChildren<MeshRenderer>().sharedMaterials,
                    roadEnds, roadTails, Ch5Ground, (x, z) => Ch5Ground(x, z) > k_Ch5Water + 0.1f, "Ch5_RoadEnd", 5100);
                string roadEndsPath = Ch5Tile("Assets/_Project/Art/Graybox/Ch5_RoadEnds.asset");
                AssetDatabase.DeleteAsset(roadEndsPath);
                for (int i = 0; i < roadEnds.Count; i++)
                    if (i == 0)
                        AssetDatabase.CreateAsset(roadEnds[i], roadEndsPath);
                    else
                        AssetDatabase.AddObjectToAsset(roadEnds[i], roadEndsPath);
                AssetDatabase.SaveAssets();
            }
            Transform Spot5(string name, Vector2 at) => Marker(name, paths, OnGround5(at.x, at.y));
            var landing = Spot5("Landing", k_Landing);
            var storkSpot = Spot5("StorkSpot", k_StorkSpot);
            var storkDrop = Spot5("StorkDrop", k_StorkDrop);
            var totoSleeps = Spot5("TotoSleeps", k_TotoSleeps);
            var wakeSpot = Spot5("WakeSpot", k_WakeSpot);
            var wakeToto = Spot5("WakeToto", k_WakeToto);
            var wakeScarecrow = Spot5("WakeScarecrow", k_WakeScarecrow);
            var wakeTin = Spot5("WakeTin", k_WakeTin);
            var wakeLion = Spot5("WakeLion", k_WakeLion);
            var endSpot = Spot5("ChapterEnd", k_Ch5End);
            var drowsyFrom = Marker("DrowsyFrom", paths, OnGround5(k_DrowsyFrom, 17f));
            var drowsyTo = Marker("DrowsyTo", paths, OnGround5(k_DrowsyTo, 17f));

            var river = BuildCh5River(land);
            var raftTrees = new List<RaftTree>();
            for (int i = 0; i < k_RaftTrees.Length; i++)
                raftTrees.Add(BuildRaftTree(land, "RaftTree" + (i + 1), k_RaftTrees[i], 5.5f + i * 0.4f, Ch5("ch5_prompt_chop"), 3100 + i * 13));
            var raft = BuildRaft(land, k_RaftAt, Ch5("ch5_prompt_board"));
            Set(raft.Root.gameObject.AddComponent<WaterContact>(), "m_Water", river.Water.GetComponent<Renderer>());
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
            AssetDatabase.DeleteAsset(Ch5Tile("Assets/_Project/Art/Environment/Ch5/BigBloom.mat"));
            AssetDatabase.CreateAsset(bloomLook, Ch5Tile("Assets/_Project/Art/Environment/Ch5/BigBloom.mat"));
            foreach (var look in bloom.GetComponentsInChildren<Renderer>())
                look.sharedMaterial = bloomLook;
            var sniffPoppy = Spot("SniffPoppy", land, sniffAt + Vector3.up * 1.1f, Ch5("ch5_prompt_sniff"), 2.2f, bloom.GetComponentInChildren<Renderer>());
            int poppies = BuildPoppies(land, Ch5PoppyBare, 51);
            BuildCh5Woods(land, Ch5Bare, Ch5SouthBank - 3f, 23);
            BuildCh5FarForest(land, 37);
            BuildCh5FarCity(land);
            if (!asTile)
                BuildCh4BackView(land);       // on the big map what lies south is Chapter 4 itself
            BuildCh5Banks(land, 29);
            BuildCh5Grass(land);
            HideEmerald(land, OnGround5(k_PoppyEmerald.x, k_PoppyEmerald.y, 1.05f), 5);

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
            var lion = LionFigure(land, OnGround5(k_Ch5Start.x - 0.4f, k_Ch5Start.z - 3.6f), 0f, out var lionParts);
            lion.GetComponent<NavMeshAgent>().enabled = true;
            lion.GetComponent<CompanionFollower>().enabled = true;
            var tinBody = TinBodyForPlayer(tinMan, land);
            TileExport.Cast(toto.gameObject, CastRole.Toto);
            TileExport.Cast(scarecrow.gameObject, CastRole.Scarecrow);
            TileExport.Cast(tinMan.gameObject, CastRole.TinWoodman);
            TileExport.Cast(lion.gameObject, CastRole.Lion);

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
            Set(director, "m_WakeSpot", wakeSpot);
            Set(director, "m_WakeToto", wakeToto);
            Set(director, "m_WakeScarecrow", wakeScarecrow);
            Set(director, "m_WakeTin", wakeTin);
            Set(director, "m_WakeLion", wakeLion);
            Set(director, "m_LionPush", raft.LionPush);
            // The Witch's smoke, a little less of it (the user, N-40).
            var treeSmoke = WitchSmoke(land, "Ch5_TreeSmoke");
            treeSmoke.name = "TreeSmoke";
            treeSmoke.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22), new ParticleSystem.Burst(0.12f, 12) });
            var treeSmokeShape = treeSmoke.shape;
            treeSmokeShape.radius = 0.8f;
            Set(director, "m_Smoke", treeSmoke);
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
            SetArray(director, "m_RaftTrees", raftTrees.Select(t => (Object)t.Tree).ToArray());
            SetArray(director, "m_RaftTreeTrunks", raftTrees.Select(t => (Object)t.Trunk).ToArray());
            SetArray(director, "m_ChopTrees", raftTrees.Select(t => (Object)t.Chop).ToArray());
            SetArray(director, "m_ChopStands", raftTrees.Select(t => (Object)t.Stand).ToArray());
            Set(director, "m_Raft", raft.Root);
            SetArray(director, "m_RaftSeats", raft.Seats.Cast<Object>().ToArray());
            Set(director, "m_BoardRaft", raft.Board);
            SetArray(director, "m_RaftRails", raft.Rails.Cast<Object>().ToArray());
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
            Set(director, "m_SniffPoppy", sniffPoppy);
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N5_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N5_End1"), Art("N5_End2") });

            if (asTile)
            {
                TileExport.SaveTile(scene, 5);
                return;
            }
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
        /// "BodyTin", off and beside the land until the director puts it under her (on the big map the Dorothy is the rig's). Only its Animator, skin and FootGrounder are kept
        /// (no colliders, no posing scripts: her CharacterController is the solid). Null with the box Tin
        /// Woodman, and the director keeps the old way (he chops at her word).
        /// </summary>
        static GameObject TinBodyForPlayer(Transform tinMan, Transform parent)
        {
            var animator = tinMan.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || animator.transform == tinMan)
                return null;
            var copy = Object.Instantiate(animator.gameObject, parent, false);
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
            // The river (YBR/OzRiver): clear as the brook, deeper, by world metres. Set here, not left to the shader's
            // defaults: a saved material keeps its old numbers.
            var river = Mat("Ch5_River", new Color(0.14f, 0.3f, 0.46f));
            river.shader = Shader.Find("YBR/OzRiver");
            river.SetFloat("_Centre", k_Ch5RiverCentre);
            river.SetFloat("_BankOff", k_Ch5RiverHalf - 0.4f);
            river.SetVector("_Absorption", new Vector4(0.5f, 0.16f, 0.12f, 0f));
            river.SetColor("_ScatterColor", new Color(0.16f, 0.46f, 0.5f));
            river.SetColor("_SkyHorizon", new Color(1f, 0.76f, 0.58f));
            river.SetColor("_SkyZenith", new Color(0.62f, 0.54f, 0.74f));
            river.SetColor("_Trees", new Color(0.3f, 0.36f, 0.26f));
            river.SetFloat("_RippleStrength", 0.14f);
            river.SetFloat("_Caustics", 0.32f);
            river.SetColor("_PebbleColor", new Color(0.66f, 0.58f, 0.46f));
            river.SetFloat("_FoamDepth", 0.05f);
            // A broken damp lap, not a white ruled line along the straight bank where the raft lies (the commander, 2026-11-05).
            river.SetFloat("_FoamStrength", 0.32f);
            river.SetColor("_FoamColor", new Color(0.66f, 0.66f, 0.58f));
            EditorUtility.SetDirty(river);
            Mat("Ch5_Bark", new Color(0.36f, 0.26f, 0.16f));
            Mat("Ch5_Leaves", new Color(0.24f, 0.46f, 0.18f));
            // The raft's logs and the truck's limbs: the Quaternius bark, so they read as the trees they were cut from.
            var bark = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/ThirdParty/Quaternius_StylizedNature/Textures/Bark_NormalTree.png");
            foreach (var (wood, colour) in new[] { ("Ch5_Raft", new Color(0.72f, 0.74f, 0.66f)), ("Ch5_Truck", new Color(0.86f, 0.76f, 0.62f)) })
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
            return (TileExport.IsBuilding && p.z < -17f) || Off(s_Ch5RoadSouth) < 2.9f || Off(s_Ch5RoadNorth) < 2.9f
                || Vector2.Distance(flat, new Vector2(k_Ch5Start.x, k_Ch5Start.z)) < 5f
                || Mathf.Abs(p.z - RiverCentre5(p.x)) < k_Ch5RiverHalf + 1.2f
                || k_RaftTrees.Any(t => Vector2.Distance(flat, new Vector2(t.x, t.z)) < 2.5f)
                || Vector2.Distance(flat, k_WakeSpot) < 4.5f
                || Vector2.Distance(flat, k_Landing) < 2.5f;
        }

        /// <summary>Where no poppy stands: as Ch5Bare, but down to the water's edge, not stopping at the top of the bank; the roads clear by less.</summary>
        static bool Ch5PoppyBare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(flat, line, out _);
            return Off(s_Ch5RoadNorth) < 2.1f
                || Ch5Ground(p.x, p.z) < k_Ch5Water + 0.06f
                || Vector2.Distance(flat, k_Landing) < 2.2f
                || Vector2.Distance(flat, k_WakeSpot) < 3.2f;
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
                    meadow[j * across + i] = (byte)(poppies || (TileExport.IsBuilding && j - 70f < -17f) ? 0 : 1);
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
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            // The ground is Ch5Ground, not OzLand's, by up to 1.6 m along the river: on OzLand's height the grass by the banks
            // lay buried or hung in the air (the user, N-45: "only a green texture"). All of it stands on this now.
            const float groundCell = 1f;
            int groundRow = across + 1, groundRows = deep + 1;
            var groundAt = new float[groundRow * groundRows];
            for (int j = 0; j < groundRows; j++)
                for (int i = 0; i < groundRow; i++)
                    groundAt[j * groundRow + i] = Ch5Ground(area.x + i * groundCell, area.y + j * groundCell);
            foreach (var each in new[] { field, under })
                each.BakeGround(area, groundCell, groundRow, groundAt);
            // The slopes down to the water, a field of their own on a finer mask.
            const float cell = 0.5f;
            int stripAcross = Mathf.RoundToInt(140f / cell), stripDeep = Mathf.RoundToInt(40f / cell);
            var stripArea = new Rect(-70f, -15f, stripAcross * cell, stripDeep * cell);
            var open = new byte[stripAcross * stripDeep];
            for (int j = 0; j < stripDeep; j++)
                for (int i = 0; i < stripAcross; i++)
                {
                    float x = stripArea.x + (i + 0.5f) * cell, z = stripArea.y + (j + 0.5f) * cell;
                    open[j * stripAcross + i] = (byte)(Ch5Ground(x, z) > k_Ch5Water + 0.05f && Mathf.Abs(z - RiverCentre5(x)) < k_Ch5RiverHalf + 0.8f ? 1 : 0);
                }
            var slope = new GameObject("GrassOnTheSlope").AddComponent<GrassField>();
            slope.transform.SetParent(parent);
            slope.Shape(new Vector2(0f, 5f), 75f, 80f, 7f, 7f, null, 0.3f, 0.1f, 60);
            slope.Mask(stripArea, cell, stripAcross, open);
            slope.BakeGround(area, groundCell, groundRow, groundAt);
            slope.ScaleTufts(0.85f);
            slope.Configure(material, new[] { Lane(s_Ch5RoadSouth, 1.4f), Lane(s_Ch5RoadNorth, 1.4f) }, new Vector3[0], new Rect[0], new Vector3[0]);
            // The river as a lane too: GrassField samples OzLand, which knows nothing of the cut.
            under.Configure(material, new[] { Lane(s_Ch5RoadNorth, 1.4f), Lane(RiverLine5(), k_Ch5RiverHalf + 0.6f) }, new Vector3[0], new Rect[0], new Vector3[0]);
            field.Configure(material,
                new[] { Lane(s_Ch5RoadSouth, 1.4f), Lane(s_Ch5RoadNorth, 1.4f), Lane(RiverLine5(), k_Ch5RiverHalf + 0.6f) },
                new[] { new Vector3(k_Ch5Start.x, k_Ch5Start.z, 2f), new Vector3(k_RaftAt.x, k_RaftAt.z - 1.5f, 2.5f) },
                new Rect[0],
                new[] { new Vector3(k_WakeSpot.x, k_WakeSpot.y, 5f), new Vector3(-8f, 24f, 5f) });
        }
    }
}
