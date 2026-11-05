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
    /// Chapter 2, "The Scarecrow" (docs/chapters/ch2_scarecrow.md): the yellow brick road runs north
    /// through the Munchkin farms (blue fences, round blue houses, a well, haystacks) past a fenced
    /// cornfield where the Scarecrow hangs on his pole with crows at the corn, to a fork whose signpost
    /// has blown down: the yellower brick road on to the edge of a forest, and a faded old road back
    /// toward a farm. Same land as Chapter 1 (OzLand, so its brook runs east of the road). The
    /// Scarecrow, crows, pole, signpost, fences and corn are plain geometry until their models arrive.
    /// Built from code like the other chapters: run "YBR/Build/Chapter 2 (The Scarecrow)", never
    /// hand-edit the scene.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch2ScenePath = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
        const string k_Ch2VolumePath = "Assets/_Project/Art/Graybox/Ch2_Volume.asset";

        // The road comes up from the south, forks at (0, 14): the right branch (yellow brick) goes north
        // along the brook to the forest's edge, the wrong one (old faded brick) north-west to a farm.
        static readonly Vector2[] k_Ch2RoadBends =
        {
            new(2f, -46f), new(0f, -40f), new(-3f, -33f), new(-1f, -26f), new(2f, -19f), new(1f, -12f),
            new(-1f, -5f), new(0f, 2f), new(1f, 9f), new(0f, 14f),
        };
        static readonly Vector2[] k_Ch2RightBends = { new(0f, 14f), new(2f, 20f), new(4f, 27f), new(5f, 34f), new(4f, 41f), new(3f, 47f) };
        // The old road (the user, 2026-11-02: longer, so it can mislead): north-west as before, then round the inside of the
        // farms' wall (radius 48) for about 75 m in all, to the gate of the west farmhouse.
        static readonly Vector2[] k_Ch2WrongBends = { new(0f, 14f), new(-4f, 18f), new(-9f, 22f), new(-14f, 27f), new(-20f, 31f), new(-27f, 33f), new(-33.5f, 30.5f), new(-38.5f, 24f), new(-41.5f, 14f), new(-42.5f, 4f), new(-42f, -2f) };
        static readonly Vector2 k_Ch2Fork = new(0f, 14f);
        /// <summary>The cornfield (x, z), west of the road; the Scarecrow's pole stands in it facing the road.</summary>
        static readonly Rect k_Cornfield = new(-16.5f, -14f, 13.2f, 25f);
        static readonly Vector3 k_PolePosition = new(-8f, 0f, 1f);
        static readonly Vector2 k_EmeraldSpot = new(-12.4f, -2.35f);
        static readonly Vector3 k_Ch2House1 = new(8f, 0f, -10f);     // on the flat land round the origin
        static readonly Vector3 k_Ch2House2 = new(-24f, 0f, 22f);    // OzLand's flat yard
        static readonly Vector3 k_WellSpot = new(3.2f, 0f, -36f);
        static readonly Vector3 k_HaySpot = new(5.5f, 0f, -27f);     // in the gap of the east roadside fence
        static readonly Vector3 k_MunchkinSpot = new(4.2f, 0f, -13.5f);
        static readonly Vector3 k_ForestEdge = new(3f, 0f, 45f);
        /// <summary>The far farmhouses (x, z): inside the tile's wall (radius 48), each in a clearing of its own (Ch2Bare).</summary>
        static readonly Vector2[] k_FarHouses = { new(-22f, 39.5f), new(31f, 28f), new(-40f, -12f), new(40f, -8f) };
        static readonly Vector3 k_Ch2Start = new(1.5f, 0f, -43f);

        static Vector2[] s_Ch2Road, s_Ch2Right, s_Ch2Wrong;

        [MenuItem("YBR/Build/Chapter 2 (The Scarecrow)")]
        public static void BuildChapter2() => BuildChapter2(false);
        /// <summary>Chapter 2 as a tile of the big map (YBR/Build/World calls it by name; docs/BIGMAP_C_STEP.md).</summary>
        [MenuItem("YBR/Build/Tiles/Chapter 2")]
        public static void BuildChapter2Tile() => BuildChapter2(true);

        static void BuildChapter2(bool asTile)
        {
            using var tile = TileExport.Begin(2, asTile);      // a tile: the land flattens towards the seams; own scene: nothing
            s_Materials.Clear();
            s_RockClearings.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            Ch2Materials();
            // One unbroken road from the south, through the fork, to the forest (the user, 2026-10-28: the real
            // road must read as one road, not two joined); the old road leaves it at the fork.
            // On the big map it runs on straight to the seams (TileExport.SeamRoad; unchanged in the chapter's own scene).
            s_Ch2Road = Curve(TileExport.SeamRoad(k_Ch2RoadBends.Concat(k_Ch2RightBends.Skip(1)).ToArray()));
            s_Ch2Right = Curve(k_Ch2RightBends);
            // The old road's band starts clear of the yellow bricks at the fork.
            s_Ch2Wrong = Curve(k_Ch2WrongBends).Where(p => Vector2.Distance(p, k_Ch2Fork) > 1.6f).ToArray();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            // The same sun and sky as Chapter 1 (P-1: the land of Oz in full sun, no lower, cooler afternoon of its own).
            OzLight(sun);
            Ch1Horizon();

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 12, 200f, 66f, 14);     // fair-weather sky (ART-137)
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var farms = new GameObject("Farms").transform;
            farms.SetParent(environment.transform);
            BuildMeadowGround(farms);
            if (asTile)
            {
                // The meadow's round wall crosses the road at z +-48; on the big map the road runs on through both seams.
                TileExport.Drop(farms.Find("Boundary").gameObject);
                BuildCh2TileCorridor(farms);
            }
            BuildCh2Roads(farms, out var mainRoad, out var rightRoad, out var fork);
            // The brook keeps its rocks off the roads named in Chapter 1's fields: here those are this chapter's.
            (s_Yellow, s_Red, s_Green) = (s_Ch2Road, s_Ch2Right, s_Ch2Wrong);
            BuildBrook(farms, out _);
            BuildMunchkinHouse(farms, OnGround(k_Ch2House1.x, k_Ch2House1.z));
            BuildMunchkinHouse(farms, OnGround(k_Ch2House2.x, k_Ch2House2.z));
            var spots = BuildRoadside(farms);
            var cornfield = BuildCornfield(farms, out var crows, out var cornfieldSpot);
            var scarecrow = BuildScarecrow(cornfield, k_PolePosition, 90f, out var scarecrowParts);
            TileExport.Cast(scarecrow.gameObject, CastRole.Scarecrow);
            var signpost = BuildFallenSignpost(farms, new Vector3(k_SignpostSpot.x, 0f, k_SignpostSpot.y), k_SignpostYaw);
            RoadClearance.Allow(signpost);      // blown down at the fork on purpose (2-5)
            BuildFarmGate(farms, k_Ch2WrongBends[^1]);
            BuildFarmPlants(farms);
            BuildCh2Fields(farms);
            BuildFarmGrass(farms);
            var forestEdge = Marker("ForestEdge", farms, OnGround(k_ForestEdge.x, k_ForestEdge.z));
            // The crows fly off this way: north-west, down the old road, high.
            var crowFlight = Marker("CrowFlight", farms, OnGround(-22f, 40f, 16f));

            // ---- Dorothy on the road, Toto at her heels, the basket in her hand ----
            var player = BuildDorothy(OnGround(k_Ch2Start.x, k_Ch2Start.z), 0f, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(OnGround(k_Ch2Start.x + 0.9f, k_Ch2Start.z - 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f);
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            // Chapter 1's Tripo basket, hanging by its handle from a grip in her right palm (as Chapter 1 does it).
            // The director hangs it once her Animator has posed the hand, keeping its world size (her armature is
            // scaled 0.01, so it is made under her root, not under the grip); not solid.
            var dorothyAnimator = player.GetComponentInChildren<Animator>();
            var rightHand = dorothyAnimator != null && dorothyAnimator.isHuman ? dorothyAnimator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (rightHand != null)
            {
                var grip = new GameObject("BasketGrip").transform;
                grip.SetParent(rightHand, false);
                grip.localPosition = new Vector3(0f, 0.08f, 0.02f);
                hand = grip;
            }
            var basket = BasketModel(player.transform, hand.position - Vector3.up * 0.25f);

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.62f, 0.78f, 0.95f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch2VolumePath, 0f);       // Oz, in full colour
            OzPost(volume.sharedProfile);
            if (volume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var sunnier))
            {
                sunnier.postExposure.Override(0.16f);
                sunnier.saturation.Override(Ch1DoorLight.k_OzSaturation);
            }
            if (volume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var ozBloom))
            {
                ozBloom.threshold.Override(1f);
                ozBloom.intensity.Override(0.55f);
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
            var director = systems.AddComponent<Ch2Director>();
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

            Set(director, "m_Road", mainRoad);
            Set(director, "m_RightRoad", rightRoad);
            SetVector2Array(director, "m_WrongRoadLine", s_Ch2Wrong);
            SetArray(director, "m_RoadSpots", spots.ToArray());
            Set(director, "m_FarmerTalk", spots.First(s => s.name == "House").GetComponentInChildren<Interactable>());
            Set(director, "m_Cornfield", cornfieldSpot);
            Set(director, "m_Fork", fork);
            Set(director, "m_ForestEdge", forestEdge);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_ScarecrowAgent", scarecrow.GetComponent<NavMeshAgent>());
            Set(director, "m_Landing", scarecrowParts.Landing);
            Set(director, "m_ScarecrowHead", scarecrowParts.Head);
            Set(director, "m_ScarecrowEye", scarecrowParts.Eye);
            var scarecrowFace = scarecrow.GetComponentInChildren<FaceExpression>();
            if (scarecrowFace != null)
                Set(director, "m_ScarecrowFace", scarecrowFace);
            Set(director, "m_ScarecrowHand", scarecrowParts.Hand);
            if (scarecrow.TryGetComponent<BodyLean>(out var lean))
                Set(director, "m_ScarecrowLean", lean);
            if (scarecrow.TryGetComponent<ScarecrowFirstSteps>(out var firstSteps))
                Set(director, "m_FirstSteps", firstSteps);
            Set(director, "m_CornField", cornfield.GetComponentInChildren<CornField>());
            BuildOzAir(farms);
            Set(director, "m_LookAtScarecrow", scarecrowParts.Look);
            Set(director, "m_LiftFromPole", scarecrowParts.Lift);
            Set(director, "m_Basket", basket);
            SetArray(director, "m_Crows", crows.ToArray());
            Set(director, "m_CrowFlight", crowFlight);
            Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png");
            Set(director, "m_IntroArt", Art("N2_Intro"));
            SetArray(director, "m_EndArt", new Object[] { Art("N2_End1"), Art("N2_End2"), Art("N2_End3") });

            if (asTile)
            {
                TileExport.SaveTile(scene, 2);
                return;
            }
            RoadClearance.Apply(scene);       // nothing grows on the yellow brick road (TEAM §9)
            EditorSceneManager.SaveScene(scene, k_Ch2ScenePath);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_Ch2ScenePath);
        }

        static UnityEngine.Localization.LocalizedString Ch2(string key) => Loc.Get("Ch2", key);

        /// <summary>Chapter 2's own colours (sRGB), named so they never overwrite another chapter's materials.</summary>
        static void Ch2Materials()
        {
            // Shared with Chapter 1's basket (Mat sets the colour each build, so name them first, in Chapter 1's colours).
            Mat("Basket", new Color(0.62f, 0.46f, 0.28f));
            Mat("Cloth", new Color(0.95f, 0.94f, 0.9f));
            Mat("Ch2_FenceBlue", new Color(0.4f, 0.56f, 0.9f));
            Mat("Ch2_OldBrick", new Color(0.7f, 0.64f, 0.46f)).SetFloat("_Smoothness", 0.08f);
            Mat("Ch2_CornStalk", new Color(0.36f, 0.6f, 0.24f));
            Mat("Ch2_CornLeaf", new Color(0.46f, 0.68f, 0.28f));
            Mat("Ch2_CornEar", new Color(0.96f, 0.82f, 0.3f));
            Mat("Ch2_Straw", new Color(0.92f, 0.78f, 0.36f));
            Mat("Ch2_Sack", new Color(0.9f, 0.84f, 0.7f));
            Mat("Ch2_SuitBlue", new Color(0.32f, 0.44f, 0.72f));      // "a blue suit of clothes, worn and faded"
            Mat("Ch2_BootBlue", new Color(0.2f, 0.28f, 0.5f));
            Mat("Ch2_Ink", new Color(0.08f, 0.08f, 0.1f));
            Mat("Ch2_Crow", new Color(0.06f, 0.06f, 0.08f)).SetFloat("_Smoothness", 0.4f);
            Mat("Ch2_Beak", new Color(0.85f, 0.6f, 0.2f));
            Mat("Ch2_Hay", new Color(0.9f, 0.76f, 0.38f));
            Mat("Ch2_WellStone", new Color(0.52f, 0.6f, 0.72f));
        }

        // ---------------------------------------------------------------- Roads

        /// <summary>Radius of the round brick plaza at the fork (Chapter 1's); the old road starts under its rim.</summary>
        const float k_Ch2PlazaRadius = 2.6f;
        const string k_OldRoadMeshPath = "Assets/_Project/Art/Graybox/Ch2_OldRoadBricks.asset";
        const string k_PlazaMeshPath = "Assets/_Project/Art/Graybox/Ch2_Plaza.asset";

        /// <summary>
        /// The yellow brick road, one unbroken Blender module from the south through the fork to the forest; a round
        /// brick plaza over it at the fork (Chapter 1's spiral plaza, all yellow), so the two roads part from a
        /// place instead of one road's bricks lying on the other's (the user, 2026-10-28); and the old road
        /// from the plaza's rim to the farm: single bricks laid in courses in the grass, thinning out little by
        /// little over its whole length (no dirt track: the user, 2026-10-31, wanted plain grass from the fork to the end), so "aren't the bricks that way yellower?" is something you can see.
        /// Walked on, so no colliders.
        /// </summary>
        static void BuildCh2Roads(Transform parent, out RoadPath mainRoad, out RoadPath rightRoad, out Transform fork)
        {
            var paths = new GameObject("Paths").transform;
            paths.SetParent(parent);
            mainRoad = BrickRoad("Yellow", paths, s_Ch2Road, 0.055f);
            rightRoad = mainRoad;
            // Just above the road's kerbs, so both legs of the road run on under it with nothing poking through
            // (PlazaJoin; the user, 2026-10-30: the two roads going south met the plaza badly, the old road well).
            Ch2Plaza(paths, OnGround(k_Ch2Fork.x, k_Ch2Fork.y), PlazaJoin.PlazaLift(0.055f));

            // The old road starts under the plaza's rim, the same way every road meets a plaza.
            var wrongAll = PlazaJoin.RoadFrom(Curve(k_Ch2WrongBends), k_Ch2Fork, k_Ch2PlazaRadius);
            OldRoadPaving(paths, wrongAll);
            fork = Marker("Fork", paths, OnGround(k_Ch2Fork.x, k_Ch2Fork.y));
        }

        /// <summary>Chapter 1's round spiral plaza (Blender), every brick in the yellow road's colours; a little above the road.</summary>
        static void Ch2Plaza(Transform parent, Vector3 centre, float lift)
        {
            string path = $"{k_RoadModels}/SM_PlazaYellow.fbx";
            var module = RoadModule(path);
            if (module == null)
                return;
            var plaza = new GameObject("BrickPlaza", typeof(MeshFilter), typeof(MeshRenderer));
            plaza.transform.SetParent(parent);
            plaza.transform.position = centre + Vector3.up * lift;
            plaza.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // Laid on the ground's own slope (PlazaJoin.LaidOnGround: a flat disc floated over the grass on the low
            // side, and the road cut a line across it on the high side). Saved as a mesh of its own (the tile's land
            // is flattened towards the seams, so it has one too).
            var bent = PlazaJoin.LaidOnGround(module, plaza.transform, (x, z) => OnGround(x, z).y);
            bent.name = "Ch2_Plaza";
            string meshPath = TileExport.IsBuilding ? k_PlazaMeshPath.Replace(".asset", "_Tile.asset") : k_PlazaMeshPath;
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null)
                AssetDatabase.CreateAsset(bent, meshPath);
            else
            {
                EditorUtility.CopySerialized(bent, saved);
                Object.DestroyImmediate(bent);
                bent = saved;
            }
            plaza.GetComponent<MeshFilter>().sharedMesh = bent;
            // The module's slots carry three palettes (M_RoadYellow/Red/Green_Brick0..Kerb); all take the yellow road's own materials.
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var slots = new[] { "Brick0", "Brick1", "Brick2", "Mortar", "Kerb" };
            plaza.GetComponent<MeshRenderer>().sharedMaterials = source.Select((m, i) =>
            {
                string slot = slots.FirstOrDefault(s => m != null && m.name.EndsWith(s)) ?? slots[Mathf.Min(i, slots.Length - 1)];
                return s_Materials.TryGetValue("RoadYellow_" + slot, out var own) ? own : m;
            }).ToArray();
        }

        /// <summary>
        /// The old road's paving, one mesh (saved at k_OldRoadMeshPath): bricks 24 x 12 cm laid crosswise in running
        /// bond from the plaza's rim, every course at first, then fewer and fewer, edges first, the survivors
        /// skewed and sunk into the ground, until near the farm gate only a stray brick or two is left.
        /// Its kerbs go the same way, long bricks along both edges, gaps opening as it goes (N-16: the fork had lost them).
        /// Three brick colours and the kerb (the yellow road's Brick0-2 and Kerb materials). Not solid.
        /// </summary>
        static void OldRoadPaving(Transform parent, Vector2[] line)
        {
            const float course = 0.135f, brickLong = 0.24f, brickShort = 0.12f, joint = 0.015f, halfWidth = 1.08f;
            var lengths = new float[line.Length];
            for (int i = 1; i < line.Length; i++)
                lengths[i] = lengths[i - 1] + Vector2.Distance(line[i - 1], line[i]);
            float total = lengths[^1];
            Vector2 At(float s, out Vector2 forward)
            {
                int i = 1;
                while (i < line.Length - 1 && lengths[i] < s)
                    i++;
                forward = (line[i] - line[i - 1]).normalized;
                float t = Mathf.InverseLerp(lengths[i - 1], lengths[i], s);
                return Vector2.Lerp(line[i - 1], line[i], t);
            }
            const float start = 0f;      // the line already starts under the plaza's rim (PlazaJoin.RoadFrom)

            var random = new System.Random(23);
            float R() => (float)random.NextDouble();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, List<int> tris)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                normals.AddRange(new[] { normal, normal, normal, normal });
                foreach (var v in new[] { a, b, c, d })
                    uvs.Add(new Vector2(v.x, v.z) * 0.5f);
                tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            void Brick(Vector3 centre, Vector3 across, Vector3 along, float height, List<int> tris, float wide = brickLong, float deep = brickShort)
            {
                var x = across * (wide / 2f);
                var z = along * (deep / 2f);
                var top = centre + Vector3.up * (height / 2f);
                var bottom = centre - Vector3.up * (height / 2f);
                Quad(top - x - z, top - x + z, top + x + z, top + x - z, Vector3.up, tris);
                Quad(bottom - x + z, top - x + z, top - x - z, bottom - x - z, -across, tris);
                Quad(bottom + x - z, top + x - z, top + x + z, bottom + x + z, across, tris);
                Quad(bottom - x - z, top - x - z, top + x - z, bottom + x - z, -along, tris);
                Quad(bottom + x + z, top + x + z, top - x + z, bottom - x + z, along, tris);
            }

            int row = 0;
            for (float s = start; s < total - 1f; s += course, row++)
            {
                var centreLine = At(s, out var forward);
                var right = new Vector2(forward.y, -forward.x);
                // How much paving is left here: whole for a good way past the plaza, half way about 60% along, nothing at the gate.
                float t = Mathf.Clamp01((s - start) / (total - 1f - start));
                float left = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.97f, t));
                float offset = (row % 2) * (brickLong + joint) / 2f;
                for (float a = -halfWidth - offset; a < halfWidth; a += brickLong + joint)
                {
                    float across = a + brickLong / 2f;
                    if (Mathf.Abs(across) > halfWidth - brickLong * 0.35f)
                        continue;
                    float edge = Mathf.Abs(across) / halfWidth;
                    float keep = left * (1f - 0.7f * edge * edge * (1f - left));
                    if (t > 0.02f && R() > keep)
                        continue;
                    // The fewer there are, the more the survivors have shifted, turned and sunk.
                    float loose = 1f - left;
                    var p = centreLine + right * (across + (R() - 0.5f) * 0.08f * loose) + forward * (R() - 0.5f) * 0.1f * loose;
                    float yaw = (R() - 0.5f) * (4f + 70f * loose * loose);
                    var along = Quaternion.Euler(0f, -yaw, 0f) * new Vector3(forward.x, 0f, forward.y);
                    var acrossDir = Vector3.Cross(Vector3.up, along);
                    float height = 0.06f;
                    float sink = Mathf.Lerp(0.04f, 0.0f, left) + R() * 0.01f;
                    var centre = new Vector3(p.x, OzLand.GroundHeight(p.x, p.y) + 0.065f - height / 2f - sink, p.y);
                    Brick(centre, acrossDir, along, height, triangles[random.Next(3)]);
                }
            }

            // The kerbs: end to end while the paving is whole, then broken runs, tilted and sunk, gone before the paving is.
            const float kerbLong = 0.42f, kerbWide = 0.11f, kerbHeight = 0.1f;
            foreach (float side in new[] { -1f, 1f })
                for (float s = start; s < total - 1f; s += kerbLong + joint)
                {
                    float t = Mathf.Clamp01((s - start) / (total - 1f - start));
                    float left = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.8f, t));
                    if (t > 0.02f && R() > left)
                        continue;
                    float loose = 1f - left;
                    var centreLine = At(s + kerbLong / 2f, out var forward);
                    var right = new Vector2(forward.y, -forward.x);
                    var p = centreLine + right * side * (halfWidth + kerbWide / 2f + (R() - 0.5f) * 0.1f * loose);
                    float yaw = (R() - 0.5f) * (2f + 30f * loose * loose);
                    var along = Quaternion.Euler(0f, -yaw, 0f) * new Vector3(forward.x, 0f, forward.y);
                    float sink = Mathf.Lerp(0f, 0.05f, loose) + R() * 0.008f;
                    var centre = new Vector3(p.x, OzLand.GroundHeight(p.x, p.y) + 0.065f + PlazaJoin.KerbRise - kerbHeight / 2f - sink, p.y);
                    Brick(centre, Vector3.Cross(Vector3.up, along), along, kerbHeight, triangles[3], kerbWide, kerbLong);
                }

            // The tile's land is flattened towards the seams, so its paving is a mesh of its own.
            string meshPath = TileExport.IsBuilding ? k_OldRoadMeshPath.Replace(".asset", "_Tile.asset") : k_OldRoadMeshPath;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Ch2_OldRoadBricks" };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 4;
            for (int i = 0; i < 4; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);

            var paving = new GameObject("OldRoadBricks", typeof(MeshFilter), typeof(MeshRenderer));
            paving.transform.SetParent(parent);
            paving.GetComponent<MeshFilter>().sharedMesh = mesh;
            paving.GetComponent<MeshRenderer>().sharedMaterials = new[] { "Brick0", "Brick1", "Brick2", "Kerb" }
                .Select(slot => s_Materials.TryGetValue("RoadYellow_" + slot, out var m) ? m : Mat("Ch2_OldBrick", new Color(0.7f, 0.64f, 0.46f))).ToArray();
        }

        // ---------------------------------------------------------------- The big map's tile

        /// <summary>Where the road crosses the tile's seams (Scripts/World/WorldLayout.cs, chapter 2's entry and exit).</summary>
        static readonly Vector2 k_Ch2Entry = new(2f, -54f), k_Ch2Exit = new(3f, 55f);

        /// <summary>
        /// The tile's invisible walls (solid boxes on Ignore Raycast, so the NavMesh is baked without them), in place of
        /// the meadow's round one: the same circle, radius 48, but open where the road leaves it south and north, and
        /// from each opening two walls 8 m either side of the road run on to the seam, where the next chapter's
        /// tile takes over. Only built for the tile.
        /// </summary>
        static void BuildCh2TileCorridor(Transform parent)
        {
            const float radius = 48f, half = 8f;
            var boundary = new GameObject("TileBoundary").transform;
            boundary.SetParent(parent);
            int index = 0;
            void Wall(Vector2 a, Vector2 b)
            {
                float length = Vector2.Distance(a, b);
                if (length < 0.01f)
                    return;
                var wall = new GameObject("Wall" + index++) { layer = k_IgnoreRaycastLayer };
                wall.transform.SetParent(boundary);
                var middle = (a + b) / 2f;
                wall.transform.SetPositionAndRotation(OnGround(middle.x, middle.y, 2f), Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
                wall.AddComponent<BoxCollider>().size = new Vector3(0.5f, 12f, length + 0.5f);
            }
            void Arc(float from, float to)
            {
                int steps = Mathf.CeilToInt(Mathf.Abs(to - from) / 0.18f);
                for (int i = 0; i < steps; i++)
                {
                    float a0 = Mathf.Lerp(from, to, (float)i / steps), a1 = Mathf.Lerp(from, to, (float)(i + 1) / steps);
                    Wall(new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius);
                }
            }
            float Up(float x) => Mathf.Sqrt(radius * radius - x * x);
            // The four corners where the corridors leave the circle.
            var southEast = new Vector2(k_Ch2Entry.x + half, -Up(k_Ch2Entry.x + half));
            var southWest = new Vector2(k_Ch2Entry.x - half, -Up(k_Ch2Entry.x - half));
            var northEast = new Vector2(k_Ch2Exit.x + half, Up(k_Ch2Exit.x + half));
            var northWest = new Vector2(k_Ch2Exit.x - half, Up(k_Ch2Exit.x - half));
            float Angle(Vector2 p) => Mathf.Atan2(p.y, p.x);
            // East half: north-east corner round by the east to the south-east one; west half likewise round by the west.
            Arc(Angle(northEast), Angle(southEast));
            Arc(Angle(southWest) + Mathf.PI * 2f, Angle(northWest));
            // The corridors, out to the seams.
            Wall(southEast, new Vector2(southEast.x, k_Ch2Entry.y));
            Wall(southWest, new Vector2(southWest.x, k_Ch2Entry.y));
            Wall(northEast, new Vector2(northEast.x, k_Ch2Exit.y));
            Wall(northWest, new Vector2(northWest.x, k_Ch2Exit.y));
        }

        // ---------------------------------------------------------------- Farms

        /// <summary>
        /// A Munchkin fence "painted a dainty blue color" between two points on the ground: Chapter 1's Tripo bays
        /// (FenceBay, solid, one box each), as many as fit, each stretched a little so the run ends on `to`.
        /// </summary>
        static GameObject Fence(Transform parent, Vector2 from, Vector2 to)
        {
            var root = new GameObject("Fence");
            root.transform.SetParent(parent);
            var run = to - from;
            int bays = Mathf.Max(1, Mathf.RoundToInt(run.magnitude / 2f));
            float stretch = run.magnitude / (2f * bays);
            var along = new Vector3(run.x, 0f, run.y).normalized;
            for (int i = 0; i < bays; i++)
            {
                var foot = from + run * ((float)i / bays);
                var bay = FenceBay(root.transform, OnGround(foot.x, foot.y), along);
                if (bay != null)
                    bay.transform.localScale = new Vector3(stretch, 1f, 1f);
            }
            return root;
        }

        /// <summary>
        /// Things by the road Dorothy remarks on, south to north: a blue-stone well, haystacks, and a
        /// Munchkin by his gate who bows. Well and haystacks are solid; the figure is a story figure
        /// (capsule, kinematic). Returns the spots the director watches, named Well, Hay, House.
        /// </summary>
        /// <summary>The Munchkin at his gate: one of Chapter 1's own-faced Tripo Munchkins (ART-127), not the old ART-124 one.</summary>
        static string FarmerModel => System.IO.File.Exists($"{k_CharacterArt}/Munchkin/SK_MunchkinMoustache.fbx") ? "Munchkin/SK_MunchkinMoustache" : "Munchkin/SK_Munchkin";

        /// <summary>The Tripo well cut so the pail can move (well_open.py); its texture is T_StoneWellOpen_BaseColor beside it.</summary>
        const string k_WellModelName = "SM_StoneWellOpen";

        /// <summary>
        /// The well has water in it now, and F draws a pail for the bag (WellDraw; the user, 2026-11-02). The shaft had no
        /// water in it: a dark disc inside the ring. A rope from the drum to the pail. The water, rope and pail have no
        /// colliders; the capsule round the well stays.
        /// </summary>
        static void WellThatDraws(Transform well, Transform model)
        {
            var pail = model.Find("WellBucket");
            if (pail == null)
                return;
            var water = Mat("Ch2_WellWater", new Color(0.07f, 0.17f, 0.2f));
            water.SetFloat("_Smoothness", 0.96f);
            EditorUtility.SetDirty(water);
            // The water and rope hang in this plain frame. The pail stays on the model, which is a prefab instance and can't give it up; WellDraw
            // works its pail and rope in one space, so the model's root has to match this frame: at the well, upright, unscaled (Ch2Prop, yaw 0).
            var rig = new GameObject("WellRig").transform;
            rig.SetParent(well, false);
            rig.SetPositionAndRotation(well.position, Quaternion.identity);
            GameObject Disc(string name, Transform parent, Vector3 at, float across, float high)
            {
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = name;
                Object.DestroyImmediate(disc.GetComponent<Collider>());
                disc.transform.position = at;
                disc.transform.rotation = Quaternion.identity;
                // Cylinder is 2 high: half of `high` on y.
                disc.transform.localScale = new Vector3(across, high * 0.5f, across);
                disc.transform.SetParent(parent, true);
                disc.GetComponent<Renderer>().sharedMaterial = water;
                return disc;
            }
            var pailTop = pail.position;
            // The water stands just under the pail as it hangs; the pail's foot is 0.69 m under its handle.
            Disc("WellWater", rig, pailTop + Vector3.down * 0.73f, 1.18f, 0.01f);
            var inPail = Disc("PailWater", pail, pailTop + Vector3.down * 0.42f, 0.29f, 0.01f);
            inPail.SetActive(false);

            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.name = "WellRope";
            Object.DestroyImmediate(rope.GetComponent<Collider>());
            rope.transform.SetParent(rig, false);
            rope.GetComponent<Renderer>().sharedMaterial = Mat("Ch2_WellRope", new Color(0.46f, 0.36f, 0.22f));
            rope.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var spot = Spot("DrawWater", well, well.position + Vector3.up * 1f, UI("ui_prompt_draw"), 2.1f, null);
            well.gameObject.AddComponent<WellDraw>().Configure(spot, pail, rope.transform, inPail,
                rig.InverseTransformPoint(pailTop + Vector3.up * 0.1f), UI("bag_full"), UI("ach_draw_water"));
        }

        static List<Transform> BuildRoadside(Transform parent)
        {
            var spots = new List<Transform>();
            var roadside = new GameObject("Roadside").transform;
            roadside.SetParent(parent);

            // The well: a ring of blue stone, two posts and a little roof, a bucket on the rim. Its own root
            // ("Well", the director's spot) holds SM_StoneWell, which the Tripo model replaces in place.
            var well = new GameObject("Well").transform;
            well.SetParent(roadside);
            well.position = OnGround(k_WellSpot.x, k_WellSpot.z);
            var wellModel = Ch2Prop(k_WellModelName, well, well.position, 0f, placeholder =>
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Ring";
                Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.transform.SetParent(placeholder, false);
                ring.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                ring.transform.localScale = new Vector3(1.4f, 0.4f, 1.4f);
                ring.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch2_WellStone"];
                foreach (int side in new[] { -1, 1 })
                    Box("Post", placeholder, placeholder.position + new Vector3(side * 0.6f, 1.3f, 0f), new Vector3(0.1f, 1.6f, 0.1f), "Wood", collider: false);
                Box("Roof", placeholder, placeholder.position + new Vector3(0f, 2.15f, 0f), new Vector3(1.7f, 0.08f, 1.1f), "Ch2_FenceBlue", collider: false);
                Box("Bucket", placeholder, placeholder.position + new Vector3(0.35f, 0.92f, 0.3f), new Vector3(0.24f, 0.24f, 0.24f), "Wood", collider: false);
            });
            // Solid: a capsule round the stone ring and posts, sized from whichever model is there (the Tripo
            // well is 2.1 x 2.2 x 1.75 m, the placeholder 1.7 x 2.2 x 1.4).
            AddBoundsCapsule(wellModel.gameObject, 0.95f);
            WellThatDraws(well, wellModel);
            spots.Add(well);

            // Haystacks "piled up like little hills": three stacks, solid, the tallest a little over 2 m, in the
            // gap of the east roadside fence so nothing stands between them and the road. The spot (the
            // director's "Hay") stays near the road; the stacks stand east of it.
            var hay = new GameObject("Hay").transform;
            hay.SetParent(roadside);
            hay.position = OnGround(k_HaySpot.x, k_HaySpot.z);
            foreach (var (offset, size) in new[] { (new Vector3(1.4f, 0f, -0.5f), 2.7f), (new Vector3(3.1f, 0f, 2.0f), 2.0f), (new Vector3(3.3f, 0f, -2.6f), 1.8f) })
            {
                var p = hay.position + offset;
                Haystack(hay, OnGround(p.x, p.z), size);
            }
            spots.Add(hay);

            // Fences along the road, with a gate in front of the first house and a Munchkin at it.
            foreach (var (from, to) in new[] {
                (new Vector2(4.5f, -40f), new Vector2(4.5f, -30f)), (new Vector2(-7f, -42f), new Vector2(-6.5f, -33f)),
                (new Vector2(-6f, -30f), new Vector2(-4.5f, -20f)), (new Vector2(4.5f, -24f), new Vector2(4.8f, -16f)),
                (new Vector2(6.5f, -16f), new Vector2(12f, -16f)) })
                Fence(roadside, from, to);
            var munchkin = StoryFigure("MunchkinFarmer", roadside, OnGround(k_MunchkinSpot.x, k_MunchkinSpot.z, k_FigureHalfHeight), 270f,
                new Color(0.3f, 0.44f, 0.84f), k_FigureHalfHeight, new Color(0.26f, 0.38f, 0.74f), FarmerModel, 1f, out _);
            munchkin.name = "House";      // the director's spot name: the house he came out of is behind him
            // F to have a word with him, as with Chapter 1's Munchkins at home (Ch2Director.FarmerChat).
            Spot("Talk", munchkin, munchkin.position + Vector3.up * 0.3f, Ch2("ch2_prompt_chat"), 1.8f,
                munchkin.GetComponentsInChildren<Renderer>().FirstOrDefault());
            spots.Add(munchkin);
            return spots;
        }

        /// <summary>
        /// The cornfield: rows of ripe corn (not solid) inside a blue fence that opens toward the road,
        /// three crows at the corn by the pole. Returns the field's root, the crows, and the roadside spot
        /// where Dorothy first sees the Scarecrow.
        /// </summary>
        static Transform BuildCornfield(Transform parent, out List<Transform> crows, out Transform roadsideSpot)
        {
            var field = new GameObject("Cornfield").transform;
            field.SetParent(parent);
            var r = k_Cornfield;
            // Fence round it, with the gap on the road side (east) where the Scarecrow faces.
            Fence(field, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin));
            Fence(field, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax));
            Fence(field, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax));
            Fence(field, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, k_PolePosition.z - 1.6f));
            Fence(field, new Vector2(r.xMax, k_PolePosition.z + 1.6f), new Vector2(r.xMax, r.yMax));

            var corn = new GameObject("Corn").transform;
            corn.SetParent(field);
            corn.gameObject.AddComponent<CornField>().Configure(GoldDust(corn, "Dust", new Color(1f, 0.86f, 0.45f, 0.9f), 0.018f, 0.045f, -0.012f, 1.2f, 2.6f, 0.25f));
            var random = new System.Random(31);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            // Dense rows, close enough that the ground hardly shows (ART-137: corn taller than Dorothy, a wall of it).
            for (float z = r.yMin + 0.8f; z < r.yMax - 0.5f; z += 0.7f)
                for (float x = r.xMin + 0.8f; x < r.xMax - 0.5f; x += 0.6f)
                {
                    var p = new Vector2(x + Range(-0.15f, 0.15f), z + Range(-0.15f, 0.15f));
                    // A clearing round the pole: she stands in it (F reaches 2.8 m) and he takes his first steps in it.
                    if (Vector2.Distance(p, new Vector2(k_PolePosition.x, k_PolePosition.z)) < 4f)
                        continue;
                    // A trodden lane from the fence gap to the pole: the Tripo corn (about 1.9 m) is taller than
                    // Dorothy, and without it he can't be seen from the road.
                    if (p.x > k_PolePosition.x && Mathf.Abs(p.y - k_PolePosition.z) < 1.0f)
                        continue;
                    {
                        // Ripe corn in the sun: a wall this dense shadows itself nearly black, so the stalks take no shadows from each other.
                        var stalk = CornStalk(corn, OnGround(p.x, p.y), Range(0f, 360f), Range(0.85f, 1.05f));
                        foreach (var part in stalk.GetComponentsInChildren<Renderer>())
                            part.receiveShadows = false;
                    }
                }

            // The model's picture is dark and its leaves mostly face away from the sun: ripe corn in full sun, a gold-green
            // lift of its own picture, so the field isn't the darkest thing in a bright chapter.
            var cornMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch2_CornStalk.mat");
            if (cornMaterial != null && cornMaterial.GetTexture("_BaseMap") != null)
            {
                cornMaterial.SetColor("_BaseColor", new Color(1.45f, 1.4f, 1.05f));
                cornMaterial.SetTexture("_EmissionMap", cornMaterial.GetTexture("_BaseMap"));
                cornMaterial.SetColor("_EmissionColor", new Color(0.3f, 0.3f, 0.26f));
                cornMaterial.EnableKeyword("_EMISSION");
                cornMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(cornMaterial);
            }

            // Three crows on the corn by the clearing, in sight of the road, pecking at the tassels; they fly off when
            // Toto barks. Each stands on a stalk's own top and rides its lean (N-4: their feet were on nothing, in the clearing).
            // Not solid.
            crows = new List<Transform>();
            foreach (var (dx, dz, yaw) in new[] { (2.6f, 4.3f, 200f), (1.2f, -4.8f, 340f), (-3.4f, 3.4f, 120f) })
            {
                var stalk = NearestStalk(corn, k_PolePosition + new Vector3(dx, 0f, dz));
                var crow = new GameObject("Crow") { layer = k_IgnoreRaycastLayer };
                crow.transform.SetPositionAndRotation(StalkTop(stalk), Quaternion.Euler(0f, yaw, 0f));
                var body = Box("Body", crow.transform, Vector3.zero, new Vector3(0.18f, 0.16f, 0.34f), "Ch2_Crow", collider: false);
                body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(-12f, 0f, 0f));
                Box("Head", crow.transform, Vector3.zero, new Vector3(0.12f, 0.12f, 0.14f), "Ch2_Crow", collider: false)
                    .transform.SetLocalPositionAndRotation(new Vector3(0f, 0.1f, 0.2f), Quaternion.identity);
                Box("Beak", crow.transform, Vector3.zero, new Vector3(0.04f, 0.04f, 0.1f), "Ch2_Beak", collider: false)
                    .transform.SetLocalPositionAndRotation(new Vector3(0f, 0.09f, 0.31f), Quaternion.identity);
                Box("Tail", crow.transform, Vector3.zero, new Vector3(0.1f, 0.03f, 0.16f), "Ch2_Crow", collider: false)
                    .transform.SetLocalPositionAndRotation(new Vector3(0f, 0.03f, -0.22f), Quaternion.Euler(15f, 0f, 0f));
                foreach (var child in crow.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                CrowModel(crow.transform);          // the Tripo crow (ART-133) when it is in
                crow.transform.localScale = Vector3.one * k_CrowSize;
                FeetOnRoot(crow.transform);
                CrowFlying(crow.transform);
                crow.transform.SetParent(stalk, true);
                crow.AddComponent<StalkBird>();
                crows.Add(crow.transform);
            }

            // The hidden emerald (N-90): behind the Scarecrow, between two rows, deep enough that the clearing and the lane don't show it. Not solid.
            HideEmerald(field, OnGround(k_EmeraldSpot.x, k_EmeraldSpot.y) + Vector3.up * 0.2f, 2);

            roadsideSpot = Marker("CornfieldSpot", field, OnGround(r.xMax + 0.9f, k_PolePosition.z));
            return field;
        }

        /// <summary>How much bigger than before the crows are, so a flight far over the field can be followed (N-4).</summary>
        const float k_CrowSize = 1.7f;
        /// <summary>A crow's feet sink this far into the tassel, which sways a little in the shader's wind (m).</summary>
        const float k_CrowSink = 0.04f;

        /// <summary>
        /// What makes a crow fly (N-80): its model's mesh with the Fly shape, and two wings for CrowFlight to bend. The mesh
        /// has no bones and its wings are folded (ART-133 is a perched model). Not solid, ignored layer.
        /// </summary>
        static void CrowFlying(Transform crow)
        {
            var model = crow.Find("Model");
            var filter = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            if (filter == null)
                return;
            var skin = model.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var shaped = CrowShapes(filter.sharedMesh, crow.worldToLocalMatrix * filter.transform.localToWorldMatrix, skin, out var shoulder);
            Object.DestroyImmediate(model.gameObject);
            var body = new GameObject("Flesh", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
            body.transform.SetParent(crow, false);
            body.sharedMesh = shaped;
            body.sharedMaterial = skin;
            body.localBounds = new Bounds(new Vector3(0f, 0.15f, 0f), Vector3.one * 0.8f);
            body.updateWhenOffscreen = true;
            var flight = crow.gameObject.AddComponent<CrowFlight>();
            Set(flight, "m_Body", body);
            Set(flight, "m_WingLeft", CrowWing(crow, "WingLeft"));
            Set(flight, "m_WingRight", CrowWing(crow, "WingRight"));
            var serialized = new SerializedObject(flight);
            serialized.FindProperty("m_Shoulder").vector3Value = shoulder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var child in crow.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
        }

        /// <summary>A wing: CrowFlight makes and bends its mesh; the texture is cut from ART-133 (SourceArt/blender/build/crow_wing.py).</summary>
        static MeshRenderer CrowWing(Transform crow, string name)
        {
            const string path = "Assets/_Project/Art/Environment/Ch2/T_CrowWing_BaseColor.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && (importer.wrapMode != TextureWrapMode.Clamp || !importer.alphaIsTransparency || !importer.mipMapsPreserveCoverage))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                // Far off a cut-out thins to nothing as it mips, and these are watched flying away.
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.5f;
                importer.SaveAndReimport();
            }
            var feathers = Mat("Ch2_CrowWing", Color.white);
            feathers.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            // The sheet's wing is drawn in dim light: up to the body's blue under the game's sun.
            feathers.SetColor("_BaseColor", new Color(1.7f, 1.7f, 1.95f));
            feathers.SetFloat("_Smoothness", 0.25f);
            feathers.SetFloat("_AlphaClip", 1f);
            feathers.SetFloat("_Cutoff", 0.5f);
            feathers.SetFloat("_Cull", 0f);
            feathers.EnableKeyword("_ALPHATEST_ON");
            feathers.SetOverrideTag("RenderType", "TransparentCutout");
            feathers.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(feathers);
            var wing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            wing.transform.SetParent(crow, false);
            var renderer = wing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = feathers;
            renderer.enabled = false;
            return renderer;
        }

        /// <summary>
        /// SM_Crow's mesh under its root (feet at 0, beak along +z), saved at one path so both scenes that use it keep it
        /// across a rebuild, with one blend shape. Fly: the body pitched level round its middle, the head brought back up
        /// so the beak isn't pointing at the ground, the legs drawn up, the folded wings drawn in (the spread wings take their
        /// place). Numbers read off the model's side view, as (forward from the middle of its length, height above its
        /// tail's tip). The bit of perch Tripo made with the feet (tan, under them) is left out: it stands on the corn.
        /// </summary>
        static Mesh CrowShapes(Mesh source, Matrix4x4 bake, Material skin, out Vector3 shoulder)
        {
            const string folder = "Assets/_Project/Art/Graybox/Ch2_Crow";
            const string path = folder + "/SM_CrowFlight.asset";
            ProjectSetup.EnsureFolder(folder);
            var mesh = new Mesh { name = "SM_CrowFlight", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(Enumerable.Range(0, source.subMeshCount).Select(sub => new CombineInstance { mesh = source, subMeshIndex = sub, transform = bake }).ToArray(), true, true);
            var v = mesh.vertices;
            var n = mesh.normals;
            var uv = mesh.uv;
            var map = new Texture2D(2, 2);
            map.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(skin.GetTexture("_BaseMap"))));
            float lowest = v.Min(p => p.y), middle = (v.Min(p => p.z) + v.Max(p => p.z)) * 0.5f;
            Vector3 Side(float forward, float height) => new(0f, lowest + height, middle + forward);
            float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
            Vector3 Pivot(Vector3 p, Vector3 at, float degrees) => at + Quaternion.Euler(degrees, 0f, 0f) * (p - at);
            var heart = Side(0.0035f, 0.155f);
            var neck = Side(0.039f, 0.219f);
            var hip = Side(-0.004f, 0.085f);
            const float level = 48f, headBack = -42f, legsIn = 0.45f, wingsIn = 0.45f, bodyEdge = 0.05f;

            // The perch: tan under its feet, or out past them to the sides.
            var perch = new bool[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float height = v[i].y - lowest;
                var c = map.GetPixelBilinear(uv[i].x, uv[i].y);
                perch[i] = height < 0.085f && v[i].z - middle > -0.07f && (Mathf.Abs(v[i].x) > 0.075f || (c.r > 0.3f && c.r > c.b * 1.3f));
            }
            var triangles = mesh.triangles;
            var kept = new List<int>(triangles.Length);
            for (int t = 0; t < triangles.Length; t += 3)
                if (!perch[triangles[t]] && !perch[triangles[t + 1]] && !perch[triangles[t + 2]])
                    kept.AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
            mesh.SetTriangles(kept, 0);

            var position = new Vector3[v.Length];
            var normal = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i];
                float height = p.y - lowest, forward = p.z - middle;
                float towardHead = 0.8f * (height - 0.219f) + 0.6f * (forward - 0.039f);
                float head = Step(-0.015f, 0.02f, towardHead);
                float legs = Mathf.Abs(p.x) < 0.075f && forward > -0.055f ? 1f - Step(0.06f, 0.085f, height) : 0f;
                float wings = (1f - head) * Step(0.05f, 0.08f, height) * (1f - legs);
                if (Mathf.Abs(p.x) > bodyEdge && wings > 0f)
                    p.x = Mathf.Lerp(p.x, Mathf.Sign(p.x) * (bodyEdge + (Mathf.Abs(p.x) - bodyEdge) * wingsIn), wings);
                Vector3 Whole(Vector3 q) => Pivot(q, heart, level);
                Vector3 Head(Vector3 q) => Whole(Pivot(q, neck, headBack));
                Vector3 Leg(Vector3 q) => Whole(hip + (q - hip) * legsIn);
                Vector3 Blend(Vector3 q) => Vector3.Lerp(Vector3.Lerp(Whole(q), Head(q), head), Leg(q), legs);
                position[i] = Blend(p) - v[i];
                normal[i] = (Blend(heart + n[i]) - Blend(heart)).normalized - n[i];
            }
            mesh.AddBlendShapeFrame("Fly", 100f, position, normal, null);
            shoulder = Pivot(Side(-0.012f, 0.2f), heart, level) + Vector3.right * 0.045f;
            Object.DestroyImmediate(map);
            mesh.RecalculateBounds();
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, saved);
            saved.name = "SM_CrowFlight";
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(saved);
            return saved;
        }

        /// <summary>The corn plant standing nearest `spot`.</summary>
        static Transform NearestStalk(Transform corn, Vector3 spot)
        {
            Transform best = null;
            float nearest = float.MaxValue;
            foreach (Transform child in corn)
            {
                if (child.GetComponentInChildren<MeshFilter>() == null)
                    continue;
                float d = Vector2.Distance(new Vector2(child.position.x, child.position.z), new Vector2(spot.x, spot.z));
                if (d < nearest)
                {
                    nearest = d;
                    best = child;
                }
            }
            return best;
        }

        /// <summary>The top of a corn plant's stem: its highest point within a hand of its own upright, not a leaf's tip out to one side.</summary>
        static Vector3 StalkTop(Transform stalk)
        {
            const float reach = 0.22f;
            var top = stalk.position;
            top.y = float.MinValue;
            foreach (var filter in stalk.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                    continue;
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var p = filter.transform.TransformPoint(vertex);
                    if (p.y > top.y && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(stalk.position.x, stalk.position.z)) < reach)
                        top = p;
                }
            }
            return top + Vector3.down * k_CrowSink;
        }

        /// <summary>
        /// Slides a bird's model so its claws are at its root: the root is its feet, and it turns about them. The claws are
        /// the lowest points under its body, not its lowest of all: a crow's tail hangs lower than its feet.
        /// </summary>
        static void FeetOnRoot(Transform bird)
        {
            const float underBody = 0.16f, clawHeight = 0.02f;
            var model = bird.Find("Model");
            var renderer = model != null ? model.GetComponentInChildren<Renderer>() : null;
            var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
                return;
            var body = renderer.bounds.center;
            var under = filter.sharedMesh.vertices.Select(v => filter.transform.TransformPoint(v))
                .Where(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(body.x, body.z)) < underBody).ToList();
            if (under.Count == 0)
                return;
            float lowest = under.Min(p => p.y);
            var low = under.Where(p => p.y < lowest + clawHeight).ToList();
            var claws = low.Aggregate(Vector3.zero, (a, b) => a + b) / low.Count;
            model.position += bird.position - claws;
        }

        struct ScarecrowParts
        {
            public Transform Landing;
            public Transform Head;
            public Transform Eye;
            public Transform Hand;
            public Interactable Look;
            public Interactable Lift;
        }

        /// <summary>
        /// The Scarecrow on his pole (book chapter III): a sack head with a painted face, an old pointed
        /// blue Munchkin hat, a faded blue suit stuffed with straw, boots with blue tops, arms out along
        /// the crossbar. His root's pivot is at his feet, lifted above the corn; solid (capsule, kinematic),
        /// with a NavMesh agent and follower that stay off until Dorothy lifts him down, on the ignored
        /// layer so the NavMesh isn't baked round him. The pole and crossbar stay behind, solid. `yaw`
        /// is where he faces (90: east, toward the road). Plain geometry until the Tripo model (ART-132).
        /// </summary>
        static Transform BuildScarecrow(Transform parent, Vector3 polePosition, float yaw, out ScarecrowParts parts)
        {
            var ground = OnGround(polePosition.x, polePosition.z);
            var facing = Quaternion.Euler(0f, yaw, 0f);

            // The pole, stuck in the ground, and the crossbar his arms rest on. He hangs "high on a pole", his feet
            // k_FeetUp above the ground, so the Tripo corn (up to 2 m) does not hide him from the road.
            const float k_FeetUp = 1.25f;
            float poleHalf = (k_FeetUp + 1.9f) / 2f;
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(parent);
            pole.transform.SetPositionAndRotation(ground + new Vector3(0f, poleHalf, 0f) - facing * Vector3.forward * 0.22f, facing);
            pole.transform.localScale = new Vector3(0.12f, poleHalf, 0.12f);
            var crossbar = Box("Crossbar", pole.transform, ground + new Vector3(0f, k_FeetUp + 1.2f, 0f) - facing * Vector3.forward * 0.22f, new Vector3(1.7f, 0.08f, 0.08f), "Wood");
            crossbar.transform.rotation = facing;
            // What is seen is the modelled pole (top 3.15 m, crossbar 2.45 m, as these); these two stay as its colliders, solid.
            foreach (var part in new[] { pole, crossbar })
            {
                Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(part.GetComponent<MeshFilter>());
            }
            // His arms lie along the bar at 2.31 m (PivotPose), 0.19 m in front of where the pole stood; the model's bar is at 2.45 m, 0.06 m
            // in front of its pole. So it sits this much lower, its foot further in the ground, and this much closer, the pole at his back ("in my back").
            WoodModel("SM_ScarecrowPole", parent, ground - facing * Vector3.forward * (0.22f - 0.08f) + Vector3.down * 0.14f, facing);

            var root = new GameObject("Scarecrow") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(ground + new Vector3(0f, k_FeetUp, 0f), facing);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.85f, 0f);
            capsule.radius = 0.3f;
            capsule.height = 1.7f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();           // the chapter's NavMesh is baked for Toto's type
            agent.radius = 0.3f;
            agent.height = 1.7f;
            agent.speed = 2.4f;
            agent.acceleration = 16f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 1.6f;
            agent.enabled = false;
            var follower = root.AddComponent<CompanionFollower>();
            SetFloat(follower, "m_FollowDistance", 3.0f);
            SetFloat(follower, "m_CatchUpDistance", 7f);
            SetFloat(follower, "m_WalkSpeed", 2.4f);
            SetFloat(follower, "m_RunSpeed", 4.6f);
            follower.enabled = false;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            Renderer bodyRendererOverride = null;
            GameObject Part(string name, Transform under, Vector3 local, Vector3 size, string material, Vector3? euler = null)
            {
                var part = Box(name, under, Vector3.zero, size, material, collider: false);
                part.transform.SetLocalPositionAndRotation(local, Quaternion.Euler(euler ?? Vector3.zero));
                return part;
            }
            // Boots with blue tops, legs, the stuffed suit, straw poking out at every cuff.
            foreach (int side in new[] { -1, 1 })
            {
                Part("Boot", visual, new Vector3(side * 0.12f, 0.1f, 0.05f), new Vector3(0.18f, 0.2f, 0.32f), "Ch2_BootBlue");
                Part("Leg", visual, new Vector3(side * 0.12f, 0.5f, 0f), new Vector3(0.17f, 0.62f, 0.17f), "Ch2_SuitBlue");
                Part("Straw", visual, new Vector3(side * 0.12f, 0.22f, 0.02f), new Vector3(0.22f, 0.06f, 0.22f), "Ch2_Straw");
                Part("Arm", visual, new Vector3(side * 0.56f, 1.2f, 0f), new Vector3(0.62f, 0.14f, 0.14f), "Ch2_SuitBlue", new Vector3(0f, 0f, side * 6f));
                Part("Straw", visual, new Vector3(side * 0.92f, 1.19f, 0f), new Vector3(0.14f, 0.18f, 0.18f), "Ch2_Straw");
            }
            var body = Part("Body", visual, new Vector3(0f, 1.0f, 0f), new Vector3(0.5f, 0.64f, 0.3f), "Ch2_SuitBlue");
            Part("Straw", visual, new Vector3(0f, 1.33f, 0f), new Vector3(0.3f, 0.06f, 0.26f), "Ch2_Straw");
            // The head: the sack, the painted face (one eye winks, so it has its own transform), the hat.
            var head = new GameObject("Head").transform;
            head.SetParent(visual, false);
            head.localPosition = new Vector3(0f, 1.52f, 0f);
            Part("Sack", head, Vector3.zero, new Vector3(0.34f, 0.36f, 0.32f), "Ch2_Sack");
            Part("EyeL", head, new Vector3(-0.08f, 0.05f, 0.165f), new Vector3(0.06f, 0.07f, 0.02f), "Ch2_Ink");
            var eye = Part("EyeR", head, new Vector3(0.08f, 0.05f, 0.165f), new Vector3(0.06f, 0.07f, 0.02f), "Ch2_Ink");
            Part("Nose", head, new Vector3(0f, -0.02f, 0.17f), new Vector3(0.05f, 0.06f, 0.03f), "Ch2_Ink");
            Part("Mouth", head, new Vector3(0f, -0.1f, 0.165f), new Vector3(0.16f, 0.025f, 0.02f), "Ch2_Ink");
            var hat = new GameObject("Hat").transform;
            hat.SetParent(head, false);
            hat.localPosition = new Vector3(0f, 0.17f, 0f);
            hat.localRotation = Quaternion.Euler(0f, 0f, -8f);           // sits a little askew
            void Tier(string name, float y, float radius, float height, string material)
            {
                var tier = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tier.name = name;
                Object.DestroyImmediate(tier.GetComponent<Collider>());
                tier.transform.SetParent(hat, false);
                tier.transform.localPosition = new Vector3(0f, y, 0f);
                tier.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
                tier.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
            }
            Tier("Brim", 0.01f, 0.3f, 0.02f, "Ch2_SuitBlue");
            Tier("Crown1", 0.12f, 0.16f, 0.2f, "Ch2_SuitBlue");
            Tier("Crown2", 0.3f, 0.1f, 0.18f, "Ch2_SuitBlue");
            Tier("Crown3", 0.44f, 0.05f, 0.12f, "Ch2_SuitBlue");
            var handMarker = Marker("Hand", visual, Vector3.zero);
            handMarker.localPosition = new Vector3(-0.6f, 1.08f, 0.12f);
            // The Tripo model when it is in (OzProps.ScarecrowModel): on the pole his arms lie along the
            // crossbar (invisible shoulder pivots, PivotPose, the Animator held still) until he is lifted down
            // and his agent comes on; then he walks with the shared clips. The basket goes in his left hand.
            var model = ScarecrowModel(root.transform, visual);
            if (model != null)
            {
                var shoulderL = new GameObject("ShoulderL").transform;
                shoulderL.SetParent(visual, false);
                shoulderL.localRotation = Quaternion.Euler(0f, 0f, -84f);       // out along the bar, drooping a little
                var shoulderR = new GameObject("ShoulderR").transform;
                shoulderR.SetParent(visual, false);
                shoulderR.localRotation = Quaternion.Euler(0f, 0f, 84f);
                model.AddComponent<PivotPose>().Configure(head, shoulderL, shoulderR, null, null, agent, directArms: true, limbsOnlyWhileFrozen: true);
                var hand = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
                var grip = BoneMount("Hand", hand, hand.position, root.transform.rotation);
                Object.DestroyImmediate(handMarker.gameObject);
                handMarker = grip;
                bodyRendererOverride = model.GetComponentInChildren<SkinnedMeshRenderer>();
                root.AddComponent<BodyLean>().Configure(model.GetComponent<Animator>(), root.transform);
                // Straw flies when he comes off the pole and when he lands. Bits of dust: no collider.
                var straw = GoldDust(root.transform, "Straw", new Color(0.95f, 0.78f, 0.36f, 1f), 0.025f, 0.07f, 0.16f, 0.9f, 2f, 0.9f);
                root.AddComponent<ScarecrowFirstSteps>().Configure(model.GetComponent<Animator>(), model.GetComponent<PivotPose>(), root.GetComponent<HumanoidAnimator>(), straw);
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // Where he is set down: between the pole and the road, on the ground.
            var landing = Marker("Landing", parent, Vector3.zero);
            var landAt = ground + facing * Vector3.forward * 1.3f;
            landing.position = OnGround(landAt.x, landAt.z);

            var bodyRenderer = bodyRendererOverride != null ? bodyRendererOverride : body.GetComponent<Renderer>();
            var look = Spot("LookAtScarecrow", parent, ground + facing * Vector3.forward * 0.6f + Vector3.up * (k_FeetUp + 0.7f), Ch2("ch2_prompt_look"), 3.6f, bodyRenderer);
            var lift = pole.AddComponent<Interactable>();
            lift.Configure(Ch2("ch2_prompt_free"), InteractionKind.Hold, 2.8f, bodyRenderer, 1.8f, root.transform);

            parts = new ScarecrowParts { Landing = landing, Head = head, Eye = eye.transform, Hand = handMarker, Look = look, Lift = lift };
            return root.transform;
        }

        /// <summary>Between the two roads, in plain sight of the fork; it lay across the old road (the user, 2026-11-02: clear that road).</summary>
        static readonly Vector2 k_SignpostSpot = new(-1.4f, 21f);
        /// <summary>Along the wedge between the roads, its broken end to the fork: 2.1 m at least from each road's centre line, end to end (road half width 1.6).</summary>
        const float k_SignpostYaw = 5f;

        /// <summary>The signpost at the fork, blown over and broken off at its stump: post and stump solid, the boards not.</summary>
        static GameObject BuildFallenSignpost(Transform parent, Vector3 at, float yaw)
        {
            var root = new GameObject("FallenSignpost");
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(OnGround(at.x, at.z), Quaternion.Euler(0f, yaw, 0f));
            WoodModel("SM_FallenSignpost", root.transform, root.transform.position, root.transform.rotation);
            var post = root.AddComponent<BoxCollider>();
            post.center = new Vector3(0f, 0.09f, 0f);
            post.size = new Vector3(0.2f, 0.18f, 2.4f);
            var stump = root.AddComponent<BoxCollider>();
            stump.center = new Vector3(0.03f, 0.2f, -1.58f);
            stump.size = new Vector3(0.18f, 0.5f, 0.18f);
            return root;
        }

        /// <summary>
        /// The farm the old road leads to, coming from the north: a fence across its end with a shut gate (solid), the
        /// west farmhouse and a haystack (solid) behind. Plainly someone's yard, so plainly not the way to the Emerald
        /// City; the player turns back. No wall or sign needed.
        /// </summary>
        static void BuildFarmGate(Transform parent, Vector2 roadEnd)
        {
            var farm = new GameObject("Farmyard").transform;
            farm.SetParent(parent);
            Fence(farm, roadEnd + new Vector2(-5f, -1.5f), roadEnd + new Vector2(-1.2f, -1.5f));
            Fence(farm, roadEnd + new Vector2(1.2f, -1.5f), roadEnd + new Vector2(7f, -1.5f));
            // The shut gate between the two fence ends: one more bay of the same fence (solid).
            Fence(farm, roadEnd + new Vector2(-1.2f, -1.5f), roadEnd + new Vector2(1.2f, -1.5f)).name = "Gate";
            Haystack(farm, OnGround(roadEnd.x - 3f, roadEnd.y - 5f), 2f);
        }

        // ---------------------------------------------------------------- Props the Tripo models replace

        const string k_Ch2Art = "Assets/_Project/Art/Environment/Ch2";

        /// <summary>One of the modelled wooden things (the pole, the signpost), which share one weathered wood. Colliders are the caller's.</summary>
        static GameObject WoodModel(string name, Transform parent, Vector3 at, Quaternion turn)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_Ch2Art}/{name}.fbx");
            var wood = Mat("Ch2_WeatheredWood", Color.white);
            wood.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch2Art}/T_Ch2Wood_BaseColor.png"));
            wood.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch2Art}/T_Ch2Wood_Normal.png"));
            wood.EnableKeyword("_NORMALMAP");
            wood.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(wood);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            model.name = name;
            model.transform.SetPositionAndRotation(at, turn * asset.transform.rotation);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = wood;
            return model;
        }

        /// <summary>
        /// A prop under a root named `name` (SM_CornStalk, SM_StoneWell, SM_Haystack), origin on the centre of
        /// its base: the Tripo model at k_Ch2Art/name.fbx (textured by T_&lt;name minus SM_&gt;_BaseColor.png) when it
        /// is there, otherwise the plain placeholder `build` makes under the root. Sizes are in
        /// docs/chapters/ch2_scarecrow.md. Colliders are the caller's.
        /// </summary>
        static Transform Ch2Prop(string name, Transform parent, Vector3 ground, float yaw, System.Action<Transform> build, float scale = 1f)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_Ch2Art}/{name}.fbx");
            Transform root;
            if (model != null)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(model, parent)).transform;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch2Art}/T_{name.Substring(3)}_BaseColor.png");
                if (texture != null)
                {
                    var material = Mat("Ch2_" + name.Substring(3), Color.white);
                    material.SetTexture("_BaseMap", texture);
                    material.SetFloat("_Smoothness", 0.2f);
                    EditorUtility.SetDirty(material);
                    foreach (var r in root.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = material;
                }
                root.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation);
                root.localScale = model.transform.localScale * scale;
            }
            else
            {
                root = new GameObject(name).transform;
                root.SetParent(parent);
                root.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
                build(root);
                root.localScale = Vector3.one * scale;
            }
            root.name = name;
            return root;
        }

        /// <summary>Soft specks that don't play by themselves; a script calls Emit. In the world's space, so they stay where they were thrown.</summary>
        static ParticleSystem GoldDust(Transform parent, string name, Color colour, float small, float big, float gravity, float shortest, float longest, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.25f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(small, big);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = colour;
            main.gravityModifier = gravity;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.enabled = false;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var over = dust.colorOverLifetime;
            over.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            over.color = fade;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch1_DoorLight.mat");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return dust;
        }

        /// <summary>Where the rocks are (x, z, radius): the grass doesn't grow up through them.</summary>
        static readonly List<Vector3> s_RockClearings = new();

        /// <summary>
        /// A mossy rock, about `across` metres, solid (the forest's, not the pack's orange ones, which by the road looked like
        /// painted card: the commander, 2026-11-03): Forest/SM_Rock_Mossy, modelled for this.
        /// </summary>
        static GameObject MossyRock(Transform parent, Vector3 p, float across, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Forest/SM_Rock_Mossy.fbx")
                ?? ForestUndergrowthArt.Model(ForestUndergrowthArt.Rock);
            if (asset == null)
                return null;
            var rock = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            rock.name = "MossyRock";
            rock.transform.SetPositionAndRotation(OnGround(p.x, p.z), Quaternion.Euler(0f, yaw, 0f) * asset.transform.rotation);
            var renderers = rock.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return rock;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            float grow = across / Mathf.Max(0.01f, Mathf.Max(bounds.size.x, bounds.size.z));
            rock.transform.localScale *= grow;
            AddBoundsCapsule(rock, 0.9f);
            // Bedded in the turf, not set down on it. It is a flat rock, about a third as high as it is wide: by its height, or the grass closes over it.
            rock.transform.position += Vector3.down * 0.15f * bounds.size.y * grow;
            s_RockClearings.Add(new Vector3(p.x + (bounds.center.x - p.x) * grow, p.z + (bounds.center.z - p.z) * grow, across * 0.5f));
            return rock;
        }

        /// <summary>One corn plant, about 1.9 m (SM_CornStalk): stalk, two leaves, an ear. Walked through: no collider.</summary>
        static Transform CornStalk(Transform parent, Vector3 ground, float yaw, float scale) =>
            Ch2Prop("SM_CornStalk", parent, ground, yaw, root =>
            {
                const float height = 1.9f;
                var stalk = Box("Stalk", root, root.position + Vector3.up * height / 2f, new Vector3(0.07f, height, 0.07f), "Ch2_CornStalk", collider: false);
                stalk.transform.rotation = root.rotation;
                var leaf = Box("Leaf", root, root.position + Vector3.up * height * 0.38f, new Vector3(0.9f, 0.03f, 0.14f), "Ch2_CornLeaf", collider: false);
                leaf.transform.rotation = root.rotation * Quaternion.Euler(0f, 0f, 22f);
                var leaf2 = Box("Leaf", root, root.position + Vector3.up * height * 0.6f, new Vector3(0.7f, 0.03f, 0.12f), "Ch2_CornLeaf", collider: false);
                leaf2.transform.rotation = root.rotation * Quaternion.Euler(0f, 110f, 28f);
                var ear = Box("Ear", root, root.position + Vector3.up * height * 0.68f + root.right * 0.09f, new Vector3(0.11f, 0.3f, 0.11f), "Ch2_CornEar", collider: false);
                ear.transform.rotation = root.rotation * Quaternion.Euler(0f, 0f, 12f);
            }, scale);

        /// <summary>A haystack "piled up like a little hill" (SM_Haystack): a dome `size` across. Solid: a sphere collider on its root.</summary>
        static Transform Haystack(Transform parent, Vector3 ground, float size)
        {
            var stack = Ch2Prop("SM_Haystack", parent, ground, 0f, root =>
            {
                var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dome.name = "Dome";
                Object.DestroyImmediate(dome.GetComponent<Collider>());
                dome.transform.SetParent(root, false);
                dome.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                dome.transform.localScale = new Vector3(1f, 0.8f, 1f);
                dome.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch2_Hay"];
            }, size);
            // Solid: a sphere fitted to the dome (the Tripo stack is 1.1 m across and 0.8 m high before `size`).
            var solid = stack.gameObject.AddComponent<SphereCollider>();
            solid.center = new Vector3(0f, 0.2f, 0f);
            solid.radius = 0.55f;
            return stack;
        }

        // ---------------------------------------------------------------- Fields (round two, ART-137)

        /// <summary>Wheat fields between the farms (rects, x/z), kept clear of trees and grass.</summary>
        static readonly Rect[] k_Ch2Wheat =
        {
            new(-30f, -44f, 20f, 13f), new(18f, -42f, 16f, 20f), new(-34f, -4f, 17f, 16f), new(18f, -12f, 14f, 18f),
        };

        /// <summary>
        /// The farmland of ART-137 round the road: wheat fields (GrassField, OzWheat, not solid), rows of
        /// sunflowers behind the roadside fences and round the houses (not solid), flower beds by the
        /// houses and the well (not solid), boulders along the road (solid), the blue fence round the wheat
        /// (Chapter 1's bays, solid), and a far ring of woods so the horizon is trees, not the empty edge of
        /// the land (trunks solid).
        /// </summary>
        static void BuildCh2Fields(Transform parent)
        {
            var root = new GameObject("Fields").transform;
            root.SetParent(parent);
            var random = new System.Random(43);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];

            var wheat = OzWheatMaterial();
            if (wheat != null)
            {
                var field = new GameObject("Wheat").AddComponent<GrassField>();
                field.transform.SetParent(root);
                field.Shape(new Vector2(0f, -15f), 60f, 70f, 11f, 11f, k_Ch2Wheat, 0f, 0f, 29);
                field.ScaleTufts(2f);
                GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
                field.Configure(wheat, new[] { Lane(s_Ch2Road, 2.2f), Lane(OzLand.Brook, 2f) }, System.Array.Empty<Vector3>(), System.Array.Empty<Rect>(), System.Array.Empty<Vector3>());
            }

            // Sunflowers: a row behind each roadside fence (on the far side from the road) and round each wheat field's road edge.
            var sunflowers = new GameObject("Sunflowers").transform;
            sunflowers.SetParent(root);
            void Row(Vector2 from, Vector2 to, float back)
            {
                var along = (to - from).normalized;
                var side = new Vector2(along.y, -along.x);
                // Back from the road: the side whose points are further from the road's middle.
                var mid = (from + to) / 2f;
                if (OzLand.DistanceToPolyline(mid + side, s_Ch2Road, out _) < OzLand.DistanceToPolyline(mid - side, s_Ch2Road, out _))
                    side = -side;
                float length = Vector2.Distance(from, to);
                for (float d = 0.4f; d < length; d += Range(0.9f, 1.3f))
                {
                    var p = from + along * d + side * (back + Range(-0.15f, 0.15f));
                    var look = -new Vector3(side.x, 0f, side.y);      // the heads turn to the road
                    PlaceSunflower(sunflowers, OnGround(p.x, p.y), look + new Vector3(Range(-0.3f, 0.3f), 0f, Range(-0.3f, 0.3f)), Range(0.85f, 1.1f));
                }
            }
            foreach (var (from, to) in new[] {
                (new Vector2(4.5f, -40f), new Vector2(4.5f, -30f)), (new Vector2(-7f, -42f), new Vector2(-6.5f, -33f)),
                (new Vector2(-6f, -30f), new Vector2(-4.5f, -20f)), (new Vector2(4.5f, -24f), new Vector2(4.8f, -16f)) })
                Row(from, to, 0.7f);
            foreach (var house in new[] { k_Ch2House1, k_Ch2House2 })
                for (int i = 0; i < 9; i++)
                {
                    float a = (i / 9f) * Mathf.PI * 1.4f + 2.2f;
                    var p = new Vector2(house.x + Mathf.Cos(a) * 3.6f, house.z + Mathf.Sin(a) * 3.6f);
                    PlaceSunflower(sunflowers, OnGround(p.x, p.y), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), Range(0.85f, 1.05f));
                }

            // The wheat fields' blue fences, along the side nearest the road (Chapter 1's bays, solid).
            var fences = new GameObject("FieldFences").transform;
            fences.SetParent(root);
            foreach (var w in k_Ch2Wheat)
            {
                bool east = Mathf.Abs(w.xMin) < Mathf.Abs(w.xMax);
                float x = east ? w.xMin : w.xMax;
                for (float z = w.yMin; z + 2f <= w.yMax; z += 2f)
                {
                    // No bay across the brook or down its banks (the east field's fence meets it near z = -8).
                    if (OzLand.DistanceToPolyline(new Vector2(x, z + 1f), OzLand.Brook, out _) < 2.8f)
                        continue;
                    FenceBay(fences, OnGround(x, z), Vector3.forward);
                }
            }

            // Flower beds: tight clumps by the houses' doors and round the well.
            var beds = new GameObject("FlowerBeds").transform;
            beds.SetParent(root);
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
            foreach (var bed in new[] {
                new Vector3(k_Ch2House1.x - 3f, 0f, k_Ch2House1.z - 2.5f), new Vector3(k_Ch2House1.x + 2.5f, 0f, k_Ch2House1.z - 3f),
                new Vector3(k_Ch2House2.x + 3f, 0f, k_Ch2House2.z - 2.5f), new Vector3(k_WellSpot.x + 1.4f, 0f, k_WellSpot.z + 1.5f),
                new Vector3(k_WellSpot.x + 1.8f, 0f, k_WellSpot.z - 1.2f), new Vector3(-3.2f, 0f, -12f), new Vector3(3.4f, 0f, 6f) })
                for (int i = 0; i < 9; i++)
                    Place(Pick(NatureArt.Flowers), beds, bed + new Vector3(Range(-0.9f, 0.9f), 0f, Range(-0.7f, 0.7f)), Range(0.22f, 0.32f));

            // Boulders by the road, as in ART-137's foreground (solid).
            var boulders = new GameObject("Boulders").transform;
            boulders.SetParent(root);
            for (int i = 0; i < 14; i++)
            {
                float z = Range(-42f, 40f);
                float x = (R() < 0.5f ? -1f : 1f) * Range(3.4f, 6f);
                var p = new Vector3(x, 0f, z);
                if (Ch2Bare(p) || k_Ch2Wheat.Any(w => w.Contains(new Vector2(p.x, p.z))))
                    continue;
                MossyRock(boulders, p, Range(1.1f, 1.9f), Range(0f, 360f));
            }

            // Far farmhouses between the fruit trees and the far woods (ART-137's distance): the Munchkins' round
            // blue-domed house (Chapter 1's Tripo SM_MunchkinHouse, solid capsule), its door (-z) toward the road.
            // (They stood on the tile's wall at radius 48, hidden in the trees; the commander, 2026-10-31.)
            foreach (var far in k_FarHouses)
            {
                var at = OnGround(far.x, far.y);
                var toCentre = new Vector3(-far.x, 0f, -far.y);
                BuildMunchkinHouse(root, at, Quaternion.LookRotation(-toCentre).eulerAngles.y);
                // Sunflowers in an arc before the door, none on the path to it.
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 0.5f - 1.25f;
                    if (Mathf.Abs(a) < 0.3f)
                        continue;
                    var f = at + Quaternion.LookRotation(toCentre) * new Vector3(Mathf.Sin(a) * 3.6f, 0f, Mathf.Cos(a) * 3.6f);
                    PlaceSunflower(sunflowers, OnGround(f.x, f.z), toCentre, Range(0.85f, 1.05f));
                }
            }

            // The far woods: a ring out past the farms, so every horizon is trees (trunks solid).
            var woods = new GameObject("FarWoods").transform;
            woods.SetParent(root);
            // The shared forest (ForestPlanting.cs, the commander's forest pass, 2026-10-29).
            var farForest = new Forest(woods, 29, OzLand.GroundHeight, new[] { s_Ch2Road, s_Ch2Right, s_Ch2Wrong }, Ch2Bare);
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.055f)
            {
                foreach (float radius in new[] { 52f, 58f, 64f })
                {
                    var p = new Vector3(Mathf.Cos(a + Range(-0.02f, 0.02f)) * radius, 0f, Mathf.Sin(a + Range(-0.02f, 0.02f)) * radius);
                    if (p.x < OzLand.GroundWest + 2f || p.x > OzLand.GroundEast - 2f || p.z > OzLand.GroundNorth - 2f || p.z < OzLand.GroundSouth + 2f)
                        continue;
                    if (OzLand.DistanceToPolyline(new Vector2(p.x, p.z), OzLand.Brook, out _) < 3f || R() < 0.15f)
                        continue;
                    farForest.Tree(p, 1.15f);
                }
            }
        }

        static bool Ch2Bare(Vector3 p)
        {
            float Off(Vector2[] line) => OzLand.DistanceToPolyline(new Vector2(p.x, p.z), line, out _);
            var flat = new Vector2(p.x, p.z);
            var grown = new Rect(k_Cornfield.xMin - 1.5f, k_Cornfield.yMin - 1.5f, k_Cornfield.width + 3f, k_Cornfield.height + 3f);
            // The old road's whole way is open grass, nothing to walk round: it has to look like the way on.
            return Off(s_Ch2Road) < 2.4f || Off(s_Ch2Right) < 2.4f || Off(s_Ch2Wrong) < 5f
                || Vector2.Distance(flat, k_SignpostSpot) < 2.5f
                || Off(OzLand.Brook) < 2.0f
                || grown.Contains(flat)
                || Vector2.Distance(flat, new Vector2(k_Ch2House1.x, k_Ch2House1.z)) < 4.5f
                || Vector2.Distance(flat, new Vector2(k_Ch2House2.x, k_Ch2House2.z)) < 4.5f
                || Vector2.Distance(flat, k_Ch2Fork) < 3.5f
                || Vector2.Distance(flat, new Vector2(k_WellSpot.x, k_WellSpot.z)) < 2.5f
                || Vector2.Distance(flat, new Vector2(k_HaySpot.x, k_HaySpot.z)) < 5.5f     // the stacks reach 5 m east of the spot
                || Vector2.Distance(flat, new Vector2(k_MunchkinSpot.x, k_MunchkinSpot.z)) < 2f
                || Vector2.Distance(flat, new Vector2(k_Ch2Start.x, k_Ch2Start.z)) < 3f
                || Vector2.Distance(flat, k_Ch2WrongBends[^1]) < 8f
                || k_FarHouses.Any(h => Vector2.Distance(flat, h) < 6.5f)
                || k_Ch2Wheat.Any(w => w.Contains(flat));
        }

        /// <summary>
        /// The farms' trees (the shared Forest), flowers and bushes (Quaternius, CC0): trees loosely about the fields, a
        /// dense wall of trees across the north where the forest begins (with a gap for the road), bushes
        /// and flower clumps. Trunks and bushes solid; flowers and grass walked through.
        /// </summary>
        static void BuildFarmPlants(Transform parent)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(17);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];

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
            Vector3 OnFarms(float radius)
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    float distance = Mathf.Sqrt(R()) * radius;
                    var p = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                    if (!Ch2Bare(p))
                        return p;
                }
                return new Vector3(radius, 0f, 0f);
            }

            // The shared forest (ForestPlanting.cs, the commander's forest pass, 2026-10-29): Tripo trees mixed
            // by how far from the road, random size and turn, three crown tints; nothing within 0.5 m of the bricks.
            var forest = new Forest(root, 17, OzLand.GroundHeight, new[] { s_Ch2Road, s_Ch2Right, s_Ch2Wrong }, Ch2Bare);
            // Fruit trees about the farms, thicker toward the edges.
            for (int i = 0; i < 70; i++)
            {
                var p = OnFarms(44f);
                if (p.z > 40f || (p.magnitude < 20f && R() < 0.6f))
                    continue;
                forest.Tree(p, 0.85f);
            }
            // The forest's edge: two staggered rows of big trees across the north, open only where the road enters.
            for (float x = -40f; x <= 40f; x += 2.3f)
            {
                foreach (float z in new[] { 44.5f, 47.5f })
                {
                    var p = new Vector3(x + Range(-0.7f, 0.7f), 0f, z + Range(-0.6f, 0.6f));
                    if (Mathf.Abs(p.x - k_ForestEdge.x) < 3.2f && z < 46f)
                        continue;
                    if (Mathf.Abs(p.x - k_ForestEdge.x) < 2.4f)
                        continue;
                    if (Off(p, s_Ch2Wrong) < 5f)
                        continue;
                    forest.Tree(p, 1.1f);
                }
            }
            // Below the forest's edge: ferns, bushes, saplings and stones, outside the fields.
            forest.Understorey(new Vector2(-42f, 41f), new Vector2(42f, 50f), 260);
            Debug.Log(forest.Report("Ch2"));
            static float Off(Vector3 p, Vector2[] line) => OzLand.DistanceToPolyline(new Vector2(p.x, p.z), line, out _);

            var flowers = new GameObject("Flowers").transform;
            flowers.SetParent(root);
            for (int i = 0; i < 70; i++)
                Place(Pick(NatureArt.Flowers), flowers, OnFarms(42f), Range(0.28f, 0.45f));
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 18; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, OnFarms(42f), Range(0.3f, 0.45f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            for (int i = 0; i < 8; i++)
            {
                // Solid, like every rock (the companions check found these with none).
                MossyRock(rocks, OnFarms(40f), Range(1.1f, 2.2f), Range(0f, 360f));
            }
        }

        /// <summary>The farms' shader grass (GrassField, OzGrass), kept off the roads, the brook, the field and the yards.</summary>
        static void BuildFarmGrass(Transform parent)
        {
            const string atlasPath = k_RoadModels + "/T_OzGrassAtlas.png";
            const string materialPath = k_MaterialDir + "/OzGrass.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                if (AssetImporter.GetAtPath(atlasPath) == null)
                {
                    Debug.LogWarning($"[YBR] Missing {atlasPath}: run SourceArt/tools/grass_atlas.py (and build Chapter 1 once for the grass material).");
                    return;
                }
                material = new Material(Shader.Find("YBR/OzGrass"));
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var field = new GameObject("Grass").AddComponent<GrassField>();
            field.transform.SetParent(parent);
            GrassField.Lane Lane(Vector2[] points, float halfWidth) => new() { Points = points, HalfWidth = halfWidth };
            field.Configure(material,
                new[] { Lane(s_Ch2Road, 1.4f), Lane(s_Ch2Right, 1.4f), Lane(OldRoadPaved(), 1.1f), Lane(OzLand.Brook, 1.5f) },
                new[] {
                    new Vector3(k_Ch2House1.x, k_Ch2House1.z, 3.2f), new Vector3(k_Ch2House2.x, k_Ch2House2.z, 3.2f),
                    new Vector3(k_Ch2Fork.x, k_Ch2Fork.y, k_Ch2PlazaRadius + 0.3f), new Vector3(k_WellSpot.x, k_WellSpot.z, 1.4f),
                    new Vector3(k_HaySpot.x + 2.5f, k_HaySpot.z, 3.5f),
                    // It lies low: in full grass nobody at the fork could see there was a signpost.
                    new Vector3(k_SignpostSpot.x, k_SignpostSpot.y + 0.6f, 1.3f), new Vector3(k_SignpostSpot.x, k_SignpostSpot.y - 0.8f, 1.2f) }
                    .Concat(k_FarHouses.Select(h => new Vector3(h.x, h.y, 3.2f)))
                    .Concat(s_RockClearings).ToArray(),
                new[] { new Rect(k_Cornfield.xMin - 0.3f, k_Cornfield.yMin - 0.3f, k_Cornfield.width + 0.6f, k_Cornfield.height + 0.6f) },
                new[] { new Vector3(-10f, -30f, 4f), new Vector3(10f, 20f, 4f), new Vector3(-12f, 12f, 4.5f) });
        }

        /// <summary>
        /// The old road while its bricks still lie close (its first 40%, OldRoadPaving): grass stays off that
        /// stretch only, and grows in among the scattered bricks beyond it, right up to the farm gate.
        /// </summary>
        static Vector2[] OldRoadPaved()
        {
            float total = 0f;
            for (int i = 1; i < s_Ch2Wrong.Length; i++)
                total += Vector2.Distance(s_Ch2Wrong[i - 1], s_Ch2Wrong[i]);
            var paved = new List<Vector2> { s_Ch2Wrong[0] };
            float s = 0f;
            for (int i = 1; i < s_Ch2Wrong.Length && s < total * 0.4f; i++)
            {
                s += Vector2.Distance(s_Ch2Wrong[i - 1], s_Ch2Wrong[i]);
                paved.Add(s_Ch2Wrong[i]);
            }
            return paved.ToArray();
        }

        static void SetVector2Array(Object target, string field, Vector2[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[YBR] {target.GetType().Name} has no field {field}");
                return;
            }
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).vector2Value = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
