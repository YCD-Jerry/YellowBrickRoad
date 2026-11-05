using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.UI;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 1, "The Munchkins" (until 2026-10-31 "The First Day in Oz"; docs/chapters/ch1_first_day_in_oz.md): the prologue's house,
    /// landed in a green meadow of fruit trees, flowers and a brook, with a little blue Munchkin house
    /// in the distance and three paths at the edge, one of them yellow brick. The Witch of the North
    /// and the Munchkins are stand-in figures until their models arrive. Built from code like the
    /// prologue: run "YBR/Build/Chapter 1 (The First Day in Oz)", never hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch1ScenePath = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
        const string k_Ch1VolumePath = "Assets/_Project/Art/Graybox/Ch1_Volume.asset";

        const string k_RoadModels = "Assets/_Project/Art/Environment/Ch1";

        // The three roads fork at the meadow's south edge and wind away over the hills: yellow brick
        // south, red brick west, deep blue brick east (k_GreenBends: it was green). Each is a curve through these points (x, z).
        static readonly Vector3 k_RoadStart = new(0f, 0f, -11f);
        static readonly Vector2[] k_YellowBends =
        {
            new(0f, -11f), new(0f, -15f), new(0f, -17f), new(-1.2f, -20f), new(-2f, -25f), new(1.5f, -30f), new(4.5f, -35f),
            new(2f, -40f), new(3f, -44f), new(6f, -49f), new(3f, -54f), new(4f, -59f),
            // On through the Munchkins' farms (the user, 2026-10-27: two or three times longer, fields round it).
            new(2f, -66f), new(5f, -74f), new(9f, -82f), new(7f, -91f), new(3f, -100f), new(4f, -110f),
            new(8f, -120f), new(6f, -130f), new(2f, -140f), new(3f, -150f), new(5f, -160f), new(4f, -172f),
        };
        static readonly Vector2[] k_RedBends =
        {
            // Out of the plaza straight from its centre (the mouth at 190 degrees, inside the red band), then away.
            new(0f, -11f), new(-3.94f, -11.69f), new(-6.89f, -12.22f), new(-10f, -15f), new(-15f, -26f), new(-20f, -28f),
            new(-24f, -34f), new(-29f, -38f), new(-35f, -43f), new(-40f, -49f),
        };
        static readonly Vector2[] k_GreenBends =
        {
            // Out of the plaza straight from its centre (the mouth at -10 degrees, inside the blue band), then away.
            new(0f, -11f), new(3.94f, -11.69f), new(6.89f, -12.22f), new(10f, -15f), new(15f, -22f), new(19f, -28f),
            new(24f, -32f), new(30f, -35f), new(35f, -41f), new(41f, -46f),
        };
        // Sampled every half metre, for laying the roads and keeping plants off them.
        static Vector2[] s_Yellow, s_Red, s_Green;
        static Vector2[] Curve(Vector2[] bends) => OzLand.CatmullRom(bends, 0.5f).ToArray();

        /// <summary>Radius of the brick plaza at the fork; paths and roads start or end just inside its rim.</summary>
        const float k_PlazaRadius = 5f;

        /// <summary>A point on the ground, `lift` above it.</summary>
        static Vector3 OnGround(float x, float z, float lift = 0f) => new(x, OzLand.GroundHeight(x, z) + lift, z);

        [MenuItem("YBR/Build/Chapter 1 (The First Day in Oz)")]
        public static void BuildChapter1() => BuildChapter1(false);

        /// <summary>Chapter 1 as a tile of the big map (YBR/Build/World calls it; docs/BIGMAP_C_STEP.md).</summary>
        [MenuItem("YBR/Build/Tiles/Chapter 1")]
        public static void BuildChapter1Tile() => BuildChapter1(true);

        static void BuildChapter1(bool asTile)
        {
            using var tile = TileExport.Begin(1, asTile);      // the tile: the hills flatten towards its seam
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            // Every road at the fork runs on under the plaza's rim (PlazaJoin).
            var fork = new Vector2(k_RoadStart.x, k_RoadStart.z);
            // The yellow brick road is the one that crosses the seam into Chapter 2 (straightened there in the tile).
            s_Yellow = PlazaJoin.RoadFrom(Curve(TileExport.SeamRoad(k_YellowBends)), fork, k_PlazaRadius);
            s_Red = PlazaJoin.RoadFrom(Curve(k_RedBends), fork, k_PlazaRadius);
            s_Green = PlazaJoin.RoadFrom(Curve(k_GreenBends), fork, k_PlazaRadius);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);
            // From the side of the first look, not against it: out of the door she faced the sun and the trees were dark (audit, 2026-11-03).
            sun.transform.rotation = Quaternion.Euler(44f, k_Ch1SunYaw, 0f);
            Ch1Horizon();

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 11, 210f, 70f, 14);     // fair-weather sky (ART-136)
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var meadow = new GameObject("Meadow").transform;
            meadow.SetParent(environment.transform);
            BuildMeadowGround(meadow, roadSouth: true);
            BuildPaths(meadow, out var roadStart, out var road);
            BuildBrook(meadow, out var brookSpot);
            BuildMunchkinHouse(meadow, new Vector3(-24f, 0f, 22f));
            PlanFarms();
            BuildCountryside(meadow);
            var lookAround = new List<Interactable>();
            s_Birds.Clear();
            BuildMeadowPlants(meadow, out var flowerSpot);
            // Nothing tall where the view stands behind her at the bird watch (a tuft filled the frame).
            var meadowGrass = meadow.Find("Plants/Grass");
            if (meadowGrass != null)
                foreach (var tuft in meadowGrass.Cast<Transform>().Where(t => Vector3.ProjectOnPlane(t.position - k_BirdWatch, Vector3.up).magnitude < 2.8f).ToArray())
                    Object.DestroyImmediate(tuft.gameObject);
            ClearSunflowersFromTrunks(meadow);
            BuildMeadowGrass(meadow, flowerSpot);

            // ---- The house, landed ----
            var house = BuildHouse(meadow, Vector3.zero, flying: false);
            HideEmerald(meadow, OnGround(k_EmeraldBehindTheHouse.x, k_EmeraldBehindTheHouse.y, 0.2f), 1);    // N-90: found by walking round the back, no hint of any kind
            if (house.Door != null)
            {
                house.Door.localRotation = Quaternion.identity;          // shut until she opens it
            }
            // The shut door blocks Dorothy (collider) and Toto (a carving NavMesh obstacle, off the baked
            // layers): the NavMesh is baked once with the doorway open, and opening the door just turns
            // this off.
            var doorShut = Box("DoorShut", house.Root, new Vector3(0f, 1.25f, -3f), new Vector3(1.2f, 2.2f, 0.12f), "Wood");
            doorShut.layer = k_IgnoreRaycastLayer;
            var doorObstacle = doorShut.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            doorObstacle.carving = true;
            doorObstacle.size = Vector3.one;
            var doorRenderer = house.Door != null ? house.Door.GetComponent<Renderer>() : doorShut.GetComponent<Renderer>();
            if (house.Door != null)
                StripRenderer(doorShut);
            var doorTransform = house.Door != null ? house.Door : doorShut.transform;

            var doorInside = Spot("DoorInside", house.Root, new Vector3(0f, 1f, -2.55f), UI("ui_prompt_open"), 1.6f, doorRenderer);
            var doorOutside = Spot("DoorOutside", house.Root, new Vector3(0f, 1f, -4.1f), UI("ui_prompt_lock"), 1.1f, doorRenderer);
            var doorReopen = Spot("DoorReopen", house.Root, new Vector3(0f, 1f, -4.1f), UI("ui_prompt_letout"), 1.1f, doorRenderer);
            var doorAgain = Spot("DoorAgain", house.Root, new Vector3(0f, 1f, -4.1f), UI("ui_prompt_open"), 1.1f, doorRenderer);
            var washstand = Spot("WashstandSpot", house.Root, new Vector3(3.05f, k_FloorTop + 0.9f, 0.3f), UI("ui_prompt_dress"), 1.6f, FindRenderer(house.Root, "PR_Washstand"));
            var cupboard = Spot("CupboardSpot", house.Root, new Vector3(0.3f, k_FloorTop + 1f, 2.45f), UI("ui_prompt_basket"), 1.7f, FindRenderer(house.Root, "PR_Cupboard"));
            var bread = BreadModel(house.Root, new Vector3(0.3f + 0.24f, k_FloorTop + 0.875f, 2.67f - 0.05f));

            // The silver shoes, set on the table, and the basket of bread.
            Mat("Silver", new Color(0.82f, 0.84f, 0.88f)).SetFloat("_Metallic", 0.85f);
            var shoesOnTable = Shoes("ShoesOnTable", house.Root, new Vector3(-1.75f, k_FloorTop + 0.75f, -0.25f), 30f);   // soles on the table top (1.0 m)
            var tableShoes = Spot("TableShoes", house.Root, new Vector3(-1.75f, k_FloorTop + 0.85f, -0.25f), UI("ui_prompt_shoes"), 1.7f, shoesOnTable.GetComponentInChildren<Renderer>());
            // The basket of bread (ART-126b, Tripo, SourceArt/blender/build/prop_build.py: 34 cm across, origin on
            // its base). No collider: it is picked up, and carried it would push Dorothy about.
            Mat("Basket", new Color(0.62f, 0.46f, 0.28f));
            var basket = BasketModel(house.Root, new Vector3(-1.5f, k_FloorTop + 0.78f, 0.15f));
            var basketPickup = basket.AddComponent<Interactable>();
            basketPickup.Configure(UI("ui_prompt_lift"), InteractionKind.Press, 1.6f, basket.GetComponentInChildren<Renderer>());

            // ---- Outside: three things to look at ----
            lookAround.Add(Spot("Flowers", meadow, OnGround(flowerSpot.x, flowerSpot.z, 0.4f), UI("ui_prompt_look"), 2.4f, null));
            // One small place to watch the birds from (the user, 2026-11-02: pressed from anywhere near, everyone's stands
            // followed her into the wall). She is set on its middle; far enough back that the view, behind her and looking
            // up, finds the birds on their branch above her head.
            lookAround.Add(Spot("Birds", meadow, OnGround(k_BirdWatch.x, k_BirdWatch.z, 1.2f), UI("ui_prompt_look"), 1f, null));
            lookAround.Add(Spot("Brook", meadow, OnGround(brookSpot.x, brookSpot.z, 0.3f), UI("ui_prompt_look"), 2.4f, null));

            // ---- The corner of the house: two feet in silver shoes under a block of wood ----
            Mat("Stocking", new Color(0.12f, 0.1f, 0.12f));
            var corner = new GameObject("Corner").transform;
            corner.SetParent(meadow);
            // Under the house's east wall at its southern corner (the user, 2026-10-29/30: "the house's bottom log on the
            // east side is the beam, so she lies under the house"; "the beam still stands out on its own"): the house
            // itself is what lies on her. The spot is on the feet's side.
            corner.position = new Vector3(4.6f, 0f, -2.7f);
            GameObject beam;
            Transform feet, cornerShoes;
            var feetModel = PropModel($"{k_EnvironmentArt}/SM_WitchFeetBeam.fbx");
            if (feetModel != null)
            {
                // ART-193 from Tripo: the sill beam, her legs in plain dark stockings and the silver shoes, as three
                // parts (the legs vanish, the shoes stay). Origin under the beam's middle, the feet towards -z.
                // Not solid: the house over them is.
                var placed = (GameObject)PrefabUtility.InstantiatePrefab(feetModel, corner);
                placed.name = "WitchFeetBeam";
                // The feet (its -z) point east; the legs run in under the east wall's bottom log (the shell's sill:
                // x 3.58, 0.1-0.4 m up; its south wall at z -3.15), and shins show between it and the shoes, which stand
                // 0.28 m clear of the wall (the user, 2026-11-02: they sat hard against it).
                placed.transform.SetPositionAndRotation(new Vector3(3.60f, OzLand.GroundHeight(4.05f, corner.position.z) - 0.01f, corner.position.z), Quaternion.Euler(0f, -90f, 0f));
                var skin = TripoSkin("WitchFeetBeam");
                var silver = SilverShoes();
                Transform Part(string suffix) => placed.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith(suffix));
                beam = Part("_Beam").gameObject;
                feet = Part("_Legs");
                cornerShoes = Part("_Shoes");
                foreach (var renderer in placed.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = renderer.transform == cornerShoes ? silver : skin ?? renderer.sharedMaterial;
                // The model's own beam would stand out against the wall as a separate block: the house is the beam.
                beam.SetActive(false);
                feet.name = "WitchFeet";
                cornerShoes.name = "CornerShoes";
            }
            else
            {
                beam = Box("Beam", corner, corner.position + new Vector3(0f, 0.18f, 0f), new Vector3(1.3f, 0.36f, 0.4f), "Wood");
                beam.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
                feet = new GameObject("WitchFeet").transform;
                feet.SetParent(corner, false);
                cornerShoes = new GameObject("CornerShoes").transform;
                cornerShoes.SetParent(corner, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    var leg = Box("Leg", feet, Vector3.zero, new Vector3(0.1f, 0.1f, 0.5f), "Stocking", collider: false);
                    leg.transform.SetPositionAndRotation(corner.position + new Vector3(0.25f + side * 0.1f, 0.07f, -0.45f), Quaternion.Euler(0f, 35f, 0f));
                    var shoe = Box("SilverShoe", cornerShoes, Vector3.zero, new Vector3(0.12f, 0.08f, 0.22f), "Silver", collider: false);
                    shoe.transform.SetPositionAndRotation(corner.position + new Vector3(0.42f + side * 0.1f, 0.05f, -0.68f), Quaternion.Euler(0f, 35f, 0f));
                }
            }
            var cornerSpot = corner.gameObject.AddComponent<Interactable>();
            cornerSpot.Configure(UI("ui_prompt_look"), InteractionKind.Press, 2.4f, cornerShoes.GetComponentInChildren<Renderer>());

            // ---- The Witch of the North and three Munchkins (stand-ins), waiting in the trees ----
            var treeLine = Marker("TreeLine", meadow, new Vector3(-15f, k_FigureHalfHeight, -15f));
            var witch = StoryFigure("WitchOfTheNorth", meadow, treeLine.position, 45f, new Color(0.96f, 0.96f, 0.98f), k_FigureHalfHeight, new Color(0.97f, 0.97f, 1f), "Witch/SK_WitchNorth", 1f, out var witchHat);
            // The slate she conjures: a framed school slate, hanging in the air where Ch1Director.ConjureSlate puts it
            // (the user, 2026-11-02: not in her hand). Half as big again, to read at a distance. No collider: it is magic.
            Mat("Slate", new Color(0.2f, 0.22f, 0.23f));
            Mat("SlateFrame", new Color(0.58f, 0.42f, 0.26f));
            var slate = new GameObject("Slate");
            slate.transform.SetParent(meadow);
            slate.transform.SetPositionAndRotation(witch.position + witch.forward * 0.3f - Vector3.up * 0.02f, witch.rotation * Quaternion.Euler(-20f, 0f, 0f));
            var slateFace = Box("Face", slate.transform, slate.transform.position, new Vector3(0.4f, 0.28f, 0.015f), "Slate", collider: false);
            slateFace.transform.localRotation = Quaternion.identity;
            // GPT's chalk words (ART-128, LT_ch1_slate_zh/en) on the face Dorothy sees, swapped with the language.
            var chalkZh = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MenuUi.LetteringFolder}/LT_ch1_slate_zh.png");
            var chalkEn = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MenuUi.LetteringFolder}/LT_ch1_slate_en.png");
            if (chalkZh != null || chalkEn != null)
            {
                var chalk = GameObject.CreatePrimitive(PrimitiveType.Quad);
                chalk.name = "Chalk";
                Object.DestroyImmediate(chalk.GetComponent<Collider>());
                chalk.transform.SetParent(slate.transform, false);
                // The quad shows its -Z side, so turn it to face the slate's front (+Z), a hair off the board.
                chalk.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.0085f), Quaternion.Euler(0f, 180f, 0f));
                chalk.transform.localScale = new Vector3(0.36f, 0.252f, 1f);   // 1024x720 picture at 90% of the 0.4x0.28 board
                chalk.GetComponent<Renderer>().sharedMaterial = TransparentUnlit("Chalk", chalkZh ?? chalkEn, new Color(0.93f, 0.91f, 0.87f));
                chalk.AddComponent<WorldLettering>().Configure(chalkZh, chalkEn);
            }
            foreach (var (offset, size) in new[] {
                (new Vector3(0f, 0.155f, 0f), new Vector3(0.46f, 0.03f, 0.025f)), (new Vector3(0f, -0.155f, 0f), new Vector3(0.46f, 0.03f, 0.025f)),
                (new Vector3(-0.215f, 0f, 0f), new Vector3(0.03f, 0.28f, 0.025f)), (new Vector3(0.215f, 0f, 0f), new Vector3(0.03f, 0.28f, 0.025f)) })
            {
                var rail = Box("Frame", slate.transform, slate.transform.position, size, "SlateFrame", collider: false);
                rail.transform.SetLocalPositionAndRotation(offset, Quaternion.identity);
            }
            slate.transform.localScale = Vector3.one * 1.5f;
            var munchkinBlues = new[] { new Color(0.28f, 0.42f, 0.82f), new Color(0.36f, 0.52f, 0.9f), new Color(0.22f, 0.34f, 0.7f) };
            var munchkins = new Transform[3];
            // Spread beside and behind her (her own frame: x across, z ahead), none hidden behind her.
            var munchkinStands = new[] { new Vector3(-1.3f, 0f, -0.8f), new Vector3(1.0f, 0f, -0.7f), new Vector3(1.9f, 0f, -1.3f) };
            // Each has his own face (ART-127, from ART-120c) once Tripo has made him; until then the ART-124 Munchkin.
            var munchkinModels = new[] { "Munchkin/SK_MunchkinElder", "Munchkin/SK_MunchkinMoustache", "Munchkin/SK_MunchkinThird" };
            for (int i = 0; i < 3; i++)
            {
                string model = File.Exists($"{k_CharacterArt}/{munchkinModels[i]}.fbx") ? munchkinModels[i] : "Munchkin/SK_Munchkin";
                munchkins[i] = StoryFigure("Munchkin" + (i + 1), meadow, witch.TransformPoint(munchkinStands[i]), 45f, munchkinBlues[i], k_FigureHalfHeight, munchkinBlues[i] * 0.85f, model, 0.975f + 0.025f * i, out _);
            }
            var villagers = MunchkinsAtHome(meadow, munchkinBlues);

            // ---- Dorothy beside her bed, Toto at her feet ----
            // She wakes in her Kansas frock (as at the end of the prologue) and puts on the gingham at the washstand.
            var player = BuildDorothy(new Vector3(2.1f, k_FloorTop, -1.95f), 270f, out var hand, out var glow, out var cameraTarget, CharacterArt.DorothyKansasModelPath);
            var toto = BuildToto(new Vector3(2.0f, k_FloorTop, -1.1f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");   // silver shoes on the bricks
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            var gingham = Mat("Gingham", new Color(0.62f, 0.74f, 0.92f));
            // Her Oz clothes (ART-130: gingham, pink sunbonnet, silver shoes) are a second model, hidden until she
            // dresses at the washstand; the basket hangs from a grip in that model's right hand.
            var ozBody = DorothyOzBody(player);
            if (ozBody != null)
            {
                var ozHand = ozBody.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                if (ozHand != null)
                {
                    var grip = new GameObject("BasketGrip").transform;
                    grip.SetParent(ozHand, false);
                    grip.localPosition = new Vector3(0f, 0.08f, 0.02f);
                    hand = grip;
                }
            }

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            BuildRoomZone(house.Root, rig.Look);
            rig.Camera.backgroundColor = new Color(0.62f, 0.78f, 0.95f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;        // Oz has a sky (OzLight)

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch1VolumePath, ColorGrade.KansasSaturation);    // gray until the door opens, if Kansas is gray
            OzPost(volume.sharedProfile);
            if (volume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var sunnier))
                sunnier.postExposure.Override(0.16f);
            if (volume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var glow2))
            {
                glow2.threshold.Override(1f);
                glow2.intensity.Override(0.55f);
            }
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
            var director = systems.AddComponent<Ch1Director>();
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

            Set(director, "m_House", house.Root);
            Set(director, "m_DoorLight", BuildDoorLight(house.Root));
            var sunflowerField = meadow.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Sunflowers");
            if (sunflowerField != null)
                WakeSunflowers(sunflowerField);     // after the door light: the dust shares its soft material
            BuildOzAir(meadow);
            Set(director, "m_DoorReopen", doorReopen);
            Set(director, "m_DoorAgain", doorAgain);
            Set(director, "m_Door", doorTransform);
            Set(director, "m_DoorShut", doorShut.GetComponent<Collider>());
            Set(director, "m_DoorInside", doorInside);
            // Off the middle of the doorway, at the top of the plaza, so the view past her runs down the roads (ThroughTheDoor).
            Set(director, "m_DoorReveal", Marker("DoorReveal", meadow, OnGround(k_DoorReveal.x, k_DoorReveal.z), k_DoorRevealYaw));
            Set(director, "m_DoorOutside", doorOutside);
            Set(director, "m_Washstand", washstand);
            Set(director, "m_Cupboard", cupboard);
            Set(director, "m_TableShoes", tableShoes);
            Set(director, "m_ShoesOnTable", shoesOnTable);
            Set(director, "m_BasketPickup", basketPickup);
            Set(director, "m_Basket", basket);
            Set(director, "m_Bread", bread);
            SetArray(director, "m_LookAround", lookAround.ToArray());
            Set(director, "m_Corner", cornerSpot);
            Set(director, "m_WitchFeet", feet.gameObject);
            Set(director, "m_CornerShoes", cornerShoes.gameObject);
            Set(director, "m_RoadStart", roadStart);
            Set(director, "m_Road", road);
            Set(director, "m_Witch", witch);
            witch.gameObject.AddComponent<ShortSteps>();
            Set(director, "m_Slate", slate);
            Set(director, "m_SlateSmoke", SlateSmoke(meadow));
            SetArray(director, "m_Munchkins", munchkins);
            SetArray(director, "m_Villagers", villagers);
            SetArray(director, "m_Birds", s_Birds.ToArray());
            // Where they stand when she meets them (Ch1Director.MeetTheWitch): west of her on open grass, clear of the
            // house, the plaza's rim and the tree. The figures' pivots are at half height.
            var castStands = new List<Transform>();
            for (int i = 0; i < k_CastStands.Length; i++)
            {
                var at = k_CastStands[i];
                castStands.Add(Marker(i == 0 ? "StandWitch" : i < k_CastStands.Length - 1 ? "StandMunchkin" + i : "StandToto", meadow,
                    OnGround(at.x, at.z) + Vector3.up * (i < k_CastStands.Length - 1 ? k_FigureHalfHeight : 0f)));
            }
            SetArray(director, "m_CastStands", castStands.ToArray());
            Set(director, "m_TreeLine", treeLine);
            Set(director, "m_WitchSmoke", WitchSmoke(meadow));
            Set(director, "m_DorothyBody", player.transform.Find("Body").GetComponent<Renderer>());
            Set(director, "m_GinghamDress", gingham);
            Set(director, "m_DorothyOz", ozBody);
            // Illustrations come from the ART queue (ART-121 …); until then the pages show text only.
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N1_Intro"));
            Set(director, "m_KissArt", Art("N1_KissMark"));
            // The kiss itself (ART-211, N1_Kiss.png); the kiss mark's picture stands in until GPT's arrives.
            Set(director, "m_KissCutArt", Art("N1_Kiss") ?? Art("N1_KissMark"));

            if (s_FurnitureTemplate != null)
            {
                Object.DestroyImmediate(s_FurnitureTemplate);
                s_FurnitureTemplate = null;
            }
            if (asTile)
            {
                TileExport.SaveTile(scene, 1);
                AssetDatabase.SaveAssets();
                return;
            }
            // Nothing grows or stands on a brick road (the user's rule, TEAM 9); the report is in the console.
            RoadClearance.Apply(scene);
            EditorSceneManager.SaveScene(scene, k_Ch1ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_Ch1ScenePath);
        }

        static UnityEngine.Localization.LocalizedString UI(string key) => Loc.Get(Loc.UI, key);

        // ---------------------------------------------------------------- Chapter 1 pieces

        /// <summary>
        /// "A country of marvelous beauty" on a clear bright morning, after the Little Prince game's real
        /// look (docs/REFERENCE_SAC.md B16, 2026-10-27: clear blue sky, hard shadows, saturated greens,
        /// no haze): a sun well up in the south-south-west, so stepping out of the door Dorothy looks
        /// along the lit road with crisp shadows; a procedural sky with the sun's disc; only a thin far
        /// haze; ambient light from a sky-to-ground gradient rather than one flat grey.
        /// </summary>
        static void OzLight(Light sun)
        {
            sun.intensity = 2.5f;       // the land of Oz in full sun (the user, 2026-11-02; was 2.0)
            sun.color = new Color(1f, 0.95f, 0.82f);
            sun.transform.rotation = Quaternion.Euler(44f, 28f, 0f);
            sun.shadowStrength = 1f;
            RenderSettings.sun = sun;

            const string skyPath = k_MaterialDir + "/OzSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunDisk", 2f);                  // high quality disc
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.66f, 0.86f));   // a clear blue, pale at the horizon
            sky.SetColor("_GroundColor", new Color(0.42f, 0.45f, 0.32f));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.8f, 0.8f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.38f, 0.18f);

            // A thin, slightly blue distance haze: the far trees soften, the meadow itself stays clear.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.84f, 0.9f, 0.97f);
            RenderSettings.fogDensity = 0.004f;
        }

        /// <summary>
        /// Chapter 1's post on top of the shared grade (whose saturation the story fades from gray):
        /// filmic tone mapping, a soft warm glow on bright things, cool shadows and warm highlights, and
        /// a gentle blur far off that makes the meadow read as a storybook diorama.
        /// </summary>
        static void OzPost(VolumeProfile profile)
        {
            T Add<T>(string name) where T : VolumeComponent
            {
                var component = profile.Add<T>(true);
                component.name = name;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments.postExposure.Override(0.1f);
                adjustments.contrast.Override(18f);
                adjustments.colorFilter.Override(Color.white);
            }
            Add<UnityEngine.Rendering.Universal.Tonemapping>("Tonemapping").mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
            var bloom = Add<UnityEngine.Rendering.Universal.Bloom>("Bloom");
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.97f, 0.9f));
            var split = Add<UnityEngine.Rendering.Universal.SplitToning>("SplitToning");
            split.shadows.Override(new Color(0.5f, 0.56f, 0.66f));
            split.highlights.Override(new Color(0.66f, 0.62f, 0.54f));
            split.balance.Override(0f);
            var depth = Add<UnityEngine.Rendering.Universal.DepthOfField>("DepthOfField");
            depth.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian);
            depth.gaussianStart.Override(45f);
            // Far edge pushed out and the blur halved (commander, 2026-10-28) so the sky's clouds and far landmarks read clearly; the near woods keep their depth.
            depth.gaussianEnd.Override(350f);
            depth.gaussianMaxRadius.Override(0.5f);
            depth.highQualitySampling.Override(false);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// The leaves of a stylized-pack tree in another green (Light: young and pale; Gold: late summer),
        /// a tinted copy kept beside our other graybox materials.
        /// </summary>
        static Material TintedLeaves(Material source, string tint)
        {
            string path = $"{k_MaterialDir}/{source.name}_{tint}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            var colour = tint == "Light" ? new Color(1.12f, 1.18f, 0.92f) : new Color(1.2f, 1.08f, 0.6f);
            var baseColour = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
            material.SetColor("_BaseColor", new Color(Mathf.Clamp01(baseColour.r * colour.r), Mathf.Clamp01(baseColour.g * colour.g), Mathf.Clamp01(baseColour.b * colour.b), baseColour.a));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Chapter 1's own horizon (look round two: a yellow band between the far trees). The shared sky
        /// (OzSky.mat, every chapter) stays; Chapter 1 gets a copy with a bluer, thinner atmosphere and
        /// a ground colour like the far grass, and a bluer fog, so meadow, trees and sky meet without the band.
        /// </summary>
        static void Ch1Horizon()
        {
            // A painted gradient (T_OzSkyGradient.png, made by SourceArt/blender/build/oz_sky_gradient.py): a bright azure, paler
            // and warmer down to the horizon, after ART-218 v3. The procedural sky went navy overhead, and green-yellow low down
            // as soon as it was brightened (commander, 2026-11-03). It has no sun disc; the clouds are their own objects.
            const string path = k_MaterialDir + "/OzSky_Ch1.mat";
            string gradientPath = $"{k_EnvironmentArt}/T_OzSkyGradient.png";
            if (AssetImporter.GetAtPath(gradientPath) is TextureImporter gradientImporter
                && (gradientImporter.wrapMode != TextureWrapMode.Clamp || gradientImporter.textureCompression != TextureImporterCompression.Uncompressed || gradientImporter.mipmapEnabled))
            {
                gradientImporter.wrapMode = TextureWrapMode.Clamp;
                gradientImporter.textureCompression = TextureImporterCompression.Uncompressed;
                gradientImporter.mipmapEnabled = false;
                gradientImporter.npotScale = TextureImporterNPOTScale.None;
                gradientImporter.SaveAndReimport();
            }
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.shader = Shader.Find("Skybox/Panoramic");
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(gradientPath));
            sky.SetFloat("_Mapping", 1f);       // latitude-longitude
            sky.SetFloat("_ImageType", 0f);     // the whole sphere
            sky.SetFloat("_Exposure", 1f);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.96f);
        }

        static void OzMaterials()
        {
            var ground = Mat("OzGround", new Color(0.4f, 0.6f, 0.28f));
            // GPT's meadow (ART-122), made seamless here by cross-fading it with a half-shifted copy;
            // one tile every 6 m of the 120 m ground.
            const string meadowPath = k_RoadModels + "/T_OzMeadow.png";
            if (AssetImporter.GetAtPath(meadowPath) is TextureImporter meadowImporter)
            {
                if (meadowImporter.wrapMode != TextureWrapMode.Repeat || meadowImporter.maxTextureSize != 1024)
                {
                    meadowImporter.wrapMode = TextureWrapMode.Repeat;
                    meadowImporter.maxTextureSize = 1024;
                    meadowImporter.SaveAndReimport();
                }
                ground.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(meadowPath));
                // One tile every 6 m of ground, which runs from west to east and south to north (OzLand).
                ground.SetTextureScale("_BaseMap", new Vector2((OzLand.GroundEast - OzLand.GroundWest) / 6f, (OzLand.GroundNorth - OzLand.GroundSouth) / 6f));
                ground.SetColor("_BaseColor", new Color(0.92f, 0.95f, 0.9f));
                EditorUtility.SetDirty(ground);
            }
            Mat("YellowBrick", new Color(0.93f, 0.78f, 0.3f));
            Mat("GrassPath", new Color(0.56f, 0.7f, 0.38f));
            Mat("MunchkinWall", new Color(0.42f, 0.58f, 0.9f));
            Mat("MunchkinDome", new Color(0.26f, 0.4f, 0.78f));
            // The brook: clear running water (YBR/OzWater) you see its sandy, pebbled bed through.
            var water = Mat("Brook", new Color(0.16f, 0.34f, 0.4f));
            water.shader = Shader.Find("YBR/OzWater");
            water.SetFloat("_FoamDepth", 0.035f);
            water.SetFloat("_FlowSpeed", 0.5f);
            // A bright clear stream under a blue sky (ART-136). The strong web of caustics read as cracked glass (audit, 2026-11-03).
            water.SetFloat("_Caustics", 0.13f);
            water.SetFloat("_RippleStrength", 0.55f);
            water.SetFloat("_Refraction", 0.05f);
            water.SetFloat("_Smoothness", 0.86f);
            water.SetFloat("_Streaks", 0.5f);
            water.SetVector("_Absorption", new Vector4(1.25f, 0.4f, 0.26f, 0f));
            water.SetColor("_ScatterColor", new Color(0.2f, 0.52f, 0.72f));
            water.SetColor("_SkyTint", new Color(0.85f, 0.95f, 1.1f));
            EditorUtility.SetDirty(water);
        }

        /// <summary>An invisible spot to press F on, with an optional object to light up.</summary>
        static Interactable Spot(string name, Transform parent, Vector3 position, UnityEngine.Localization.LocalizedString prompt, float radius, Renderer highlight)
        {
            var spot = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            spot.transform.SetParent(parent);
            spot.transform.position = position;
            var interactable = spot.AddComponent<Interactable>();
            interactable.Configure(prompt, InteractionKind.Press, radius, highlight);
            return interactable;
        }

        static Renderer FindRenderer(Transform root, string name) =>
            root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == name);

        /// <summary>The silver shoes' own material: the Tripo feet's picture, metallic and a little cooler.</summary>
        static Material SilverShoes()
        {
            var skin = TripoSkin("WitchFeetBeam");
            var silver = Mat("Ch1_WitchShoesSilver", new Color(1.05f, 1.1f, 1.2f));
            silver.SetTexture("_BaseMap", skin != null ? skin.GetTexture("_BaseMap") : null);
            silver.SetFloat("_Metallic", 0.55f);     // white at 0.35, dark in the shade at 0.8 (2026-10-30)
            silver.SetFloat("_Smoothness", 0.78f);
            EditorUtility.SetDirty(silver);
            return silver;
        }

        /// <summary>
        /// The pair of silver shoes Dorothy carries in and tries on: the very shoes from under the house (ART-193's
        /// _Shoes part, the user 2026-10-31: the table still had the old stand-ins), standing on their soles with
        /// their middle at <paramref name="position"/> (its y the soles' height). Boxes only while there is no model.
        /// </summary>
        static GameObject Shoes(string name, Transform parent, Vector3 position, float yaw)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // ART-194 from Tripo: the pair side by side, 22 cm long, origin between the soles, toes to +z. Silver needs
            // the metal (the art pipeline: about 0.8 metallic, 0.55 smooth); soles, heels and lining are brown in the picture.
            var pairModel = PropModel($"{k_EnvironmentArt}/SM_SilverShoes.fbx");
            if (pairModel != null)
            {
                var pair = (GameObject)PrefabUtility.InstantiatePrefab(pairModel, root.transform);
                pair.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var skin = TripoSkin("SilverShoes");
                if (skin != null)
                {
                    skin.SetFloat("_Metallic", 0.8f);
                    skin.SetFloat("_Smoothness", 0.55f);
                    EditorUtility.SetDirty(skin);
                    foreach (var renderer in pair.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = skin;
                }
                return root;
            }
            // Until then the shoes from under the house (ART-193's _Shoes part).
            var feetModel = PropModel($"{k_EnvironmentArt}/SM_WitchFeetBeam.fbx");
            if (feetModel != null)
            {
                var placed = (GameObject)PrefabUtility.InstantiatePrefab(feetModel, root.transform);
                placed.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var shoes = placed.GetComponentsInChildren<Renderer>().First(r => r.name.EndsWith("_Shoes"));
                foreach (var renderer in placed.GetComponentsInChildren<Renderer>())
                    if (renderer != shoes)
                        renderer.gameObject.SetActive(false);
                shoes.sharedMaterial = SilverShoes();
                // On the model they are on her feet as she lies, toes up: tipped flat on their soles (the pitch that
                // makes the pair lowest), then a girl's size, 24 cm long (they fit Dorothy, not the Witch).
                var vertices = shoes.GetComponent<MeshFilter>().sharedMesh.vertices;
                var toModel = Matrix4x4.TRS(shoes.transform.localPosition, shoes.transform.localRotation, shoes.transform.localScale);
                float bestPitch = 0f, lowest = float.MaxValue, length = 0.24f;
                for (float pitch = -70f; pitch <= 70f; pitch += 1f)
                {
                    var turn = Quaternion.Euler(pitch, 0f, 0f);
                    float min = float.MaxValue, max = float.MinValue, back = float.MaxValue, front = float.MinValue;
                    foreach (var v in vertices)
                    {
                        var p = turn * toModel.MultiplyPoint3x4(v);
                        min = Mathf.Min(min, p.y);
                        max = Mathf.Max(max, p.y);
                        back = Mathf.Min(back, p.z);
                        front = Mathf.Max(front, p.z);
                    }
                    if (max - min < lowest)
                    {
                        lowest = max - min;
                        bestPitch = pitch;
                        length = front - back;
                    }
                }
                placed.transform.localRotation = Quaternion.Euler(bestPitch, 0f, 0f);
                // Model units to the placed root's: its own import scale is in the prefab's local scale.
                placed.transform.localScale *= 0.24f / Mathf.Max(0.01f, length * placed.transform.localScale.z);
                var bounds = shoes.bounds;
                placed.transform.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y, position.z - bounds.center.z);
                return root;
            }
            for (int side = -1; side <= 1; side += 2)
                Box("Shoe", root.transform, Vector3.zero, new Vector3(0.1f, 0.07f, 0.22f), "Silver", collider: false)
                    .transform.localPosition = new Vector3(side * 0.07f, 0f, 0f);
            return root;
        }

        /// <summary>Chapter 1's characters (Tripo, made ready by SourceArt/blender/build/figure_build.py).</summary>
        const string k_CharacterArt = "Assets/_Project/Art/Characters";
        const string k_EnvironmentArt = "Assets/_Project/Art/Environment/Ch1";

        /// <summary>The Witch's brim centre on her model (figure_build.py prints it), where her cap pivots.</summary>
        static readonly Vector3 k_WitchHatBrim = new(0f, 1.3710f, 0f);   // figure_build prints it: 1.80 m Witch

        /// <summary>
        /// Half a story figure's height, where its root sits above the ground: the Witch and the Munchkins
        /// are about as tall as the twelve-year-old Dorothy (1.45 m; figure_build.py sizes them).
        /// </summary>
        const float k_FigureHalfHeight = 0.74f;

        /// <summary>
        /// A story figure: an unscaled root half a figure's height above the ground (the director walks,
        /// turns, bows and shrinks it), solid (a capsule collider, kinematic) and steered round by Toto's
        /// agent (a NavMesh obstacle), on the ignored layer so the NavMesh isn't baked round where it
        /// waits. Its body is the Tripo model when there is one (`model`, e.g. "Witch/SK_WitchNorth"),
        /// else a capsule with a pointed hat. `hat` is what comes off when the Witch takes her cap off.
        /// </summary>
        static Transform StoryFigure(string name, Transform parent, Vector3 position, float yaw, Color body, float halfHeight, Color hatColor, string model, float modelScale, out Transform hat)
        {
            var figure = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            figure.transform.SetParent(parent);
            figure.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var capsule = figure.AddComponent<CapsuleCollider>();
            capsule.radius = 0.28f;
            capsule.height = 2f * halfHeight;
            figure.AddComponent<Rigidbody>().isKinematic = true;
            var obstacle = figure.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule;
            obstacle.radius = 0.3f;
            obstacle.height = 2f * halfHeight;

            var asset = model != null ? FigureModel($"{k_CharacterArt}/{model}.fbx") : null;
            if (asset != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(asset, figure.transform);
                visual.name = "Visual";
                visual.transform.SetLocalPositionAndRotation(new Vector3(0f, -halfHeight, 0f), Quaternion.identity);
                visual.transform.localScale = Vector3.one * modelScale;
                ConfigureStoryFigureAnimation(figure, visual);
                var skin = FigureMaterial(model);
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = skin;
                foreach (var child in visual.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                hat = null;
                var hatAsset = model.StartsWith("Witch/") ? AssetDatabase.LoadAssetAtPath<GameObject>($"{k_CharacterArt}/Witch/SM_WitchHat.fbx") : null;
                var head = visual.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "mixamorig:Head");
                if (hatAsset != null && head != null)
                {
                    // The cap rides on her head bone from a pivot squared with her body, so the
                    // director can tip it forward off her head (RotateLocal about x).
                    hat = new GameObject("HatPivot").transform;
                    hat.SetParent(head, false);
                    hat.SetPositionAndRotation(visual.transform.TransformPoint(k_WitchHatBrim), figure.transform.rotation);
                    // Mixamo bones carry the skeleton's x0.01 import scale; the cap keeps its own size.
                    var boneScale = head.lossyScale;
                    hat.localScale = new Vector3(1f / boneScale.x, 1f / boneScale.y, 1f / boneScale.z) * modelScale;
                    var cap = (GameObject)PrefabUtility.InstantiatePrefab(hatAsset, hat);
                    cap.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    foreach (var renderer in cap.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = skin;
                    foreach (var child in cap.GetComponentsInChildren<Transform>())
                        child.gameObject.layer = k_IgnoreRaycastLayer;
                }
                return figure.transform;
            }

            var stand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            stand.name = "Visual";
            Object.DestroyImmediate(stand.GetComponent<Collider>());
            stand.layer = k_IgnoreRaycastLayer;
            stand.transform.SetParent(figure.transform, false);
            stand.transform.localScale = new Vector3(0.55f, halfHeight, 0.55f);
            stand.GetComponent<Renderer>().sharedMaterial = Mat(name, body);
            hat = new GameObject("Hat").transform;
            hat.SetParent(figure.transform, false);
            hat.localPosition = new Vector3(0f, halfHeight, 0f);
            var hatMaterial = Mat(name + "Hat", hatColor);
            var brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            brim.name = "Brim";
            Object.DestroyImmediate(brim.GetComponent<Collider>());
            brim.transform.SetParent(hat, false);
            brim.transform.localScale = new Vector3(0.82f, 0.02f, 0.82f);
            brim.GetComponent<Renderer>().sharedMaterial = hatMaterial;
            var crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            crown.name = "Crown";
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            crown.transform.SetParent(hat, false);
            crown.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            crown.transform.localScale = new Vector3(0.3f, 0.34f, 0.3f);
            crown.GetComponent<Renderer>().sharedMaterial = hatMaterial;
            return figure.transform;
        }

        /// <summary>
        /// Munchkins at home (the user, 2026-10-31: some standing outside their houses, for a few words with Dorothy):
        /// one at the meadow house and one at each of the first two farms (the chapter closes 80 m down the road,
        /// past the second), a step from the door and beside its path, never on it. F talks (Ch1Director.Villagers),
        /// as often as she likes. Solid: kinematic capsules, as every story figure. Any sunflower where one stands
        /// goes.
        /// </summary>
        static Interactable[] MunchkinsAtHome(Transform parent, Color[] blues)
        {
            var root = new GameObject("MunchkinsAtHome").transform;
            root.SetParent(parent);
            // Each house's middle and the way its door looks (the model's -z): the meadow house unturned, the farms' to the road.
            var homes = new List<(Vector2 house, Vector2 door)> { (new Vector2(-24f, 22f), Vector2.down) };
            homes.AddRange(s_Farms.Take(2).Select(f => (f.Yard, (f.RoadPoint - f.Yard).normalized)));
            // The current Munchkins (ART-127 set), never the old two-faced SK_Munchkin (the user, via the commander, 2026-10-31).
            var models = new[] { "Munchkin/SK_MunchkinMoustache", "Munchkin/SK_MunchkinElder", "Munchkin/SK_MunchkinThird" };
            var sunflowers = parent.Find("Farms/Sunflowers");
            var spots = new List<Interactable>();
            for (int i = 0; i < homes.Count; i++)
            {
                var (house, door) = homes[i];
                var side = new Vector2(-door.y, door.x) * (i % 2 == 0 ? 1f : -1f);
                var at = house + door * 3.2f + side * 1.15f;
                var look = door + side * 0.5f;
                string model = File.Exists($"{k_CharacterArt}/{models[i]}.fbx") ? models[i] : "Munchkin/SK_Munchkin";
                var figure = StoryFigure("MunchkinAtHome" + (i + 1), root, OnGround(at.x, at.y) + Vector3.up * k_FigureHalfHeight,
                    Quaternion.LookRotation(new Vector3(look.x, 0f, look.y)).eulerAngles.y, blues[i % blues.Length], k_FigureHalfHeight,
                    blues[i % blues.Length] * 0.85f, model, 0.97f + 0.03f * i, out _);
                if (sunflowers != null)
                    foreach (var flower in sunflowers.Cast<Transform>().ToList())
                        if (Vector2.Distance(new Vector2(flower.position.x, flower.position.z), at) < 0.9f)
                            Object.DestroyImmediate(flower.gameObject);
                var highlight = figure.GetComponentsInChildren<Renderer>().FirstOrDefault();
                spots.Add(Spot("Talk", figure, figure.position + Vector3.up * 0.3f, Loc.Get(Loc.Ch1, "ch1_prompt_chat"), 1.8f, highlight));
            }
            return spots.ToArray();
        }

        /// <summary>A static prop FBX from Blender (no rig, no materials of its own, no collider); null if not built.</summary>
        static GameObject PropModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                return null;
            if (importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.isReadable)
            {
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>A Tripo figure's FBX, imported as a Humanoid (Mixamo skeleton) without its own materials; null if not built.</summary>
        /// <summary>The Oz-clothes Dorothy beside her Kansas one, inactive, animated by the same controller.</summary>
        static GameObject DorothyOzBody(GameObject player)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.DorothyOzModelPath);
            if (model == null)
                return null;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
            visual.name = "BodyOz";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterArt.DorothyControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var child in visual.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = k_IgnoreRaycastLayer;
            visual.SetActive(false);
            return visual;
        }

        /// <summary>
        /// The bread on the cupboard's counter, right of the bowls, in the open hutch (N-75; SourceArt/blender/build/bread_build.py;
        /// origin on the counter). Taken with F. No collider: it sits on the cupboard, whose box stops her, and it goes away.
        /// </summary>
        static GameObject BreadModel(Transform parent, Vector3 position)
        {
            const string folder = "Assets/_Project/Art/Props";
            var model = PropModel(folder + "/SM_Bread.fbx");
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/M_Bread.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, folder + "/M_Bread.mat");
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/T_Bread.png"));
            material.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(material);
            var bread = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            bread.name = "Bread";
            bread.transform.SetPositionAndRotation(parent.TransformPoint(position), parent.rotation);
            foreach (var renderer in bread.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            return bread;
        }

        /// <summary>The Tripo basket on the shelf, or the old box if its model isn't imported.</summary>
        static GameObject BasketModel(Transform parent, Vector3 position)
        {
            const string folder = "Assets/_Project/Art/Props";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/SM_Basket.fbx");
            if (model == null)
            {
                var box = Box("Basket", parent, position + Vector3.up * 0.09f, new Vector3(0.36f, 0.18f, 0.26f), "Basket", collider: false);
                box.layer = k_IgnoreRaycastLayer;
                return box;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/M_Basket.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, folder + "/M_Basket.mat");
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/T_Basket_BaseColor.jpg"));
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            var basket = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            basket.name = "Basket";
            basket.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 20f, 0f));
            // 27 cm across, a child's bread basket (the model is 34): it hangs clear of her skirt (CarriedBasket).
            basket.transform.localScale = Vector3.one * 0.8f;
            foreach (var renderer in basket.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            foreach (var child in basket.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return basket;
        }

        static GameObject FigureModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                return null;
            if (importer.animationType != ModelImporterAnimationType.Human || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Our URP material on a figure's Tripo texture (Characters/folder/T_name_BaseColor).</summary>
        static Material FigureMaterial(string model)
        {
            string folder = model.Substring(0, model.IndexOf('/'));
            string name = model.Substring(model.IndexOf("SK_") + 3);
            var texture = AssetDatabase.FindAssets($"T_{name}_BaseColor t:Texture2D", new[] { $"{k_CharacterArt}/{folder}" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))).FirstOrDefault();
            var material = Mat($"M_{name}", Color.white);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0.2f);
            // The Witch's bells and the stars on her gown (figure_textures.py): R metallic, A smoothness.
            var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_CharacterArt}/{folder}/T_{name}_Metallic.png");
            material.SetTexture("_MetallicGlossMap", metallic);
            if (metallic != null)
            {
                if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(metallic)) is TextureImporter importer && importer.sRGBTexture)
                {
                    importer.sRGBTexture = false;
                    importer.SaveAndReimport();
                }
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness", 1f);
            }
            else
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// The meadow's rolling ground (OzLand.Height): a 120 m grid of 1 m squares, flat round the house,
        /// solid underfoot (a mesh collider, which Toto's NavMesh is baked from).
        /// </summary>
        static void BuildMeadowGround(Transform parent, bool roadSouth = false)
        {
            const int across = OzLand.GroundEast - OzLand.GroundWest, deep = OzLand.GroundNorth - OzLand.GroundSouth;
            var vertices = new Vector3[(across + 1) * (deep + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int j = 0; j <= deep; j++)
                for (int i = 0; i <= across; i++)
                {
                    float x = OzLand.GroundWest + i, z = OzLand.GroundSouth + j;
                    vertices[j * (across + 1) + i] = OnGround(x, z);
                    uvs[j * (across + 1) + i] = new Vector2((float)i / across, (float)j / deep);
                }
            var triangles = new int[across * deep * 6];
            int t = 0;
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, c = a + across + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = a + 1;
                    triangles[t++] = a + 1; triangles[t++] = c; triangles[t++] = c + 1;
                }
            var mesh = new Mesh { name = "Ch1_Ground", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;     // the camera never sinks below it
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials["OzGround"];

            if (roadSouth)
            {
                BuildRoadSouthBoundary(parent);
                return;
            }
            // Invisible ring at the meadow's edge, open where the three paths leave.
            var boundary = new GameObject("Boundary");
            boundary.transform.SetParent(parent);
            const int segments = 28;
            const float radius = 48f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var wall = new GameObject("Wall" + i);
                wall.transform.SetParent(boundary.transform);
                var inward = new Vector3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
                var at = -inward * radius;
                wall.transform.position = OnGround(at.x, at.z, 2f);
                wall.transform.rotation = Quaternion.LookRotation(inward);
                wall.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * radius / segments + 0.5f, 10f, 0.5f);
            }
        }

        /// <summary>
        /// Chapter 1's invisible walls (solid box colliders on Ignore Raycast, so the NavMesh is baked without
        /// them): round the meadow, except to the south, where a corridor follows the yellow brick road through
        /// the farms to its end. They stand outside the tree belts, so the player meets woods, not a wall.
        /// </summary>
        static void BuildRoadSouthBoundary(Transform parent)
        {
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(parent);
            const float radius = 48f, west = -25f, east = 36f, south = -182f;
            var outline = new List<Vector2>();
            // Round the meadow the long way, from the corridor's east side to its west side.
            float from = Mathf.Atan2(-Mathf.Sqrt(radius * radius - east * east), east);
            float to = Mathf.Atan2(-Mathf.Sqrt(radius * radius - west * west), west) + Mathf.PI * 2f;
            int steps = Mathf.CeilToInt((to - from) / 0.18f);
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(from, to, (float)i / steps);
                outline.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
            outline.Add(new Vector2(west, south));
            outline.Add(new Vector2(east, south));
            outline.Add(outline[0]);
            for (int i = 0; i + 1 < outline.Count; i++)
            {
                var a = outline[i];
                var b = outline[i + 1];
                float length = Vector2.Distance(a, b);
                if (length < 0.01f)
                    continue;
                var wall = new GameObject("Wall" + i) { layer = k_IgnoreRaycastLayer };
                wall.transform.SetParent(boundary);
                var middle = (a + b) / 2f;
                wall.transform.SetPositionAndRotation(OnGround(middle.x, middle.y, 2f), Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
                wall.AddComponent<BoxCollider>().size = new Vector3(0.5f, 12f, length + 0.5f);
            }
        }

        /// <summary>One of the farms south of the meadow: its yard, where it meets the road, and its wheat field.</summary>
        struct Farm
        {
            public Vector2 Yard;
            public Vector2 RoadPoint;
            public Vector2 Along;      // the road's direction there (towards the end)
            public float Side;         // +1 east of the road, -1 west
            public Rect Field;         // across the road (x, z, width, depth)
            public Rect BackField;     // behind the house
        }

        static Farm[] s_Farms = System.Array.Empty<Farm>();
        /// <summary>The songbirds in the bird tree, for the director's view while Dorothy watches them.</summary>
        static readonly List<Transform> s_Birds = new();

        static Vector2 YellowAt(Vector2 p, out Vector2 along)
        {
            float best = float.MaxValue;
            var closest = s_Yellow[0];
            along = Vector2.down;
            for (int i = 0; i + 1 < s_Yellow.Length; i++)
            {
                float d = Vector2.Distance(p, s_Yellow[i]);
                if (d < best)
                {
                    best = d;
                    closest = s_Yellow[i];
                    along = (s_Yellow[i + 1] - s_Yellow[i]).normalized;
                }
            }
            return closest;
        }

        /// <summary>Where each farm's house, fence and fields go (OzLand.FarmYards), for the countryside and the plants.</summary>
        static void PlanFarms()
        {
            s_Farms = OzLand.FarmYards.Select(yard =>
            {
                var road = YellowAt(yard, out var along);
                float side = Mathf.Sign(yard.x - road.x);
                // Wheat across the road, from just off the verge out to the tree belt, as long as the yard.
                float near = road.x - side * 4.5f, far = road.x - side * 19f;
                var field = Rect.MinMaxRect(Mathf.Min(near, far), yard.y - 9f, Mathf.Max(near, far), yard.y + 9f);
                float backNear = yard.x + side * 6f, backFar = yard.x + side * 14f;
                var back = Rect.MinMaxRect(Mathf.Min(backNear, backFar), yard.y - 7f, Mathf.Max(backNear, backFar), yard.y + 7f);
                return new Farm { Yard = yard, RoadPoint = road, Along = along, Side = side, Field = field, BackField = back };
            }).ToArray();
        }

        static bool InFarmland(Vector2 p, float margin) =>
            s_Farms.Any(f => Vector2.Distance(p, f.Yard) < 8f + margin
                || Grow(f.Field, margin).Contains(p) || Grow(f.BackField, margin).Contains(p));

        static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        /// <summary>
        /// The Munchkins' farms along the yellow brick road as in ART-120c: a round blue house in each flat yard,
        /// its door to the road, blue fences with round knobs along the verges, sunflowers taller than Dorothy
        /// along the fences, wheat across the road (BuildMeadowGrass sows it). Colliders: houses and fences are
        /// solid (a capsule each; a box per fence bay); sunflowers are not (walked past, like flowers).
        /// </summary>
        static void BuildCountryside(Transform parent)
        {
            var root = new GameObject("Farms").transform;
            root.SetParent(parent);
            var random = new System.Random(31);
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

            var fenceModel = PropModel($"{k_EnvironmentArt}/SM_FenceSection.fbx");
            var sunflowerModel = PropModel($"{k_EnvironmentArt}/SM_Sunflower.fbx");

            var fences = new GameObject("Fences").transform;
            fences.SetParent(root);
            var sunflowers = new GameObject("Sunflowers").transform;
            sunflowers.SetParent(root);

            // A run of fence along the road, `side` of it, between two distances along it; a gap where `gapAt` is.
            // Neighbouring farms' runs overlap on one side of the road: each bay is placed once.
            var bays = new HashSet<(int, float)>();
            void FenceRun(float side, float start, float end, float? gapAt)
            {
                if (fenceModel == null)
                    return;
                float run = 0f;
                for (int i = 0; i + 1 < s_Yellow.Length; i++)
                {
                    var a = s_Yellow[i];
                    var b = s_Yellow[i + 1];
                    float step = Vector2.Distance(a, b);
                    // One bay every 2 m of road, at the first sample past each 2 m mark.
                    // A bay runs 2 m on from its foot: the gate keeps the whole bay clear of 0.9 m either side of the path.
                    if (run >= start && run <= end && Mathf.Repeat(run, 2f) < step && !(gapAt.HasValue && run > gapAt.Value - 2.9f && run < gapAt.Value + 0.9f)
                        && bays.Add((i, side)))
                    {
                        var along = (b - a).normalized;
                        var across = new Vector2(-along.y, along.x);    // +x while the road runs south: the way Farm.Side counts
                        var foot = a + across * side * 3.1f;
                        var tangent = new Vector3(along.x, 0f, along.y);
                        FenceBay(fences, OnGround(foot.x, foot.y), tangent);
                    }
                    run += step;
                }
            }

            void Sunflower(Vector2 at, Vector2 face)
            {
                // Never on the bricks or their kerb (the road's half width 1.2 m, half a metre clear, the leaves).
                if (sunflowerModel == null || OzLand.DistanceToPolyline(at, s_Yellow, out _) < 2.2f)
                    return;
                var look = new Vector3(face.x, 0f, face.y) + new Vector3(Range(-0.3f, 0.3f), 0f, Range(-0.3f, 0.3f));
                PlaceBloomingSunflower(sunflowers, OnGround(at.x, at.y), look, Range(0.85f, 1.15f));
            }

            // Distance along the road to its nearest sample to p.
            float AlongTo(Vector2 p)
            {
                OzLand.DistanceToPolyline(p, s_Yellow, out float along);
                return along;
            }

            foreach (var farm in s_Farms)
            {
                // The house, door towards the road (its door faces its -z).
                var toRoad = farm.RoadPoint - farm.Yard;
                BuildMunchkinHouse(root, OnGround(farm.Yard.x, farm.Yard.y), Quaternion.LookRotation(new Vector3(-toRoad.x, 0f, -toRoad.y)).eulerAngles.y);
                float at = AlongTo(farm.Yard);
                // Fences: the house side, with a gate gap for the path; the field side, the field's length.
                FenceRun(farm.Side, at - 12f, at + 12f, at);
                FenceRun(-farm.Side, at - 9f, at + 9f, null);
                // Sunflowers behind the house-side fence, facing the road, and a clump by the door.
                for (int i = 0; i < 14; i++)
                {
                    float d = Mathf.Lerp(at - 11f, at + 11f, (i + Range(0f, 0.6f)) / 14f);
                    if (Mathf.Abs(d - at) < 2.4f)
                        continue;
                    var p = PointAlongYellow(d, out var along);
                    var across = new Vector2(-along.y, along.x);
                    Sunflower(p + across * farm.Side * Range(3.8f, 4.6f), -across * farm.Side);
                }
                for (int i = 0; i < 6; i++)
                {
                    var p = farm.Yard + toRoad.normalized * 3.4f + new Vector2(Range(-2.5f, 2.5f), Range(-2.5f, 2.5f));
                    // Either side of the path to the door, never in front of it.
                    var pathSide = new Vector2(-toRoad.normalized.y, toRoad.normalized.x);
                    if (Vector2.Distance(p, farm.Yard) > 2.9f && Mathf.Abs(Vector2.Dot(p - farm.Yard, pathSide)) > 1.4f)
                        Sunflower(p, toRoad);
                }
                // A row along the wheat field's far edge.
                for (int i = 0; i < 10; i++)
                {
                    float z = Mathf.Lerp(farm.Field.yMin, farm.Field.yMax, (i + 0.5f) / 10f);
                    float x = farm.Side > 0f ? farm.Field.xMin - 0.8f : farm.Field.xMax + 0.8f;
                    Sunflower(new Vector2(x, z), new Vector2(farm.Side, 0f));
                }
            }
        }

        /// <summary>The point on the yellow brick road `distance` metres from its start, and its direction there.</summary>
        static Vector2 PointAlongYellow(float distance, out Vector2 along)
        {
            float run = 0f;
            for (int i = 0; i + 1 < s_Yellow.Length; i++)
            {
                var a = s_Yellow[i];
                var b = s_Yellow[i + 1];
                float step = Vector2.Distance(a, b);
                if (run + step >= distance)
                {
                    along = (b - a).normalized;
                    return Vector2.Lerp(a, b, step > 0f ? (distance - run) / step : 0f);
                }
                run += step;
            }
            along = (s_Yellow[^1] - s_Yellow[^2]).normalized;
            return s_Yellow[^1];
        }

        /// <summary>
        /// A flat band along a curve, each edge vertex at height(centre, vertex) (no collider: walked on
        /// or waded through).
        /// </summary>
        static GameObject Ribbon(string name, Transform parent, Vector2[] line, float width, string material, System.Func<Vector2, Vector2, float> height)
        {
            var vertices = new Vector3[line.Length * 2];
            var uvs = new Vector2[vertices.Length];
            float run = 0f;
            for (int i = 0; i < line.Length; i++)
            {
                var forward = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var right = new Vector2(forward.y, -forward.x) * (width / 2f);
                if (i > 0)
                    run += Vector2.Distance(line[i - 1], line[i]);
                for (int side = 0; side < 2; side++)
                {
                    var p = line[i] + (side == 0 ? -right : right);
                    vertices[i * 2 + side] = new Vector3(p.x, height(line[i], p), p.y);
                    uvs[i * 2 + side] = new Vector2(side, run / width);
                }
            }
            var triangles = new int[(line.Length - 1) * 6];
            for (int i = 0, t = 0; i + 1 < line.Length; i++)
            {
                int a = i * 2;
                triangles[t++] = a; triangles[t++] = a + 2; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = a + 2; triangles[t++] = a + 3;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ribbon = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            ribbon.transform.SetParent(parent);
            ribbon.GetComponent<MeshFilter>().sharedMesh = mesh;
            ribbon.GetComponent<Renderer>().sharedMaterial = s_Materials.TryGetValue(material, out var m) ? m : Mat(material, DefaultColor(material));
            return ribbon;
        }

        // Brick colours of the Blender road modules (linear, as set there): three brick shades, mortar, kerb.
        static readonly Dictionary<string, Color[]> k_RoadPalettes = new()
        {
            // Yellow a deep gold: the warm light and the filmic grade wash paler bricks out to beige.
            ["Yellow"] = new[] { new Color(0.95f, 0.66f, 0.14f), new Color(0.88f, 0.58f, 0.12f), new Color(0.98f, 0.76f, 0.26f), new Color(0.44f, 0.38f, 0.28f), new Color(0.82f, 0.55f, 0.14f) },
            ["Red"] = new[] { new Color(0.62f, 0.25f, 0.18f), new Color(0.54f, 0.20f, 0.15f), new Color(0.70f, 0.33f, 0.23f), new Color(0.42f, 0.36f, 0.32f), new Color(0.50f, 0.22f, 0.17f) },
            // The third road is deep blue, the Munchkins' colour, like their domes (the user, 2026-10-28; it was
            // green). Its Blender module and slots are still called Green. (Linear values: .gamma below.)
            // Lifted from near navy to the royal blue of the chapter's card (ART-218 v3; audit, 2026-11-03).
            ["Blue"] = new[] { new Color(0.016f, 0.06f, 0.48f), new Color(0.011f, 0.042f, 0.37f), new Color(0.03f, 0.095f, 0.6f), new Color(0.14f, 0.15f, 0.21f), new Color(0.008f, 0.026f, 0.24f) },
        };

        static readonly string[] k_RoadSlots = { "Brick0", "Brick1", "Brick2", "Mortar", "Kerb" };

        /// <summary>The palette a Blender road material belongs to, from its name (M_Road<Kind>_<Slot>).</summary>
        static string RoadPalette(string materialName, string fallback)
        {
            foreach (var kind in new[] { "Yellow", "Red", "Green", "Blue" })
                if (materialName.StartsWith("M_Road" + kind))
                    return kind == "Green" ? "Blue" : kind;
            return fallback == "Green" ? "Blue" : fallback;
        }

        /// <summary>Our URP brick material for one palette slot (k_RoadSlots), with the fine fired-brick grain.</summary>
        static Material RoadMaterial(string palette, int slot)
        {
            RoadGrain(out var grain, out var grainNormal);
            bool mortar = k_RoadSlots[slot] == "Mortar";
            var material = Mat($"Road{palette}_{k_RoadSlots[slot]}", k_RoadPalettes[palette][slot].gamma);
            // Fired brick: a hard, faint sheen and a fine gritty grain; the mortar dull and coarse.
            material.SetFloat("_Smoothness", mortar ? 0.05f : 0.34f);
            material.SetTexture("_BaseMap", grain);
            material.SetTexture("_BumpMap", grainNormal);
            material.SetFloat("_BumpScale", mortar ? 1.2f : 0.7f);
            material.EnableKeyword("_NORMALMAP");
            // The modules' UVs are in metres; one grain tile is 40 cm.
            material.SetTextureScale("_BaseMap", Vector2.one * 2.5f);
            material.SetTextureScale("_BumpMap", Vector2.one * 2.5f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A brick road of the given kind laid along a curve (the module is bent onto it at load).</summary>
        static RoadPath BrickRoad(string kind, Transform parent, Vector2[] line, float lift)
        {
            string path = $"{k_RoadModels}/SM_Road{kind}.fbx";
            var module = RoadModule(path);
            if (module == null)
                return null;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var materials = RoadMaterials(kind, source);

            var road = new GameObject($"{kind}BrickRoad", typeof(MeshFilter), typeof(MeshRenderer));
            road.transform.SetParent(parent);
            road.GetComponent<MeshRenderer>().sharedMaterials = materials;
            var roadPath = road.AddComponent<RoadPath>();
            roadPath.Configure(line, module, 1.2f, lift);
            return roadPath;
        }

        /// <summary>Our own URP materials in a Blender road module's colours, matched to its slots by name (Brick0-2, Mortar, Kerb).</summary>
        static Material[] RoadMaterials(string kind, Material[] source)
        {
            var materials = new Material[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                string name = source[i] != null ? source[i].name : "";
                int slot = System.Array.FindIndex(k_RoadSlots, s => name.EndsWith(s));
                if (slot < 0)
                    slot = Mathf.Min(i, k_RoadSlots.Length - 1);
                materials[i] = RoadMaterial(RoadPalette(name, kind), slot);
            }
            return materials;
        }

        /// <summary>A Blender module made readable and plain (no animation, cameras or lights); null if not built yet.</summary>
        static Mesh RoadModule(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogWarning($"[YBR] Missing road module {path}: run SourceArt/blender/build/road_build.py.");
                return null;
            }
            // Readable, so RoadPath can bend it in the player.
            if (!importer.isReadable || importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                importer.isReadable = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().First();
        }

        /// <summary>
        /// The round plaza where the three roads part, after ART-136 v2 (the user, 2026-10-28: "let the three
        /// roads spiral inside the circle"): bricks laid in rings, each coloured by the band it falls in, three
        /// bands (yellow, deep blue, red) winding one and a quarter turns in to a centre stone and each opening
        /// at the rim onto its own road. Built here rather than in Blender so every brick sits on the ground under
        /// it. The roads run on under its rim and it lies just above their kerbs (PlazaJoin), so it is brick to
        /// brick all round with nothing between (the user, 2026-10-29/30). Walked on: no collider (the ground's is
        /// under it).
        /// </summary>
        const float k_PlazaJointDepth = 0.015f;

        static void BrickPlaza(Transform parent, Vector3 centre, float lift)
        {
            const float joint = 0.02f, brickHeight = 0.06f, ringWidth = 0.17f, brickLong = 0.30f;
            const float turns = 1.25f;
            var palettes = new[] { "Yellow", "Blue", "Red" };
            // Where the roads leave the rim (degrees, x towards z; k_*Bends): yellow -90, blue -10, red 190. The
            // bands part half way between them, so each road opens out of its own colour.
            const float yellowToBlue = -50f, blueToRed = 90f, redToYellow = 230f;
            var random = new System.Random(7);
            var c = new Vector2(centre.x, centre.z);
            float Ground(float x, float z) => OzLand.GroundHeight(x, z) + lift;

            // Untwisted in the outer 0.7 m, so the bands meet their roads square.
            int Band(float r, float angle)
            {
                float u = angle + 360f * turns * Mathf.Clamp01(1f - r / (k_PlazaRadius - 0.7f));
                u = Mathf.Repeat(u - (redToYellow - 360f), 360f) + redToYellow - 360f;
                return u < yellowToBlue ? 0 : u < blueToRed ? 1 : 2;
            }

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>[palettes.Length * k_RoadSlots.Length];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = new List<int>();

            void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, int submesh, bool top)
            {
                int start = vertices.Count;
                foreach (var v in new[] { a, b, d, e })
                {
                    vertices.Add(v - new Vector3(centre.x, 0f, centre.z));
                    uvs.Add(top ? new Vector2(v.x, v.z) : new Vector2(v.x + v.z, v.y));
                }
                triangles[submesh].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            Vector3 OnPlaza(float r, float a, float rise)
            {
                float x = c.x + r * Mathf.Cos(a * Mathf.Deg2Rad), z = c.y + r * Mathf.Sin(a * Mathf.Deg2Rad);
                return new Vector3(x, Ground(x, z) + rise, z);
            }

            // A block between two radii and two angles, its top on the ground (+ `rise`), `height` deep.
            void Block(float r0, float r1, float a0, float a1, float rise, float height, int submesh)
            {
                var t00 = OnPlaza(r0, a0, rise); var t01 = OnPlaza(r0, a1, rise);
                var t11 = OnPlaza(r1, a1, rise); var t10 = OnPlaza(r1, a0, rise);
                var down = Vector3.down * height;
                Quad(t00, t01, t11, t10, submesh, true);
                Quad(t10, t11, t11 + down, t10 + down, submesh, false);   // outer
                Quad(t01, t00, t00 + down, t01 + down, submesh, false);   // inner
                Quad(t00, t10, t10 + down, t00 + down, submesh, false);   // start
                Quad(t11, t01, t01 + down, t11 + down, submesh, false);   // end
            }

            // The mortar bed under it all, a little below the brick tops, following the ground.
            const int bedRings = 30, bedSegments = 240;
            for (int ring = 0; ring < bedRings; ring++)
                for (int seg = 0; seg < bedSegments; seg++)
                {
                    float a0 = 360f * seg / bedSegments, a1 = 360f * (seg + 1) / bedSegments;
                    float r0 = k_PlazaRadius * ring / bedRings, r1 = k_PlazaRadius * (ring + 1) / bedRings;
                    Quad(OnPlaza(r0, a0, -k_PlazaJointDepth), OnPlaza(r0, a1, -k_PlazaJointDepth), OnPlaza(r1, a1, -k_PlazaJointDepth), OnPlaza(r1, a0, -k_PlazaJointDepth),
                        Band((r0 + r1) / 2f, (a0 + a1) / 2f) * k_RoadSlots.Length + 3, true);
                }

            // Bricks in rings, every other ring set half a brick round.
            // Whole rings from the centre stone to the rim (about 17 cm each), so the last is no sliver.
            float inner = 0.34f, outer = k_PlazaRadius;
            int rings = Mathf.RoundToInt((outer - inner) / ringWidth);
            float pitch = (outer - inner) / rings;
            for (int ring = 0; ring < rings; ring++)
            {
                float r0 = inner + ring * pitch + joint / 2f, r1 = Mathf.Min(outer, inner + (ring + 1) * pitch) - joint / 2f, mid = (r0 + r1) / 2f;
                int count = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * mid / (brickLong + joint)));
                float step = 360f / count, gap = joint / mid * Mathf.Rad2Deg / 2f, offset = ring % 2 == 0 ? 0f : step / 2f;
                for (int i = 0; i < count; i++)
                {
                    float a0 = offset + i * step + gap, a1 = offset + (i + 1) * step - gap;
                    int band = Band(mid, (a0 + a1) / 2f);
                    double pick = random.NextDouble();
                    int shade = pick < 0.5 ? 0 : pick < 0.8 ? 1 : 2;
                    Block(r0, r1, a0, a1, (float)(random.NextDouble() - 0.5) * 0.004f, brickHeight, band * k_RoadSlots.Length + shade);
                }
            }
            // The centre stone.
            Block(0f, inner - joint, 0f, 360f, 0.03f, brickHeight, 4);     // standing a little proud: the roads' ends meet under it


            var mesh = new Mesh { name = "Ch1_SpiralPlaza", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var plaza = new GameObject("SpiralBrickPlaza", typeof(MeshFilter), typeof(MeshRenderer));
            plaza.transform.SetParent(parent);
            plaza.transform.position = new Vector3(centre.x, 0f, centre.z);
            plaza.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[triangles.Length];
            for (int band = 0; band < palettes.Length; band++)
                for (int slot = 0; slot < k_RoadSlots.Length; slot++)
                    materials[band * k_RoadSlots.Length + slot] = RoadMaterial(palettes[band], slot);
            plaza.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        /// <summary>
        /// The meadow's dense grass and wildflowers (GrassField + the OzGrass shader, after the Little Prince
        /// game's grass): the atlas is drawn by SourceArt/tools/grass_atlas.py. Kept off the roads, the
        /// plaza, the brook and the houses; thickest round the house, with a flower bank where
        /// Dorothy looks at the flowers.
        /// </summary>
        static void BuildMeadowGrass(Transform parent, Vector3 flowerSpot)
        {
            const string atlasPath = k_RoadModels + "/T_OzGrassAtlas.png";
            if (AssetImporter.GetAtPath(atlasPath) is not TextureImporter importer)
            {
                Debug.LogWarning($"[YBR] Missing {atlasPath}: run SourceArt/tools/grass_atlas.py.");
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
            const string materialPath = k_MaterialDir + "/OzGrass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("YBR/OzGrass"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = Shader.Find("YBR/OzGrass");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            var field = new GameObject("Grass").AddComponent<GrassField>();
            field.transform.SetParent(parent);
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            field.Configure(material,
                new[] { Lane(s_Yellow, 1.3f), Lane(s_Red, 1.3f), Lane(s_Green, 1.3f), Lane(OzLand.Brook, 1.5f) },
                // The last: where the camera comes down behind her as she watches the birds; a flower in the lens crossed the picture.
                new[] { new Vector3(k_RoadStart.x, k_RoadStart.z, k_PlazaRadius - 0.1f), new Vector3(-24f, 22f, 2.6f), new Vector3(3.9f, -2.7f, 0.9f), new Vector3(6.7f, -10.1f, 1.5f) },
                new[] { new Rect(-4.6f, -4.2f, 9.2f, 8.4f) },
                new[] { new Vector3(flowerSpot.x, flowerSpot.z, 4.5f), new Vector3(12f, 6f, 4f), new Vector3(-14f, -20f, 5f) });

            // The same meadow grass along the road south, through the farms (not in the yards or the fields).
            var yards = s_Farms.Select(f => new Vector3(f.Yard.x, f.Yard.y, 7f)).ToArray();
            var fields = s_Farms.SelectMany(f => new[] { f.Field, f.BackField }).ToArray();
            var south = new GameObject("GrassSouth").AddComponent<GrassField>();
            south.transform.SetParent(parent);
            south.Shape(new Vector2(5f, -118f), 34f, 78f, 7f, 3f, null, 0.12f, 0.05f, 22);
            south.Configure(material, new[] { Lane(s_Yellow, 1.3f) }, yards, fields,
                new[] { new Vector3(-14f, -78f, 4f), new Vector3(22f, -128f, 4f), new Vector3(-12f, -160f, 4f) });

            // Wheat, ripe gold (SourceArt/tools/wheat_atlas.py), in each farm's fields; about twice grass height.
            var wheat = OzWheatMaterial();
            if (wheat != null)
            {
                var wheatField = new GameObject("Wheat").AddComponent<GrassField>();
                wheatField.transform.SetParent(parent);
                wheatField.Shape(new Vector2(5f, -110f), 90f, 95f, 11f, 11f, fields, 0f, 0f, 23);
                wheatField.ScaleTufts(2f);
                wheatField.Configure(wheat, new[] { Lane(s_Yellow, 2.4f) }, yards, System.Array.Empty<Rect>(), System.Array.Empty<Vector3>());
            }
        }

        /// <summary>
        /// The grain laid over every road's colours: a pale speckled albedo and its normal map, both
        /// tiling, made here once (deterministic noise) and kept beside the road modules.
        /// </summary>
        static void RoadGrain(out Texture2D albedo, out Texture2D normal)
        {
            string albedoPath = $"{k_RoadModels}/T_RoadGrain.png", normalPath = $"{k_RoadModels}/T_RoadGrain_N.png";
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (albedo != null && normal != null)
                return;

            const int size = 256;
            var random = new System.Random(5);
            // Tiling value noise: a lattice of random values that wraps at the edge, smoothly blended.
            float[] Lattice(int n)
            {
                var values = new float[n * n];
                for (int k = 0; k < values.Length; k++)
                    values[k] = (float)random.NextDouble();
                return values;
            }
            float Noise(float[] lattice, int n, float u, float v)
            {
                float x = u * n, y = v * n;
                int x0 = (int)x, y0 = (int)y;
                float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
                float L(int i, int j) => lattice[(j % n) * n + i % n];
                return Mathf.Lerp(Mathf.Lerp(L(x0, y0), L(x0 + 1, y0), fx), Mathf.Lerp(L(x0, y0 + 1), L(x0 + 1, y0 + 1), fx), fy);
            }
            var octaves = new[] { (n: 6, w: 0.45f), (n: 24, w: 0.3f), (n: 64, w: 0.25f) };
            var lattices = octaves.Select(o => Lattice(o.n)).ToArray();
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float h = 0f;
                    for (int o = 0; o < octaves.Length; o++)
                        h += octaves[o].w * Noise(lattices[o], octaves[o].n, (float)x / size, (float)y / size);
                    height[y * size + x] = h;
                }
            // Little pits, as in fired clay.
            for (int k = 0; k < 140; k++)
            {
                int cx = random.Next(size), cy = random.Next(size);
                float r = 1f + (float)random.NextDouble() * 1.8f;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < r)
                            height[((cy + dy + size) % size) * size + (cx + dx + size) % size] -= 0.35f * (1f - d / r);
                    }
            }

            var albedoPixels = new Color32[size * size];
            var normalPixels = new Color32[size * size];
            float H(int x, int y) => height[((y + size) % size) * size + (x + size) % size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float h = H(x, y);
                    byte a = (byte)(255f * Mathf.Clamp01(0.8f + 0.25f * h));
                    albedoPixels[y * size + x] = new Color32(a, a, a, 255);
                    var n = new Vector3((H(x - 1, y) - H(x + 1, y)) * 4f, (H(x, y - 1) - H(x, y + 1)) * 4f, 1f).normalized;
                    normalPixels[y * size + x] = new Color32((byte)(127.5f + 127.5f * n.x), (byte)(127.5f + 127.5f * n.y), (byte)(127.5f + 127.5f * n.z), 255);
                }
            void Save(string path, Color32[] pixels, bool isNormal)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.SetPixels32(pixels);
                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.maxTextureSize = size;
                importer.SaveAndReimport();
            }
            Save(albedoPath, albedoPixels, false);
            Save(normalPath, normalPixels, true);
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        }

        static void BuildPaths(Transform parent, out Transform roadStart, out RoadPath yellow)
        {
            var paths = new GameObject("Paths").transform;
            paths.SetParent(parent);
            // Three roads leave the plaza and wind over the hills; the house stands in open grass, with no
            // path of its own down to the plaza (user's call, 2026-10-27).
            // Brick tops this high above the ground; the mortar between them lies 3 cm lower and must stay
            // above it. Each road leaves the spiral plaza straight out from its centre.
            var blue = BrickRoad("Green", paths, s_Green, 0.055f);     // deep blue now (k_RoadPalettes); the module is still Green
            if (blue != null)
                blue.name = "BlueBrickRoad";
            BrickRoad("Red", paths, s_Red, 0.055f);
            yellow = BrickRoad("Yellow", paths, s_Yellow, 0.055f);
            BrickPlaza(paths, k_RoadStart, PlazaJoin.PlazaLift(0.055f));     // on the roads' ends, above their kerbs
            roadStart = Marker("RoadStart", paths, OnGround(k_RoadStart.x, k_RoadStart.z));
        }

        static void BuildBrook(Transform parent, out Vector3 spot)
        {
            // A little brook winding past east of the house, sunk in its channel (OzLand cuts it 0.65 m deep).
            // The water stands OzLand.BrookWater over the bed, well below the meadow, so Dorothy wades in it
            // up to her shins; the sheet is wider than the stream, so its edges dip under the banks and the
            // shore follows the ground, with foam where it meets it (YBR/OzWater). Colliders: the water
            // none (walked through); the banks and bed are the ground mesh's own.
            var brook = new GameObject("Brook").transform;
            brook.SetParent(parent);
            var line = OzLand.CatmullRom(OzLand.BrookBends, 0.5f).ToArray();
            Ribbon("Water", brook, line, 3.0f, "Brook", (centre, _) => OzLand.Height(centre.x, centre.y) + OzLand.BrookWater);
            spot = new Vector3(OzLand.BrookBends[2].x, 0f, OzLand.BrookBends[2].y);
            // The water's voice (AUD-002 AMB-11): two looping 3D sources along the stream, heard from a few
            // metres and gone by twenty; AmbientLoop keeps them at the player's SFX level.
            var brookLoop = AudioArt.Clip("AMB-11");
            if (brookLoop != null)
            {
                var quarter = line[line.Length / 5];
                foreach (var at in new[] { spot, new Vector3(quarter.x, 0f, quarter.y) })
                {
                    var voice = new GameObject("BrookSound");
                    voice.transform.SetParent(brook);
                    voice.transform.position = OnGround(at.x, at.z) + Vector3.up * 0.3f;
                    var source = voice.AddComponent<AudioSource>();
                    source.clip = brookLoop;
                    source.loop = true;
                    source.playOnAwake = false;
                    source.spatialBlend = 1f;
                    source.rolloffMode = AudioRolloffMode.Logarithmic;
                    source.minDistance = 2.5f;
                    source.maxDistance = 20f;
                    source.dopplerLevel = 0f;
                    voice.AddComponent<AmbientLoop>().Configure(0.8f);
                }
            }

            // Pebbles in the shallows and along both banks, more on the outside of the bends; small and
            // stepped over, so not solid.
            var stones = new GameObject("BrookStones").transform;
            stones.SetParent(brook);
            var random = new System.Random(11);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 2; i < line.Length - 2; i += 2)
            {
                var forward = (line[i + 1] - line[i - 1]).normalized;
                var right = new Vector2(forward.y, -forward.x);
                for (int k = 0; k < 2; k++)
                {
                    if (random.NextDouble() < 0.35)
                        continue;
                    // Mostly at the water's edge (about 1.3 m out) and up the bank, now and then one out in
                    // the stream.
                    float side = random.NextDouble() < 0.5 ? -1f : 1f;
                    float offset = random.NextDouble() < 0.15 ? Range(0f, 0.7f) : Range(1.0f, 1.7f);
                    var p = line[i] + right * side * offset + forward * Range(-0.25f, 0.25f);
                    var asset = NatureArt.Model(NatureArt.Stones[random.Next(NatureArt.Stones.Length)]);
                    if (asset == null)
                        continue;
                    var stone = (GameObject)PrefabUtility.InstantiatePrefab(asset, stones);
                    stone.transform.SetPositionAndRotation(new Vector3(p.x, OzLand.GroundHeight(p.x, p.y) - 0.02f, p.y),
                        Quaternion.Euler(Range(-8f, 8f), Range(0f, 360f), Range(-8f, 8f)));
                    stone.transform.localScale = Vector3.one * Range(0.35f, 0.75f);
                    foreach (var collider in stone.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(collider);
                }
            }

            // Mossy boulders at the water's edge and a few out in it, where the foam gathers round them, with ferns on the
            // banks (ART-136: a stream among rocks, not a stripe in a lawn). Boulders solid; ferns not. Clear of where she looks.
            var rocks = new GameObject("BrookRocks").transform;
            rocks.SetParent(brook);
            var rockModel = ForestUndergrowthArt.Model(ForestUndergrowthArt.Rock);
            var dress = new System.Random(31);
            float Dress(float a, float b) => a + (float)dress.NextDouble() * (b - a);
            var lookAt = new Vector2(spot.x, spot.z);
            for (int i = 3; i < line.Length - 2 && rockModel != null; i++)
            {
                var forward = (line[i + 1] - line[i - 1]).normalized;
                var right = new Vector2(forward.y, -forward.x);
                float side = dress.NextDouble() < 0.5 ? -1f : 1f;
                bool inTheWater = dress.NextDouble() < 0.22;
                if (dress.NextDouble() < 0.72)
                {
                    var p = line[i] + right * side * (inTheWater ? Dress(0.1f, 0.75f) : Dress(1.05f, 1.6f));
                    if (Vector2.Distance(p, lookAt) > 1.6f && OzLand.DistanceToPolyline(p, s_Green, out _) > 1.8f && OzLand.DistanceToPolyline(p, s_Yellow, out _) > 1.8f && OzLand.DistanceToPolyline(p, s_Red, out _) > 1.8f)
                    {
                        var rock = (GameObject)PrefabUtility.InstantiatePrefab(rockModel, rocks);
                        rock.transform.SetPositionAndRotation(new Vector3(p.x, OzLand.GroundHeight(p.x, p.y) - 0.06f, p.y), Quaternion.Euler(Dress(-10f, 10f), Dress(0f, 360f), Dress(-10f, 10f)));
                        FitTo(rock, inTheWater ? Dress(0.38f, 0.6f) : Dress(0.45f, 1.05f));
                        AddBoundsCapsule(rock, 0.8f);
                    }
                }
                if (dress.NextDouble() < 0.8)
                {
                    var p = line[i] - right * side * Dress(1.55f, 2.3f) + forward * Dress(-0.4f, 0.4f);
                    if (Vector2.Distance(p, lookAt) > 1.4f && OzLand.DistanceToPolyline(p, s_Green, out _) > 1.6f && OzLand.DistanceToPolyline(p, s_Yellow, out _) > 1.6f && OzLand.DistanceToPolyline(p, s_Red, out _) > 1.6f)
                    {
                        var plant = ForestUndergrowthArt.Model(ForestUndergrowthArt.Ferns[dress.Next(ForestUndergrowthArt.Ferns.Length)]);
                        if (plant != null)
                        {
                            var fern = (GameObject)PrefabUtility.InstantiatePrefab(plant, rocks);
                            fern.transform.SetPositionAndRotation(OnGround(p.x, p.y), Quaternion.Euler(0f, Dress(0f, 360f), 0f));
                            FitTo(fern, Dress(0.55f, 0.95f));
                            foreach (var collider in fern.GetComponentsInChildren<Collider>())
                                Object.DestroyImmediate(collider);
                        }
                    }
                }
            }
        }

        /// <summary>Scales a model so its longest side is this many metres, whatever size it came in.</summary>
        static void FitTo(GameObject model, float metres)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;
            var box = renderers[0].bounds;
            foreach (var r in renderers)
                box.Encapsulate(r.bounds);
            float longest = Mathf.Max(box.size.x, box.size.y, box.size.z);
            if (longest > 0.001f)
                model.transform.localScale *= metres / longest;
        }

        // Munchkin house colours (sRGB, from ART-125: sky-blue wall, cobalt dome), matched to the Blender
        // model's slots by name. Strong, since the warm light and the filmic grade pale them.
        static readonly Dictionary<string, Color> k_MunchkinHouseColours = new()
        {
            ["M_MunchkinWall"] = new Color(0.45f, 0.66f, 0.92f),
            ["M_MunchkinTrim"] = new Color(0.58f, 0.76f, 0.96f),
            ["M_MunchkinDome"] = new Color(0.08f, 0.24f, 0.78f),
            ["M_MunchkinDoor"] = new Color(0.14f, 0.34f, 0.70f),
            ["M_WindowFrame"] = new Color(0.42f, 0.29f, 0.18f),
            ["M_WindowGlow"] = new Color(1.00f, 0.74f, 0.38f),
            ["M_Brass"] = new Color(0.78f, 0.58f, 0.22f),
            ["M_Stone"] = new Color(0.74f, 0.70f, 0.62f),
        };

        /// <summary>
        /// One 2 m bay of the Munchkins' blue fence (SM_FenceSection, origin at its left post's foot, running
        /// along +x), its run along `along`. Solid: one box over the bay. Null if the model isn't imported.
        /// Shared with Chapter 2.
        /// </summary>
        static GameObject FenceBay(Transform parent, Vector3 foot, Vector3 along)
        {
            var model = PropModel($"{k_EnvironmentArt}/SM_FenceSection.fbx");
            if (model == null)
                return null;
            var material = TripoSkin("FenceSection") ?? Mat("FenceBlue", new Color(0.22f, 0.4f, 0.82f));
            var bay = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            // Tipped along its run so the far post stands on the ground too (on the farm slopes a level bay
            // left one end up to 0.6 m in the air or under the grass).
            var facing = Vector3.Cross(along, Vector3.up);
            var end = foot + along.normalized * 2f;
            float rise = OzLand.GroundHeight(end.x, end.z) - foot.y;
            var slope = Quaternion.AngleAxis(Mathf.Atan2(rise, 2f) * Mathf.Rad2Deg, facing.normalized);
            bay.transform.SetPositionAndRotation(foot, slope * Quaternion.LookRotation(facing, Vector3.up));
            foreach (var r in bay.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = material;
            // Matched to the Tripo bay (ART-144: 2 m long, 0.94 m high, round knobs on the posts).
            var solid = bay.AddComponent<BoxCollider>();
            solid.center = new Vector3(1f, 0.48f, 0.05f);
            solid.size = new Vector3(2f, 0.96f, 0.22f);
            return bay;
        }

        /// <summary>
        /// A sunflower (SM_Sunflower, origin at the stem's foot, head facing +z) turned to `look`. Walked
        /// through: no collider. Null if the model isn't imported. Shared with Chapter 2.
        /// </summary>
        static GameObject PlaceSunflower(Transform parent, Vector3 ground, Vector3 look, float scale)
        {
            var model = PropModel($"{k_EnvironmentArt}/SM_Sunflower.fbx");
            if (model == null)
                return null;
            var skin = TripoSkin("Sunflower");
            // SM_Sunflower's slots, in the order countryside_build.py made them: stem and leaves, seed disc, petals.
            var slots = skin != null ? null : new[]
            {
                Mat("SunflowerStem", new Color(0.3f, 0.52f, 0.18f)), Mat("SunflowerDisc", new Color(0.3f, 0.17f, 0.07f)),
                Mat("SunflowerPetal", new Color(1f, 0.78f, 0.1f)),
            };
            var flower = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            flower.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(look));
            flower.transform.localScale = Vector3.one * scale;
            foreach (var r in flower.GetComponentsInChildren<Renderer>())
                if (skin != null)
                    r.sharedMaterial = skin;
                else
                    r.sharedMaterials = slots;
            return flower;
        }

        /// <summary>
        /// Chapter 1's sunflower: PlaceSunflower's, cut into a stem and a head with a bud shape (sunflower_bloom.py) for
        /// SunflowerField to open and turn. Walked through: no collider. Chapter 2's stay as they are.
        /// </summary>
        static GameObject PlaceBloomingSunflower(Transform parent, Vector3 ground, Vector3 look, float scale)
        {
            string path = $"{k_EnvironmentArt}/SM_SunflowerBloom.fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter importer && (!importer.importBlendShapes || importer.importBlendShapeNormals != ModelImporterNormals.Calculate))
            {
                importer.importBlendShapes = true;
                importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
                importer.SaveAndReimport();
            }
            var model = PropModel(path);
            if (model == null)
                return PlaceSunflower(parent, ground, look, scale);
            var flower = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            flower.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(look));
            flower.transform.localScale = Vector3.one * scale;
            var skin = TripoSkin("Sunflower");
            foreach (var r in flower.GetComponentsInChildren<Renderer>())
                if (skin != null)
                    r.sharedMaterial = skin;
            return flower;
        }

        /// <summary>The field's life: gold dust thrown up as a flower opens, and the SunflowerField itself.</summary>
        static void WakeSunflowers(Transform sunflowers)
        {
            var go = new GameObject("Pollen");
            go.transform.SetParent(sunflowers, false);
            var pollen = go.AddComponent<ParticleSystem>();
            pollen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = pollen.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.04f);
            main.startColor = new Color(1f, 0.86f, 0.45f, 0.9f);
            main.gravityModifier = -0.012f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = pollen.emission;
            emission.enabled = false;
            var shape = pollen.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;
            var colour = pollen.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch1_DoorLight.mat");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var field = sunflowers.gameObject.AddComponent<SunflowerField>();
            Set(field, "m_Pollen", pollen);
        }

        /// <summary>The birds' tree (CC0, Quaternius Textured LowPoly Trees), where it stands and where she watches it from.</summary>
        const string k_BirdTreeModel = "Assets/_Project/Art/ThirdParty/Quaternius_TexturedTrees/Models/Tree_6.fbx";
        const float k_Ch1SunYaw = 120f;

        static readonly Vector3 k_DoorReveal = new(-0.25f, 0f, -7.4f);
        const float k_DoorRevealYaw = 186f;

        static readonly Vector3 k_BirdTreeAt = new(11f, 0f, -3.5f);
        static readonly Vector3 k_BirdWatch = new(8f, 0f, -9f);

        /// <summary>Chapter 1's hidden emerald, behind Dorothy's house (x, z).</summary>
        static readonly Vector2 k_EmeraldBehindTheHouse = new(2.4f, 4.3f);

        /// <summary>How high the limb the birds stand on is (m): above the far treetops from where she stands, so they have the sky behind them.</summary>
        const float k_BirdLimbHeight = 4f;
        const float k_BirdScale = 2.6f;

        /// <summary>The Witch, the three Munchkins, Toto, when she meets them (x, z).</summary>
        static readonly Vector3[] k_CastStands =
        {
            // A half ring open towards her, nobody behind anybody from where the view arrives (MeetTheWitch).
            new(5.25f, 0f, -8.5f), new(5.2f, 0f, -10.5f), new(6.1f, 0f, -5.7f), new(7.9f, 0f, -5.1f), new(9.1f, 0f, -9.6f),
        };

        /// <summary>
        /// Plants the birds' tree: its longest level limb (from its bark, 30-72% of its height) found, scaled to
        /// k_BirdLimbHeight, turned to run across the view from k_BirdWatch and a little towards it, roots in the ground, a
        /// solid trunk. <paramref name="perches"/> are three points on top of that limb, read from the bark: followed in from
        /// the limb's tip, 0.3, 0.92 and 1.42 m back along it (clear of the twig and the fork). <paramref name="barkTop"/> gives the top of the bark at a point near a height. Beyond its first LOD it is an opaque shell, so no leaf cards flicker.
        /// </summary>
        /// <summary>Tree_Leaves' mean colour times this is the forest leaves' mean; bird_tree_far.py bakes the shell's green the same way.</summary>
        static readonly Color k_BirdLeafTint = new(0.73f, 0.68f, 0.44f);

        static Material BirdTreeTint(Material source, string name, Color tint)
        {
            string path = $"{k_MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(source);
            material.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BirdTree(Transform parent, out Vector3[] perches, out System.Func<Vector3, float?> barkTop)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(k_BirdTreeModel);
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            tree.name = "BirdTree";
            tree.transform.position = Vector3.zero;
            var filter = tree.GetComponentInChildren<MeshFilter>();
            var renderer = filter.GetComponent<Renderer>();
            var mesh = filter.sharedMesh;
            // Its pack's leaves are much paler than the forest's and its trunk stands in the big crown's shadow, so the crown
            // read as white and the trunk as black (commander, 2026-11-03): its own tinted copies, the pack's stay as they are.
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m.name.Contains("Bark")
                ? BirdTreeTint(m, "Ch1_BirdTreeBark", new Color(1.55f, 1.45f, 1.3f))
                : BirdTreeTint(m, "Ch1_BirdTreeLeaves", k_BirdLeafTint)).ToArray();
            int barkSlot = System.Array.FindIndex(renderer.sharedMaterials, m => m.name.Contains("Bark"));
            var bark = mesh.GetIndices(barkSlot);
            var verts = mesh.vertices;
            Vector3[] World() => verts.Select(filter.transform.TransformPoint).ToArray();
            static Vector3 Mean(Vector3[] points) => points.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, points.Length);

            var world = World();
            var barkPoints = bark.Distinct().Select(i => world[i]).ToArray();
            float floor = world.Min(v => v.y), height = world.Max(v => v.y) - floor;
            var axis = Mean(barkPoints.Where(v => v.y < floor + height * 0.1f).ToArray());
            float best = -1f, limbAngle = 0f, limbHeight = height / 2f;
            for (float angle = 0f; angle < 360f; angle += 15f)
            {
                var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var limb = barkPoints.Where(v =>
                {
                    var flat = new Vector3(v.x - axis.x, 0f, v.z - axis.z);
                    return flat.magnitude > height * 0.08f && v.y > floor + height * 0.3f && v.y < floor + height * 0.72f && Vector3.Angle(flat, direction) < 10f;
                }).ToArray();
                if (limb.Length < 8)
                    continue;
                float score = limb.Max(v => new Vector2(v.x - axis.x, v.z - axis.z).magnitude) / height - (limb.Max(v => v.y) - limb.Min(v => v.y)) / height * 0.6f;
                if (score > best)
                {
                    best = score;
                    limbAngle = angle;
                    limbHeight = limb.Average(v => v.y) - floor;
                }
            }
            tree.transform.localScale *= k_BirdLimbHeight / limbHeight;
            var towardsWatch = Vector3.ProjectOnPlane(k_BirdWatch - k_BirdTreeAt, Vector3.up).normalized;
            var wanted = (new Vector3(towardsWatch.z, 0f, -towardsWatch.x) + towardsWatch * 1.2f).normalized;   // to her left and towards her: its outer end, which curves away, then runs square across her view
            tree.transform.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(wanted).eulerAngles.y - limbAngle, 0f) * tree.transform.rotation;
            world = World();
            floor = world.Min(v => v.y);
            var foot = Mean(world.Where(v => v.y < floor + 0.8f).ToArray());
            float ground = OzLand.GroundHeight(k_BirdTreeAt.x, k_BirdTreeAt.z);
            tree.transform.position += new Vector3(k_BirdTreeAt.x - foot.x, ground - floor - 0.05f, k_BirdTreeAt.z - foot.z);

            world = World();
            barkPoints = bark.Distinct().Select(i => world[i]).ToArray();
            var trunkAt = new Vector3(k_BirdTreeAt.x, 0f, k_BirdTreeAt.z);
            float Reach(Vector3 v) => new Vector2(v.x - trunkAt.x, v.z - trunkAt.z).magnitude;
            float limbUp = ground + k_BirdLimbHeight;
            var outer = barkPoints.Where(v => Mathf.Abs(v.y - limbUp) < 1.6f && Vector3.Angle(new Vector3(v.x - trunkAt.x, 0f, v.z - trunkAt.z), wanted) < 25f).ToArray();
            var tip = outer.OrderByDescending(Reach).First();
            float length = Reach(tip);
            var centres = new List<Vector3>();
            var along = tip;
            for (float r = length - 0.05f; r > length * 0.2f; r -= 0.1f)
            {
                var previous = along;
                var slice = barkPoints.Where(v => Mathf.Abs(Reach(v) - r) < 0.14f && (v - previous).magnitude < 0.55f).ToArray();
                if (slice.Length == 0)
                    continue;
                along = Mean(slice);
                centres.Add(along);
            }
            float? TopOfBark(Vector3 near)
            {
                float? top = null;
                for (int i = 0; i + 2 < bark.Length; i += 3)
                {
                    Vector3 a = world[bark[i]], b = world[bark[i + 1]], c = world[bark[i + 2]];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-7f)
                        continue;
                    float u = ((b.z - c.z) * (near.x - c.x) + (c.x - b.x) * (near.z - c.z)) / d;
                    float v = ((c.z - a.z) * (near.x - c.x) + (a.x - c.x) * (near.z - c.z)) / d;
                    if (u < 0f || v < 0f || u + v > 1f)
                        continue;
                    // The highest bark just round this height (not a branch overhead).
                    float y = u * a.y + v * b.y + (1f - u - v) * c.y;
                    if (y > near.y - 0.3f && y < near.y + 0.15f && (top == null || y > top))
                        top = y;
                }
                return top;
            }
            barkTop = TopOfBark;
            perches = new[] { 0.3f, 0.92f, 1.42f }.Select(back =>
            {
                var centre = centres[centres.Count - 1];
                float walked = 0f;
                for (int i = 1; i < centres.Count; i++)
                {
                    walked += (centres[i] - centres[i - 1]).magnitude;
                    if (walked >= back)
                    {
                        centre = centres[i];
                        break;
                    }
                }
                return new Vector3(centre.x, TopOfBark(centre + Vector3.up * 0.1f) ?? centre.y, centre.z);
            }).ToArray();

            // Solid: the trunk (its own width, from the first ring of bark above the roots: it is low-poly). The crown is walked under.
            float ring = barkPoints.Where(v => v.y > ground + 0.5f).Min(v => v.y);
            var chest = barkPoints.Where(v => v.y < ring + 0.3f && v.y > ground + 0.5f).ToArray();
            var middle = Mean(chest);
            var trunkGo = new GameObject("Trunk");
            trunkGo.transform.SetParent(tree.transform, false);
            trunkGo.transform.SetPositionAndRotation(new Vector3(middle.x, ground, middle.z), Quaternion.identity);
            var lossy = tree.transform.lossyScale;
            trunkGo.transform.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
            var trunk = trunkGo.AddComponent<CapsuleCollider>();
            trunk.radius = chest.Max(v => new Vector2(v.x - middle.x, v.z - middle.z).magnitude);
            trunk.height = 3f;
            trunk.center = new Vector3(0f, 1.5f, 0f);
            return tree;
        }

        /// <summary>
        /// Past about 47 m the birds' tree is its own opaque shell (SourceArt/blender/build/bird_tree_far.py: about 600 and 110
        /// triangles, baked from it), so its alpha leaf cards never flicker in the distance (the user: "don't let those trees
        /// flicker any more"). Up close the cards are big and clean. The birds go with the near model.
        /// </summary>
        static void BirdTreeFar(GameObject tree, Renderer model, Renderer[] birds, float ground)
        {
            var asset = PropModel($"{k_EnvironmentArt}/SM_BirdTreeFar.fbx");
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(k_BirdTreeModel);
            var far = (GameObject)PrefabUtility.InstantiatePrefab(asset, tree.transform.parent);
            far.name = "BirdTreeFar";
            // Turned as the tree was.
            far.transform.rotation = tree.transform.rotation * Quaternion.Inverse(modelAsset.transform.rotation) * far.transform.rotation;
            Renderer Shell(int level)
            {
                var shell = far.GetComponentsInChildren<Renderer>().First(r => r.name.EndsWith($"_LOD{level}"));
                var material = Mat($"Ch1_BirdTreeFar_{level}", Color.white);
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_EnvironmentArt}/T_BirdTreeFar_Far{level}.png"));
                material.SetFloat("_Smoothness", 0.15f);
                EditorUtility.SetDirty(material);
                shell.sharedMaterial = material;
                return shell;
            }
            var shell1 = Shell(1);
            var shell2 = Shell(2);
            shell2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            far.transform.localScale *= model.bounds.size.y / shell1.bounds.size.y;
            far.transform.position += new Vector3(model.bounds.center.x - shell1.bounds.center.x, ground - shell1.bounds.min.y, model.bounds.center.z - shell1.bounds.center.z);
            far.transform.SetParent(tree.transform, true);
            var lods = tree.AddComponent<LODGroup>();
            // The project's LOD bias is 2: 0.3 is about 47 m at the game's view.
            lods.SetLODs(new[]
            {
                new LOD(0.3f, new[] { model }.Concat(birds).ToArray()),
                new LOD(0.12f, new[] { shell1 }),
                new LOD(0.006f, new[] { shell2 }),
            });
            lods.RecalculateBounds();
        }

        /// <summary>
        /// The wisp of pale blue-green smoke the Witch of the North leaves as she goes (the user, 2026-10-29: her
        /// spin and shrink looked comic; "let her turn into a wisp of smoke and vanish"): one soft puff that
        /// rises, curls and thins in about two and a half seconds. Stopped until the director plays it.
        /// </summary>
        static ParticleSystem WitchSmoke(Transform parent, string materialName = "Ch1_WitchSmoke")
        {
            var go = new GameObject("WitchSmoke");
            go.transform.SetParent(parent);
            var smoke = go.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.0f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.8f, 0.9f, 0.92f, 0.7f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = smoke.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40), new ParticleSystem.Burst(0.12f, 24), new ParticleSystem.Burst(0.3f, 12) });

            // From her height, out of a small upward cone: a column that leans and curls as it rises.
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.3f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.position = new Vector3(0f, 0.2f, 0f);

            var noise = smoke.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.4f;

            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.8f));

            var spin = smoke.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);

            var colour = smoke.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(new Color(0.78f, 0.9f, 0.9f), 0f), new GradientColorKey(new Color(0.94f, 0.97f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0.4f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;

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
            renderer.sharedMaterial = SaveMaterial(materialName, material);
            return smoke;
        }

        /// <summary>
        /// The light of the door's moment (Ch1DoorLight): a spot outside that the shell's doorway shapes as it opens, thin
        /// edges of light round the shut door and a glow on the floor, facing the room so the yard never sees them, and the
        /// dust. None has a collider.
        /// </summary>
        static Ch1DoorLight BuildDoorLight(Transform house)
        {
            var root = new GameObject("DoorLight");
            root.transform.SetParent(house, false);
            var effects = new GameObject("Effects");
            effects.transform.SetParent(root.transform, false);
            effects.SetActive(false);

            var flood = new GameObject("Flood").AddComponent<Light>();
            flood.transform.SetParent(effects.transform, false);
            flood.transform.localPosition = new Vector3(0f, 2f, -5f);
            flood.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.7f, 0f) - new Vector3(0f, 2f, -5f) + Vector3.down * 1.5f);
            flood.type = LightType.Spot;
            flood.spotAngle = 42f;
            flood.innerSpotAngle = 24f;
            flood.range = 12f;
            flood.intensity = 0f;
            flood.color = new Color(1f, 0.95f, 0.84f);
            flood.shadows = LightShadows.Soft;

            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_BLENDMODE_ADD");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetColor("_BaseColor", new Color(1f, 0.93f, 0.78f, 1f));
            var line = new Material(material);     // the door's edges are hard lines, without the soft round picture
            line.SetTexture("_BaseMap", null);
            line = SaveMaterial("Ch1_DoorLightLine", line);
            material = SaveMaterial("Ch1_DoorLight", material);

            Renderer Edge(string name, Vector3 at, Vector3 size, Quaternion turn, Material look)
            {
                var edge = GameObject.CreatePrimitive(PrimitiveType.Quad);
                edge.name = name;
                Object.DestroyImmediate(edge.GetComponent<Collider>());
                edge.transform.SetParent(effects.transform, false);
                edge.transform.localPosition = at;
                edge.transform.localRotation = turn;
                edge.transform.localScale = size;
                var renderer = edge.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = look;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return renderer;
            }
            var towardRoom = Quaternion.identity;     // a quad faces -z, the way the door looks from the room
            var edges = new[]
            {
                Edge("EdgeLatch", new Vector3(0.592f, 1.2f, -2.895f), new Vector3(0.016f, 1.88f, 1f), towardRoom, line),
                Edge("EdgeHinge", new Vector3(-0.594f, 1.2f, -2.895f), new Vector3(0.008f, 1.88f, 1f), towardRoom, line),
                Edge("EdgeSill", new Vector3(0f, 0.264f, -2.895f), new Vector3(1.2f, 0.018f, 1f), towardRoom, line),
            };
            var floorGlow = Edge("FloorGlow", new Vector3(0f, 0.262f, -2.5f), new Vector3(1.6f, 1.1f, 1f), Quaternion.Euler(90f, 0f, 0f), material);

            var dustGo = new GameObject("Dust");
            dustGo.transform.SetParent(effects.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 1.25f, -1.3f);
            var dust = dustGo.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            dust.useAutoRandomSeed = false;
            dust.randomSeed = 1900;
            var main = dust.main;
            main.playOnAwake = false;
            main.loop = true;
            main.prewarm = true;
            main.duration = 8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
            main.startColor = new Color(1f, 0.92f, 0.75f, 0.8f);
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.rateOverTime = 16f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(4.4f, 1.9f, 3f);
            var noise = dust.noise;
            noise.enabled = true;
            noise.strength = 0.03f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            var colour = dust.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var dustRenderer = dustGo.GetComponent<ParticleSystemRenderer>();
            dustRenderer.sharedMaterial = material;
            dustRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var light = root.AddComponent<Ch1DoorLight>();
            Set(light, "m_RoomLight", house.Find("RoomLight").GetComponent<Light>());
            Set(light, "m_Flood", flood);
            SetArray(light, "m_Edges", edges);
            Set(light, "m_FloorGlow", floorGlow);
            Set(light, "m_Dust", dust);
            Set(light, "m_Effects", effects);
            return light;
        }

        /// <summary>
        /// The sun in the air of Chapter 1's land: pollen round Dorothy (OzAir). Dust only: no collider.
        /// </summary>
        static void BuildOzAir(Transform meadow)
        {
            var root = new GameObject("OzAir").transform;
            root.SetParent(meadow, false);
            var soft = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch1_DoorLight.mat");
            var go = new GameObject("Pollen");
            go.transform.SetParent(root, false);
            var air = go.AddComponent<ParticleSystem>();
            air.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            air.useAutoRandomSeed = false;
            air.randomSeed = 1900;
            var main = air.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new Color(1f, 0.9f, 0.6f, 0.85f);
            main.gravityModifier = -0.002f;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = air.emission;
            emission.rateOverTime = 34f;
            var shape = air.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 5f, 24f);
            var noise = air.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.2f;
            noise.scrollSpeed = 0.1f;
            var colour = air.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var airRenderer = go.GetComponent<ParticleSystemRenderer>();
            airRenderer.sharedMaterial = soft;
            airRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<OzAir>();
        }

        /// <summary>The Witch's smoke, made small: the puff the slate comes and goes in.</summary>
        static ParticleSystem SlateSmoke(Transform parent)
        {
            // Its own material: SaveMaterial deletes and remakes, so sharing the name left the first smoke with none.
            var smoke = WitchSmoke(parent, "Ch1_SlateSmoke");
            smoke.name = "SlateSmoke";
            var main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.32f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new Color(0.86f, 0.92f, 0.94f, 0.55f);
            var emission = smoke.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12), new ParticleSystem.Burst(0.1f, 8) });
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;
            shape.position = Vector3.zero;
            return smoke;
        }

        /// <summary>A sunflower whose stem would grow out of a tree trunk (the trees come after the farms) is dropped.</summary>
        static void ClearSunflowersFromTrunks(Transform meadow)
        {
            var trunks = meadow.GetComponentsInChildren<CapsuleCollider>().Where(c => c.name == "Trunk").ToArray();
            var sunflowers = meadow.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Sunflowers");
            if (sunflowers == null)
                return;
            foreach (var flower in sunflowers.Cast<Transform>().ToArray())
            {
                var foot = new Vector2(flower.position.x, flower.position.z);
                if (trunks.Any(c => Vector2.Distance(foot, new Vector2(c.transform.position.x, c.transform.position.z)) < c.radius * Mathf.Abs(c.transform.lossyScale.x) + 0.6f))
                    Object.DestroyImmediate(flower.gameObject);
            }
        }

        /// <summary>
        /// The ripe-gold wheat material for GrassField (SourceArt/tools/wheat_atlas.py), or null if the atlas
        /// is missing. Shared with Chapter 2.
        /// </summary>
        static Material OzWheatMaterial()
        {
            const string wheatPath = k_RoadModels + "/T_OzWheatAtlas.png";
            if (!(AssetImporter.GetAtPath(wheatPath) is TextureImporter wheatImporter))
                return null;
            if (!wheatImporter.alphaIsTransparency || wheatImporter.wrapMode != TextureWrapMode.Clamp)
            {
                wheatImporter.alphaIsTransparency = true;
                wheatImporter.mipmapEnabled = true;
                wheatImporter.mipMapsPreserveCoverage = true;
                wheatImporter.alphaTestReferenceValue = 0.45f;
                wheatImporter.wrapMode = TextureWrapMode.Clamp;
                wheatImporter.maxTextureSize = 1024;
                wheatImporter.SaveAndReimport();
            }
            const string wheatMaterialPath = k_MaterialDir + "/OzWheat.mat";
            var wheat = AssetDatabase.LoadAssetAtPath<Material>(wheatMaterialPath);
            if (wheat == null)
            {
                wheat = new Material(Shader.Find("YBR/OzGrass"));
                AssetDatabase.CreateAsset(wheat, wheatMaterialPath);
            }
            wheat.shader = Shader.Find("YBR/OzGrass");
            wheat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(wheatPath));
            wheat.SetFloat("_WindStrength", 0.2f);
            wheat.SetFloat("_FadeStart", 55f);      // whole fields, seen from the road
            wheat.SetFloat("_FadeEnd", 80f);
            wheat.enableInstancing = true;
            EditorUtility.SetDirty(wheat);
            return wheat;
        }

        /// <summary>
        /// The Tripo version of a Chapter 1 prop (one slot, coloured by its texture), as the songbird does:
        /// "Ch1_<name>" in white with T_<name>_BaseColor.png from the environment folder, or null while only the
        /// placeholder (several flat-colour slots) is there. The art pipeline session swaps the models in at the
        /// same paths, origin on the base's centre, same size and facing.
        /// </summary>
        static Material TripoSkin(string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_EnvironmentArt}/T_{name}_BaseColor.png");
            if (texture == null)
                return null;
            var material = Mat("Ch1_" + name, Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0.2f);
            // Tripo's normal map where there is one (the house's tiles and stones, the fence's grain).
            string normalPath = $"{k_EnvironmentArt}/T_{name}_Normal.png";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter normalImporter)
            {
                if (normalImporter.textureType != TextureImporterType.NormalMap)
                {
                    normalImporter.textureType = TextureImporterType.NormalMap;
                    normalImporter.SaveAndReimport();
                }
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Where a Munchkin house's stone plinth runs, in the house's own space: the middle of the round wall and
        /// its radius every 9 degrees (measured off the model at the plinth's height, 0.33-0.5 m; the model's wall
        /// is not centred on its origin).
        /// </summary>
        static (Vector2 centre, float[] rim) MunchkinPlinth(GameObject house)
        {
            const int sectors = 40;
            var band = new List<Vector3>();
            foreach (var filter in house.GetComponentsInChildren<MeshFilter>())
            {
                var toHouse = house.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var p = toHouse.MultiplyPoint3x4(v);
                    if (p.y > 0.33f && p.y < 0.5f)
                        band.Add(p);
                }
            }
            var centre = band.Count > 0 ? new Vector2(band.Average(p => p.x), band.Average(p => p.z)) : Vector2.zero;
            var rim = new float[sectors];
            foreach (var p in band)
            {
                var d = new Vector2(p.x, p.z) - centre;
                int sector = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360f) / (360f / sectors)) % sectors;
                rim[sector] = Mathf.Max(rim[sector], d.magnitude);
            }
            // The steps and the door's stones stick out of the ring: each sector takes the middle of itself and
            // its neighbours, and an empty one its neighbours'.
            var smooth = new float[sectors];
            for (int i = 0; i < sectors; i++)
            {
                var three = new[] { rim[(i + sectors - 1) % sectors], rim[i], rim[(i + 1) % sectors] }.Where(r => r > 0f).OrderBy(r => r).ToArray();
                smooth[i] = three.Length == 0 ? 2.3f : three[three.Length / 2];
            }
            return (centre, smooth);
        }

        /// <summary>
        /// A ring of stones under a Munchkin house's plinth, from just under it down into the ground (the user,
        /// 2026-10-30: the model's plinth stood 0.35 m up on nothing, with daylight under it). Two courses of
        /// rough stones in running bond with dark mortar behind the joints; where the ground falls away the
        /// stones go down with it, always 0.25 m into the ground. Solid: the house's capsule covers it.
        /// </summary>
        static void MunchkinFooting(GameObject house)
        {
            var (centre, rim) = MunchkinPlinth(house);
            int sectors = rim.Length;
            var random = new System.Random(Mathf.RoundToInt(house.transform.position.x * 31f + house.transform.position.z * 17f));
            float R() => (float)random.NextDouble();
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>() };
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles[submesh].AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            float RimAt(float angle)
            {
                float f = Mathf.Repeat(angle, 360f) / (360f / sectors);
                int i = Mathf.FloorToInt(f) % sectors;
                return Mathf.Lerp(rim[i], rim[(i + 1) % sectors], f - Mathf.Floor(f));
            }
            // The ground under a point of the ring, in the house's space, 0.25 m down.
            float Buried(Vector3 local)
            {
                var world = house.transform.TransformPoint(local);
                return OzLand.GroundHeight(world.x, world.z) - house.transform.position.y - 0.25f;
            }
            Vector3 At(float angle, float r) => new(centre.x + r * Mathf.Cos(angle * Mathf.Deg2Rad), 0f, centre.y + r * Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 Y(Vector3 v, float y) => new(v.x, y, v.z);

            const float top = 0.37f, middle = 0.17f, joint = 0.025f, depth = 0.22f, inset = 0.03f;
            float step = 360f / sectors;
            for (int course = 0; course < 2; course++)
                for (int i = 0; i < sectors; i++)
                {
                    float a0 = (i + course * 0.5f) * step, a1 = a0 + step;
                    float r0 = RimAt(a0) - inset + R() * 0.03f, r1 = RimAt(a1) - inset + R() * 0.03f;
                    float gap = joint / ((r0 + r1) / 2f) * Mathf.Rad2Deg / 2f;
                    a0 += gap;
                    a1 -= gap;
                    float y1 = course == 0 ? middle + (R() - 0.5f) * 0.03f : top - R() * 0.02f;
                    var o0 = At(a0, r0); var o1 = At(a1, r1);
                    var i0 = At(a0, r0 - depth); var i1 = At(a1, r1 - depth);
                    float b0 = course == 0 ? Buried(o0) : middle + joint, b1 = course == 0 ? Buried(o1) : middle + joint;
                    Quad(Y(o0, y1), Y(i0, y1), Y(i1, y1), Y(o1, y1), 0);       // top
                    Quad(Y(o0, b0), Y(o0, y1), Y(o1, y1), Y(o1, b1), 0);       // face
                    Quad(Y(i0, b0), Y(i0, y1), Y(o0, y1), Y(o0, b0), 0);       // ends
                    Quad(Y(o1, b1), Y(o1, y1), Y(i1, y1), Y(i1, b1), 0);
                }
            // The mortar behind the joints: one ring a little inside the stones' faces.
            for (int i = 0; i < sectors; i++)
            {
                float a0 = i * step, a1 = a0 + step;
                var p0 = At(a0, RimAt(a0) - inset - 0.04f); var p1 = At(a1, RimAt(a1) - inset - 0.04f);
                Quad(Y(p0, Buried(p0)), Y(p0, top - 0.01f), Y(p1, top - 0.01f), Y(p1, Buried(p1)), 1);
            }

            var mesh = new Mesh { name = "MunchkinFooting" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles[0], 0);
            mesh.SetTriangles(triangles[1], 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var footing = new GameObject("Footing", typeof(MeshFilter), typeof(MeshRenderer));
            footing.transform.SetParent(house.transform, false);
            footing.GetComponent<MeshFilter>().sharedMesh = mesh;
            footing.GetComponent<MeshRenderer>().sharedMaterials = new[]
                { Mat("MunchkinFootingStone", new Color(0.8f, 0.78f, 0.74f)), Mat("MunchkinFootingMortar", new Color(0.42f, 0.4f, 0.37f)) };
        }

        /// <summary>
        /// Bushes and clumps of red and orange flowers along a Munchkin house's wall (the user, 2026-10-30: "no plants
        /// round their houses at all; some lush ones, right beside the house"), answering the flowers climbing the
        /// wall. The door's side is left open for the steps. Bushes solid (a capsule each), flowers not;
        /// RoadClearance moves any that come onto a road.
        /// </summary>
        static void MunchkinGarden(GameObject house)
        {
            var (centre, rim) = MunchkinPlinth(house);
            var garden = new GameObject("Garden").transform;
            garden.SetParent(house.transform, false);
            var random = new System.Random(Mathf.RoundToInt(house.transform.position.x * 13f - house.transform.position.z * 7f));
            float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
            var flowers = AssetDatabase.LoadAssetAtPath<Material>($"{NatureArt.Folder}/Materials/M_NatureFlowers.mat");
            Material Tint(string name, Color colour)
            {
                string path = $"{k_MaterialDir}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null && flowers != null)
                {
                    material = new Material(flowers);
                    AssetDatabase.CreateAsset(material, path);
                }
                if (material != null)
                {
                    material.SetColor("_BaseColor", colour);
                    EditorUtility.SetDirty(material);
                }
                return material;
            }
            var reds = new[] { Tint("Ch1_GardenRed", new Color(1f, 0.22f, 0.16f)), Tint("Ch1_GardenOrange", new Color(1f, 0.55f, 0.15f)) };

            // The door looks down the model's -z: 40 degrees either side of it stay clear.
            const float door = -90f;
            float step = 360f / rim.Length;
            for (float angle = Range(0f, 6f); angle < 360f; angle += Range(9f, 14f))
            {
                if (Mathf.Abs(Mathf.DeltaAngle(angle, door)) < 40f)
                    continue;
                int sector = Mathf.FloorToInt(Mathf.Repeat(angle, 360f) / step) % rim.Length;
                bool bush = random.NextDouble() < 0.5;
                float r = rim[sector] + (bush ? Range(0.35f, 0.6f) : Range(0.15f, 0.4f));
                var local = new Vector3(centre.x + r * Mathf.Cos(angle * Mathf.Deg2Rad), 0f, centre.y + r * Mathf.Sin(angle * Mathf.Deg2Rad));
                var world = house.transform.TransformPoint(local);
                var asset = NatureArt.Model(bush ? NatureArt.Bush : random.NextDouble() < 0.5 ? "Flower_3_Group" : "Flower_4_Group");
                if (asset == null)
                    continue;
                var plant = (GameObject)PrefabUtility.InstantiatePrefab(asset, garden);
                plant.transform.SetPositionAndRotation(OnGround(world.x, world.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                plant.transform.localScale = Vector3.one * (bush ? Range(0.38f, 0.55f) : Range(0.32f, 0.45f));
                NatureArt.PaintForOz(plant);
                if (bush)
                    AddBoundsCapsule(plant, 0.8f);
                else if (reds[0] != null)
                    foreach (var renderer in plant.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials = renderer.sharedMaterials
                            .Select(m => m != null && m.name == "M_NatureFlowers" ? reds[random.Next(2)] : m).ToArray();
            }
        }

        static void BuildMunchkinHouse(Transform parent, Vector3 position, float yaw = 0f)
        {
            // "Each was round, with a big dome for a roof", painted blue: the Blender model from ART-125
            // (SourceArt/blender/build/munchkin_house_build.py), door facing -z down the stepping stones. Solid:
            // a capsule round the wall and dome (the stones and step are walked on). Its yard is flat (OzLand).
            const string modelPath = "Assets/_Project/Art/Environment/Ch1/SM_MunchkinHouse.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model != null)
            {
                var placed = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
                placed.name = "MunchkinHouse";
                placed.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                var skin = TripoSkin("MunchkinHouse");
                foreach (var renderer in placed.GetComponentsInChildren<Renderer>())
                {
                    if (skin != null)
                    {
                        renderer.sharedMaterial = skin;
                        continue;
                    }
                    var materials = renderer.sharedMaterials;
                    for (int m = 0; m < materials.Length; m++)
                    {
                        string slot = materials[m] != null ? materials[m].name : "";
                        var colour = k_MunchkinHouseColours.TryGetValue(slot, out var c) ? c : Color.white;
                        var material = materials[m] = Mat("Ch1_" + slot, colour);
                        material.SetFloat("_Smoothness", slot == "M_Brass" ? 0.6f : slot == "M_WindowGlow" ? 0.8f : 0.2f);
                        if (slot == "M_WindowGlow")
                        {
                            // Lamplight behind the panes.
                            material.EnableKeyword("_EMISSION");
                            material.SetColor("_EmissionColor", colour * 1.2f);
                            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        }
                        EditorUtility.SetDirty(material);
                    }
                    renderer.sharedMaterials = materials;
                }
                var solid = placed.AddComponent<CapsuleCollider>();
                solid.radius = 2.3f;
                solid.height = 5.2f;
                solid.center = new Vector3(0f, 2.6f, 0f);
                MunchkinFooting(placed);
                MunchkinGarden(placed);
                return;
            }

            var house = new GameObject("MunchkinHouse").transform;
            house.SetParent(parent);
            house.position = position;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wall.name = "Wall";
            wall.transform.SetParent(house, false);
            wall.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            wall.transform.localScale = new Vector3(4.4f, 1.2f, 4.4f);     // its yard is flat (OzLand)
            wall.GetComponent<Renderer>().sharedMaterial = s_Materials["MunchkinWall"];
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Dome";
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(house, false);
            dome.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            dome.transform.localScale = new Vector3(4.6f, 3.2f, 4.6f);
            dome.GetComponent<Renderer>().sharedMaterial = s_Materials["MunchkinDome"];
            var door = Box("Door", house, position + new Vector3(0f, 0.8f, -2.19f), new Vector3(0.9f, 1.6f, 0.1f), "Wood", collider: false);
            door.transform.SetParent(house, true);
        }

        /// <summary>
        /// Oz's meadow (Quaternius Stylized Nature MegaKit, CC0, in its own green): grass in patches,
        /// flower banks, fruit trees round the edge and a few bushes. Trees and bushes are solid; grass
        /// and flowers are walked through. Bare: the house yard, the paths and the brook.
        /// </summary>
        static void BuildMeadowPlants(Transform parent, out Vector3 flowerSpot)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(7);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];

            float Off(Vector3 p, Vector2[] line) => OzLand.DistanceToPolyline(new Vector2(p.x, p.z), line, out _);
            bool Bare(Vector3 p) =>
                (Mathf.Abs(p.x) < 6f && Mathf.Abs(p.z) < 5.5f)
                || Off(p, s_Yellow) < 2.2f
                || Off(p, s_Red) < 2.2f
                || Off(p, s_Green) < 2.2f
                || Off(p, OzLand.Brook) < 1.9f
                || Vector2.Distance(new Vector2(p.x, p.z), new Vector2(k_RoadStart.x, k_RoadStart.z)) < k_PlazaRadius + 0.8f
                || Vector3.Distance(p, new Vector3(-24f, 0f, 22f)) < 4f
                || InFarmland(new Vector2(p.x, p.z), 1f)
                // where the Witch and the Munchkins stand
                || (p.x > -5f && p.x < 2f && p.z > -10f && p.z < -5f)
                // and where they first appear, at the tree line (TreeLine, -15, -15): no trunk among them
                || Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-15f, -15f)) < 4f;

            GameObject Place(string model, Transform parentTransform, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parentTransform);
                go.transform.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            Vector3 OnMeadow(float radius)
            {
                for (int tries = 0; tries < 30; tries++)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    float distance = Mathf.Sqrt(R()) * radius;
                    var p = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                    if (!Bare(p))
                        return p;
                }
                return new Vector3(radius, 0f, 0f);
            }

            // Green grass, denser than Kansas, thinning with distance.
            var grass = new GameObject("Grass").transform;
            grass.SetParent(root);
            // A few big tufts among the shader grass (BuildMeadowGrass), for some bolder shapes.
            for (int i = 0; i < 160; i++)
            {
                var p = OnMeadow(46f);
                if (p.magnitude > 24f && R() > 0.55f)
                    continue;
                var tuft = Place(Pick(NatureArt.Grasses), grass, p, Range(0.3f, 0.5f));
                if (tuft != null && p.magnitude < 26f)
                    tuft.AddComponent<WindSway>();
            }

            // Banks of flowers: one big bank west of the house to look at, and scattered clumps.
            var flowers = new GameObject("Flowers").transform;
            flowers.SetParent(root);
            flowerSpot = new Vector3(-8f, 0f, -6f);
            for (int i = 0; i < 26; i++)
                Place(Pick(NatureArt.Flowers), flowers, flowerSpot + new Vector3(Range(-2.6f, 2.6f), 0f, Range(-2f, 2f)), Range(0.32f, 0.5f));
            for (int i = 0; i < 90; i++)
                Place(Pick(NatureArt.Flowers), flowers, OnMeadow(40f), Range(0.28f, 0.45f));

            // Fruit trees: a loose ring round the meadow and a few nearer, one of them full of birds.
            var trees = new GameObject("Trees").transform;
            trees.SetParent(root);
            // Mostly the textured-trees pack (green trees and birches, some crowns pink, orange, pale or
            // yellow: Oz is a colourful country), a few MegaKit trees, and pines far out. Every trunk is solid.
            GameObject PlaceTree(string model, Vector3 p, float scale)
            {
                var asset = NatureArt.TreeModel(model) ?? NatureArt.Model(model);
                if (asset == null)
                    return null;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, trees);
                // On top of the model's own root transform: the textured-trees FBXs come in at x100 and
                // tipped -90 degrees, and overwriting that left them a few centimetres tall.
                tree.transform.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                tree.transform.localScale = asset.transform.localScale * scale;
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int m = 0; m < materials.Length; m++)
                    {
                        if (materials[m] == null)
                            continue;
                        if (materials[m].name == "M_TT_Tree_Leaves" && R() < 0.35f)
                            materials[m] = NatureArt.LeafColour(NatureArt.LeafColours[random.Next(3)]);
                        else if (materials[m].name == "M_TT_Birch_Leaves" && R() < 0.4f)
                            materials[m] = NatureArt.LeafColour("Birch_Leaves_Yellow");
                        // Look round two: the stylized pack's trees in lighter and yellower greens too.
                        else if (model.StartsWith("CommonTree") && materials[m].name.Contains("Leaves") && R() < 0.5f)
                            materials[m] = TintedLeaves(materials[m], R() < 0.5f ? "Light" : "Gold");
                    }
                    renderer.sharedMaterials = materials;
                }
                // The trunk on its own upright, unscaled child, whatever the model's root does.
                var trunkGo = new GameObject("Trunk");
                trunkGo.transform.SetParent(tree.transform, false);
                trunkGo.transform.SetPositionAndRotation(tree.transform.position, Quaternion.identity);
                var lossy = tree.transform.lossyScale;
                trunkGo.transform.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
                var trunk = trunkGo.AddComponent<CapsuleCollider>();
                trunk.radius = 0.3f * scale;
                trunk.height = 3f;
                trunk.center = new Vector3(0f, 1.5f, 0f);
                return tree;
            }
            // The shared forest (ForestPlanting.cs, the commander's forest pass, 2026-10-29): every ring, belt and
            // wood below plants through it, so the Tripo trees are mixed by how far from a road they stand, each a
            // random size and turn with one of three crown tints, and nothing grows within 0.5 m of the bricks.
            var forest = new Forest(root, 7, OzLand.GroundHeight, new[] { s_Yellow, s_Red, s_Green }, Bare);
            GameObject Pine(Vector3 p, float scale) => forest.Tree(p, scale);
            GameObject Tree(Vector3 p, float scale) => forest.Tree(p, scale);
            for (int i = 0; i < 44; i++)
            {
                float angle = i * Mathf.PI * 2f / 44f + Range(-0.06f, 0.06f);
                var p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(24f, 38f);
                if (!Bare(p))
                    Tree(p, Range(0.8f, 1.15f));
            }
            for (int i = 0; i < 26; i++)
            {
                float angle = i * Mathf.PI * 2f / 26f + Range(-0.05f, 0.05f);
                var p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(40f, 46f);
                if (!Bare(p))
                    Pine(p, Range(0.9f, 1.2f));
            }
            // More trees, many kinds (the user, 2026-10-27: "the field has far too few trees ... lush, full of
            // hope"): a second ring among the first, woods beyond the meadow's invisible wall, belts either side
            // of the road through the farms, more woods outside the corridor's walls, and a wood where the road
            // ends. All MegaKit and textured-trees species, some crowns coloured.
            void AnyTree(Vector3 p, float scale)
            {
                float pick = R();
                if (pick < 0.15f)
                    Pine(p, scale * 1.05f);
                else
                    Tree(p, scale);
            }
            for (int i = 0; i < 40; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / 40f + Range(-0.05f, 0.05f);
                var p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(28f, 44f);
                if (!Bare(p))
                    AnyTree(p, Range(0.8f, 1.2f));
            }
            for (int i = 0; i < 90; i++)
            {
                float angle = i * Mathf.PI * 2f / 90f + Range(-0.03f, 0.03f);
                var p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(50f, 64f);
                if (p.z < -30f && p.x > -28f && p.x < 40f)
                    continue;       // the road's corridor runs out this way
                if (p.x > OzLand.GroundWest + 2f && p.x < OzLand.GroundEast - 2f && p.z < OzLand.GroundNorth - 2f && !Bare(p))
                    AnyTree(p, Range(0.95f, 1.35f));
            }
            for (float z = -44f; z > -180f; z -= 3.4f)
            {
                var road = YellowAt(new Vector2(4f, z), out _);
                foreach (float side in new[] { -1f, 1f })
                {
                    // Two rows near the road, a third beyond the fields, inside the corridor's walls.
                    for (int row = 0; row < 3; row++)
                    {
                        var p = new Vector3(road.x + side * (12f + row * 6f + Range(-1.5f, 1.5f)), 0f, z + Range(-1.2f, 1.2f));
                        if (p.x > -23f && p.x < 34f && !Bare(p))
                            AnyTree(p, Range(0.85f, 1.25f));
                    }
                    var far = new Vector3(side < 0f ? Range(-46f, -28f) : Range(38f, 58f), 0f, z + Range(-1.5f, 1.5f));
                    if (!Bare(far))
                        AnyTree(far, Range(1f, 1.4f));
                }
            }
            for (float x = -22f; x < 34f; x += 3.6f)
                for (int row = 0; row < 3; row++)
                {
                    var p = new Vector3(x + Range(-1.2f, 1.2f), 0f, -176f - row * 4f + Range(-1f, 1f));
                    if (!Bare(p) && Mathf.Abs(p.x - 4f) > (row == 0 ? 2.5f : 0f))
                        AnyTree(p, Range(0.9f, 1.3f));
                }
            // Two of these once stood on the red road; they now stand either side of it, and any that a
            // future road change puts back on a road is skipped rather than planted in the bricks.
            foreach (var p in new[] { new Vector3(-12f, 0f, 8f), new Vector3(-15f, 0f, -17f), new Vector3(16f, 0f, 12f), new Vector3(-17f, 0f, -12f), new Vector3(-8f, 0f, -21f) })
            {
                if (Bare(p))
                    Debug.LogWarning($"[YBR] Ch1 tree at {p} would stand on a road or the yard; skipped.");
                else
                    Tree(p, 0.8f);
            }
            // Below the woods (not on the meadow round the house, not in the farms): ferns, bushes, saplings, stones.
            forest.Understorey(new Vector2(-64f, -186f), new Vector2(64f, 64f), 900, p => p.magnitude < 24f);
            Debug.Log(forest.Report("Ch1"));
            // The birds' tree (the user, 2026-11-02: the fruit tree was ugly and the birds up in it could not be seen): tall,
            // with one long level limb across Dorothy's view, and the three songbirds standing on it. "Birds with rare and
            // brilliant plumage": Tripo's model from ART-131 in three plumages (SourceArt/blender/build/songbird_build.py and
            // songbird_textures.py). No collider on the birds: they are looked at, never touched.
            var birdTree = BirdTree(trees, out var perches, out var barkTop);
            var birdColours = new[] { new Color(0.9f, 0.25f, 0.2f), new Color(0.98f, 0.8f, 0.2f), new Color(0.2f, 0.55f, 0.95f) };
            var plumages = new[] { "Red", "Yellow", "Blue" };
            var songbird = PropModel($"{k_EnvironmentArt}/SM_Songbird.fbx");
            var towardsWatch = Vector3.ProjectOnPlane(k_BirdWatch - k_BirdTreeAt, Vector3.up).normalized;
            for (int i = 0; i < perches.Length; i++)
            {
                var plumage = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_EnvironmentArt}/T_Songbird_{plumages[i]}.png");
                var feathers = Mat("Bird" + i, plumage != null ? Color.white : birdColours[i]);
                feathers.SetTexture("_BaseMap", plumage);
                feathers.SetFloat("_Smoothness", 0.25f);
                EditorUtility.SetDirty(feathers);
                // Side on to her and a little towards her, each its own way, so all three read against the sky.
                var facing = Quaternion.LookRotation(Quaternion.Euler(0f, new[] { -55f, 50f, -40f }[i], 0f) * towardsWatch);
                GameObject bird;
                if (songbird != null)
                {
                    bird = (GameObject)PrefabUtility.InstantiatePrefab(songbird, trees);
                    bird.name = "Bird" + i;
                    bird.transform.rotation = facing;
                    bird.transform.localScale *= k_BirdScale;      // a storybook songbird, big enough to see from the ground
                    foreach (var r in bird.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = feathers;
                    // Its lowest point (the feet) on the limb, a hair into the bark.
                    var body = bird.GetComponentInChildren<MeshFilter>();
                    float feet = body.sharedMesh.vertices.Min(v => body.transform.TransformPoint(v).y);
                    // Its claws over the limb's centre line, then lowered until the first of them touches the bark.
                    Vector3[] Claws()
                    {
                        var points = body.sharedMesh.vertices.Select(body.transform.TransformPoint).ToArray();
                        float lowest = points.Min(v => v.y);
                        return points.Where(v => v.y < lowest + 0.03f).ToArray();
                    }
                    var claws = Claws();
                    var under = claws.Aggregate(Vector3.zero, (a, b) => a + b) / claws.Length;
                    bird.transform.position += new Vector3(perches[i].x - under.x, perches[i].y - feet, perches[i].z - under.z);
                    var clearances = Claws().Select(v => (v, top: barkTop(v))).Where(c => c.top.HasValue).Select(c => c.v.y - c.top.Value).ToArray();
                    if (clearances.Length > 0)
                        bird.transform.position += Vector3.down * (clearances.Min() + 0.003f);
                }
                else
                    bird = Box("Bird" + i, trees, perches[i] + Vector3.up * 0.08f, new Vector3(0.2f, 0.16f, 0.3f), "Bird" + i, collider: false);
                // Perched: no bob, or the feet leave the branch; it moves about its claws (PerchedBird).
                bird.transform.SetParent(birdTree.transform, true);
                if (songbird != null)
                {
                    var body = bird.GetComponentInChildren<MeshFilter>();
                    var points = body.sharedMesh.vertices.Select(body.transform.TransformPoint).ToArray();
                    float lowest = points.Min(v => v.y);
                    var low = points.Where(v => v.y < lowest + 0.03f).ToArray();
                    var claws = low.Aggregate(Vector3.zero, (a, b) => a + b) / low.Length;
                    bird.AddComponent<PerchedBird>().Configure(i + 1, birdTree.transform.InverseTransformPoint(claws));
                }
                s_Birds.Add(bird.transform);
            }
            BirdTreeFar(birdTree, birdTree.GetComponentInChildren<MeshFilter>().GetComponent<Renderer>(),
                s_Birds.Select(b => b.GetComponentInChildren<Renderer>()).ToArray(), OzLand.GroundHeight(k_BirdTreeAt.x, k_BirdTreeAt.z));
            // Their songs (AUD-002 SFX-32): a phrase every so often from up in the branches.
            var song = new GameObject("BirdSong").transform;
            song.SetParent(birdTree.transform);
            song.position = perches[1];
            song.gameObject.AddComponent<BirdSong>().Configure("SFX-32", 8f, 20f, 0.45f, 1.4f);

            // Undergrowth where the Little Prince's planet has ferns among the rocks. Round two: the pack
            // has no fern, so each is a rosette: five to seven of its long leafy plants, slim, leaning out
            // from one middle like fronds, in a deeper green. Scattered over the meadow, thicker at the
            // edges; knee high. Not solid.
            var undergrowth = new GameObject("Undergrowth").transform;
            undergrowth.SetParent(root);
            var frondGreen = Mat("FernFrond", new Color(0.24f, 0.46f, 0.18f));
            for (int i = 0; i < 110; i++)
            {
                var p = OnMeadow(i < 45 ? 24f : 46f);
                var fern = new GameObject("Fern").transform;
                fern.SetParent(undergrowth);
                fern.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                int fronds = random.Next(5, 8);
                float size = Range(0.32f, 0.5f);
                for (int f = 0; f < fronds; f++)
                {
                    var asset = NatureArt.Model("Plant_7");
                    if (asset == null)
                        break;
                    var frond = (GameObject)PrefabUtility.InstantiatePrefab(asset, fern);
                    frond.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, f * 360f / fronds + Range(-12f, 12f), 0f) * Quaternion.Euler(Range(38f, 55f), 0f, 0f));
                    frond.transform.localScale = new Vector3(size * 0.45f, size * Range(0.9f, 1.15f), size);
                    foreach (var r in frond.GetComponentsInChildren<Renderer>())
                    {
                        var materials = r.sharedMaterials;
                        for (int m = 0; m < materials.Length; m++)
                            materials[m] = frondGreen;
                        r.sharedMaterials = materials;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 24; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, OnMeadow(40f), Range(0.3f, 0.45f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            DressTheFirstLook(root, flowerSpot);
        }

        /// <summary>
        /// What the first look from the door falls on (ART-136, ART-218 v3): banks of flowers against the house, either side of
        /// the yard and on the far side of the plaza, with mossy rocks and a little of the Munchkins' fence. Its own random
        /// numbers, so nothing planted before it moves. Flowers not solid; rocks and fence solid, and clear of every road.
        /// </summary>
        static void DressTheFirstLook(Transform root, Vector3 flowerSpot)
        {
            // Nothing between the camera and her while she watches the birds: a stem right in front of the lens crossed the picture.
            foreach (var group in new[] { "Flowers", "Grass", "Undergrowth" })
            {
                var parent = root.Find(group);
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var p = parent.GetChild(i).position;
                    if (new Vector2(p.x - k_BirdWatch.x, p.z - k_BirdWatch.z).magnitude < k_BirdWatchClear)
                        Object.DestroyImmediate(parent.GetChild(i).gameObject);
                }
            }

            var dressed = new GameObject("FirstLook").transform;
            dressed.SetParent(root);
            var random = new System.Random(23);
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
            bool Clear(Vector2 p) =>
                OzLand.DistanceToPolyline(p, s_Yellow, out _) > 1.6f && OzLand.DistanceToPolyline(p, s_Red, out _) > 1.6f && OzLand.DistanceToPolyline(p, s_Green, out _) > 1.6f
                && OzLand.DistanceToPolyline(p, OzLand.Brook, out _) > 1.9f
                && Vector2.Distance(p, new Vector2(k_RoadStart.x, k_RoadStart.z)) > k_PlazaRadius + 0.55f
                && !(Mathf.Abs(p.x) < 3.75f && Mathf.Abs(p.y) < 3.2f)       // the house
                && !(Mathf.Abs(p.x) < 1.25f && p.y < -3f && p.y > -6.5f)    // the way out of the door
                && !k_CastStands.Any(s => Vector2.Distance(p, new Vector2(s.x, s.z)) < 0.55f);
            void Drift(Vector2 centre, Vector2 halfSize, int count, float small, float big)
            {
                for (int i = 0; i < count; i++)
                {
                    // Thicker towards the middle of the drift.
                    var p = centre + new Vector2(Range(-1f, 1f) * Mathf.Abs(Range(-1f, 1f)) * halfSize.x + Range(-0.2f, 0.2f), Range(-1f, 1f) * Mathf.Abs(Range(-1f, 1f)) * halfSize.y + Range(-0.2f, 0.2f));
                    // Fewer of the yellow spikes, which swamped the bank.
                    var asset = NatureArt.Model(NatureArt.Flowers[random.NextDouble() < 0.68 ? random.Next(2) * 2 : random.Next(2) * 2 + 1]);
                    if (asset == null || !Clear(p))
                        continue;
                    var flower = (GameObject)PrefabUtility.InstantiatePrefab(asset, dressed);
                    flower.transform.SetPositionAndRotation(OnGround(p.x, p.y), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                    flower.transform.localScale = Vector3.one * Range(small, big);
                    NatureArt.PaintForOz(flower);
                    flower.AddComponent<WindSway>();
                }
            }
            void Rock(Vector2 p, float metres)
            {
                var asset = ForestUndergrowthArt.Model(ForestUndergrowthArt.Rock);
                if (asset == null || !Clear(p))
                    return;
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(asset, dressed);
                rock.transform.SetPositionAndRotation(OnGround(p.x, p.y) - Vector3.up * 0.08f, Quaternion.Euler(Range(-8f, 8f), Range(0f, 360f), Range(-8f, 8f)));
                FitTo(rock, metres);
                AddBoundsCapsule(rock, 0.8f);
            }
            void Fence(Vector2 from, Vector2 to)
            {
                var along = new Vector3(to.x - from.x, 0f, to.y - from.y);
                FenceBay(dressed, OnGround(from.x, from.y), along);
            }
            // Against the house, either side of the door.
            Drift(new Vector2(-2.6f, -3.75f), new Vector2(1.15f, 0.4f), 16, 0.34f, 0.5f);
            Drift(new Vector2(2.6f, -3.75f), new Vector2(1.15f, 0.4f), 16, 0.34f, 0.5f);
            // Either side of the yard, in the bottom corners of the first look; the west one runs into the bank she looks at.
            Drift(new Vector2(-4.6f, -6.2f), new Vector2(2f, 1.5f), 34, 0.32f, 0.52f);
            Drift(new Vector2(4.1f, -5.2f), new Vector2(1.2f, 0.9f), 14, 0.3f, 0.46f);
            Drift(new Vector2(flowerSpot.x, flowerSpot.z), new Vector2(4.2f, 3.2f), 54, 0.34f, 0.56f);
            // Beds on the far side of the plaza, between the roads, each with its rocks and a bit of fence behind.
            var plaza = new Vector2(k_RoadStart.x, k_RoadStart.z);
            foreach (float bearing in new[] { 142f, 218f })
            {
                Vector2 On(float degrees, float r) => plaza + new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * r;
                Drift(On(bearing, 7.1f), new Vector2(1.9f, 1.2f), 30, 0.32f, 0.5f);
                Rock(On(bearing - 13f, 6.6f), 0.95f);
                Rock(On(bearing + 11f, 6.9f), 0.7f);
                Rock(On(bearing + 3f, 8.3f), 1.15f);
                Fence(On(bearing - 14f, 8.5f), On(bearing, 8.9f));
                Fence(On(bearing, 8.9f), On(bearing + 14f, 8.5f));
            }
            // The Munchkin house seen from the meadow stood alone on the grass (ART-136: a blue fence, sunflowers): a fence
            // either side of its path, with sunflowers behind and flowers at their feet. Fence solid, flowers not.
            var home = new Vector2(-24f, 22f);
            foreach (float side in new[] { -1f, 1f })
            {
                var near = home + new Vector2(side * 1.7f, -4.3f);
                var far = near + new Vector2(side * 2f, 0.1f);
                var end = far + new Vector2(side * 1.7f, 1.05f);
                Fence(near, far);
                Fence(far, end);
                for (int i = 0; i < 4; i++)
                {
                    var p = near + new Vector2(side * (0.35f + i * 0.95f + Range(-0.12f, 0.12f)), 0.75f + i * 0.14f + Range(-0.1f, 0.1f));
                    PlaceSunflower(dressed, OnGround(p.x, p.y), OnGround(home.x, home.y - 12f), Range(0.9f, 1.15f));
                }
                Drift(near + new Vector2(side * 1.6f, -0.65f), new Vector2(1.5f, 0.35f), 12, 0.3f, 0.44f);
            }
        }

        /// <summary>How far round where she watches the birds (m) no plant stands: the camera comes in to 1.8 m behind her.</summary>
        const float k_BirdWatchClear = 2.6f;

        /// <summary>An unlit, alpha-blended picture material (chalk on the slate, painted words on wood).</summary>
        static Material TransparentUnlit(string name, Texture2D picture, Color tint)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", tint);
            material.SetTexture("_BaseMap", picture);
            return SaveMaterial(name, material);
        }
    }
}
