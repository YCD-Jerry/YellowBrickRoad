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
    /// Chapter 3, "The Tin Woodman" (docs/chapters/ch3_tin_woodman.md): the yellow brick road runs north
    /// through a dark forest (big Quaternius trees close on both sides, light falling in shafts through
    /// the leaves) past a sunlit clearing west of the road where the Tin Woodman stands rusted beside the
    /// tree he was chopping, his cottage with the oil-can on its high shelf, a tangle of branches across
    /// the road, a beetle on the bricks, and out of the trees to a far green glint: the Emerald City.
    /// Same land as Chapters 1 and 2 (OzLand, so its brook runs east of the road). The Tin Woodman, axe,
    /// oil-can, cottage, beetle and branches are plain geometry until their models arrive (ART-134/135).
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
            var heights = new List<float>();
            for (float t = 0f; t <= clip.length; t += 1f / 30f)
            {
                UnityEngine.Playables.PlayableExtensions.SetTime(playable, t);
                graph.Evaluate();
                heights.Add(hand.position.y);
            }
            graph.Destroy();
            Object.DestroyImmediate(copy);
            int top = heights.IndexOf(heights.Max());
            int low = top;
            for (int i = top; i < heights.Count; i++)
                if (heights[i] < heights[low])
                    low = i;
            float hit = low / 30f;
            Debug.Log($"[YBR] Tin Woodman's chop: {clip.length:F2} s, hand highest at {top / 30f:F2} s, axe bites at {hit:F2} s");
            return hit;
        }

        /// <summary>
        /// The Tripo cottage (ART-135) measured by raycasts (2026-10-28): its walls are one sheet, at 1.31 x its
        /// file scale 4.13 x 3.86 m outside, centred (-0.225, -0.15) off its origin; its door 1.0 m wide,
        /// floor to 2.42 m. The scale makes that door a man's height (at 0.97 it was 1.55 m). The box room
        /// is fitted to those walls (half-sizes to the walls' middles), the doorway to that door.
        /// </summary>
        const string k_AxeModel = "Assets/_Project/Art/Props/SM_TinAxe.fbx";
        const float k_CottageModelScale = 1.31f, k_CottageHalfX = 1.95f, k_CottageHalfZ = 1.81f;
        static readonly Vector3 k_CottageModelOffset = new(0.225f, 0f, 0.15f);
        const float k_CottageDoorX = 0.675f, k_CottageDoorWidth = 1.05f, k_CottageDoorHeight = 2.42f;
        /// <summary>Its sill (and so the room's floor) stands this high, up two steps from the ground.</summary>
        const float k_CottageFloor = 0.49f;
        const float k_CottageYaw = 150f;                    // its door faces south-east, toward him
        static readonly Vector2 k_BranchSpot = new(0f, 22f);
        static readonly Vector2 k_BeetleSpot = new(0.6f, 31f);
        static readonly Vector3 k_ForestExit = new(0f, 0f, 42f);
        /// <summary>Past here the trees thin out; past k_ForestEnd + 8 there are none.</summary>
        const float k_ForestEnd = 38f;
        static readonly Vector3 k_EmeraldSpot = new(-4f, 0f, 230f);

        static Vector2[] s_Ch3Road;

        [MenuItem("YBR/Build/Chapter 3 (The Tin Woodman)")]
        public static void BuildChapter3()
        {
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            s_Ch3Road = Curve(k_Ch3RoadBends);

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
            var groundRenderer = forest.Find("Ground")?.GetComponent<Renderer>();
            if (groundRenderer != null)
                groundRenderer.sharedMaterial = s_Materials["Ch3_ForestFloor"];
            var paths = new GameObject("Paths").transform;
            paths.SetParent(forest);
            var road = BrickRoad("Yellow", paths, s_Ch3Road, 0.055f);
            var groanSpot = Marker("GroanSpot", paths, OnGround(k_GroanSpot.x, k_GroanSpot.y));
            var forestExit = Marker("ForestExit", paths, OnGround(k_ForestExit.x, k_ForestExit.z));
            BuildBrook(forest, out _);

            var clearing = BuildClearing(forest, out var axeRest);
            var tinMan = BuildTinWoodman(clearing, k_TinManSpot, 90f, axeRest, out var tin);
            var cottage = BuildCottage(forest, k_CottageSpot, k_CottageYaw, out var cottageParts);
            var branch = BuildBlockedRoad(forest, k_BranchSpot, out var branchParts);
            var beetle = BuildBeetle(forest, k_BeetleSpot);
            var glint = BuildEmeraldGlint(forest, k_EmeraldSpot);
            BuildSunShafts(forest);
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
            Set(director, "m_ScarecrowAgent", scarecrow.GetComponent<NavMeshAgent>());
            Set(director, "m_ScarecrowHand", scarecrowParts.Hand);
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
            SetArray(director, "m_Tears", tin.Tears.Cast<Object>().ToArray());
            SetArray(director, "m_NeckRust", tin.NeckRust.Cast<Object>().ToArray());
            SetArray(director, "m_ArmRust", tin.ArmRust.Cast<Object>().ToArray());
            SetArray(director, "m_LegRust", tin.LegRust.Cast<Object>().ToArray());
            SetArray(director, "m_JawRust", tin.JawRust.Cast<Object>().ToArray());
            Set(director, "m_LookAtTinMan", tin.Look);
            Set(director, "m_OilNeck", tin.OilNeck);
            Set(director, "m_OilArms", tin.OilArms);
            Set(director, "m_OilLegs", tin.OilLegs);
            Set(director, "m_OilJaw", tin.OilJaw);
            Set(director, "m_Cottage", cottage);
            Set(director, "m_CottageWait", cottageParts.Wait);
            Set(director, "m_Shelf", cottageParts.Shelf);
            Set(director, "m_ShelfStand", cottageParts.ShelfStand);
            Set(director, "m_OilCan", cottageParts.OilCan);
            Set(director, "m_ShadowPlay", cottageParts.ShadowPlay);
            Set(director, "m_Branch", branch);
            SetArray(director, "m_BranchPieces", branchParts.Pieces.Cast<Object>().ToArray());
            Set(director, "m_BranchCollider", branchParts.Collider);
            Set(director, "m_BranchObstacle", branchParts.Obstacle);
            Set(director, "m_ChopBranch", branchParts.Chop);
            Set(director, "m_ChopStand", branchParts.Stand);
            SetArray(director, "m_ChopTrees", branchParts.Trees.Cast<Object>().ToArray());
            // His chop (d2ac0df) for the three crooked trees, and the moment in it when the axe bites.
            var chop = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/TinWoodman/Animations/A_TinWoodman_Chop.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (chop != null && tinMan.GetComponentInChildren<Animator>() is { } tinAnimator)
            {
                Set(director, "m_ChopClip", chop);
                SetFloat(director, "m_ChopHit", ChopHitTime(tinAnimator, chop));
            }
            Set(director, "m_Beetle", beetle);
            SetArray(director, "m_Glint", glint.Cast<Object>().ToArray());
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N3_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N3_End1"), Art("N3_End2") });

            EditorSceneManager.SaveScene(scene, k_Ch3ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_Ch3ScenePath);
        }

        static UnityEngine.Localization.LocalizedString Ch3(string key) => Loc.Get("Ch3", key);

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
            Mat("Ch3_Tear", new Color(0.62f, 0.82f, 1f)).SetFloat("_Smoothness", 0.95f);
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
            Mat("Ch3_Beetle", new Color(0.1f, 0.15f, 0.08f)).SetFloat("_Smoothness", 0.6f);
            var emerald = Mat("Ch3_Emerald", new Color(0.2f, 0.9f, 0.45f));
            emerald.EnableKeyword("_EMISSION");
            emerald.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            emerald.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.5f) * 1.4f);
            EditorUtility.SetDirty(emerald);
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
            sun.intensity = 2.0f;
            sun.color = new Color(1f, 0.95f, 0.8f);
            sun.transform.rotation = Quaternion.Euler(52f, 28f, 0f);
            sun.shadowStrength = 1f;
            RenderSettings.sun = sun;
            var sky = AssetDatabase.LoadAssetAtPath<Material>(k_MaterialDir + "/OzSky.mat");
            if (sky != null)
                RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Round two (the user's reference, B16): the grass in the shade was too dark. The fill under
            // the crowns comes up, warm-green from the sides and the ground, so the shade reads as cool
            // daylight, not dusk; no fog is added for it.
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.62f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.47f, 0.58f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.29f, 0.16f);
            // Shadows stay hard-edged but not black: under the crowns the grass keeps a fifth of the sun.
            sun.shadowStrength = 0.8f;
            DynamicGI.UpdateEnvironment();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.66f);
            RenderSettings.fogDensity = 0.006f;
        }

        /// <summary>On top of OzPost: a touch darker and greener, and the far blur closer in under the trees.</summary>
        static void ForestPost(VolumeProfile profile)
        {
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments.postExposure.Override(0.05f);
                adjustments.colorFilter.Override(new Color(0.96f, 1f, 0.97f));
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.DepthOfField>(out var depth))
            {
                depth.gaussianStart.Override(30f);
                depth.gaussianEnd.Override(80f);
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
            // The notch, on the side he stands on (east), chopped a little more than half through.
            var toHim = (k_TinManSpot - k_ChoppedTree);
            toHim.y = 0f;
            var notchFacing = Quaternion.LookRotation(toHim.normalized);
            var notch = Slab("Notch", tree, new Vector3(0f, 1.05f, 0f) + notchFacing * Vector3.forward * 0.3f, new Vector3(0.62f, 0.36f, 0.34f), "Ch3_HeartWood");
            notch.transform.rotation = notchFacing;
            var random = new System.Random(41);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
            {
                var p = treeBase + notchFacing * new Vector3(Range(-0.8f, 0.8f), 0f, Range(0.5f, 1.6f));
                var chip = Box("Chip", tree, OnGround(p.x, p.z, 0.02f), new Vector3(Range(0.1f, 0.2f), 0.03f, Range(0.05f, 0.1f)), "Ch3_HeartWood", collider: false);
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
        /// Spot lights pointing down along the sun, with a faint haze cylinder each: "a ray of sunshine
        /// that fell between the trees". Two on the clearing, the rest along the road. No shadows, no
        /// colliders.
        /// </summary>
        static void BuildSunShafts(Transform parent)
        {
            var root = new GameObject("SunShafts").transform;
            root.SetParent(parent);
            var sunDirection = Quaternion.Euler(52f, 28f, 0f) * Vector3.forward;
            foreach (var (x, z, strength) in new[] {
                (k_TinManSpot.x + 0.4f, k_TinManSpot.z + 0.2f, 1.3f), (k_ClearingCentre.x - 2.5f, k_ClearingCentre.y + 3.5f, 0.8f),
                (1f, -32f, 1f), (0.5f, -18f, 0.9f), (-0.5f, 8f, 1f), (0.5f, 27f, 0.9f), (k_CottageSpot.x + 4f, k_CottageSpot.z - 2f, 0.7f) })
            {
                var ground = OnGround(x, z);
                var shaft = new GameObject("SunShaft");
                shaft.transform.SetParent(root);
                shaft.transform.SetPositionAndRotation(ground - sunDirection * 16f, Quaternion.LookRotation(sunDirection));
                var light = shaft.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.95f, 0.76f);
                light.intensity = 9f * strength;
                light.range = 24f;
                light.spotAngle = 26f;
                light.innerSpotAngle = 10f;
                light.shadows = LightShadows.None;
                // No haze geometry (B16: no fog; its hard edges read as glass): the pool of light alone.
            }
        }

        // ---------------------------------------------------------------- The Tin Woodman

        struct TinParts
        {
            public Transform Head, Jaw, ShoulderL, ShoulderR, HipL, HipR, HandR, Axe, AxeShoulder;
            public List<Transform> Pupils, Tears;
            public List<GameObject> NeckRust, ArmRust, LegRust, JawRust;
            public Interactable Look, OilNeck, OilArms, OilLegs, OilJaw;
        }

        /// <summary>
        /// The Tin Woodman as the book has him (chapter V): a man made entirely of tin, head, arms and
        /// legs jointed onto a cylinder body with rivets, a funnel for a hat, an uplifted axe in both
        /// hands, rusted stiff: rust rings round every joint, shed one by one as he is oiled. Pivots at
        /// the neck, both shoulders and both hips are what the director turns. Root pivot at his feet;
        /// solid (capsule, kinematic), with a NavMesh agent and follower that stay off until his legs are
        /// oiled, on the ignored layer so the NavMesh isn't baked round him. The oil spots (hold F) are
        /// his children so they follow him; the jaw's stays off until the beetle. `yaw` is where he faces.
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
                Pupils = new List<Transform>(), Tears = new List<Transform>(),
                NeckRust = new List<GameObject>(), ArmRust = new List<GameObject>(), LegRust = new List<GameObject>(), JawRust = new List<GameObject>(),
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
                var rust = Ball("Rust", jaw, new Vector3(side * 0.15f, 0.01f, 0.02f), 0.075f, "Ch3_Rust");
                rust.SetActive(false);
                parts.JawRust.Add(rust);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Ball("Eye", head, new Vector3(side * 0.065f, 0.3f, 0.13f), 0.07f, "Ch2_Ink");
                parts.Pupils.Add(Ball("Pupil", head, new Vector3(side * 0.065f, 0.3f, 0.158f), 0.03f, "Ch3_EyeShine").transform);
                var tear = Ball("Tear", head, new Vector3(side * 0.065f, 0.26f, 0.15f), 0.035f, "Ch3_Tear");
                tear.SetActive(false);
                parts.Tears.Add(tear.transform);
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
                for (int i = 0; i < parts.JawRust.Count; i++)
                {
                    Onto(parts.JawRust[i], headBone);
                    parts.JawRust[i].transform.position = headBone.position + root.transform.right * (i == 0 ? -0.09f : 0.09f) - root.transform.up * 0.03f;
                }
                for (int i = 0; i < parts.Tears.Count; i++)
                {
                    var tear = parts.Tears[i];
                    Onto(tear.gameObject, headBone);
                    tear.position = headBone.position + root.transform.forward * 0.11f + root.transform.up * 0.06f + root.transform.right * (i == 0 ? -0.05f : 0.05f);
                }
                // The axe in his right fist (the fingers run along the hand bone's +y; the haft down past them),
                // and the carrying place on his back by the right shoulder.
                var hand = B(HumanBodyBones.RightHand);
                var grip = BoneMount("AxeGrip", hand, hand.position, hand.rotation * Quaternion.Euler(0f, 0f, 180f));
                parts.Axe.SetParent(grip, false);
                parts.Axe.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                parts.HandR = grip;
                var spine = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest);
                var shoulderMount = BoneMount("AxeShoulder", spine, parts.AxeShoulder.position, parts.AxeShoulder.rotation);
                Object.DestroyImmediate(parts.AxeShoulder.gameObject);
                parts.AxeShoulder = shoulderMount;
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
            parts.OilNeck = Oil("OilNeck", head, Lit(head.Find("Skull").GetComponent<Renderer>()), 2.6f);
            parts.OilArms = Oil("OilArms", parts.ShoulderR, Lit(parts.ShoulderR.Find("UpperArm").GetComponent<Renderer>()), 2.6f);
            parts.OilLegs = Oil("OilLegs", parts.HipL, Lit(parts.HipL.Find("Thigh").GetComponent<Renderer>()), 2.6f);
            parts.OilJaw = Oil("OilJaw", jaw, Lit(jaw.Find("Chin").GetComponent<Renderer>()), 2.6f);
            return root.transform;
        }

        // ---------------------------------------------------------------- The cottage

        struct CottageParts
        {
            public ShadowPlay ShadowPlay;
            public Interactable Shelf;
            public Transform ShelfStand;
            public Transform OilCan;
            public Transform Wait;
        }

        /// <summary>
        /// His little cottage: log walls (solid, on the camera's collision layer so the view stays
        /// inside), a thatch roof, a doorway with no door, a bed in the far corner, and a high shelf on the
        /// back wall with the oil-can on it, out of Dorothy's reach. `yaw` is the way the door faces.
        /// Floor, walls, bed and shelf solid; the can is not.
        /// </summary>
        static Transform BuildCottage(Transform parent, Vector3 at, float yaw, out CottageParts parts)
        {
            var root = new GameObject("Cottage").transform;
            root.SetParent(parent);
            root.SetPositionAndRotation(OnGround(at.x, at.z), Quaternion.Euler(0f, yaw, 0f));
            const float halfX = k_CottageHalfX, half = k_CottageHalfZ, height = 2.9f, thick = 0.24f;
            // The floor is level with the model's sill, so she walks up its two steps and straight in.
            // Everything in the room stands on it: `up` lifts what was laid out for a floor at 0.12.
            const float floorTop = k_CottageFloor, up = floorTop - 0.12f;
            var floor = Slab("Floor", root, new Vector3(0f, floorTop / 2f, 0f), new Vector3(halfX * 2f, floorTop, half * 2f), "Ch3_Plank", collider: true);
            floor.layer = k_HouseLayer;
            // The shell (walls, logs, roof, window) is SM_WoodcutterCottage, the placeholder the Tripo cottage
            // (ART-135) replaces: its boxes keep their colliders, their renderers go off under the model.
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
            // The doorway sits a little to the +x side, where the Tripo cottage (ART-135) has its door.
            const float door = k_CottageDoorWidth, doorX = k_CottageDoorX, doorTop = k_CottageDoorHeight;
            float left = doorX - door / 2f + halfX, right = halfX - (doorX + door / 2f);
            Wall("FrontWallL", new Vector3(-halfX + left / 2f, height / 2f, half), new Vector3(left, height, thick));
            Wall("FrontWallR", new Vector3(halfX - right / 2f, height / 2f, half), new Vector3(right, height, thick));
            Wall("Lintel", new Vector3(doorX, (doorTop + height) / 2f, half), new Vector3(door, height - doorTop, thick));
            // Log courses: thin bands along the outside of each wall, so the walls read as logs.
            foreach (var (dx, dz, along) in new[] { (0f, -half - 0.13f, true), (0f, half + 0.13f, true), (-halfX - 0.13f, 0f, false), (halfX + 0.13f, 0f, false) })
                for (float y = 0.3f; y < height - 0.2f; y += 0.45f)
                    Slab("Log", shell, new Vector3(dx, y, dz), along ? new Vector3(halfX * 2f + 0.3f, 0.12f, 0.06f) : new Vector3(0.06f, 0.12f, half * 2f + 0.3f), "Ch3_Log");
            var roof = Slab("Roof", shell, new Vector3(0f, height + 0.1f, 0f), new Vector3(halfX * 2f + 0.9f, 0.2f, half * 2f + 0.9f), "Ch3_Thatch", collider: true);
            Slab("Ridge", shell, new Vector3(0f, height + 0.55f, 0f), new Vector3(halfX * 2f + 0.3f, 0.7f, 1.6f), "Ch3_Thatch", new Vector3(0f, 0f, 0f));
            // Daylight through the doorway, and a soft warm fill so the room is never black (no shadows).
            var fill = new GameObject("RoomLight");
            fill.transform.SetParent(root, false);
            fill.transform.localPosition = new Vector3(0f, 2.2f + up, 0.4f);
            var fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(1f, 0.9f, 0.72f);
            // Warm and bright enough that the shelf, the bed and the screen read from the door (user test, 2026-10-28).
            fillLight.intensity = 4.5f;
            fillLight.range = 7.5f;
            fillLight.shadows = LightShadows.None;
            // A small window in the right wall lets a square of light in.
            var window = Slab("Window", shell, new Vector3(halfX, 1.7f, -0.6f), new Vector3(thick + 0.04f, 0.7f, 0.8f), "Window");
            window.GetComponent<Renderer>().sharedMaterial = Mat("Window", DefaultColor("Window"));
            var cottageModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch3/SM_WoodcutterCottage.fbx");
            if (cottageModel != null)
            {
                foreach (var r in shell.GetComponentsInChildren<Renderer>())
                    r.enabled = false;
                var real = (GameObject)PrefabUtility.InstantiatePrefab(cottageModel, shell);
                // Centred on the box room and scaled so its walls stand on the box walls (k_CottageModelScale).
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
            // The doorway, really open (the user, 2026-10-28: the door would not open, no way in). The Tripo
            // shell has its door modelled shut, so the build cuts a copy of its mesh: every triangle inside
            // the doorway goes, the model file itself is untouched. Then a plank door leaf on a hinge that F
            // swings open and shut (SwingDoor), solid in both; on the ignored layer, as moving things are.
            if (cottageModel != null)
            {
                CutDoorway(shell, root, new Vector3(doorX, 0f, half + thick / 2f), door, doorTop);
                LineInside(shell);
            }
            // The model's two steps up to the door, solid (it has no colliders of its own).
            foreach (var (top, z0, z1) in new[] { (0.28f, half + 0.69f, half + 0.99f), (floorTop, half + 0.12f, half + 0.69f) })
            {
                var step = Slab("Step", shell, new Vector3(doorX, top / 2f, (z0 + z1) / 2f), new Vector3(1.35f, top, z1 - z0), null, collider: true);
                step.GetComponent<Renderer>().enabled = false;
            }
            var hinge = new GameObject("DoorHinge") { layer = k_IgnoreRaycastLayer }.transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(doorX - door / 2f + 0.04f, floorTop, half - 0.02f);
            float leafHeight = doorTop - floorTop - 0.04f;
            var leaf = Slab("DoorLeaf", hinge, new Vector3(door / 2f - 0.04f, leafHeight / 2f, 0f), new Vector3(door - 0.1f, leafHeight, 0.07f), "Ch3_Plank", collider: true);
            leaf.layer = k_IgnoreRaycastLayer;
            Slab("Brace", leaf.transform, new Vector3(0f, 0.1f, 0.6f), new Vector3(0.7f, 0.06f, 0.6f), "Ch3_Log", new Vector3(0f, 0f, 35f)).layer = k_IgnoreRaycastLayer;
            var handle = Spot("DoorHandle", root, root.TransformPoint(new Vector3(doorX, floorTop + 1.0f, half)), UI("ui_prompt_open"), 1.8f, leaf.GetComponent<Renderer>());
            var swing = root.gameObject.AddComponent<SwingDoor>();
            swing.Configure(hinge, handle, 105f);
            // Where the companions wait while she goes in: off to one side of the door, well clear of it.
            parts.Wait = Marker("CottageWait", root, Vector3.zero);
            var waitAt = root.TransformPoint(new Vector3(doorX - 3.2f, 0f, half + 2.6f));
            parts.Wait.position = OnGround(waitAt.x, waitAt.z);
            // The bed in the far left corner.
            float bedX = -halfX + thick / 2f + 0.5f, bedZ = -half + thick / 2f + 1.0f;
            Slab("Bed", root, new Vector3(bedX, 0.32f + up, bedZ), new Vector3(0.95f, 0.4f, 1.95f), "Ch3_Plank", collider: true);
            Slab("Mattress", root, new Vector3(bedX, 0.58f + up, bedZ), new Vector3(0.88f, 0.14f, 1.85f), "Ch3_Blanket");
            Slab("Pillow", root, new Vector3(bedX, 0.7f + up, bedZ - 0.7f), new Vector3(0.6f, 0.12f, 0.35f), "Cloth");
            // The shelf, high on the back wall, on two brackets; the can on it.
            // Right of the screen, in the corner the doorway faces.
            const float shelfX = 1.2f;
            var shelfAt = new Vector3(shelfX, 2.08f + up, -half + thick / 2f + 0.22f);
            Slab("Shelf", root, shelfAt, new Vector3(1.0f, 0.05f, 0.44f), "Ch3_Plank", collider: true);
            foreach (float dx in new[] { -0.36f, 0.36f })
                Slab("Bracket", root, shelfAt + new Vector3(dx, -0.14f, -0.08f), new Vector3(0.06f, 0.24f, 0.24f), "Ch3_Plank");
            var can = OilCanProp(root, shelfAt + new Vector3(0.1f, 0.025f, 0f));
            var canRenderer = can.GetComponentInChildren<Renderer>();
            parts.OilCan = can;
            parts.ShelfStand = Marker("ShelfStand", root, Vector3.zero);
            parts.ShelfStand.localPosition = new Vector3(shelfX, floorTop, -half + 1.0f);
            var shelfSpot = Spot("ShelfSpot", root, root.TransformPoint(new Vector3(shelfX, 1.5f + up, -half + 0.9f)), Ch3("ch3_prompt_shelf"), 2.4f, canRenderer);
            shelfSpot.Configure(Ch3("ch3_prompt_shelf"), InteractionKind.Hold, 2.4f, canRenderer, 1.8f, can);
            parts.Shelf = shelfSpot;
            parts.ShadowPlay = BuildShadowPlay(root, half, thick, up);
            return root;
        }

        /// <summary>
        /// The shadow-play screen on the back wall inside (docs/chapters/ch3_shadow_play_brief.md): a warm lit
        /// patch of wall, 2.2 x 1.3 m above the bed, with a lamp on the floor in front of it. The puppets are
        /// flat boxes made by ShadowPlay itself. Nothing here is solid.
        /// </summary>
        static ShadowPlay BuildShadowPlay(Transform cottage, float half, float thick, float up)
        {
            // Over the bed, between the left wall and the shelf.
            const float screenX = -0.62f;
            var size = new Vector2(2.2f, 1.3f);
            var play = new GameObject("ShadowPlay").transform;
            play.SetParent(cottage, false);
            play.SetLocalPositionAndRotation(new Vector3(screenX, 1.68f + up, -half + thick / 2f + 0.01f), Quaternion.identity);
            Material Unlit(string name, Color color)
            {
                var material = Mat(name, color);
                material.shader = Shader.Find("Universal Render Pipeline/Unlit");
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(material);
                return material;
            }
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Screen";
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.transform.SetParent(play, false);
            // A quad faces -z; turned round it faces +z, out into the room.
            screen.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            screen.transform.localScale = new Vector3(size.x, size.y, 1f);
            var screenRenderer = screen.GetComponent<Renderer>();
            screenRenderer.sharedMaterial = Unlit("Ch3_ShadowScreen", new Color(0.24f, 0.17f, 0.1f));
            screenRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var ink = Unlit("Ch3_ShadowInk", new Color(0.118f, 0.078f, 0.047f));
            // The edges of the lit patch fall off to a darker amber.
            foreach (var (x, y, w, h) in new[] { (0f, size.y / 2f, size.x + 0.08f, 0.04f), (0f, -size.y / 2f, size.x + 0.08f, 0.04f),
                (-size.x / 2f, 0f, 0.04f, size.y), (size.x / 2f, 0f, 0.04f, size.y) })
            {
                var edge = Slab("Edge", play, new Vector3(x, y, 0.004f), new Vector3(w, h, 0.004f), "Ch3_ShadowEdge");
                edge.GetComponent<Renderer>().sharedMaterial = Unlit("Ch3_ShadowEdge", new Color(0.45f, 0.3f, 0.15f));
            }
            // The oil lamp on the floor that throws the shadows: a box and a warm light.
            var lampAt = cottage.TransformPoint(new Vector3(screenX + 0.35f, 0.12f + up, -half + 0.75f));
            var lampBox = Box("ShadowLamp", cottage, lampAt + Vector3.up * 0.1f, new Vector3(0.12f, 0.2f, 0.12f), "Ch3_Brass", collider: false);
            lampBox.layer = k_IgnoreRaycastLayer;
            var lightGo = new GameObject("ShadowLampLight");
            lightGo.transform.SetParent(cottage, false);
            lightGo.transform.localPosition = new Vector3(screenX + 0.35f, 0.6f + up, -half + 0.65f);
            var lamp = lightGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.73f, 0.4f);
            lamp.range = 3.2f;
            lamp.intensity = 0f;
            lamp.shadows = LightShadows.None;
            var component = play.gameObject.AddComponent<ShadowPlay>();
            component.Configure(screenRenderer, ink, lamp, size);
            return component;
        }

        /// <summary>
        /// The Tripo walls are a single sheet facing out, so seen from inside they were lit as if from outside
        /// (dark and blue). Each mesh under `shell` gets a twin facing in (triangles and normals turned), lit by
        /// the room's own lamp; the twin casts no shadow. Saved beside the doorway cut.
        /// </summary>
        static void LineInside(Transform shell)
        {
            const string folder = "Assets/_Project/Art/Graybox/Ch3_Cottage";
            ProjectSetup.EnsureFolder(folder);
            foreach (var filter in shell.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled)
                    continue;
                var inside = Object.Instantiate(filter.sharedMesh);
                inside.name = filter.sharedMesh.name.Replace("(Clone)", "") + "_Inside";
                var normals = inside.normals;
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = -normals[i];
                inside.normals = normals;
                for (int sub = 0; sub < inside.subMeshCount; sub++)
                {
                    var triangles = inside.GetTriangles(sub);
                    for (int i = 0; i < triangles.Length; i += 3)
                        (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                    inside.SetTriangles(triangles, sub);
                }
                string path = $"{folder}/{inside.name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(inside, path);
                var twin = new GameObject("Inside");
                twin.transform.SetParent(filter.transform, false);
                twin.AddComponent<MeshFilter>().sharedMesh = inside;
                var twinRenderer = twin.AddComponent<MeshRenderer>();
                twinRenderer.sharedMaterials = renderer.sharedMaterials;
                twinRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Cuts a doorway through a model under `shell`: a copy of each of its meshes without the triangles
        /// whose middle falls inside the doorway (`door` wide, `height` high, centred on `at` in `cottage`'s
        /// space, through the front wall's thickness). Saved beside the graybox materials; the model file is untouched.
        /// </summary>
        static void CutDoorway(Transform shell, Transform cottage, Vector3 at, float door, float height)
        {
            const string folder = "Assets/_Project/Art/Graybox/Ch3_Cottage";
            ProjectSetup.EnsureFolder(folder);
            foreach (var filter in shell.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || filter.GetComponent<Renderer>() == null || !filter.GetComponent<Renderer>().enabled)
                    continue;
                var source = filter.sharedMesh;
                var toCottage = cottage.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var vertices = source.vertices;
                var cut = Object.Instantiate(source);
                cut.name = source.name + "_Doorway";
                int removed = 0;
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var triangles = source.GetTriangles(sub);
                    var kept = new List<int>(triangles.Length);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        var middle = toCottage.MultiplyPoint3x4((vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f);
                        bool inDoorway = Mathf.Abs(middle.x - at.x) < door / 2f && middle.y > at.y - 0.05f && middle.y < height
                            && middle.z > at.z - 0.3f && middle.z < at.z + 0.3f;
                        if (inDoorway)
                        {
                            removed++;
                            continue;
                        }
                        kept.Add(triangles[i]);
                        kept.Add(triangles[i + 1]);
                        kept.Add(triangles[i + 2]);
                    }
                    cut.SetTriangles(kept, sub);
                }
                if (removed == 0)
                {
                    Object.DestroyImmediate(cut);
                    continue;
                }
                string path = $"{folder}/{cut.name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(cut, path);
                filter.sharedMesh = cut;
                Debug.Log($"[YBR] Cottage doorway: {removed} triangles cut from {source.name}");
            }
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

        // ---------------------------------------------------------------- The blocked road and the beetle

        struct BranchParts
        {
            public List<Transform> Pieces;
            public Collider Collider;
            public NavMeshObstacle Obstacle;
            public Interactable Chop;
            /// <summary>One per leaning tree, at its trunk over the road: the Tin Woodman chops it (F).</summary>
            public List<Interactable> Trees;
            public Transform Stand;
        }

        /// <summary>
        /// "The trees and branches grew so thick over the road that the travelers could not pass": three
        /// real trees grown crooked across the road (the user, 2026-10-27), each chopped down by the Tin
        /// Woodman under the player's control, one swing each; one box collider for Dorothy and a carving
        /// NavMesh obstacle for the companions (both go off when he chops), on the ignored layer so the
        /// baked NavMesh runs through; invisible walls either side so nobody squeezes round. Returns the
        /// root (its trees fall and vanish when chopped).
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

            // Three real trees (Quaternius, CC0) grown crooked from the roadsides, leaning right across the
            // road: their trunks cross it at about chest height, their crowns lie over the far side.
            parts = new BranchParts { Pieces = new List<Transform>(), Trees = new List<Interactable>() };
            var random = new System.Random(53);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var leafy = NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray();
            foreach (var (side, offset, tilt, model) in new[] { (-1f, -0.9f, 62f, 0), (1f, 0.3f, 58f, 2), (-1f, 1.5f, 66f, 4) })
            {
                var asset = NatureArt.TreeModel(leafy[model % leafy.Length]);
                if (asset == null)
                    continue;
                // Rooted 3.2 m off the road's middle, leaning toward (and past) it.
                var foot = root.transform.position + root.transform.right * side * 3.2f + forward * offset;
                foot = OnGround(foot.x, foot.z);
                var lean = -root.transform.right * side;
                var bent = Quaternion.FromToRotation(Vector3.up, Vector3.up * Mathf.Cos(tilt * Mathf.Deg2Rad) + lean * Mathf.Sin(tilt * Mathf.Deg2Rad));
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                tree.name = "LeaningTree";
                tree.transform.SetPositionAndRotation(foot, bent * Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                tree.transform.localScale = asset.transform.localScale * Range(0.9f, 1.05f);
                parts.Pieces.Add(tree.transform);
                // Where he swings: on the trunk, at the road's edge on its own side.
                var reach = foot + lean * 1.4f + Vector3.up * 0.9f;
                parts.Trees.Add(Spot("ChopTree", root.transform, reach, Ch3("ch3_prompt_chop"), 2.6f, tree.GetComponentInChildren<Renderer>()));
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.2f, 0.3f);
            box.size = new Vector3(5.6f, 2.4f, 3.4f);
            parts.Collider = box;
            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;
            parts.Obstacle = obstacle;
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            // Nobody slips round the ends: invisible walls out to the trees, baked (default layer).
            var walls = new GameObject("SideWalls").transform;
            walls.SetParent(parent);
            walls.SetPositionAndRotation(root.transform.position, root.transform.rotation);
            foreach (float side in new[] { -1f, 1f })
                Slab("SideWall", walls, new Vector3(side * 5.2f, 1.5f, 0f), new Vector3(5f, 3f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;

            // Where he stands to chop, and the spot the player asks him from, just south of the boughs.
            parts.Stand = Marker("ChopStand", parent, Vector3.zero);
            var stand = root.transform.position - forward * 1.7f + root.transform.right * 0.5f;
            parts.Stand.SetPositionAndRotation(OnGround(stand.x, stand.z), Quaternion.LookRotation(forward));
            parts.Chop = Spot("ChopBranch", parent, root.transform.position - forward * 1.4f + Vector3.up * 1.0f, Ch3("ch3_prompt_chop"), 3.2f,
                parts.Pieces.Count > 0 ? parts.Pieces[0].GetComponentInChildren<Renderer>() : null);
            return root;
        }

        /// <summary>A little beetle on the bricks: a dark domed body, a head, two feelers. Not solid; the director crawls it.</summary>
        static Transform BuildBeetle(Transform parent, Vector2 at)
        {
            var beetle = new GameObject("Beetle") { layer = k_IgnoreRaycastLayer };
            beetle.transform.SetParent(parent);
            beetle.transform.SetPositionAndRotation(OnGround(at.x, at.y, 0.05f), Quaternion.Euler(0f, 90f, 0f));
            var body = Ball("Body", beetle.transform, Vector3.zero, 1f, "Ch3_Beetle");
            body.transform.localScale = new Vector3(0.13f, 0.08f, 0.2f);
            Ball("Head", beetle.transform, new Vector3(0f, -0.005f, 0.11f), 0.07f, "Ch3_Beetle");
            foreach (int side in new[] { -1, 1 })
                Slab("Feeler", beetle.transform, new Vector3(side * 0.03f, 0.02f, 0.17f), new Vector3(0.008f, 0.008f, 0.08f), "Ch2_Ink", new Vector3(-20f, side * 25f, 0f));
            foreach (var child in beetle.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return beetle.transform;
        }

        /// <summary>
        /// The Emerald City, far beyond the forest: a cluster of tall glowing green blocks on the horizon
        /// (emissive; the director pulses them). Far outside the ground, not solid, no shadows.
        /// </summary>
        static List<Renderer> BuildEmeraldGlint(Transform parent, Vector3 at)
        {
            var city = new GameObject("EmeraldCityFar").transform;
            city.SetParent(parent);
            city.position = at;
            var renderers = new List<Renderer>();
            foreach (var (dx, dz, w, h) in new[] { (0f, 0f, 3.2f, 13f), (-4.5f, 2f, 2.6f, 8f), (5f, -1f, 2.8f, 9f), (-9f, -2f, 2.2f, 6f), (9.5f, 2.5f, 2.4f, 7f), (2f, 5f, 2f, 5f) })
            {
                var tower = Slab("Tower", city, new Vector3(dx, h / 2f, dz), new Vector3(w, h, w), "Ch3_Emerald");
                tower.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                renderers.Add(tower.GetComponent<Renderer>());
                var spire = Slab("Spire", city, new Vector3(dx, h + 1.2f, dz), new Vector3(w * 0.4f, 2.4f, w * 0.4f), "Ch3_Emerald");
                spire.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                renderers.Add(spire.GetComponent<Renderer>());
            }
            return renderers;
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

        static bool Ch3Bare(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(flat, line, out _);
            return Off(s_Ch3Road) < 2.9f
                || Off(OzLand.Brook) < 2.2f
                || Vector2.Distance(flat, k_ClearingCentre) < 8.5f
                || Vector2.Distance(flat, new Vector2(k_CottageSpot.x, k_CottageSpot.z)) < 5.2f
                || Vector2.Distance(flat, new Vector2(k_Ch3Start.x, k_Ch3Start.z)) < 3.5f;
        }

        /// <summary>
        /// The forest: big Quaternius trees (CC0) on a jittered grid over the whole land, close on both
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

            var trees = new GameObject("Trees").transform;
            trees.SetParent(root);
            GameObject PlaceTree(string model, Vector3 p, float scale)
            {
                var asset = NatureArt.TreeModel(model) ?? NatureArt.Model(model);
                if (asset == null)
                    return null;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, trees);
                // On top of the model's own root transform (the textured-trees FBXs come in at x100, tipped -90).
                tree.transform.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                tree.transform.localScale = asset.transform.localScale * scale;
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int m = 0; m < materials.Length; m++)
                        if (materials[m] != null && materials[m].name == "M_TT_Tree_Leaves" && R() < 0.2f)
                            materials[m] = NatureArt.LeafColour("Leaves_Light");
                        else if (materials[m] != null && materials[m].name == "M_TT_Birch_Leaves" && R() < 0.3f)
                            materials[m] = NatureArt.LeafColour("Birch_Leaves_Yellow");
                    renderer.sharedMaterials = materials;
                }
                // The trunk on its own upright, unscaled child, whatever the model's root does.
                var trunkGo = new GameObject("Trunk");
                trunkGo.transform.SetParent(tree.transform, false);
                trunkGo.transform.SetPositionAndRotation(tree.transform.position, Quaternion.identity);
                var lossy = tree.transform.lossyScale;
                trunkGo.transform.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
                var trunk = trunkGo.AddComponent<CapsuleCollider>();
                trunk.radius = 0.32f * scale;
                trunk.height = 4f;
                trunk.center = new Vector3(0f, 2f, 0f);
                return tree;
            }
            void Tree(Vector3 p, float scale)
            {
                float pick = R();
                // Pines keep their branches low, at Dorothy's eye height: none of them by the road.
                if (pick < 0.3f && OzLand.DistanceToPolyline(new Vector2(p.x, p.z), s_Ch3Road, out _) < 9f)
                    pick = 0.3f + 0.7f * R();
                // Round two: more kinds of tree (the first round had too few): the stylized pack's common
                // trees among the textured pack's oaks, birches and pines.
                if (pick < 0.25f)
                    PlaceTree(Pick(NatureArt.Pines), p, scale * 1.15f);
                else if (pick < 0.42f)
                    PlaceTree(Pick(NatureArt.LeafyTrees.Where(n => n.StartsWith("Birch")).ToArray()), p, scale * 0.85f);
                else if (pick < 0.6f)
                    PlaceTree(Pick(NatureArt.Trees), p, scale * 1.05f);
                else
                    PlaceTree(Pick(NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray()), p, scale * 1.1f);
            }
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
                    float scale = offRoad < 5f ? Range(1.45f, 1.75f) : Range(1.2f, 1.6f);
                    if (offRoad < k_RoadsideTrees)
                    {
                        var away = AwayFromRoad(p);
                        p += away * (k_RoadsideTrees - offRoad + Range(0f, 1.2f));
                        if (Ch3Bare(p))
                            continue;
                    }
                    Tree(p, scale);
                }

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
            for (int i = 0; i < 12; i++)
                Place(Pick(NatureArt.Rocks), rocks, InForest(44f), Range(0.5f, 1.0f));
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
