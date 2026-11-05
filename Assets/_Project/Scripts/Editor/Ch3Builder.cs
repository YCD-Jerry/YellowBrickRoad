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
    /// Chapter 3, "The Tin Woodman" (docs/chapters/ch3_tin_woodman.md): the yellow brick road runs north
    /// through a dark forest (big Quaternius trees close on both sides, light falling in shafts through
    /// the leaves) past a sunlit clearing west of the road where the Tin Woodman stands rusted beside the
    /// tree he was chopping, his cottage with the oil-can on the bench by its door, two trees fallen across
    /// the road, and out of the trees into the open.
    /// Same land as Chapters 1 and 2 (OzLand, so its brook runs east of the road). The Tin Woodman, axe,
    /// oil-can and cottage are plain geometry until their models arrive (ART-134/135).
    /// Built from code like the other chapters: run "YBR/Build/Chapter 3 (The Tin Woodman)", never
    /// hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch3ScenePath = "Assets/_Project/Scenes/Ch3_TinWoodman.unity";
        const string k_Ch3VolumePath = "Assets/_Project/Art/Graybox/Ch3_Volume.asset";

        // The road comes up from the south and runs north through the whole forest, never far from x = 0.
        static readonly Vector2[] k_Ch3RoadBends =
        {
            new(1f, -50f), new(0f, -44f), new(-1f, -37f), new(1f, -30f), new(2f, -23f), new(1f, -16f), new(0f, -9f),
            new(1f, -2f), new(0f, 5f), new(-1f, 12f), new(0f, 19f), new(1f, 26f), new(0f, 33f), new(0f, 40f), new(1f, 47f), new(0f, 56f),
        };
        static readonly Vector3 k_Ch3Start = new(1f, 0f, -43f);
        static readonly Vector2 k_GroanSpot = new(1f, -14f);
        /// <summary>The sunlit clearing west of the road: the Tin Woodman faces east, toward the road.</summary>
        static readonly Vector3 k_TinManSpot = new(-7f, 0f, -6f);
        static readonly Vector2 k_ClearingCentre = new(-6.5f, -3f);
        static readonly Vector3 k_ChoppedTree = new(-8.9f, 0f, -4.4f);
        static readonly Vector3 k_CottageSpot = new(-10f, 0f, 5f);
        /// <summary>
        /// When the axe bites in `clip`: sampled every 1/30 s on a copy of `animator`'s model, the moment after
        /// the right hand's highest point that the hand is lowest (the end of the downward swing).
        /// </summary>
        static float ChopHitTime(Animator animator, AnimationClip clip)
        {
            var copy = Object.Instantiate(animator.gameObject);
            copy.transform.position = new Vector3(0f, 3000f, 0f);
            var copyAnimator = copy.GetComponent<Animator>();
            var hand = copyAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            var graph = UnityEngine.Playables.PlayableGraph.Create("ChopProbe");
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "Probe", copyAnimator);
            var playable = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, playable);
            const float rate = 60f;
            var heights = new List<float>();
            var forwards = new List<float>();
            for (float t = 0f; t <= clip.length; t += 1f / rate)
            {
                UnityEngine.Playables.PlayableExtensions.SetTime(playable, t);
                graph.Evaluate();
                heights.Add(hand.position.y);
                forwards.Add(Vector3.Dot(hand.position - copy.transform.position, copy.transform.forward));
            }
            graph.Destroy();
            Object.DestroyImmediate(copy);
            int top = heights.IndexOf(heights.Max());
            int low = top;
            for (int i = top; i < heights.Count; i++)
                if (heights[i] < heights[low])
                    low = i;
            // The bite is the hand's furthest forward on the way down: there the blade is furthest out (1.48 m, N-56). By
            // the hand's lowest point the axe has already come back to 0.73 m.
            int bite = top;
            for (int i = top; i <= low; i++)
                if (forwards[i] > forwards[bite])
                    bite = i;
            float hit = bite / rate;
            Debug.Log($"[YBR] Tin Woodman's chop: {clip.length:F2} s, hand highest at {top / rate:F2} s, axe bites at {hit:F2} s");
            return hit;
        }

        /// <summary>
        /// The Tripo cottage (ART-135) measured by raycasts (2026-10-28): its walls are one sheet, at 1.31 x its
        /// file scale 4.13 x 3.86 m outside, centred (-0.225, -0.15) off its origin; its door 1.0 m wide,
        /// floor to 2.42 m. The scale makes that door a man's height (at 0.97 it was 1.55 m). The solid box
        /// walls are fitted to those walls (half-sizes to the walls' middles). Its bench by the door: seat
        /// 0.70 m high, x -1.95..-0.55, z 2.15..2.75 in the cottage's space.
        /// </summary>
        const string k_AxeModel = "Assets/_Project/Art/Props/SM_TinAxe.fbx";
        const float k_CottageModelScale = 1.31f, k_CottageHalfX = 1.95f, k_CottageHalfZ = 1.81f;
        static readonly Vector3 k_CottageModelOffset = new(0.225f, 0f, 0.15f);
        const float k_CottageDoorX = 0.675f;
        /// <summary>Its sill stands this high, up two steps from the ground.</summary>
        const float k_CottageFloor = 0.49f;
        static readonly Vector3 k_CottageBench = new(-1.25f, 0.70f, 2.45f);
        const float k_CottageYaw = 150f;                    // its door faces south-east, toward him
        static readonly Vector2 k_BranchSpot = new(0f, 22f);
        static readonly Vector3 k_ForestExit = new(0f, 0f, 42f);
        /// <summary>Past here the trees thin out; past k_ForestEnd + 8 there are none.</summary>
        const float k_ForestEnd = 38f;

        static Vector2[] s_Ch3Road;

        [MenuItem("YBR/Build/Chapter 3 (The Tin Woodman)")]
        public static void BuildChapter3() => BuildChapter3(false);

        /// <summary>Chapter 3 as a tile of the big map (YBR/Build/World calls it by name; docs/BIGMAP_C_STEP.md).</summary>
        [MenuItem("YBR/Build/Tiles/Chapter 3")]
        public static void BuildChapter3Tile() => BuildChapter3(true);

        static void BuildChapter3(bool asTile)
        {
            // As a tile the land flattens toward the seams; for the chapter's own scene this does nothing.
            using var tile = TileExport.Begin(3, asTile);
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            s_Ch3Road = Curve(TileExport.SeamRoad(k_Ch3RoadBends));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            ForestLight(sun);

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 13, 190f, 70f, 12);     // seen through the gaps in the crowns
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var forest = new GameObject("Forest").transform;
            forest.SetParent(environment.transform);
            BuildMeadowGround(forest);
            if (asTile)
                SeamCorridor(forest);
            var groundRenderer = forest.Find("Ground")?.GetComponent<Renderer>();
            if (groundRenderer != null)
                groundRenderer.sharedMaterial = s_Materials["Ch3_ForestFloor"];
            var paths = new GameObject("Paths").transform;
            paths.SetParent(forest);
            var road = BrickRoad("Yellow", paths, s_Ch3Road, 0.055f);
            var groanSpot = Marker("GroanSpot", paths, OnGround(k_GroanSpot.x, k_GroanSpot.y));
            var forestExit = Marker("ForestExit", paths, OnGround(k_ForestExit.x, k_ForestExit.z));
            // The brook keeps its rocks off the roads named in Chapter 1's fields: here, this chapter's one (empty until
            // Chapter 1 has been built in this session, which threw).
            (s_Yellow, s_Red, s_Green) = (s_Ch3Road, s_Ch3Road, s_Ch3Road);
            BuildBrook(forest, out _);

            var clearing = BuildClearing(forest, out var axeRest);
            var tinMan = BuildTinWoodman(clearing, k_TinManSpot, 90f, axeRest, out var tin);
            var cottage = BuildCottage(forest, k_CottageSpot, k_CottageYaw, out var cottageParts);
            var branch = BuildBlockedRoad(forest, k_BranchSpot, out var branchParts);
            var shafts = BuildSunShafts(forest);
            var fx = BuildOilFx(forest);
            BuildForestTrees(forest);
            BuildForestGrass(forest);

            // ---- Dorothy on the road, Toto at her heels, the Scarecrow with the basket ----
            var player = BuildDorothy(OnGround(k_Ch3Start.x, k_Ch3Start.z), 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(OnGround(k_Ch3Start.x + 0.9f, k_Ch3Start.z - 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var scarecrow = ScarecrowFigure(forest, OnGround(k_Ch3Start.x - 1.3f, k_Ch3Start.z - 1.2f), 0f, out var scarecrowParts);
            var basket = BasketProp(scarecrowParts.Hand);
            TileExport.Cast(scarecrow.gameObject, CastRole.Scarecrow);
            TileExport.Cast(tinMan.gameObject, CastRole.TinWoodman);

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.4f, 0.5f, 0.42f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch3VolumePath, 0f);       // Oz, in full colour
            OzPost(volume.sharedProfile);
            ForestPost(volume.sharedProfile);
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
            var director = systems.AddComponent<Ch3Director>();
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

            Set(director, "m_Road", road);
            Set(director, "m_GroanSpot", groanSpot);
            Set(director, "m_Clearing", clearing);
            Set(director, "m_ForestExit", forestExit);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_Basket", basket);
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_TinAgent", tinMan.GetComponent<NavMeshAgent>());
            Set(director, "m_TinHead", tin.Head);
            Set(director, "m_TinJaw", tin.Jaw);
            Set(director, "m_TinShoulderL", tin.ShoulderL);
            Set(director, "m_TinShoulderR", tin.ShoulderR);
            Set(director, "m_TinHipL", tin.HipL);
            Set(director, "m_TinHipR", tin.HipR);
            Set(director, "m_TinHand", tin.HandR);
            SetArray(director, "m_TinPupils", tin.Pupils.Cast<Object>().ToArray());
            Set(director, "m_Axe", tin.Axe);
            Set(director, "m_AxeRest", axeRest);
            Set(director, "m_AxeShoulder", tin.AxeShoulder);
            SetArray(director, "m_NeckRust", tin.NeckRust.Cast<Object>().ToArray());
            SetArray(director, "m_ArmRust", tin.ArmRust.Cast<Object>().ToArray());
            SetArray(director, "m_LegRust", tin.LegRust.Cast<Object>().ToArray());
            Set(director, "m_LookAtTinMan", tin.Look);
            Set(director, "m_OilNeck", tin.OilNeck);
            Set(director, "m_OilArms", tin.OilArms);
            Set(director, "m_OilLegs", tin.OilLegs);
            Set(director, "m_OilSpare", tin.OilSpare);
            Set(director, "m_Cottage", cottage);
            Set(director, "m_CanSpot", cottageParts.Can);
            Set(director, "m_OilCan", cottageParts.OilCan);
            Set(director, "m_ChopStand", branchParts.Stand);
            SetArray(director, "m_TreeBlocks", branchParts.Blocks.Cast<Object>().ToArray());
            SetArray(director, "m_ChopTrees", branchParts.Trees.Cast<Object>().ToArray());
            // His chop (d2ac0df) for the two crooked trees, and the moment in it when the axe bites.
            var chop = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/TinWoodman/Animations/A_TinWoodman_Chop.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (chop != null && tinMan.GetComponentInChildren<Animator>() is { } tinAnimator)
            {
                Set(director, "m_ChopClip", chop);
                SetFloat(director, "m_ChopHit", ChopHitTime(tinAnimator, chop));
            }
            Set(director, "m_Shafts", shafts);
            Set(director, "m_OilDrops", fx.Drops);
            Set(director, "m_RustFlakes", fx.Flakes);
            Set(director, "m_Glints", fx.Glints);
            Set(director, "m_WoodChips", fx.Chips);
            // The Witch's smoke, a little less of it (the user, N-40), wide enough for a whole tree. Not solid.
            var treeSmoke = WitchSmoke(forest, "Ch3_TreeSmoke");
            treeSmoke.name = "TreeSmoke";
            treeSmoke.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22), new ParticleSystem.Burst(0.12f, 12) });
            var treeSmokeShape = treeSmoke.shape;
            treeSmokeShape.radius = 1.4f;
            Set(director, "m_TreeSmoke", treeSmoke);
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N3_Intro"));
            // His story, six comic panels (docs/chapters/ch3_comic_brief.md); a missing one shows its caption alone.
            SetArray(director, "m_StoryArt", Enumerable.Range(1, 6).Select(i => (Object)Art("N3_Story_" + i)).ToArray());

            // Nothing on the yellow brick road but what the story puts there (the user's rule, TEAM 9); the
            // tile's own clearance (in SaveTile) sees these too.
            RoadClearance.Allow(branch);
            foreach (var piece in branchParts.Pieces)
                RoadClearance.Allow(piece.gameObject);
            foreach (var block in branchParts.Blocks)
                RoadClearance.Allow(block);
            if (asTile)
            {
                TileExport.SaveTile(scene, 3);
                return;
            }
            RoadClearance.Apply(scene);
            EditorSceneManager.SaveScene(scene, k_Ch3ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_Ch3ScenePath);
        }

        static UnityEngine.Localization.LocalizedString Ch3(string key) => Loc.Get("Ch3", key);

        /// <summary>
        /// The tile's invisible walls: the meadow ring (radius 48) is closed where the road leaves it, so as a tile
        /// it opens there and two corridors, 8 m either side of the road, run on to the seams (WorldLayout's anchors), where
        /// the chapters before and after carry on. Solid box colliders on Ignore Raycast, as the ring's.
        /// </summary>
        static void SeamCorridor(Transform forest)
        {
            var ring = forest.Find("Boundary");
            if (ring != null)
                Object.DestroyImmediate(ring.gameObject);
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(forest);
            const float radius = 48f, west = -7f, east = 9f;
            // The seams are the big map's anchors for this chapter (WorldLayout), so a moved anchor moves the walls.
            var chunk = WorldLayout.Get(3);
            float south = chunk.Entry.y, north = chunk.Exit.y;
            List<Vector2> Arc(float x0, float x1, int steps)
            {
                // From the south crossing at x0 to the north crossing at x1, round its west (x0 < 0) or east side.
                float a0 = Mathf.Atan2(-Mathf.Sqrt(radius * radius - x0 * x0), x0);
                float a1 = Mathf.Atan2(Mathf.Sqrt(radius * radius - x1 * x1), x1);
                if (x0 < 0f && a1 > a0) a1 -= Mathf.PI * 2f;     // west: the long way round through 180 deg
                if (x0 > 0f && a1 < a0) a1 += Mathf.PI * 2f;
                var points = new List<Vector2>();
                for (int i = 0; i <= steps; i++)
                {
                    float angle = Mathf.Lerp(a0, a1, (float)i / steps);
                    points.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                }
                return points;
            }
            // West: up the south corridor, round the west of the ring, up the north corridor.
            var westSide = new List<Vector2> { new(west, south) };
            westSide.AddRange(Arc(west, west, 28));
            westSide.Add(new Vector2(west, north));
            var eastSide = new List<Vector2> { new(east, south) };
            eastSide.AddRange(Arc(east, east, 28));
            eastSide.Add(new Vector2(east, north));
            int n = 0;
            foreach (var side in new[] { westSide, eastSide })
                for (int i = 0; i + 1 < side.Count; i++)
                {
                    var a = side[i];
                    var b = side[i + 1];
                    float length = Vector2.Distance(a, b);
                    if (length < 0.01f)
                        continue;
                    var wall = new GameObject("Wall" + n++) { layer = k_IgnoreRaycastLayer };
                    wall.transform.SetParent(boundary);
                    var middle = (a + b) / 2f;
                    wall.transform.SetPositionAndRotation(OnGround(middle.x, middle.y, 2f), Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
                    wall.AddComponent<BoxCollider>().size = new Vector3(0.5f, 12f, length + 0.5f);
                }
        }

        /// <summary>Chapter 3's own colours (sRGB), named so they never overwrite another chapter's materials.</summary>
        static void Ch3Materials()
        {
            // The forest floor: the meadow's texture, darker and cooler under the trees.
            var floor = Mat("Ch3_ForestFloor", new Color(0.5f, 0.56f, 0.44f));
            if (s_Materials.TryGetValue("OzGround", out var meadow) && meadow.GetTexture("_BaseMap") != null)
            {
                floor.SetTexture("_BaseMap", meadow.GetTexture("_BaseMap"));
                floor.SetTextureScale("_BaseMap", meadow.GetTextureScale("_BaseMap"));
                floor.SetColor("_BaseColor", new Color(0.62f, 0.68f, 0.52f));
                EditorUtility.SetDirty(floor);
            }
            Metal("Ch3_Tin", new Color(0.8f, 0.82f, 0.85f), 0.8f, 0.9f);
            Metal("Ch3_TinDark", new Color(0.52f, 0.55f, 0.58f), 0.6f, 0.9f);
            Mat("Ch3_Rust", new Color(0.6f, 0.3f, 0.12f)).SetFloat("_Smoothness", 0.04f);
            Mat("Ch3_EyeShine", new Color(0.98f, 0.98f, 0.95f)).SetFloat("_Smoothness", 0.9f);
            Metal("Ch3_AxeSteel", new Color(0.55f, 0.58f, 0.6f), 0.7f, 0.9f);
            Mat("Ch3_Haft", new Color(0.32f, 0.22f, 0.12f));
            Metal("Ch3_Brass", new Color(0.82f, 0.64f, 0.28f), 0.7f, 0.8f);
            Mat("Ch3_Log", new Color(0.38f, 0.27f, 0.16f));
            Mat("Ch3_Thatch", new Color(0.52f, 0.43f, 0.24f));
            Mat("Ch3_Plank", new Color(0.48f, 0.36f, 0.21f));
            Mat("Ch3_Blanket", new Color(0.52f, 0.3f, 0.3f));
            Mat("Ch3_Bark", new Color(0.3f, 0.22f, 0.14f));
            Mat("Ch3_HeartWood", new Color(0.82f, 0.7f, 0.46f));
            Mat("Ch3_Leaves", new Color(0.2f, 0.38f, 0.14f));
            // Light leaking through the leaves: an unlit, nearly clear warm haze.
            var shaft = Mat("Ch3_SunShaft", new Color(1f, 0.95f, 0.7f, 0.03f));
            shaft.shader = Shader.Find("Universal Render Pipeline/Unlit");
            shaft.SetColor("_BaseColor", new Color(1f, 0.95f, 0.7f, 0.03f));
            shaft.SetFloat("_Surface", 1f);
            shaft.SetFloat("_Blend", 0f);
            shaft.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shaft.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            shaft.SetFloat("_ZWrite", 0f);
            shaft.SetFloat("_Cull", (float)CullMode.Off);
            shaft.SetOverrideTag("RenderType", "Transparent");
            shaft.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shaft.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(shaft);
        }

        static Material Metal(string name, Color color, float smoothness, float metallic)
        {
            var material = Mat(name, color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Light for a forest: a lower, warmer sun at a steeper angle (it comes down in shafts), cool
        /// green ambient under the leaves, and a thicker green-grey fog that the trees fade into. Dark,
        /// but everything near is clear. The sky is Chapter 1's (OzSky), untouched.
        /// </summary>
        static void ForestLight(Light sun)
        {
            // docs/REFERENCE_SAC.md B16: a hard, bright sun and crisp shadows, next to no fog; the forest
            // is dark only because the crowns shade it, and where the sun gets through it is bright.
            sun.intensity = 2.5f;
            sun.color = new Color(1f, 0.94f, 0.78f);
            sun.transform.rotation = Quaternion.Euler(k_SunPitch, k_SunYaw, 0f);
            sun.shadowStrength = 1f;
            RenderSettings.sun = sun;
            // Chapter 1's painted sky: the old OzSky goes navy over the crowns (QUALITY_BAR D2).
            var sky = AssetDatabase.LoadAssetAtPath<Material>(k_MaterialDir + "/OzSky_Ch1.mat") ?? AssetDatabase.LoadAssetAtPath<Material>(k_MaterialDir + "/OzSky.mat");
            if (sky != null)
                RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Round two (the user's reference, B16): the grass in the shade was too dark. The fill under
            // the crowns comes up, warm-green from the sides and the ground, so the shade reads as cool
            // daylight, not dusk; no fog is added for it.
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.62f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.34f, 0.17f);
            // Shadows stay hard-edged but not black: under the crowns the grass keeps a fifth of the sun.
            sun.shadowStrength = 0.8f;
            DynamicGI.UpdateEnvironment();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            // A little warm air between the trees, so the wood goes back in layers instead of stopping flat.
            RenderSettings.fogColor = new Color(0.66f, 0.76f, 0.55f);
            RenderSettings.fogDensity = 0.011f;
        }

        /// <summary>On top of OzPost: a touch darker and greener, and the far blur closer in under the trees.</summary>
        static void ForestPost(VolumeProfile profile)
        {
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments.postExposure.Override(0.12f);
                adjustments.colorFilter.Override(new Color(1f, 1f, 0.96f));
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.DepthOfField>(out var depth))
            {
                // Out to 220 m (was 80): the near woods keep their layers, the clouds seen through the crowns
                // stay readable (the commander, 2026-10-28, with chapter 2's shared OzPost change).
                depth.gaussianStart.Override(35f);
                depth.gaussianEnd.Override(220f);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- Shapes

        static GameObject Cyl(string name, Transform under, Vector3 local, float radius, float height, string material, Vector3? euler = null)
        {
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = name;
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            cyl.transform.SetParent(under, false);
            cyl.transform.SetLocalPositionAndRotation(local, Quaternion.Euler(euler ?? Vector3.zero));
            cyl.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            cyl.GetComponent<Renderer>().sharedMaterial = s_Materials.TryGetValue(material, out var m) ? m : Mat(material, DefaultColor(material));
            return cyl;
        }

        static GameObject Ball(string name, Transform under, Vector3 local, float diameter, string material)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = name;
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(under, false);
            ball.transform.localPosition = local;
            ball.transform.localScale = Vector3.one * diameter;
            ball.GetComponent<Renderer>().sharedMaterial = s_Materials.TryGetValue(material, out var m) ? m : Mat(material, DefaultColor(material));
            return ball;
        }

        static GameObject Slab(string name, Transform under, Vector3 local, Vector3 size, string material, Vector3? euler = null, bool collider = false)
        {
            var slab = Box(name, under, Vector3.zero, size, material, collider);
            slab.transform.SetLocalPositionAndRotation(local, Quaternion.Euler(euler ?? Vector3.zero));
            return slab;
        }

        // ---------------------------------------------------------------- The clearing

        /// <summary>
        /// The sunlit clearing: the big tree he was chopping (solid), a notch cut into it facing him, chips
        /// on the ground, and the marker where his axe will lean. Returns the clearing's root.
        /// </summary>
        static Transform BuildClearing(Transform parent, out Transform axeRest)
        {
            var clearing = new GameObject("Clearing").transform;
            clearing.SetParent(parent);
            clearing.position = OnGround(k_ClearingCentre.x, k_ClearingCentre.y);

            var treeBase = OnGround(k_ChoppedTree.x, k_ChoppedTree.z);
            var tree = new GameObject("ChoppedTree").transform;
            tree.SetParent(clearing);
            tree.position = treeBase;
            // A real tree from the pack (Quaternius, CC0), big and old; the plain cylinder only if it is missing.
            var model = NatureArt.TreeModel(NatureArt.LeafyTrees.First(n => n.StartsWith("Tree")));
            if (model != null)
            {
                var real = (GameObject)PrefabUtility.InstantiatePrefab(model, tree);
                real.transform.SetPositionAndRotation(treeBase, Quaternion.Euler(0f, 40f, 0f) * model.transform.rotation);
                real.transform.localScale = model.transform.localScale * 1.7f;
                var solid = tree.gameObject.AddComponent<CapsuleCollider>();      // the trunk is solid
                solid.radius = 0.5f;
                solid.height = 5f;
                solid.center = new Vector3(0f, 2.5f, 0f);
            }
            else
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.SetParent(tree, false);
                trunk.transform.localPosition = new Vector3(0f, 2.8f, 0f);
                trunk.transform.localScale = new Vector3(0.9f, 2.8f, 0.9f);
                trunk.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch3_Bark"];
            }
            // His side of the tree (east): the chips lie there.
            var toHim = (k_TinManSpot - k_ChoppedTree);
            toHim.y = 0f;
            var notchFacing = Quaternion.LookRotation(toHim.normalized);
            // No bite on the trunk: slabs and wrapped patches all read false on this model (audit-ch3-20261103, row 14); the chips say it until the Tripo half-chopped tree comes.
            var random = new System.Random(41);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
            {
                var p = treeBase + notchFacing * new Vector3(Range(-0.8f, 0.8f), 0f, Range(0.5f, 1.6f));
                var chip = Box("Chip", tree, OnGround(p.x, p.z, 0.02f), new Vector3(Range(0.14f, 0.28f), 0.035f, Range(0.07f, 0.14f)), "Ch3_HeartWood", collider: false);
                chip.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            }
            // A crown of leaves up top, so it reads as a tree and not a post.
            if (model == null)
                foreach (var (dx, dy, dz, d) in new[] { (0f, 5.6f, 0f, 3.4f), (1.3f, 5.0f, 0.6f, 2.4f), (-1.1f, 5.3f, -0.8f, 2.6f), (0.4f, 6.4f, -1.0f, 2.2f) })
                    Ball("Crown", tree, new Vector3(dx, dy, dz), d, "Ch3_Leaves");

            // Where the axe leans once he can lower it: head on the ground, haft against the trunk.
            axeRest = Marker("AxeRest", tree, Vector3.zero);
            var restAt = treeBase + notchFacing * Vector3.forward * 0.62f + notchFacing * Vector3.right * 0.45f;
            // (The Tripo axe is held a third of the way up its haft, so its head hangs 0.62 m below the grip.)
            axeRest.SetPositionAndRotation(OnGround(restAt.x, restAt.z, AssetDatabase.LoadAssetAtPath<GameObject>(k_AxeModel) != null ? 0.62f : 0.9f), notchFacing * Quaternion.Euler(-22f, 0f, 0f));
            return clearing;
        }

        /// <summary>
        /// "A ray of sunshine that fell between the trees", and the sun really does (InSunGap): the ground is lit by the sun
        /// itself. On each ray, a soft shaft of air along the sun's line (YBR/OzLightShaft), a warm fill so the pool stands out from
        /// the shade, and motes turning in it. Nothing solid. Ch3SunShafts brings each up as she nears it.
        /// </summary>
        static Ch3SunShafts BuildSunShafts(Transform parent)
        {
            var root = new GameObject("SunShafts").transform;
            root.SetParent(parent);
            var direction = Quaternion.Euler(k_SunPitch, k_SunYaw, 0f) * Vector3.forward;
            var material = Mat("Ch3_LightShaft", Color.white);
            material.shader = Shader.Find("YBR/OzLightShaft");
            material.SetColor("_Color", new Color(1f, 0.93f, 0.7f));
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            var rays = new List<Renderer>();
            var pools = new List<Light>();
            var strengths = new List<float>();
            const float length = 24f;
            foreach (var (x, z, width, strength, _) in k_Rays)
            {
                var ground = OnGround(x, z);
                var ray = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ray.name = "Ray";
                Object.DestroyImmediate(ray.GetComponent<Collider>());
                ray.transform.SetParent(root);
                // Local Y along the ray, its lower end a little into the ground; the shader turns it to the camera.
                ray.transform.SetPositionAndRotation(ground - direction * (length / 2f - 1f), Quaternion.FromToRotation(Vector3.up, -direction));
                ray.transform.localScale = new Vector3(width, length, 1f);
                var renderer = ray.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                rays.Add(renderer);
                strengths.Add(0.22f * strength);

                var pool = new GameObject("Pool");
                pool.transform.SetParent(root);
                pool.transform.SetPositionAndRotation(ground - direction * 12f, Quaternion.LookRotation(direction));
                var light = pool.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.93f, 0.72f);
                light.intensity = 32f * strength;
                light.range = 22f;
                light.spotAngle = width * 3.6f + 8f;
                light.innerSpotAngle = width * 1.2f;
                light.shadows = LightShadows.None;
                pools.Add(light);

                var motes = Burst("Motes", ray.transform.parent, AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch1_DoorLight.mat"), new Color(1f, 0.9f, 0.62f, 0.5f), 0.018f, 0.04f, 4f, 8f, 0.04f, -0.002f);
                motes.transform.position = ground + Vector3.up * 1.6f;
                var main = motes.main;
                main.loop = true;
                main.playOnAwake = true;
                main.maxParticles = 60;
                var emission = motes.emission;
                emission.enabled = true;
                emission.rateOverTime = 5f * strength;
                var shape = motes.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(width * 0.8f, 3f, width * 0.8f);
            }
            var leafMaterial = Mat("Ch3_LeafFall", new Color(0.52f, 0.62f, 0.2f));
            leafMaterial.SetFloat("_Cull", (float)CullMode.Off);
            leafMaterial.enableInstancing = true;
            EditorUtility.SetDirty(leafMaterial);
            var leaves = Burst("Leaves", root, leafMaterial, Color.white, 0.05f, 0.09f, 3.5f, 6.5f, 0.25f, 0.06f);
            var leavesShape = leaves.shape;
            leavesShape.shapeType = ParticleSystemShapeType.Box;
            leavesShape.scale = new Vector3(14f, 1f, 14f);
            var leavesRenderer = leaves.GetComponent<ParticleSystemRenderer>();
            leavesRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            leavesRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var leavesMain = leaves.main;
            leavesMain.startRotation3D = true;
            leavesMain.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            leavesMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            leavesMain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var spin = leaves.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
            spin.y = new ParticleSystem.MinMaxCurve(-2f, 2f);
            spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var cast = root.gameObject.AddComponent<Ch3SunShafts>();
            cast.Configure(rays.ToArray(), pools.ToArray(), strengths.ToArray(), leaves);
            return cast;
        }

        /// <summary>A particle system that stays quiet until told (Emit), in world space, not solid.</summary>
        static ParticleSystem Burst(string name, Transform parent, Material material, Color colour, float sizeMin, float sizeMax, float lifeMin, float lifeMax, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = colour;
            main.gravityModifier = gravity;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            go.layer = k_IgnoreRaycastLayer;
            return system;
        }

        struct OilFx
        {
            public ParticleSystem Drops, Flakes, Glints, Chips;
        }

        /// <summary>What the oil does: gold drops, flakes of rust coming off, a glint on the freed joint, and the axe's chips. Moved to where each happens.</summary>
        static OilFx BuildOilFx(Transform parent)
        {
            var root = new GameObject("OilFx").transform;
            root.SetParent(parent);
            var glow = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch1_DoorLight.mat");
            var drops = Burst("OilDrops", root, glow, new Color(1f, 0.74f, 0.2f, 1f), 0.035f, 0.05f, 0.45f, 0.6f, 0.05f, 0.55f);
            var flakes = Burst("RustFlakes", root, Mat("Ch3_Rust", new Color(0.6f, 0.3f, 0.12f)), Color.white, 0.012f, 0.03f, 0.8f, 1.5f, 0.55f, 0.7f);
            var glints = Burst("Glints", root, glow, new Color(1f, 0.95f, 0.75f, 1f), 0.12f, 0.3f, 0.3f, 0.6f, 0.02f, 0f);
            var chips = Burst("WoodChips", root, Mat("Ch3_HeartWood", new Color(0.82f, 0.7f, 0.46f)), Color.white, 0.03f, 0.08f, 0.6f, 1.2f, 2.4f, 1f);
            foreach (var system in new[] { flakes, chips })
            {
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                var main = system.main;
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            }
            return new OilFx { Drops = drops, Flakes = flakes, Glints = glints, Chips = chips };
        }

        // ---------------------------------------------------------------- The Tin Woodman

        struct TinParts
        {
            public Transform Head, Jaw, ShoulderL, ShoulderR, HipL, HipR, HandR, Axe, AxeShoulder;
            public List<Transform> Pupils;
            public List<GameObject> NeckRust, ArmRust, LegRust;
            public Interactable Look, OilNeck, OilArms, OilLegs, OilSpare;
        }

        /// <summary>
        /// The Tin Woodman as the book has him (chapter V): a man made entirely of tin, head, arms and
        /// legs jointed onto a cylinder body with rivets, a funnel for a hat, an uplifted axe in both
        /// hands, rusted stiff: rust rings round every joint, shed one by one as he is oiled. Pivots at
        /// the neck, both shoulders and both hips are what the director turns. Root pivot at his feet;
        /// solid (capsule, kinematic), with a NavMesh agent and follower that stay off until his legs are
        /// oiled, on the ignored layer so the NavMesh isn't baked round him. The oil spots (hold F) are
        /// his children so they follow him. `yaw` is where he faces.
        /// Plain geometry until the Tripo model (ART-134).
        /// </summary>
        static Transform BuildTinWoodman(Transform parent, Vector3 spot, float yaw, Transform axeRest, out TinParts parts)
        {
            var ground = OnGround(spot.x, spot.z);
            var facing = Quaternion.Euler(0f, yaw, 0f);
            var root = new GameObject("TinWoodman") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(ground, facing);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.radius = 0.32f;
            capsule.height = 1.8f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();
            agent.radius = 0.32f;
            agent.height = 1.8f;
            agent.speed = 2.2f;                                  // a little stiff and slow
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 1.8f;
            agent.enabled = false;
            var follower = root.AddComponent<CompanionFollower>();
            SetFloat(follower, "m_FollowDistance", 3.6f);
            SetFloat(follower, "m_CatchUpDistance", 8f);
            SetFloat(follower, "m_WalkSpeed", 2.2f);
            SetFloat(follower, "m_RunSpeed", 4.2f);
            follower.enabled = false;

            parts = new TinParts
            {
                Pupils = new List<Transform>(),
                NeckRust = new List<GameObject>(), ArmRust = new List<GameObject>(), LegRust = new List<GameObject>(),
            };
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Legs, from hip pivots: a sphere joint, thigh, knee, shin, a flat tin foot.
            foreach (int side in new[] { -1, 1 })
            {
                var hip = new GameObject(side < 0 ? "HipL" : "HipR").transform;
                hip.SetParent(visual, false);
                hip.localPosition = new Vector3(side * 0.13f, 0.86f, 0f);
                Ball("HipJoint", hip, Vector3.zero, 0.17f, "Ch3_TinDark");
                parts.LegRust.Add(Ball("Rust", hip, Vector3.zero, 0.19f, "Ch3_Rust"));
                Cyl("Thigh", hip, new Vector3(0f, -0.22f, 0f), 0.075f, 0.42f, "Ch3_Tin");
                Ball("Knee", hip, new Vector3(0f, -0.44f, 0f), 0.16f, "Ch3_TinDark");
                parts.LegRust.Add(Ball("Rust", hip, new Vector3(0f, -0.44f, 0f), 0.18f, "Ch3_Rust"));
                Cyl("Shin", hip, new Vector3(0f, -0.65f, 0f), 0.07f, 0.4f, "Ch3_Tin");
                Slab("Foot", hip, new Vector3(0f, -0.83f, 0.06f), new Vector3(0.16f, 0.07f, 0.3f), "Ch3_TinDark");
                if (side < 0) parts.HipL = hip; else parts.HipR = hip;
            }
            // The body: a tin cylinder with two rings of rivets, a pelvis band under it.
            Cyl("Pelvis", visual, new Vector3(0f, 0.9f, 0f), 0.2f, 0.12f, "Ch3_TinDark");
            Cyl("Body", visual, new Vector3(0f, 1.2f, 0f), 0.25f, 0.6f, "Ch3_Tin");
            foreach (float y in new[] { 0.95f, 1.47f })
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 10f;
                    Ball("Rivet", visual, new Vector3(Mathf.Cos(a) * 0.25f, y, Mathf.Sin(a) * 0.25f), 0.04f, "Ch3_TinDark");
                }
            // A few rust stains on the body itself: a year in the rain. They stay.
            Slab("Stain", visual, new Vector3(0.12f, 1.3f, 0.23f), new Vector3(0.12f, 0.18f, 0.03f), "Ch3_Rust", new Vector3(0f, -25f, 15f));
            Slab("Stain", visual, new Vector3(-0.2f, 1.05f, 0.14f), new Vector3(0.08f, 0.12f, 0.03f), "Ch3_Rust", new Vector3(0f, 55f, -20f));

            // Arms, from shoulder pivots, raised with the axe: joint, upper arm, elbow, forearm, hand.
            foreach (int side in new[] { -1, 1 })
            {
                var shoulder = new GameObject(side < 0 ? "ShoulderL" : "ShoulderR").transform;
                shoulder.SetParent(visual, false);
                shoulder.localPosition = new Vector3(side * 0.32f, 1.44f, 0f);
                // Up over the head, the two hands close together on the haft.
                shoulder.localRotation = Quaternion.Euler(-165f, 0f, side * 12f);
                Ball("ShoulderJoint", shoulder, Vector3.zero, 0.17f, "Ch3_TinDark");
                parts.ArmRust.Add(Ball("Rust", shoulder, Vector3.zero, 0.19f, "Ch3_Rust"));
                Cyl("UpperArm", shoulder, new Vector3(0f, -0.2f, 0f), 0.065f, 0.36f, "Ch3_Tin");
                Ball("Elbow", shoulder, new Vector3(0f, -0.4f, 0f), 0.15f, "Ch3_TinDark");
                parts.ArmRust.Add(Ball("Rust", shoulder, new Vector3(0f, -0.4f, 0f), 0.17f, "Ch3_Rust"));
                Cyl("Forearm", shoulder, new Vector3(0f, -0.58f, 0f), 0.06f, 0.34f, "Ch3_Tin");
                Slab("Hand", shoulder, new Vector3(0f, -0.78f, 0f), new Vector3(0.11f, 0.1f, 0.1f), "Ch3_TinDark");
                var hand = Marker("Hand", shoulder, Vector3.zero);
                hand.localPosition = new Vector3(0f, -0.8f, 0f);
                if (side < 0) parts.ShoulderL = shoulder; else { parts.ShoulderR = shoulder; parts.HandR = hand; }
            }
            // On his right shoulder, where he carries the axe once he walks (its head end back over it).
            parts.AxeShoulder = Marker("AxeShoulder", visual, Vector3.zero);
            parts.AxeShoulder.SetLocalPositionAndRotation(new Vector3(0.3f, 1.52f, -0.04f), Quaternion.Euler(130f, 0f, 0f));

            // The axe, in his right hand, haft down the arm's line and on past the hand (local -y).
            var axe = new GameObject("Axe").transform;
            axe.SetParent(parts.HandR, false);
            Cyl("Haft", axe, new Vector3(0f, -0.42f, 0f), 0.025f, 0.9f, "Ch3_Haft");
            Slab("AxeHead", axe, new Vector3(0f, -0.8f, 0.07f), new Vector3(0.05f, 0.2f, 0.26f), "Ch3_AxeSteel");
            Slab("Edge", axe, new Vector3(0f, -0.8f, 0.21f), new Vector3(0.012f, 0.26f, 0.06f), "Ch3_EyeShine");
            // The Tripo axe (0.9 m, butt of the haft on its origin, haft up +y, blade toward -x) in place of the
            // pieces when it is in: gripped a third of the way up the haft, head down the arm's line, edge forward.
            var axeModel = AssetDatabase.LoadAssetAtPath<GameObject>(k_AxeModel);
            if (axeModel != null)
            {
                foreach (Transform piece in axe.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(piece.gameObject);
                var real = (GameObject)PrefabUtility.InstantiatePrefab(axeModel, axe);
                real.name = "Model";
                var turn = Quaternion.LookRotation(Vector3.left, Vector3.down);     // +y to -y, -x to +z
                real.transform.SetLocalPositionAndRotation(-(turn * new Vector3(0.07f, 0.25f, 0f)), turn * axeModel.transform.rotation);
                var skin = Mat("Ch3_TinAxeTripo", Color.white);
                skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Props/T_TinAxe_BaseColor.png"));
                skin.SetFloat("_Metallic", 0.5f);
                skin.SetFloat("_Smoothness", 0.5f);
                EditorUtility.SetDirty(skin);
                foreach (var r in real.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = skin;
            }
            foreach (var child in axe.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            parts.Axe = axe;

            // The neck pivot, the head on it (a tin can with a face), the jaw hinged at the back, a funnel hat.
            var head = new GameObject("Head").transform;
            head.SetParent(visual, false);
            head.localPosition = new Vector3(0f, 1.56f, 0f);
            Cyl("Neck", head, new Vector3(0f, 0.04f, 0f), 0.07f, 0.1f, "Ch3_TinDark");
            parts.NeckRust.Add(Cyl("Rust", head, new Vector3(0f, 0.04f, 0f), 0.09f, 0.07f, "Ch3_Rust"));
            Cyl("Skull", head, new Vector3(0f, 0.29f, 0f), 0.15f, 0.26f, "Ch3_Tin");
            var jaw = new GameObject("Jaw").transform;
            jaw.SetParent(head, false);
            jaw.localPosition = new Vector3(0f, 0.12f, -0.1f);
            Cyl("Chin", jaw, new Vector3(0f, 0f, 0.1f), 0.14f, 0.07f, "Ch3_Tin");
            Ball("Hinge", jaw, new Vector3(-0.145f, 0f, 0.02f), 0.05f, "Ch3_TinDark");
            Ball("Hinge", jaw, new Vector3(0.145f, 0f, 0.02f), 0.05f, "Ch3_TinDark");
            foreach (int side in new[] { -1, 1 })
            {
                Ball("Eye", head, new Vector3(side * 0.065f, 0.3f, 0.13f), 0.07f, "Ch2_Ink");
                parts.Pupils.Add(Ball("Pupil", head, new Vector3(side * 0.065f, 0.3f, 0.158f), 0.03f, "Ch3_EyeShine").transform);
            }
            Slab("Nose", head, new Vector3(0f, 0.24f, 0.15f), new Vector3(0.04f, 0.06f, 0.03f), "Ch3_TinDark");
            var funnel = new GameObject("Funnel").transform;
            funnel.SetParent(head, false);
            funnel.localPosition = new Vector3(0f, 0.42f, 0f);
            funnel.localRotation = Quaternion.Euler(0f, 0f, -7f);
            Cyl("Rim", funnel, new Vector3(0f, 0.015f, 0f), 0.19f, 0.03f, "Ch3_Tin");
            Cyl("Cone1", funnel, new Vector3(0f, 0.07f, 0f), 0.16f, 0.08f, "Ch3_Tin");
            Cyl("Cone2", funnel, new Vector3(0f, 0.15f, 0f), 0.11f, 0.08f, "Ch3_Tin");
            Cyl("Cone3", funnel, new Vector3(0f, 0.22f, 0f), 0.07f, 0.06f, "Ch3_Tin");
            Cyl("Spout", funnel, new Vector3(0f, 0.33f, 0f), 0.03f, 0.16f, "Ch3_TinDark");
            parts.Head = head;
            parts.Jaw = jaw;

            // The Tripo model (ART-134) when it is in. The stand-in's pieces go dark but its pivots stay:
            // the director keeps turning Head, ShoulderL/R and HipL/R, and PivotPose lays those turns over
            // the skeleton as muscles. Rust, tears and the axe move onto his bones.
            var model = TinWoodmanModel(root.transform);
            if (model != null)
            {
                var animator = model.GetComponent<Animator>();
                Transform B(HumanBodyBones bone) => animator.GetBoneTransform(bone);
                var keep = new HashSet<Transform>();
                foreach (var t in parts.Axe.GetComponentsInChildren<Transform>(true))
                    keep.Add(t);
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    if (!keep.Contains(r.transform) && r.name != "Rust" && r.name != "Tear")
                        r.enabled = false;
                void Onto(GameObject piece, Transform bone)
                {
                    if (piece == null || bone == null)
                        return;
                    var world = piece.transform.lossyScale * 0.6f;     // the model's joints are slimmer than the stand-in's
                    piece.transform.SetParent(bone, false);
                    piece.transform.localPosition = Vector3.zero;
                    var scale = bone.lossyScale;
                    piece.transform.localScale = new Vector3(world.x / scale.x, world.y / scale.y, world.z / scale.z);
                }
                // Rust rings: neck; shoulders then elbows; hips then knees (the order they were made in); jaw on the head.
                foreach (var rust in parts.NeckRust)
                    Onto(rust, B(HumanBodyBones.Neck));
                Onto(parts.ArmRust[0], B(HumanBodyBones.LeftUpperArm));
                Onto(parts.ArmRust[1], B(HumanBodyBones.LeftLowerArm));
                Onto(parts.ArmRust[2], B(HumanBodyBones.RightUpperArm));
                Onto(parts.ArmRust[3], B(HumanBodyBones.RightLowerArm));
                Onto(parts.LegRust[0], B(HumanBodyBones.LeftUpperLeg));
                Onto(parts.LegRust[1], B(HumanBodyBones.LeftLowerLeg));
                Onto(parts.LegRust[2], B(HumanBodyBones.RightUpperLeg));
                Onto(parts.LegRust[3], B(HumanBodyBones.RightLowerLeg));
                var headBone = B(HumanBodyBones.Head);
                // The axe in his right fist (the fingers run along the hand bone's +y; the haft down past them),
                // and where it floats when he walks: a hand's breadth behind his back, head up past his right
                // shoulder, haft slanting down to his left, edge out (the user, 2026-10-28, like Genshin's
                // claymores; Ch3AxeOnBack drifts it gently up and down). On his root, not a bone, so it floats.
                var hand = B(HumanBodyBones.RightHand);
                var grip = BoneMount("AxeGrip", hand, hand.position, hand.rotation * Quaternion.Euler(0f, 0f, 180f));
                parts.Axe.SetParent(grip, false);
                parts.Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                parts.HandR = grip;
                var spine = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest);
                var shoulder = root.transform.InverseTransformPoint(B(HumanBodyBones.RightUpperArm).position);
                var back = root.transform.InverseTransformPoint(spine.position);
                // Steep enough to read as slung, high enough that the haft's end stays behind his waist (at the
                // first try it showed between his legs from the front).
                var up = new Vector3(0.5f, 0.87f, 0f).normalized;           // grip to axe head, in his space
                var axeHead = new Vector3(shoulder.x * 0.9f, shoulder.y + 0.25f, back.z - 0.32f);
                Object.DestroyImmediate(parts.AxeShoulder.gameObject);
                parts.AxeShoulder = Marker("AxeBack", root.transform, Vector3.zero);
                // The axe's own frame: its head down -y from the grip (0.62 m), its edge along +z.
                parts.AxeShoulder.SetLocalPositionAndRotation(axeHead - up * 0.62f, Quaternion.LookRotation(Vector3.back, -up));
                parts.AxeShoulder.gameObject.AddComponent<Ch3AxeOnBack>();
                model.AddComponent<PivotPose>().Configure(parts.Head, parts.ShoulderL, parts.ShoulderR, parts.HipL, parts.HipR, agent);
            }

            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // What the player presses F on: a look from the front, and the four joints (hold F), his children.
            // With the model in, every prompt highlights the model itself (the stand-in's pieces are dark).
            var skinned = model != null ? model.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Renderer Lit(Renderer piece) => skinned != null ? skinned : piece;
            var bodyRenderer = Lit(visual.Find("Body").GetComponent<Renderer>());
            parts.Look = Spot("LookAtTinMan", root.transform, ground + facing * Vector3.forward * 0.8f + Vector3.up * 1.4f, Ch3("ch3_prompt_look"), 3.6f, bodyRenderer);
            Interactable Oil(string name, Transform focus, Renderer highlight, float radius)
            {
                var spot = Spot(name, root.transform, focus.position, Ch3("ch3_prompt_oil"), radius, highlight);
                spot.Configure(Ch3("ch3_prompt_oil"), InteractionKind.Hold, radius, highlight, 1.2f, focus);
                return spot;
            }
            parts.OilNeck = Oil("OilNeck", head, Lit(head.Find("Skull").GetComponent<Renderer>()), 1.05f);
            parts.OilArms = Oil("OilArms", parts.ShoulderR, Lit(parts.ShoulderR.Find("UpperArm").GetComponent<Renderer>()), 1.05f);
            parts.OilLegs = Oil("OilLegs", parts.HipL, Lit(parts.HipL.Find("Thigh").GetComponent<Renderer>()), 1.05f);
            parts.OilSpare = Oil("OilSpare", head, Lit(head.Find("Skull").GetComponent<Renderer>()), 1.05f);
            return root.transform;
        }

        // ---------------------------------------------------------------- The cottage

        struct CottageParts
        {
            public Interactable Can;
            public Transform OilCan;
        }

        /// <summary>
        /// His little cottage, shut (the user, 2026-10-28: no way in, its own door stays closed; no shadow
        /// play). The Tripo model (ART-135) over box walls on the house layer, so the camera stays outside;
        /// the oil-can stands on the bench by the door, where Dorothy picks it up with F. `yaw` is the way the
        /// door faces. Walls, roof, the two steps and the bench solid; the can is not.
        /// </summary>
        static Transform BuildCottage(Transform parent, Vector3 at, float yaw, out CottageParts parts)
        {
            var root = new GameObject("Cottage").transform;
            root.SetParent(parent);
            root.SetPositionAndRotation(OnGround(at.x, at.z), Quaternion.Euler(0f, yaw, 0f));
            const float halfX = k_CottageHalfX, half = k_CottageHalfZ, height = 2.9f, thick = 0.24f;
            // The shell (walls, logs, roof, window) is SM_WoodcutterCottage, the placeholder the Tripo cottage
            // replaces: its boxes keep their colliders, their renderers go off under the model.
            var shell = new GameObject("SM_WoodcutterCottage").transform;
            shell.SetParent(root, false);
            void Wall(string name, Vector3 local, Vector3 size)
            {
                var wall = Slab(name, shell, local, size, "Ch3_Log", collider: true);
                wall.layer = k_HouseLayer;
            }
            Wall("BackWall", new Vector3(0f, height / 2f, -half), new Vector3(halfX * 2f, height, thick));
            Wall("LeftWall", new Vector3(-halfX, height / 2f, 0f), new Vector3(thick, height, half * 2f));
            Wall("RightWall", new Vector3(halfX, height / 2f, 0f), new Vector3(thick, height, half * 2f));
            Wall("FrontWall", new Vector3(0f, height / 2f, half), new Vector3(halfX * 2f, height, thick));
            // A plank door, shut, where the Tripo cottage has its own (seen only while the model is missing).
            Slab("Door", shell, new Vector3(k_CottageDoorX, 1.1f + k_CottageFloor / 2f, half + thick / 2f + 0.02f), new Vector3(0.95f, 2.2f, 0.06f), "Ch3_Plank");
            // Log courses: thin bands along the outside of each wall, so the walls read as logs.
            foreach (var (dx, dz, along) in new[] { (0f, -half - 0.13f, true), (0f, half + 0.13f, true), (-halfX - 0.13f, 0f, false), (halfX + 0.13f, 0f, false) })
                for (float y = 0.3f; y < height - 0.2f; y += 0.45f)
                    Slab("Log", shell, new Vector3(dx, y, dz), along ? new Vector3(halfX * 2f + 0.3f, 0.12f, 0.06f) : new Vector3(0.06f, 0.12f, half * 2f + 0.3f), "Ch3_Log");
            Slab("Roof", shell, new Vector3(0f, height + 0.1f, 0f), new Vector3(halfX * 2f + 0.9f, 0.2f, half * 2f + 0.9f), "Ch3_Thatch", collider: true);
            Slab("Ridge", shell, new Vector3(0f, height + 0.55f, 0f), new Vector3(halfX * 2f + 0.3f, 0.7f, 1.6f), "Ch3_Thatch", new Vector3(0f, 0f, 0f));
            var window = Slab("Window", shell, new Vector3(halfX, 1.7f, -0.6f), new Vector3(thick + 0.04f, 0.7f, 0.8f), "Window");
            window.GetComponent<Renderer>().sharedMaterial = Mat("Window", DefaultColor("Window"));
            // The bench by the door (the model has one; a plank bench stands in while it is missing).
            var bench = Slab("Bench", shell, new Vector3(k_CottageBench.x, k_CottageBench.y / 2f, k_CottageBench.z), new Vector3(1.4f, k_CottageBench.y, 0.6f), "Ch3_Plank", collider: true);
            var cottageModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch3/SM_WoodcutterCottage.fbx");
            if (cottageModel != null)
            {
                foreach (var r in shell.GetComponentsInChildren<Renderer>())
                    r.enabled = false;
                var real = (GameObject)PrefabUtility.InstantiatePrefab(cottageModel, shell);
                // Centred on the box walls and scaled so its walls stand on them (k_CottageModelScale).
                real.transform.SetLocalPositionAndRotation(k_CottageModelOffset, cottageModel.transform.rotation);
                real.transform.localScale = cottageModel.transform.localScale * k_CottageModelScale;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch3/T_WoodcutterCottage_BaseColor.png");
                if (texture != null)
                {
                    var skin = Mat("Ch3_WoodcutterCottage", Color.white);
                    skin.SetTexture("_BaseMap", texture);
                    skin.SetFloat("_Smoothness", 0.2f);
                    skin.SetFloat("_Cull", (float)CullMode.Back);
                    EditorUtility.SetDirty(skin);
                    foreach (var r in real.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = skin;
                }
            }
            // The model's two steps up to the door, solid (it has no colliders of its own).
            foreach (var (top, z0, z1) in new[] { (0.28f, half + 0.69f, half + 0.99f), (k_CottageFloor, half + 0.12f, half + 0.69f) })
            {
                var step = Slab("Step", shell, new Vector3(k_CottageDoorX, top / 2f, (z0 + z1) / 2f), new Vector3(1.35f, top, z1 - z0), null, collider: true);
                step.GetComponent<Renderer>().enabled = false;
            }
            // The oil-can on the bench, turned a little toward the path.
            var can = OilCanProp(root, k_CottageBench + new Vector3(0.25f, 0f, 0f));
            can.localRotation = Quaternion.Euler(0f, 25f, 0f);
            // At 15 cm it was a speck on the bench from the path (screenshot 2026-10-28); 27 cm reads.
            can.localScale = Vector3.one * 1.8f;
            HangByHandle(can);
            var canRenderer = can.GetComponentInChildren<Renderer>();
            parts.OilCan = can;
            parts.Can = Spot("CanSpot", root, can.position + Vector3.up * 0.15f, Ch3("ch3_prompt_can"), 2.2f, canRenderer);
            BuildStumpAndEmerald(root, half);
            return root;
        }

        /// <summary>This chapter's hidden emerald (N-90; the user chose the place): on a stump behind his cottage. The stump is solid; the emerald is not.</summary>
        static void BuildStumpAndEmerald(Transform cottage, float halfDepth)
        {
            var asset = ForestUndergrowthArt.Model(ForestUndergrowthArt.Stump);
            if (asset == null)
                throw new System.InvalidOperationException("Chapter 3: no stump for the emerald behind the cottage");
            var behind = cottage.TransformPoint(new Vector3(0.6f, 0f, -halfDepth - 1.4f));
            var stump = (GameObject)PrefabUtility.InstantiatePrefab(asset, cottage);
            stump.name = "EmeraldStump";
            stump.transform.SetPositionAndRotation(OnGround(behind.x, behind.z), asset.transform.rotation);
            stump.transform.localScale = asset.transform.localScale * 1.1f;
            var filter = stump.GetComponentInChildren<MeshFilter>();
            var box = filter.gameObject.AddComponent<BoxCollider>();
            box.center = filter.sharedMesh.bounds.center;
            box.size = filter.sharedMesh.bounds.size;
            // The top: the highest point near the middle, since a rim of bark can stand well above where a stone would lie.
            var whole = stump.GetComponentInChildren<Renderer>().bounds;
            float near = Mathf.Min(whole.extents.x, whole.extents.z) * 0.4f;
            float top = float.MinValue;
            foreach (var v in filter.sharedMesh.vertices)
            {
                var world = filter.transform.TransformPoint(v);
                if (new Vector2(world.x - whole.center.x, world.z - whole.center.z).magnitude <= near)
                    top = Mathf.Max(top, world.y);
            }
            Debug.Log($"[Ch3] emerald stump: {whole.size.x:F2} x {whole.size.z:F2} m, {whole.size.y:F2} m high, top of the middle at {top - stump.transform.position.y:F2} m");
            HideEmerald(cottage, new Vector3(whole.center.x, top + 0.2f, whole.center.z), 3);
        }

        /// <summary>
        /// Readies the can (at its final size) to be carried by its handle: its origin moves to under the handle, spout and
        /// body out on +z, so on her CarriedBasket they hang away from her skirt; a "SpoutTip" marks the end of the spout for
        /// the oil. It stays where it was on the bench.
        /// </summary>
        static void HangByHandle(Transform can)
        {
            var model = can.Find("Model");
            if (model == null)
                return;
            List<Vector3> Points()
            {
                var points = new List<Vector3>();
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in filter.sharedMesh.vertices)
                        points.Add(can.InverseTransformPoint(filter.transform.TransformPoint(v)));
                return points;
            }
            var all = Points();
            float top = all.Max(p => p.y);
            var spout = all.Where(p => p.y > top * 0.88f).ToArray();
            float yaw = Mathf.Atan2(spout.Average(p => p.x), spout.Average(p => p.z)) * Mathf.Rad2Deg;
            model.localRotation = Quaternion.Euler(0f, -yaw, 0f) * model.localRotation;
            all = Points();
            // The handle is what stands furthest back, at the body's height.
            float back = all.Where(p => p.y < top * 0.6f).Min(p => p.z);
            var handle = all.Where(p => p.z < back + 0.008f).ToArray();
            var foot = all.Where(p => p.y < top * 0.05f).ToArray();
            var shift = new Vector3(-foot.Average(p => p.x), 0f, -(back + 0.006f));
            model.localPosition += shift;
            float scale = can.localScale.y;
            can.position -= can.parent.TransformVector(can.localRotation * (shift * scale));

            var tip = new GameObject("SpoutTip").transform;
            tip.SetParent(can, false);
            tip.localPosition = Points().OrderByDescending(p => p.y).First();
            tip.gameObject.layer = can.gameObject.layer;

            var carry = can.gameObject.AddComponent<CarriedBasket>();
            SetFloat(carry, "m_Drop", handle.Average(p => p.y) * scale);
            SetFloat(carry, "m_Belly", 0.02f);
            SetFloat(carry, "m_HalfWidth", 0.03f);
            carry.enabled = false;
        }

        /// <summary>A brass oil-can: a squat body, a long thin spout, a loop handle. Pivot at its base; not solid.</summary>
        static Transform OilCanProp(Transform parent, Vector3 local)
        {
            var can = new GameObject("OilCan") { layer = k_IgnoreRaycastLayer };
            can.transform.SetParent(parent, false);
            can.transform.localPosition = local;
            Cyl("Body", can.transform, new Vector3(0f, 0.06f, 0f), 0.07f, 0.12f, "Ch3_Brass");
            Cyl("Top", can.transform, new Vector3(0f, 0.13f, 0f), 0.035f, 0.04f, "Ch3_Brass");
            Cyl("Spout", can.transform, new Vector3(0.1f, 0.19f, 0f), 0.009f, 0.26f, "Ch3_Brass", new Vector3(0f, 0f, 62f));
            Slab("Handle", can.transform, new Vector3(-0.09f, 0.08f, 0f), new Vector3(0.02f, 0.1f, 0.02f), "Ch3_Brass");
            Slab("Handle", can.transform, new Vector3(-0.06f, 0.13f, 0f), new Vector3(0.07f, 0.02f, 0.02f), "Ch3_Brass");
            // The Tripo oil-can (ART-135, 15 cm, origin on its base) in place of the pieces when it is in.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Props/SM_OilCan.fbx");
            if (model != null)
            {
                foreach (Transform piece in can.transform.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(piece.gameObject);
                var real = (GameObject)PrefabUtility.InstantiatePrefab(model, can.transform);
                real.name = "Model";
                real.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f) * model.transform.rotation);
                var skin = Mat("Ch3_OilCanTripo", Color.white);
                skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Props/T_OilCan_BaseColor.png"));
                skin.SetFloat("_Metallic", 0.6f);
                skin.SetFloat("_Smoothness", 0.55f);
                EditorUtility.SetDirty(skin);
                foreach (var r in real.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = skin;
            }
            foreach (var child in can.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return can.transform;
        }

        // ---------------------------------------------------------------- The blocked road

        struct BranchParts
        {
            public List<Transform> Pieces;
            /// <summary>One per leaning tree, at its trunk over the road: the Tin Woodman chops it (F).</summary>
            public List<Interactable> Trees;
            /// <summary>Each tree's solid trunk, in the same order.</summary>
            public List<GameObject> Blocks;
            public Transform Stand;
        }

        /// <summary>
        /// "The trees and branches grew so thick over the road that the travelers could not pass": two of the forest's
        /// tall trees grown over from either roadside, each chopped down by the Tin Woodman under the player's control.
        /// Their trunks cross the road at chest height, their crowns lie past its far side. Solid is only what is seen: each
        /// trunk its own capsule of its own width, plus a carving NavMesh obstacle under it for him and the others, both gone
        /// when that tree is cut. A 5.6 m box over both and invisible walls out to the sides stopped people where the way was
        /// plainly open (the user, 2026-11-03, N-8), so no invisible walls: the chopping starts when she comes near or passes.
        /// Colliders: the trunks solid, on the ignored layer so the baked NavMesh runs through; leaves and spots not.
        /// </summary>
        static GameObject BuildBlockedRoad(Transform parent, Vector2 at, out BranchParts parts)
        {
            // The road's direction here.
            OzLand.DistanceToPolyline(at, s_Ch3Road, out float along);
            int index = Mathf.Clamp(Mathf.RoundToInt(along / 0.5f), 1, s_Ch3Road.Length - 2);
            var forward2 = (s_Ch3Road[index + 1] - s_Ch3Road[index - 1]).normalized;
            var forward = new Vector3(forward2.x, 0f, forward2.y);
            var root = new GameObject("BlockedRoad") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(OnGround(at.x, at.y), Quaternion.LookRotation(forward));

            parts = new BranchParts { Pieces = new List<Transform>(), Trees = new List<Interactable>(), Blocks = new List<GameObject>() };
            // The forest's own tall tree (ART-196): a long bare trunk, so the trunk crosses the road and the crown comes down
            // past its far side. The pack's trees have 5 m of bark, and their crowns lay on the bricks whatever was done.
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Forest/SM_Tree_Tall.fbx");
            if (asset == null)
                throw new System.InvalidOperationException("Chapter 3: no SM_Tree_Tall for the trees across the road");
            var skins = AssetDatabase.FindAssets("Forest_Tree_Tall_ t:Material").Select(AssetDatabase.GUIDToAssetPath).OrderBy(n => n)
                .Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
            const float roadHalf = 2.6f;
            // Two (the user, 2026-10-28: three was one too many), close enough along the road that he can reach both from
            // the south side.
            foreach (var (side, offset, chest, yaw, skin) in new[] { (-1f, -1.2f, 1.05f, 40f, 0), (1f, 0.6f, 1.25f, 200f, 2) })
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                tree.name = "LeaningTree";
                tree.transform.SetPositionAndRotation(root.transform.position, Quaternion.Euler(0f, yaw, 0f) * asset.transform.rotation);
                var size = new Bounds(tree.transform.position, Vector3.zero);
                foreach (var part in tree.GetComponentsInChildren<Renderer>())
                    size.Encapsulate(part.bounds);
                tree.transform.localScale = asset.transform.localScale * (14f / size.size.y);
                if (skins.Length > 0)
                    foreach (var part in tree.GetComponentsInChildren<Renderer>())
                        part.sharedMaterials = part.sharedMaterials.Select(_ => skins[skin % skins.Length]).ToArray();
                // Stood up, its trunk's real width and where the crown starts; rooted so that crown clears the far edge.
                MeasureTrunk(tree, root.transform.position, Vector3.up, out float crown, out float trunkRadius);
                float rootedOff = Mathf.Clamp(crown - roadHalf - 0.4f, roadHalf + 0.8f, 7f);
                float tilt = Mathf.Atan2(rootedOff, chest) * Mathf.Rad2Deg;
                var foot = root.transform.position + root.transform.right * side * rootedOff + forward * offset;
                foot = OnGround(foot.x, foot.z);
                var lean = -root.transform.right * side;
                var axis = Vector3.up * Mathf.Cos(tilt * Mathf.Deg2Rad) + lean * Mathf.Sin(tilt * Mathf.Deg2Rad);
                tree.transform.SetPositionAndRotation(foot, Quaternion.FromToRotation(Vector3.up, axis) * tree.transform.rotation);
                parts.Pieces.Add(tree.transform);

                float length = Mathf.Min((rootedOff + roadHalf) / Mathf.Sin(tilt * Mathf.Deg2Rad), crown);
                Debug.Log($"[Ch3] leaning tree: crown starts {crown:F2} m up, trunk radius {trunkRadius:F2}, rooted {rootedOff:F2} m off, tilt {tilt:F0}, solid {length:F2} m");

                var block = new GameObject("TrunkBlock") { layer = k_IgnoreRaycastLayer };
                block.transform.SetParent(root.transform);
                float flat = length * Mathf.Sin(tilt * Mathf.Deg2Rad);
                var middle = foot + lean * (flat / 2f);
                block.transform.SetPositionAndRotation(OnGround(middle.x, middle.z), Quaternion.LookRotation(lean));
                var obstacle = block.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = new Vector3(0f, 1f, 0f);
                obstacle.size = new Vector3(trunkRadius * 2f, 2f, flat);
                obstacle.carving = true;
                var trunk = new GameObject("Trunk") { layer = k_IgnoreRaycastLayer };
                trunk.transform.SetParent(block.transform);
                trunk.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(axis));
                var capsule = trunk.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                capsule.radius = trunkRadius;
                capsule.height = length + trunkRadius * 2f;
                capsule.center = new Vector3(0f, 0f, length / 2f);
                parts.Blocks.Add(block);

                // Where he swings: on the trunk, at the road's edge on its own side.
                var reach = foot + lean * (rootedOff - roadHalf) + Vector3.up * 0.9f;
                parts.Trees.Add(Spot("ChopTree", root.transform, reach, Ch3("ch3_prompt_chop"), 2.8f, tree.GetComponentInChildren<Renderer>()));
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // Where she stops and he takes over, just south of the trunks, clear of their obstacles.
            parts.Stand = Marker("ChopStand", parent, Vector3.zero);
            var stand = root.transform.position - forward * 2.9f + root.transform.right * 0.5f;
            parts.Stand.SetPositionAndRotation(OnGround(stand.x, stand.z), Quaternion.LookRotation(forward));
            return root;
        }

        /// <summary>A tree's trunk radius a metre or so up, and how far along `axis` the trunk stays a trunk: where the mesh first spreads wide.</summary>
        static void MeasureTrunk(GameObject tree, Vector3 foot, Vector3 axis, out float crown, out float radius)
        {
            const float bin = 0.25f;
            var widest = new Dictionary<int, float>();
            radius = 0f;
            foreach (var filter in tree.GetComponentsInChildren<MeshFilter>())
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var offset = filter.transform.TransformPoint(v) - foot;
                    float along = Vector3.Dot(offset, axis);
                    float out_ = (offset - axis * along).magnitude;
                    int key = Mathf.FloorToInt(along / bin);
                    widest[key] = widest.TryGetValue(key, out float w) ? Mathf.Max(w, out_) : out_;
                    if (along > 0.6f && along < 1.6f)
                        radius = Mathf.Max(radius, out_);
                }
            radius = Mathf.Clamp(radius, 0.15f, 0.6f);
            crown = widest.Keys.DefaultIfEmpty(0).Max() * bin;
            foreach (var key in widest.Keys.OrderBy(k => k))
                if (key * bin > 2f && widest[key] > radius + 1.2f)
                {
                    crown = key * bin;
                    break;
                }
        }

        // ---------------------------------------------------------------- Trees and grass

        /// <summary>How far from the road's middle the forest's trunks stand, at the least.</summary>
        const float k_RoadsideTrees = 6.2f;

        /// <summary>The flat direction from the nearest point on the road's middle out to p.</summary>
        static Vector3 AwayFromRoad(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            var nearest = s_Ch3Road[0];
            foreach (var point in s_Ch3Road)
                if ((point - flat).sqrMagnitude < (nearest - flat).sqrMagnitude)
                    nearest = point;
            var away = flat - nearest;
            if (away.sqrMagnitude < 0.0001f)
                away = Vector2.right;
            away.Normalize();
            return new Vector3(away.x, 0f, away.y);
        }

        /// <summary>
        /// The ground that gets the sun through the crowns: x, z, width of the ray, its strength, and how far either side of
        /// its line no trunk stands. A crown spreads 5-6 m from its trunk, so his and the cottage's are wide; along the road a tree
        /// or two goes and the crowns still nearly meet. His first.
        /// </summary>
        static readonly (float x, float z, float width, float strength, float clear)[] k_Rays =
        {
            (k_TinManSpot.x + 0.3f, k_TinManSpot.z, 3.4f, 1f, 7.5f), (k_CottageSpot.x + 3.2f, k_CottageSpot.z - 1.6f, 2.6f, 0.7f, 5f),
            (1f, -32f, 3f, 0.7f, 2.4f), (0.5f, -18f, 2.6f, 0.65f, 2.2f), (-0.5f, 8f, 3f, 0.7f, 2.4f), (0.5f, 27f, 2.8f, 0.65f, 2.2f),
        };
        const float k_SunPitch = 52f, k_SunYaw = 28f;

        /// <summary>No tree stands between the sun and a ray's foot: a crown 14-20 m up shades ground as far as 14 m downsun of it.</summary>
        static bool InSunGap(Vector2 flat)
        {
            var toSun = -(Quaternion.Euler(0f, k_SunYaw, 0f) * Vector3.forward);
            var line = new Vector2(toSun.x, toSun.z);
            foreach (var (x, z, _, _, clear) in k_Rays)
            {
                var from = flat - new Vector2(x, z);
                float along = Vector2.Dot(from, line);
                if (along > -2f && along < 14f && Mathf.Abs(from.x * line.y - from.y * line.x) < clear)
                    return true;
            }
            return false;
        }

        static bool Ch3Bare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(flat, line, out _);
            return Off(s_Ch3Road) < 2.9f
                || Off(OzLand.Brook) < 2.2f
                || Vector2.Distance(flat, k_ClearingCentre) < 8.5f
                || Vector2.Distance(flat, new Vector2(k_CottageSpot.x, k_CottageSpot.z)) < 5.2f
                || Vector2.Distance(flat, new Vector2(k_Ch3Start.x, k_Ch3Start.z)) < 3.5f
                || InSunGap(flat);
        }

        /// <summary>
        /// The forest: the shared Forest (ForestPlanting.cs: Tripo trees mixed by depth, three crown tints,
        /// clumps and glades, ferns, bushes, saplings and stones below) on a jittered grid over the whole land, close on both
        /// sides of the road (their crowns meet over it, their trunks stay off it), none on the clearing,
        /// the cottage, the brook or the road; thinning past k_ForestEnd and gone soon after. Bushes
        /// (solid), ferns and flowers (walked through) and a few rocks (solid) below.
        /// </summary>
        static void BuildForestTrees(Transform parent)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(19);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];

            var forest = new Forest(root, 19, OzLand.GroundHeight, new[] { s_Ch3Road }, Ch3Bare);
            const float spacing = 4.4f;
            for (float z = -54f; z <= k_ForestEnd + 8f; z += spacing)
                for (float x = -54f; x <= 54f; x += spacing)
                {
                    var p = new Vector3(x + Range(-1.6f, 1.6f), 0f, z + Range(-1.6f, 1.6f));
                    if (Ch3Bare(p))
                        continue;
                    // Thinning out toward the forest's end.
                    if (p.z > k_ForestEnd && R() < Mathf.InverseLerp(k_ForestEnd, k_ForestEnd + 8f, p.z) + 0.3f)
                        continue;
                    // Nearest the road the trees are biggest, but their trunks stand back from it (k_RoadsideTrees),
                    // so their crowns arch high over the bricks instead of hanging into Dorothy's face (the user,
                    // 2026-10-27: the leaves were far too close to the road; the trees' size was right).
                    float offRoad = OzLand.DistanceToPolyline(new Vector2(p.x, p.z), s_Ch3Road, out _);
                    if (offRoad < k_RoadsideTrees)
                    {
                        var away = AwayFromRoad(p);
                        p += away * (k_RoadsideTrees - offRoad + Range(0f, 1.2f));
                        if (Ch3Bare(p))
                            continue;
                    }
                    // The shared forest (ForestPlanting.cs, 2026-10-28): Tripo trees mixed by depth, clumps and glades.
                    if (R() < 0.2f * (1f - forest.Thicket(p)))
                        continue;
                    forest.Tree(p, 1.2f);
                }
            forest.Understorey(new Vector2(-54f, -54f), new Vector2(54f, k_ForestEnd + 4f), 1400, p => p.z > k_ForestEnd + 4f);
            Debug.Log(forest.Report("Ch3"));

            GameObject Place(string model, Transform under, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                go.transform.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            Vector3 InForest(float radius)
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    float distance = Mathf.Sqrt(R()) * radius;
                    var p = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                    if (!Ch3Bare(p) && p.z < k_ForestEnd + 4f)
                        return p;
                }
                return new Vector3(radius, 0f, -radius);
            }
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 36; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, InForest(46f), Range(0.3f, 0.5f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            var weeds = new GameObject("Ferns").transform;
            weeds.SetParent(root);
            for (int i = 0; i < 90; i++)
                Place(Pick(NatureArt.Weeds), weeds, InForest(48f), Range(0.5f, 0.9f));
            var flowers = new GameObject("Flowers").transform;
            flowers.SetParent(root);
            for (int i = 0; i < 24; i++)
                Place(Pick(NatureArt.Flowers), flowers, InForest(44f), Range(0.25f, 0.4f));
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            // The pack's rocks are painted for the desert; here the same stone in the wood's shade, grey-green.
            var forestStone = Mat("Ch3_ForestStone", new Color(0.56f, 0.6f, 0.47f));
            forestStone.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureArt.Folder}/Textures/Rocks_Desert_Diffuse.png"));
            forestStone.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(forestStone);
            for (int i = 0; i < 12; i++)
            {
                var rock = Place(Pick(NatureArt.Rocks), rocks, InForest(44f), Range(0.5f, 1.0f));
                if (rock != null)
                {
                    SolidRock(rock, new[] { s_Ch3Road }, OzLand.GroundHeight);
                    foreach (var r in rock.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = forestStone;
                }
            }
        }

        /// <summary>The forest floor's shader grass (GrassField, OzGrass), kept off the road, the brook, the clearing and the cottage.</summary>
        static void BuildForestGrass(Transform parent)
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
            field.Configure(material,
                new[] { Lane(s_Ch3Road, 1.4f), Lane(OzLand.Brook, 1.5f) },
                new[] {
                    new Vector3(k_CottageSpot.x, k_CottageSpot.z, 4.2f), new Vector3(k_TinManSpot.x, k_TinManSpot.z, 2.2f),
                    new Vector3(k_ChoppedTree.x, k_ChoppedTree.z, 1.6f), new Vector3(k_Ch3Start.x, k_Ch3Start.z, 2f) },
                new Rect[0],
                new[] { new Vector3(-12f, -20f, 4f), new Vector3(10f, 10f, 4f) });
        }
    }
}
