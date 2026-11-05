using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 5's own props and ground (docs/chapters/ch5_poppy_field.md; book chapters VIII and IX),
    /// kept apart from the earlier chapters' files: the land with a real river cut across it, the bank
    /// walls, the raft and poles, the stork, the wildcat, the field mice, their Queen and her truck, the
    /// whistle, and the poppy field, every figure and prop the plainest box (the user's rule of
    /// 2026-10-27: boxes until Tripo). Only new code; OzLand, OzProps, OzProps4 and the shared helpers
    /// are called, never changed.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        // ---------------------------------------------------------------- The land with its river

        /// <summary>The river runs west to east across the whole land; the current flows east.</summary>
        const float k_Ch5RiverCentre = 5f;
        /// <summary>Half the river's width, bank to bank; the bed is flat over BedHalf.</summary>
        const float k_Ch5RiverHalf = 9f, k_Ch5RiverBedHalf = 6f;
        const float k_Ch5RiverBed = -3.2f, k_Ch5Water = -1.2f;       // full to near the top of its banks (the user, 2026-11-03: more water)
        /// <summary>The land is flat this far from the river's middle and takes OzLand's hills beyond.</summary>
        const float k_Ch5FlatHalf = 16f, k_Ch5HillsFrom = 30f;

        static float Ch5SouthBank => k_Ch5RiverCentre - k_Ch5RiverHalf;    // -4
        static float Ch5NorthBank => k_Ch5RiverCentre + k_Ch5RiverHalf;    // 14

        /// <summary>
        /// Chapter 5's ground: OzLand's meadow far from the river, flat land near it, and the river bed
        /// cut between the banks. Everything in the chapter stands on this, not on OzLand.
        /// </summary>
        /// <summary>
        /// The river's middle at x: not a ruler line (look round one) but bending gently either way, from a
        /// little noise, within 1.8 m of k_Ch5RiverCentre so the walls still fit. Straight where the raft is
        /// moored and built (x -1..14) and where it is pushed ashore (x 52..68), so those stay where the
        /// story puts them.
        /// </summary>
        static float RiverCentre5(float x)
        {
            float Calm(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.Max(Mathf.InverseLerp(from, from - 6f, x), Mathf.InverseLerp(to, to + 6f, x)));
            float bend = 1.2f * Mathf.Sin(0.11f * x + 0.6f) + 0.6f * Mathf.Sin(0.29f * x + 2.1f);
            return k_Ch5RiverCentre + bend * Mathf.Min(Calm(-1f, 14f), Calm(52f, 68f));
        }

        /// <summary>The river's middle as a line across the land (for GrassField's lanes).</summary>
        static Vector2[] RiverLine5()
        {
            var line = new List<Vector2>();
            for (float x = OzLand.GroundWest; x <= OzLand.GroundEast; x += 2f)
                line.Add(new Vector2(x, RiverCentre5(x)));
            return line.ToArray();
        }

        static float Ch5Ground(float x, float z)
        {
            float away = Mathf.Abs(z - RiverCentre5(x));
            float hills = OzLand.GroundHeight(x, z) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Ch5FlatHalf, k_Ch5HillsFrom, away));
            // Past the walkable ground the land lies down, or OzLand's far heights stand up over the trees as hills (N-43).
            float past = Mathf.Max(Mathf.Abs(x) - OzLand.GroundEast, z - OzLand.GroundNorth, -60f - z);
            if (past > 0f)
                hills *= 1f - Mathf.SmoothStep(0f, 1f, past / 35f);
            // At the seam with Chapter 4 the land lies level, as it does on Chapter 4's side: it stood 22 cm lower 40 m east of the road (N-100).
            hills *= Mathf.SmoothStep(0f, 1f, Mathf.Abs(z - YBR.WorldMap.WorldLayout.Get(5).Entry.y) / 8f);
            // South of her land, the gulf she can see the Kalidahs' woods across (N-65, ChapterFarViews).
            if (z < -60f)
                hills -= GulfDip(k_Ch5BackGulf, x, z);
            if (away >= k_Ch5RiverHalf)
                return hills;
            if (away <= k_Ch5RiverBedHalf)
                return k_Ch5RiverBed;
            return Mathf.Lerp(k_Ch5RiverBed, hills, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Ch5RiverBedHalf, k_Ch5RiverHalf, away)));
        }

        static Vector3 OnGround5(float x, float z, float lift = 0f) => new(x, Ch5Ground(x, z) + lift, z);

        /// <summary>The tile has its own copy of everything this build deletes and makes again: one build must not take the other's meshes and materials away (as Chapter 4 learned, 27a91ac7).</summary>
        static string Ch5Tile(string path) => TileExport.IsBuilding ? System.IO.Path.ChangeExtension(path, null) + "_Tile" + System.IO.Path.GetExtension(path) : path;

        /// <summary>
        /// The ground mesh (Ch5Ground on a 1 m grid over OzLand's rectangle from z -60 north), solid,
        /// on the camera's layer so the view never sinks below it; the Dog NavMesh is baked from its
        /// collider, and the river's slopes keep the companions out of the water.
        /// </summary>
        static void BuildCh5Ground(Transform parent, string material)
        {
            int south = TileExport.IsBuilding ? -17 : -60;
            const int north = OzLand.GroundNorth;
            const int across = OzLand.GroundEast - OzLand.GroundWest;
            int deep = north - south;
            var vertices = new Vector3[(across + 1) * (deep + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int j = 0; j <= deep; j++)
                for (int i = 0; i <= across; i++)
                {
                    float x = OzLand.GroundWest + i, z = south + j;
                    vertices[j * (across + 1) + i] = OnGround5(x, z);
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
            var mesh = new Mesh { name = "Ch5_Ground", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials[material];

            // The land's edges: invisible walls on all four sides.
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(parent);
            Slab("WestWall", boundary, new Vector3(OzLand.GroundWest + 1.5f, 3f, 0f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("EastWall", boundary, new Vector3(OzLand.GroundEast - 1.5f, 3f, 0f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            if (!TileExport.IsBuilding)     // on the big map the road goes on over this edge
                Slab("SouthWall", boundary, new Vector3(0f, 3f, south + 1.5f), new Vector3(140f, 10f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("NorthWall", boundary, new Vector3(0f, 3f, north - 1.5f), new Vector3(140f, 10f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
        }

        struct RiverParts
        {
            public GameObject Water;
            public GameObject SouthWall, NorthWall;
            public Collider DeepWater;
        }

        /// <summary>
        /// The broad river: flowing water over the sunken bed (Ch5_River, YBR/OzWater, not solid), an
        /// invisible wall along each bank where the water gets deep (default layer: baked into the
        /// NavMesh, so the companions stop there too; the director turns them off while the raft carries
        /// everyone through), and a trigger over the deep water that sends a swimmer back to the bank.
        /// </summary>
        static RiverParts BuildCh5River(Transform parent)
        {
            var river = new GameObject("River").transform;
            river.SetParent(parent);
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(river);
            water.transform.position = new Vector3(0f, k_Ch5Water, k_Ch5RiverCentre);
            // Wide enough for the bends; past the banks the plane is under the ground.
            water.transform.localScale = new Vector3(42f, 1f, (k_Ch5RiverHalf * 2f + 5f) / 10f);
            water.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch5_River"];
            water.layer = k_IgnoreRaycastLayer;
            var parts = new RiverParts { Water = water };
            // The walls stand where the slope is about knee deep, so she can paddle at the edge.
            float wallOff = k_Ch5RiverHalf - 1.6f;
            parts.SouthWall = Slab("RiverWallSouth", river, new Vector3(0f, k_Ch5RiverBed + 2.5f, k_Ch5RiverCentre - wallOff), new Vector3(140f, 5f, 0.5f), null, null, collider: true);
            parts.SouthWall.GetComponent<Renderer>().enabled = false;
            parts.NorthWall = Slab("RiverWallNorth", river, new Vector3(0f, k_Ch5RiverBed + 2.5f, k_Ch5RiverCentre + wallOff), new Vector3(140f, 5f, 0.5f), null, null, collider: true);
            parts.NorthWall.GetComponent<Renderer>().enabled = false;
            var deep = Slab("DeepWater", river, new Vector3(0f, k_Ch5RiverBed + 0.5f, k_Ch5RiverCentre), new Vector3(140f, 1f, k_Ch5RiverBedHalf * 2f + 1f), null, null, collider: true);
            deep.GetComponent<Renderer>().enabled = false;
            deep.layer = k_IgnoreRaycastLayer;
            var deepCollider = deep.GetComponent<Collider>();
            deepCollider.isTrigger = true;
            parts.DeepWater = deepCollider;
            return parts;
        }

        /// <summary>Chapter 2's mossy rock (the pack's orange ones look like painted card) bedded in this chapter's own ground. Solid: its capsule.</summary>
        static void Ch5MossyRock(Transform parent, float x, float z, float across, float yaw)
        {
            var rock = MossyRock(parent, new Vector3(x, 0f, z), across, yaw);
            if (rock != null)
                rock.transform.position = OnGround5(x, z) + Vector3.down * 0.2f * across;
        }

        // ---------------------------------------------------------------- Trees for the raft

        struct RaftTree
        {
            public Transform Tree;
            public Collider Trunk;
            public Interactable Chop;
            public Transform Stand;
        }

        /// <summary>
        /// A tree on the south bank the Tin Woodman fells for the raft: one of the forest's own trees, not the
        /// tall kind (it is to be felled by three blows), on a kinematic root so the director can tip it. Pivot
        /// at its foot; ignored layer (the NavMesh is baked from the ground only, and it goes away once it is
        /// chopped). Solid: its own trunk capsule.
        /// </summary>
        static RaftTree BuildRaftTree(Transform parent, string name, Vector3 at, float height, UnityEngine.Localization.LocalizedString prompt, int seed)
        {
            var ground = OnGround5(at.x, at.z);
            var tree = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            tree.transform.SetParent(parent);
            tree.transform.position = ground;
            tree.AddComponent<Rigidbody>().isKinematic = true;
            GameObject model = null;
            for (int attempt = 0; attempt < 12 && model == null; attempt++)
            {
                var forest = new Forest(parent, seed + attempt * 97, (x, z) => OnGround5(x, z).y, null, null);
                model = forest.Tree(ground, height / 7f);
                var forestRoot = model != null ? model.transform.parent.parent : null;
                if (model != null && model.name.Contains("Tall"))
                {
                    Object.DestroyImmediate(model);
                    model = null;
                }
                if (model != null)
                {
                    tree.transform.position = model.transform.position;
                    ground = model.transform.position;
                    model.transform.SetParent(tree.transform, true);
                }
                if (forestRoot != null)
                    Object.DestroyImmediate(forestRoot.gameObject);
                else
                    foreach (var left in parent.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Forest" && t.parent == parent && t.childCount == 2 && t.GetChild(0).childCount == 0).ToArray())
                        Object.DestroyImmediate(left.gameObject);
            }
            var capsule = model.GetComponentInChildren<CapsuleCollider>();
            var trunk = model.GetComponentsInChildren<Renderer>().First(r => !r.name.EndsWith("_LOD1") && !r.name.EndsWith("_LOD2"));
            foreach (var child in tree.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            var toRoad = new Vector3(-Mathf.Sign(at.x == 0f ? 1f : at.x) * 1.6f, 0f, 0.4f);
            var stand = Marker(name + "Stand", parent, OnGround5(ground.x + toRoad.x, ground.z + toRoad.z));
            stand.LookAt(new Vector3(ground.x, stand.position.y, ground.z));
            var chop = Spot("Chop" + name, parent, ground + new Vector3(0f, 1.0f, 0f), prompt, 3.2f, trunk);
            return new RaftTree { Tree = tree.transform, Trunk = capsule, Chop = chop, Stand = stand };
        }

        // ---------------------------------------------------------------- The raft and the poles

        struct RaftParts
        {
            public Transform Root;
            public Transform[] Seats;
            public Interactable Board;
            public Transform LionPush;
            public Collider[] Rails;
        }

        /// <summary>
        /// SM_Raft, 建模's model (ART-233; logs of plain cylinders if it is missing) (the user, N-42: too small for everyone): 4.5 x 6.4 m, big enough to stand
        /// all five apart, logs along its length, pivot at the bottom centre, bow to +z. One box, solid and kinematic: the
        /// director moves it; ignored layer. Hidden until all three trees are down. Seats are where the party stands
        /// aboard (Lion 1.8 x 2.6 at the stern, Scarecrow and Tin Woodman at the bow on either side, Dorothy and Toto
        /// amidships); LionPush is where the Lion's feet are while he swims behind it and pushes. Rails: a low invisible
        /// wall round the deck, solid, on while she walks about aboard (the user, N-60: she must not fall in).
        /// </summary>
        static RaftParts BuildRaft(Transform parent, Vector3 at, UnityEngine.Localization.LocalizedString boardPrompt)
        {
            var root = new GameObject("SM_Raft") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = at;
            root.AddComponent<Rigidbody>().isKinematic = true;
            const float wide = 4.5f, along = 6.4f, radius = 0.19f, top = 0.4f;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, top / 2f, 0f);
            box.size = new Vector3(wide, top, along);
            var logs = new List<GameObject>();
            // 建模's raft (ART-233) when it is in: 12 logs and their wooden pins, the same size, origin and bow. The box above is its collider.
            bool modelled = Ch5Model(root.transform, "SM_Raft");
            if (modelled)
            {
                var skin = root.GetComponentInChildren<Renderer>().sharedMaterial;
                skin.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch5/T_Raft_Normal.png"));
                skin.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(skin);
                logs.Add(root.GetComponentInChildren<Renderer>().gameObject);
            }
            int count = modelled ? 1 : Mathf.RoundToInt(wide / (radius * 2f));
            for (int i = 0; i < count && !modelled; i++)
            {
                float x = -wide / 2f + radius + i * (wide - radius * 2f) / (count - 1);
                logs.Add(Cyl("Log", root.transform, new Vector3(x, radius, 0f), radius, along - 0.1f + (i % 3) * 0.1f, "Ch5_Raft", new Vector3(90f, 0f, 0f)));
            }
            var seats = new[]
            {
                Marker("SeatDorothy", root.transform, Vector3.zero),
                Marker("SeatToto", root.transform, Vector3.zero),
                Marker("SeatScarecrow", root.transform, Vector3.zero),
                Marker("SeatTin", root.transform, Vector3.zero),
                Marker("SeatLion", root.transform, Vector3.zero),
            };
            seats[0].localPosition = new Vector3(-0.2f, top, 0.9f);
            seats[1].localPosition = new Vector3(0.75f, top, 0.5f);
            // Right up in the bow's corners: she cannot get between them and the rail, so nothing is ever in the Scarecrow's way when he leaves (N-101).
            seats[2].localPosition = new Vector3(-1.72f, top, 2.72f);
            seats[3].localPosition = new Vector3(1.72f, top, 2.72f);
            seats[4].localPosition = new Vector3(0f, top, -1.75f);
            var push = Marker("LionPush", root.transform, Vector3.zero);
            push.localPosition = new Vector3(0f, -1.33f, -along / 2f - 0.93f);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            var board = Spot("BoardRaft", root.transform, at + new Vector3(0f, 0.6f, -2.2f), boardPrompt, 3.8f, logs[count / 2].GetComponent<Renderer>());
            board.transform.SetParent(root.transform, true);
            var rails = new List<Collider>();
            foreach (var (center, size) in new[]
            {
                (new Vector3(-wide / 2f, top + 1.2f, 0f), new Vector3(0.2f, 2.4f, along)),
                (new Vector3(wide / 2f, top + 1.2f, 0f), new Vector3(0.2f, 2.4f, along)),
                (new Vector3(0f, top + 1.2f, -along / 2f), new Vector3(wide, 2.4f, 0.2f)),
                (new Vector3(0f, top + 1.2f, along / 2f), new Vector3(wide, 2.4f, 0.2f)),
            })
            {
                var rail = root.AddComponent<BoxCollider>();
                rail.center = center;
                rail.size = size;
                rail.enabled = false;
                rails.Add(rail);
            }
            root.SetActive(false);
            return new RaftParts { Root = root.transform, Seats = seats, Board = board, LionPush = push, Rails = rails.ToArray() };
        }

        /// <summary>SM_Pole: a 4 m push pole (pivot at its lower end, not solid). Hidden until the raft is built.</summary>
        static Transform BuildPole(Transform parent, string name)
        {
            var pole = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            pole.transform.SetParent(parent);
            Cyl("Shaft", pole.transform, new Vector3(0f, 2f, 0f), 0.04f, 4f, "Ch5_Pole").layer = k_IgnoreRaycastLayer;
            pole.SetActive(false);
            return pole.transform;
        }

        // ---------------------------------------------------------------- The creatures (boxes until Tripo)

        /// <summary>
        /// The Tripo model Art/Environment/Ch5/{name}.fbx (no rig, origin on its base's centre, head to +z)
        /// under <paramref name="visual"/>, textured with T_{name}_BaseColor.png; false when it isn't in,
        /// and the caller builds its boxes. Not solid, ignored layer.
        /// </summary>
        static bool Ch5Model(Transform visual, string name)
        {
            const string folder = "Assets/_Project/Art/Environment/Ch5";
            var model = PropModel($"{folder}/{name}.fbx");
            if (model == null)
                return false;
            var skin = Mat($"Ch5_{name}Tripo", Color.white);
            skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{name.Substring(3)}_BaseColor.png"));
            skin.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(skin);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
            instance.name = "Model";
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            foreach (var collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            return true;
        }

        /// <summary>
        /// SM_Stork (book VIII: "a great Stork"): the Tripo model, a third bigger than delivered so she can carry a
        /// man and spans 3 m, pivot at her feet; not solid (she only flies and lands for a moment), ignored layer,
        /// inactive until she comes. Her flight (StorkFlight): the model's mesh with two blend shapes made here
        /// (StorkShapes), and two wings cut from GPT's flying sheet. Returns her root; the "Grip" marker is in her
        /// claws in the Carry shape. The boxes if the model is missing, then no flight.
        /// </summary>
        static Transform BuildStork(Transform parent, out Transform grip, out StorkFlight flight)
        {
            var root = new GameObject("SM_Stork") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(40f, 30f, 45f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            flight = null;
            var claw = new Vector3(0f, 0.55f, 0f);
            if (Ch5Model(visual, "SM_Stork"))
            {
                visual.localScale = Vector3.one * 1.35f;
                var model = visual.Find("Model").gameObject;
                var filter = model.GetComponentInChildren<MeshFilter>();
                var skin = model.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                var shaped = StorkShapes(filter.sharedMesh, model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, skin, out claw);
                Object.DestroyImmediate(model);
                var body = new GameObject("Body", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
                body.transform.SetParent(visual, false);
                body.sharedMesh = shaped;
                body.sharedMaterial = skin;
                body.localBounds = new Bounds(new Vector3(0f, 0.6f, 0f), Vector3.one * 2.4f);
                body.updateWhenOffscreen = true;
                flight = root.AddComponent<StorkFlight>();
                Set(flight, "m_Body", body);
                Set(flight, "m_WingLeft", StorkWing(visual, "WingLeft"));
                Set(flight, "m_WingRight", StorkWing(visual, "WingRight"));
            }
            else
                StorkBoxes(visual);
            grip = Marker("Grip", visual, Vector3.zero);
            grip.localPosition = claw;
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            root.SetActive(false);
            return root.transform;
        }

        /// <summary>A wing: StorkFlight makes and bends its mesh; the texture is cut from ART-173b (SourceArt/blender/build/stork_wing.py).</summary>
        static MeshRenderer StorkWing(Transform visual, string name)
        {
            const string path = "Assets/_Project/Art/Environment/Ch5/T_StorkWing_BaseColor.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && (importer.wrapMode != TextureWrapMode.Clamp || !importer.alphaIsTransparency))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            var feathers = Mat("Ch5_StorkWing", Color.white);
            feathers.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            feathers.SetFloat("_Smoothness", 0.15f);
            feathers.SetFloat("_AlphaClip", 1f);
            feathers.SetFloat("_Cutoff", 0.5f);
            feathers.SetFloat("_Cull", 0f);
            feathers.EnableKeyword("_ALPHATEST_ON");
            feathers.SetOverrideTag("RenderType", "TransparentCutout");
            feathers.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(feathers);
            var wing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            wing.transform.SetParent(visual, false);
            var renderer = wing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = feathers;
            renderer.enabled = false;
            return renderer;
        }

        /// <summary>
        /// SM_Stork's mesh with two blend shapes, saved under Art/Graybox/Ch5_Stork (the model has no bones). Body
        /// pitched level round the hip, the neck reaching forward, the head brought back up so the beak is level;
        /// the folded wings' dark feathers drawn in against the body (the spread wings take their place). Shape 0
        /// "Fly" has the legs trailing, shape 1 "Carry" has them hanging. Numbers read off the model's side view
        /// (y up, z forward, feet at 0): hip (0.60, -0.06), neck base (0.93, 0.05), skull base (1.12, 0.09).
        /// </summary>
        static Mesh StorkShapes(Mesh source, Matrix4x4 bake, Material skin, out Vector3 claw)
        {
            const string folder = "Assets/_Project/Art/Graybox/Ch5_Stork";
            ProjectSetup.EnsureFolder(folder);
            var mesh = new Mesh { name = "SM_StorkFlight", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(Enumerable.Range(0, source.subMeshCount).Select(sub => new CombineInstance { mesh = source, subMeshIndex = sub, transform = bake }).ToArray(), true, true);
            var v = mesh.vertices;
            var n = mesh.normals;
            var uv = mesh.uv;
            var map = new Texture2D(2, 2);
            map.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(skin.GetTexture("_BaseMap"))));
            float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
            Vector3 Pivot(Vector3 p, Vector3 at, float degrees) => at + Quaternion.Euler(degrees, 0f, 0f) * (p - at);
            var hip = new Vector3(0f, 0.60f, -0.06f);
            var neck = new Vector3(0f, 0.93f, 0.05f);
            var skull = new Vector3(0f, 1.12f, 0.09f);
            var legRoot = new Vector3(0f, 0.52f, -0.06f);
            var chest = new Vector3(0f, 0.9f, 0.05f);
            var rump = new Vector3(0f, 0.52f, -0.24f);
            const float body = 52f, neckMore = 18f, headMore = -90f;
            // The folded wing's black: a dark vertex most of whose neighbours are dark too, so the thin lines between
            // the white feathers stay where they are (moved alone, each makes a spike).
            var dark = new bool[v.Length];
            for (int i = 0; i < v.Length; i++)
                dark[i] = v[i].y > 0.28f && v[i].y < 1f && v[i].z < 0.02f && Mathf.Abs(v[i].x) > 0.05f && map.GetPixelBilinear(uv[i].x, uv[i].y).grayscale < 0.33f;
            var darkAround = new int[v.Length];
            var around = new int[v.Length];
            var corners = mesh.triangles;
            for (int t = 0; t < corners.Length; t += 3)
                for (int c = 0; c < 3; c++)
                    for (int o = 1; o < 3; o++)
                    {
                        around[corners[t + c]]++;
                        if (dark[corners[t + (c + o) % 3]])
                            darkAround[corners[t + c]]++;
                    }
            var wing = new bool[v.Length];
            for (int i = 0; i < v.Length; i++)
                wing[i] = dark[i] && darkAround[i] >= around[i] * 0.6f;
            (Vector3[] position, Vector3[] normal) Shape(float legMore)
            {
                var position = new Vector3[v.Length];
                var normal = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var p = v[i];
                    bool legZone = Mathf.Abs(p.z + 0.06f) < 0.16f && p.y < 0.52f && Mathf.Abs(p.x) < 0.13f;
                    float legs = legZone ? 1f - Step(0.42f, 0.52f, p.y) : 0f;
                    // The folded wing's black feathers, drawn in toward the line down her back.
                    if (!legZone && wing[i])
                    {
                        var line = rump - chest;
                        var nearest = chest + line * Mathf.Clamp01(Vector3.Dot(p - chest, line) / line.sqrMagnitude);
                        p = nearest + (p - nearest) * 0.4f;
                    }
                    float toNeck = Step(0.86f, 0.98f, p.y) * Step(-0.04f, 0.02f, p.z);
                    float toHead = Mathf.Max(Step(1.08f, 1.16f, p.y) * toNeck, Step(0.13f, 0.17f, p.z) * Step(0.9f, 0.95f, p.y));
                    Vector3 Whole(Vector3 q) => Pivot(q, hip, body);
                    Vector3 Neck(Vector3 q) => Whole(Pivot(q, neck, neckMore));
                    Vector3 Head(Vector3 q) => Neck(Pivot(q, skull, headMore));
                    Vector3 Leg(Vector3 q) => Whole(Pivot(q, legRoot, legMore));
                    Vector3 Blend(System.Func<Vector3, Vector3> whole, System.Func<Vector3, Vector3> neckPart, System.Func<Vector3, Vector3> head, System.Func<Vector3, Vector3> leg, Vector3 q) =>
                        Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(whole(q), neckPart(q), toNeck), head(q), toHead), leg(q), legs);
                    position[i] = Blend(Whole, Neck, Head, Leg, p) - v[i];
                    var zero = Blend(Whole, Neck, Head, Leg, Vector3.zero);
                    normal[i] = (Blend(Whole, Neck, Head, Leg, n[i]) - zero).normalized - n[i];
                }
                return (position, normal);
            }
            var fly = Shape(28f);
            var carry = Shape(-40f);
            mesh.AddBlendShapeFrame("Fly", 100f, fly.position, fly.normal, null);
            mesh.AddBlendShapeFrame("Carry", 100f, carry.position, carry.normal, null);
            // Her claws in the Carry shape: the middle of everything within 4 cm of the ground as she stands.
            claw = Vector3.zero;
            int feet = 0;
            for (int i = 0; i < v.Length; i++)
                if (v[i].y < 0.04f)
                {
                    claw += v[i] + carry.position[i];
                    feet++;
                }
            claw = feet > 0 ? claw / feet : Vector3.zero;
            Object.DestroyImmediate(map);
            mesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(Ch5Tile($"{folder}/SM_StorkFlight.asset"));
            AssetDatabase.CreateAsset(mesh, Ch5Tile($"{folder}/SM_StorkFlight.asset"));
            return mesh;
        }

        static void StorkBoxes(Transform visual)
        {
            Slab("Body", visual, new Vector3(0f, 0.85f, 0f), new Vector3(0.36f, 0.34f, 0.8f), "Ch5_Stork");
            Slab("Neck", visual, new Vector3(0f, 1.05f, 0.5f), new Vector3(0.1f, 0.4f, 0.1f), "Ch5_Stork");
            Slab("Head", visual, new Vector3(0f, 1.25f, 0.56f), new Vector3(0.16f, 0.14f, 0.2f), "Ch5_Stork");
            Slab("Beak", visual, new Vector3(0f, 1.23f, 0.8f), new Vector3(0.05f, 0.05f, 0.34f), "Ch5_Beak");
            foreach (float x in new[] { -0.6f, 0.6f })
                Slab("Wing", visual, new Vector3(x, 0.95f, -0.05f), new Vector3(0.9f, 0.04f, 0.5f), "Ch5_Stork");
            foreach (float x in new[] { -0.08f, 0.08f })
                Slab("Leg", visual, new Vector3(x, 0.34f, 0f), new Vector3(0.04f, 0.68f, 0.04f), "Ch5_Beak");
        }

        /// <summary>
        /// SM_Wildcat (book IX): a yellow-grey box body, 0.9 m long, box head with pointed ears, pivot at
        /// its feet; solid (capsule along its length, kinematic, no agent: the director moves it); ignored
        /// layer; inactive until it comes hunting the Queen.
        /// </summary>
        static Transform BuildWildcat(Transform parent, Vector3 feet)
        {
            var root = new GameObject("SM_Wildcat") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = feet;
            root.AddComponent<Scurry>().Configure(0.07f, 2.6f, 7f);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.center = new Vector3(0f, 0.3f, 0f);
            capsule.radius = 0.22f;
            capsule.height = 1.0f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            Slab("Body", visual, new Vector3(0f, 0.32f, -0.1f), new Vector3(0.36f, 0.36f, 0.7f), "Ch5_Wildcat");
            Slab("Head", visual, new Vector3(0f, 0.5f, 0.38f), new Vector3(0.28f, 0.26f, 0.28f), "Ch5_Wildcat");
            foreach (float x in new[] { -0.09f, 0.09f })
                Slab("Ear", visual, new Vector3(x, 0.68f, 0.36f), new Vector3(0.07f, 0.1f, 0.04f), "Ch5_WildcatDark");
            Slab("Tail", visual, new Vector3(0f, 0.42f, -0.65f), new Vector3(0.07f, 0.07f, 0.5f), "Ch5_WildcatDark");
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            root.SetActive(false);
            return root.transform;
        }

        /// <summary>
        /// SM_FieldMouse: a grey box about 12 cm long with a thin tail, pivot at its feet, not solid,
        /// ignored layer. One is built as the template (inactive); the director instantiates the rest.
        /// With <paramref name="crowned"/> it is SM_MouseQueen: a little bigger, with a gold crown.
        /// </summary>
        static Transform BuildMouse(Transform parent, string name, Vector3 feet, bool crowned)
        {
            float s = crowned ? 1.35f : 1f;
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = feet;
            root.AddComponent<Scurry>().Configure(0.022f, 16f, 9f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            // The Tripo mice (one mesh for all forty field mice; the Queen has her own, crown and all).
            if (Ch5Model(visual, name))
            {
                foreach (var child in root.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                return root.transform;
            }
            Slab("Body", visual, new Vector3(0f, 0.035f * s, 0f), new Vector3(0.05f, 0.05f, 0.1f) * s, crowned ? "Ch5_QueenFur" : "Ch5_Mouse");
            Slab("Head", visual, new Vector3(0f, 0.045f * s, 0.06f * s), new Vector3(0.04f, 0.04f, 0.04f) * s, crowned ? "Ch5_QueenFur" : "Ch5_Mouse");
            foreach (float x in new[] { -0.015f, 0.015f })
                Slab("Ear", visual, new Vector3(x * s, 0.07f * s, 0.06f * s), new Vector3(0.015f, 0.015f, 0.005f) * s, "Ch5_MouseEar");
            Slab("Tail", visual, new Vector3(0f, 0.025f * s, -0.09f * s), new Vector3(0.008f, 0.008f, 0.1f) * s, "Ch5_MouseEar");
            if (crowned)
            {
                Cyl("Crown", visual, new Vector3(0f, 0.095f * s, 0.06f * s), 0.02f * s, 0.02f * s, "Ch5_Crown").layer = k_IgnoreRaycastLayer;
                foreach (float a in new[] { 0f, 90f, 180f, 270f })
                {
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.018f * s;
                    Slab("Point", visual, new Vector3(dir.x, 0.112f * s, 0.06f * s + dir.z), new Vector3(0.006f, 0.014f, 0.006f) * s, "Ch5_Crown");
                }
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }

        /// <summary>
        /// SM_MouseTruck (book IX: limbs with the leaves chopped off, four wheels cut from a trunk): 1.2 x 2.2 m,
        /// five round limbs side by side on two axles, four sawn slices for wheels, a long shaft; pivot at the bottom centre (the wheels' underside), not solid (the director drives it,
        /// the Lion rides it); ignored layer; inactive until it is built. "Bed" is where the Lion lies.
        /// </summary>
        static Transform BuildMouseTruck(Transform parent, Vector3 at, out Transform bed)
        {
            var root = new GameObject("SM_MouseTruck") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = at;
            for (int i = 0; i < 5; i++)
                Cyl("Limb", root.transform, new Vector3(-0.48f + i * 0.24f, 0.36f, (i % 2) * 0.05f), 0.12f, 2.2f + (i % 3) * 0.07f, "Ch5_Truck", new Vector3(90f, 0f, 0f)).layer = k_IgnoreRaycastLayer;
            foreach (var (x, z) in new[] { (-0.62f, -0.75f), (0.62f, -0.75f), (-0.62f, 0.75f), (0.62f, 0.75f) })
                Cyl("Wheel", root.transform, new Vector3(x, 0.2f, z), 0.2f, 0.1f, "Ch5_TruckDark", new Vector3(0f, 0f, 90f)).layer = k_IgnoreRaycastLayer;
            foreach (float z in new[] { -0.75f, 0.75f })
                Cyl("Axle", root.transform, new Vector3(0f, 0.2f, z), 0.035f, 1.3f, "Ch5_TruckDark", new Vector3(0f, 0f, 90f)).layer = k_IgnoreRaycastLayer;
            Cyl("Shaft", root.transform, new Vector3(0f, 0.32f, 1.7f), 0.04f, 1.2f, "Ch5_Truck", new Vector3(90f, 0f, 0f)).layer = k_IgnoreRaycastLayer;
            bed = Marker("Bed", root.transform, Vector3.zero);
            bed.localPosition = new Vector3(0f, 0.48f, 0f);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            root.SetActive(false);
            return root.transform;
        }

        /// <summary>SM_Whistle: a little silver whistle, 6 cm, hung from Dorothy's hand marker, not solid, hidden until given.</summary>
        static GameObject BuildWhistle(Transform hand)
        {
            var whistle = new GameObject("SM_Whistle") { layer = k_IgnoreRaycastLayer };
            whistle.transform.SetParent(hand, false);
            Slab("Barrel", whistle.transform, new Vector3(0f, 0f, 0f), new Vector3(0.015f, 0.015f, 0.06f), "Ch5_Whistle");
            Slab("Ring", whistle.transform, new Vector3(0f, 0.012f, -0.02f), new Vector3(0.012f, 0.012f, 0.012f), "Ch5_Whistle");
            foreach (var child in whistle.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            whistle.SetActive(false);
            return whistle;
        }

        // ---------------------------------------------------------------- The poppy field

        /// <summary>
        /// The land past the walls, so the forest and the river run on out of sight instead of stopping at the land's edge
        /// (N-43: no painted hills; the forest closes the view, as in Chapter 4's gulfs). Ch5Ground again, coarser; not solid.
        /// </summary>
        static void BuildCh5FarGround(Transform parent, string material)
        {
            const float reach = 200f, west = OzLand.GroundWest, east = OzLand.GroundEast, north = OzLand.GroundNorth;
            float south = TileExport.IsBuilding ? -17f : -60f;
            var xs = new List<float>();
            for (float x = -reach; x <= reach; x += 4f)
                xs.Add(x);
            var zs = new List<float>();
            for (float z = TileExport.IsBuilding ? -17f : -reach + 40f; z <= reach + 100f; z += Mathf.Abs(z - k_Ch5RiverCentre) < 16f || (z > -90f && z < -56f) ? 1f : 4f)
                zs.Add(z);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            foreach (float z in zs)
                foreach (float x in xs)
                {
                    vertices.Add(new Vector3(x, Ch5Ground(x, z) - 0.06f, z));
                    uvs.Add(new Vector2((x - west) / (east - west), (z - south) / (north - south)));
                }
            for (int j = 0; j < zs.Count - 1; j++)
                for (int i = 0; i < xs.Count - 1; i++)
                {
                    // Under the walkable ground it would only fight with it.
                    if (xs[i] >= west + 2f && xs[i + 1] <= east - 2f && zs[j] >= south + 2f && zs[j + 1] <= north - 2f)
                        continue;
                    // Into the gulf: its rock walls are what is seen there.
                    if (GulfDip(k_Ch5BackGulf, xs[i], zs[j]) + GulfDip(k_Ch5BackGulf, xs[i + 1], zs[j]) + GulfDip(k_Ch5BackGulf, xs[i], zs[j + 1]) + GulfDip(k_Ch5BackGulf, xs[i + 1], zs[j + 1]) > 0.2f)
                        continue;
                    int a = j * xs.Count + i, c = a + xs.Count;
                    triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ch5_FarGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = Ch5Tile("Assets/_Project/Art/Graybox/Ch5_FarGround.asset");
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject("FarGround", typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
        }

        /// <summary>
        /// The forest round the field (N-43), real trees all the way: the forest's own just past the field on east, west and
        /// north (it has eaten the old near rows, the user, N-57), and beyond them its far shells merged by block (Chapter 4's
        /// way) out to the haze. The river runs through. Trunks past the walls need no collider, but the near rows keep theirs:
        /// nothing reaches them.
        /// </summary>
        static void BuildCh5FarForest(Transform parent, int seed)
        {
            var root = new GameObject("FarForest").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            // And a way cut through for the road going on north, wider the farther off, so the city shows down it from the field (N-105).
            bool River(float x, float z) => (TileExport.IsBuilding && z < -17f) || Mathf.Abs(z - RiverCentre5(x)) < k_Ch5RiverHalf + 2f || InCh5BackGulf(x, z) || OnCh5BackRoad(x, z)
                || (z > 56f && OzLand.DistanceToPolyline(new Vector2(x, z), s_Ch5RoadNorth, out _) < 4.5f + Mathf.Max(0f, z - 87f) * 0.05f);
            var forest = new Forest(root, seed, (x, z) => Ch5Ground(x, z), null, null);
            const float inX = 69f, inNorth = 60f;
            float inSouth = TileExport.IsBuilding ? -17f : -60f;
            bool Inside(float x, float z) => (Mathf.Abs(x) < inX && z > inSouth && z < inNorth) || (Mathf.Abs(x) < k_FieldEast + 1f && z > Ch5NorthBank - 1f && z < k_FieldNorth + 1f);
            // Near rows, whole trees.
            for (float z = -82f; z <= 108f; z += 5f)
                for (float x = -120f; x <= 120f; x += 5f)
                {
                    float px = x + Range(-1.8f, 1.8f), pz = z + Range(-1.8f, 1.8f);
                    if (Inside(px, pz) || River(px, pz))
                        continue;
                    forest.Tree(new Vector3(px, 0f, pz), Range(0.95f, 1.5f));
                }
            // Far: merged shells, in blocks the view can cull.
            var piles = new Dictionary<(Material, int, int), (List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)>();
            int merged = 0;
            for (float z = -160f; z <= 290f; z += 10f)
                for (float x = -210f; x <= 210f; x += 10f)
                {
                    float px = x + Range(-3f, 3f), pz = z + Range(-3f, 3f);
                    if ((Mathf.Abs(px) < 121f && pz > -83f && pz < 109f) || River(px, pz))
                        continue;
                    var tree = forest.Tree(new Vector3(px, 0f, pz), Range(1.1f, 1.9f));
                    if (tree == null)
                        continue;
                    var far = tree.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith(Mathf.Abs(px) < 140f && pz > -100f && pz < (TileExport.IsBuilding ? 210f : 128f) ? "_LOD1" : "_LOD2"));     // on the map, as far as she looks up the road: past it, the 110-face blocks that floated over the trunks (N-133) stand behind these. All of them LOD1 was 137 MB, and this reach in the single-chapter scene, off the build list, 62 MB
                    var look = far != null ? far.GetComponent<Renderer>().sharedMaterial : null;
                    // One tint of each model out here (the fog takes the difference): each tint would be a draw in every block.
                    if (look != null && !look.name.EndsWith("_A"))
                        look = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GetAssetPath(look).Replace(look.name + ".mat", look.name.Substring(0, look.name.LastIndexOf('_')) + "_A.mat")) ?? look;
                    if (far != null && look != null)
                    {
                        var key = (look, Mathf.FloorToInt(px / 80f), Mathf.FloorToInt(pz / 80f));
                        if (!piles.TryGetValue(key, out var pile))
                            piles[key] = pile = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                        var toWorld = far.transform.localToWorldMatrix;
                        int start = pile.v.Count;
                        var source = far.sharedMesh;
                        pile.v.AddRange(source.vertices.Select(v => toWorld.MultiplyPoint3x4(v)));
                        pile.n.AddRange(source.normals.Select(v => toWorld.MultiplyVector(v).normalized));
                        pile.u.AddRange(source.uv);
                        pile.t.AddRange(source.triangles.Select(i => start + i));
                        merged++;
                    }
                    tree.SetActive(false);
                    Object.DestroyImmediate(tree);
                }
            string path = Ch5Tile("Assets/_Project/Art/Graybox/Ch5_FarForest.asset");
            AssetDatabase.DeleteAsset(path);
            int part = 0;
            foreach (var pair in piles)
            {
                var mesh = new Mesh { name = "Ch5_FarTrees" + part, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.v);
                mesh.SetNormals(pair.Value.n);
                mesh.SetUVs(0, pair.Value.u);
                mesh.SetTriangles(pair.Value.t, 0);
                mesh.RecalculateBounds();
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);     // a saved asset over 100 MB cannot go to GitHub
                if (part == 0)
                    AssetDatabase.CreateAsset(mesh, path);
                else
                    AssetDatabase.AddObjectToAsset(mesh, path);
                var go = new GameObject("FarTrees" + part++, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                go.transform.SetParent(root);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<Renderer>().sharedMaterial = pair.Key.Item1;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Ch5 far forest: {merged} merged trees in {part} meshes");
        }

        /// <summary>
        /// The Emerald City at the end of the road, faint in the haze (the user, N-105): the city's real layout as one mesh at full size, one green,
        /// its towers over the trees down the cut the road makes. Not solid, no shadows, far past anywhere she can go.
        /// </summary>
        static void BuildCh5FarCity(Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch6/City/SM_EC2_FarCity.fbx");
            if (asset == null)
                return;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            model.name = "EC2_FarCity";
            model.transform.SetPositionAndRotation(new Vector3(0f, 0f, 300f), Quaternion.Euler(0f, 180f, 0f));     // the kit's FBX axes are turned 180 about up
            foreach (var collider in model.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            foreach (var part in model.GetComponentsInChildren<Transform>())
                part.gameObject.layer = k_IgnoreRaycastLayer;
            foreach (var part in model.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(s_Materials["Ch4_Emerald"], part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Chapter 5's light and sky (the commander, 2026-11-03, toward ART-085): a low gold sun in the west, which the
        /// party walks into along the bank so the petals glow, YBR/OzEveningSky (no green ground band), peach haze,
        /// clouds rose on the lit side and violet in the shade, shadows graded violet and highlights gold.
        /// </summary>
        static void Ch5Evening(Light sun, UnityEngine.Rendering.VolumeProfile profile, Transform clouds)
        {
            sun.transform.rotation = Quaternion.Euler(15f, 108f, 0f);
            sun.color = new Color(1f, 0.83f, 0.62f);
            sun.intensity = 2.3f;
            string skyPath = Ch5Tile($"{k_MaterialDir}/Ch5_EveningSky.mat");
            AssetDatabase.DeleteAsset(skyPath);
            var sky = new Material(Shader.Find("YBR/OzEveningSky"));
            sky.SetVector("_SunDirection", -sun.transform.forward);
            AssetDatabase.CreateAsset(sky, skyPath);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.7f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.96f, 0.82f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.42f, 0.22f);
            RenderSettings.fogColor = new Color(0.98f, 0.8f, 0.6f);
            RenderSettings.fogDensity = 0.004f;
            string cloudPath = Ch5Tile($"{k_MaterialDir}/Ch5_EveningCloud.mat");
            AssetDatabase.DeleteAsset(cloudPath);
            var look = new Material(clouds.GetComponentInChildren<Renderer>().sharedMaterial);
            // Soft: lit and shaded close together and a larger, gentler noise, or the puffs go blotchy like mould.
            look.SetColor("_LitColor", new Color(1f, 0.8f, 0.76f));
            look.SetColor("_ShadeColor", new Color(1f, 0.76f, 0.88f));
            look.SetFloat("_ShadeFloor", 0.88f);
            look.SetFloat("_Brightness", 1.12f);
            look.SetFloat("_Silver", 0.35f);
            look.SetFloat("_Softness", 0.85f);
            look.SetFloat("_NoiseScale", 0.9f);
            AssetDatabase.CreateAsset(look, cloudPath);
            foreach (var cloud in clouds.GetComponentsInChildren<Renderer>())
                cloud.sharedMaterial = look;
            if (profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var adjustments))
            {
                adjustments.colorFilter.Override(new Color(1f, 0.97f, 0.9f));
                adjustments.saturation.Override(10f);
            }
            if (profile.TryGet<UnityEngine.Rendering.Universal.SplitToning>(out var split))
            {
                split.shadows.Override(new Color(0.53f, 0.47f, 0.64f));
                split.highlights.Override(new Color(0.74f, 0.62f, 0.44f));
            }
            EditorUtility.SetDirty(profile);
        }

        /// <summary>
        /// The share of k_PoppiesPerSquareMetre at (x, z): the whole north bank either side of the road and on past the walls,
        /// into what was forest (the user, N-57: twice the field), a shade thinner toward the east so it still thickens
        /// as they walk west (book VIII: "the farther they went the more poppies"), feathered at the bank and the far
        /// edges. None in the green meadow by the road where she wakes; thin where the story lies down, so the
        /// sleepers can be seen.
        /// </summary>
        static float PoppyDensity(float x, float z)
        {
            // Down to the water's edge, wherever the river's bend puts it (the user, N-45: the far bank is a flower field too).
            float bank = RiverCentre5(x) + k_Ch5RiverHalf - 1.2f;
            if (z < bank || z > k_FieldNorth || Mathf.Abs(x) > k_FieldEast)
                return 0f;
            // Every edge wanders and fades over metres, so the field thins out rather than stops (a noise of up to 3 m
            // each way added to each distance).
            float wander = (Mathf.PerlinNoise(x * 0.13f + 11f, z * 0.13f + 5f) - 0.5f) * 6f;
            float share = Mathf.Lerp(0.94f, 1f, Mathf.InverseLerp(62f, 26f, x));
            share *= Mathf.Lerp(0.85f, 1f, Mathf.InverseLerp(bank, bank + 1.5f, z + wander * 0.3f)) * Mathf.InverseLerp(k_FieldNorth, k_FieldNorth - 7f, z + wander) * Mathf.InverseLerp(k_FieldEast, k_FieldEast - 11f, Mathf.Abs(x) + wander);
            var p = new Vector2(x, z);
            // The one small green place: where she wakes (the user, 2026-11-03: everywhere else, flowers).
            share *= Mathf.InverseLerp(3.5f, 7f, Vector2.Distance(p, new Vector2(2.2f, 19f)) + wander * 0.4f);
            float road = OzLand.DistanceToPolyline(p, s_Ch5RoadNorth, out _);
            share *= Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(2.2f, 4f, road + wander * 0.2f));
            float Thin(Vector2 at, float radius, float keep) => Mathf.Lerp(keep, 1f, Mathf.InverseLerp(radius, radius + 3.2f, Vector2.Distance(p, at) + wander * 0.25f));
            share *= Thin(k_TotoSleeps, 0.7f, 0.35f) * Thin(new Vector2(k_DrowsyTo, 17f), 0.8f, 0.5f) * Thin(k_StorkDrop, 1f, 0.5f) * Thin(k_PoppyEmerald, 0.9f, 0.15f);
            return share;
        }

        /// <summary>A third fewer than N-58's 88 (the user, N-102, which replaces "no fewer flowers"); one in six in bud. Flowing keeps a quarter.</summary>
        const float k_PoppiesPerSquareMetre = 58.7f, k_PoppyBudShare = 1f / 6f;
        /// <summary>How far the field runs: twice the old bank's (the user, N-57), past the walls, eating the forest.</summary>
        const float k_FieldEast = 91f, k_FieldNorth = 87f;

        /// <summary>
        /// The field (book VIII: "great clusters of scarlet poppies... so bright in colour they almost dazzled
        /// Dorothy's eyes"): SM_Poppy (Tripo, 662 triangles, 0.6 m) near, the same plant simplified further off and its head
        /// alone beyond that, GPU-instanced by PoppyField, the places sown here on a jittered grid into a binary bed; past
        /// them the carpet (BuildPoppyCarpet). Not solid, ignored layer. Returns how many flowers were sown.
        /// </summary>
        static int BuildPoppies(Transform parent, System.Func<Vector3, bool> bare, int seed)
        {
            string folder = TileExport.IsBuilding ? "Assets/_Project/Art/Graybox/Ch5_Poppies_Tile" : "Assets/_Project/Art/Graybox/Ch5_Poppies";
            ProjectSetup.EnsureFolder(folder);
            foreach (var guid in AssetDatabase.FindAssets("t:Object", new[] { folder }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var plant = PoppyPlant(folder, out var bud, out var midPlant, out var midBud, out var farHead, out var headCentre);
            var plants = new List<Vector4>();
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            // Staggered rows and a small jitter: evenly apart, so the heads meet as little as the numbers allow (the user, N-102).
            float step = Mathf.Sqrt(2f / (Mathf.Sqrt(3f) * k_PoppiesPerSquareMetre)), rowStep = step * Mathf.Sqrt(3f) / 2f;
            int row = 0;
            for (float z = Ch5NorthBank - 3.5f; z < k_FieldNorth; z += rowStep, row++)
                for (float x = -k_FieldEast + (row % 2) * step / 2f; x < k_FieldEast; x += step)
                {
                    float px = x + (R() - 0.5f) * step * 0.5f, pz = z + (R() - 0.5f) * rowStep * 0.5f, keep = R(), turn = R() * 360f;
                    var p = new Vector3(px, 0f, pz);
                    if (keep >= PoppyDensity(px, pz) || bare(p))
                        continue;
                    var ground = OnGround5(px, pz);
                    plants.Add(new Vector4(ground.x, ground.y, ground.z, R() < k_PoppyBudShare ? turn + 360f : turn));
                }
            var bed = WritePoppyBed(folder, plants, R);
            // Its wind is the grass's, number for number, so the two lean in the same gusts.
            AssetDatabase.DeleteAsset(Ch5Tile($"{k_MaterialDir}/Ch5_PoppyField.mat"));       // the shader's numbers, not last build's
            var look = new Material(Shader.Find("YBR/OzPoppy"));
            look.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch5/T_Poppy_BaseColor.png"));
            look.SetVector("_HeadCentre", headCentre);
            look.enableInstancing = true;
            var grass = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/OzGrass.mat");
            if (grass != null)
            {
                foreach (var number in new[] { "_WindStrength", "_WindSpeed", "_GustScale", "_GustStrength" })
                    look.SetFloat(number, grass.GetFloat(number));
                look.SetVector("_WindDirection", grass.GetVector("_WindDirection"));
            }
            AssetDatabase.CreateAsset(look, Ch5Tile($"{k_MaterialDir}/Ch5_PoppyField.mat"));
            AssetDatabase.DeleteAsset(Ch5Tile($"{k_MaterialDir}/Ch5_PoppyFieldCheap.mat"));
            var cheapLook = new Material(look);
            cheapLook.EnableKeyword("OZ_POPPY_CHEAP");
            AssetDatabase.CreateAsset(cheapLook, Ch5Tile($"{k_MaterialDir}/Ch5_PoppyFieldCheap.mat"));
            var root = new GameObject("Poppies") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.AddComponent<PoppyField>().Configure(plant, bud, midPlant, midBud, farHead, look, cheapLook, bed);
            BuildPoppyCarpet(parent, folder, look);
            Debug.Log($"[YBR] Ch5 poppies: {plants.Count} plants, {plant.triangles.Length / 3} / {midPlant.triangles.Length / 3} / {farHead.triangles.Length / 3} triangles, {plant.vertexCount} / {midPlant.vertexCount} / {farHead.vertexCount} vertices (bud {bud.triangles.Length / 3} / {midBud.triangles.Length / 3}), {plants.Count * (long)plant.triangles.Length / 3} in the whole field if all were the real plant");
            return plants.Count;
        }

        /// <summary>The bed as a binary file (see PoppyBed): text would pass the project's 50 MB limit. Chunk by chunk, each by rank.</summary>
        static PoppyBed WritePoppyBed(string folder, List<Vector4> plants, System.Func<float> R)
        {
            var bed = ScriptableObject.CreateInstance<PoppyBed>();
            float low = float.MaxValue, high = float.MinValue;
            foreach (var p in plants)
            {
                low = Mathf.Min(low, p.y);
                high = Mathf.Max(high, p.y);
            }
            bed.Origin = new Vector3(-k_FieldEast - 1f, low, Ch5NorthBank - 5f);
            bed.Scale = new Vector3(2f * k_FieldEast + 2f, high - low + 0.001f, k_FieldNorth - Ch5NorthBank + 6f);
            int size = bed.ChunkSize;
            var sorted = plants.Select(p => (key: (Mathf.FloorToInt(p.x / size) * 4096 + Mathf.FloorToInt(p.z / size)) * 2 + (p.w >= 360f ? 1 : 0), rank: R(), p))
                .OrderBy(e => e.key).ThenBy(e => e.rank).ToList();
            var bytes = new byte[sorted.Count * PoppyBed.k_RecordBytes];
            int at = 0;
            void U16(float k)
            {
                int v = Mathf.Clamp(Mathf.RoundToInt(k), 0, 65535);
                bytes[at++] = (byte)v;
                bytes[at++] = (byte)(v >> 8);
            }
            foreach (var e in sorted)
            {
                U16((e.p.x - bed.Origin.x) / bed.Scale.x * 65535f);
                U16((e.p.y - bed.Origin.y) / bed.Scale.y * 65535f);
                U16((e.p.z - bed.Origin.z) / bed.Scale.z * 65535f);
                U16(e.rank * 65535f);
                bool inBud = e.p.w >= 360f;
                U16((inBud ? 32768 : 0) + (inBud ? e.p.w - 360f : e.p.w) / 360f * 32767f);
            }
            string file = $"{folder}/PoppyBed.bytes";
            System.IO.File.WriteAllBytes(file, bytes);
            AssetDatabase.ImportAsset(file);
            bed.Data = AssetDatabase.LoadAssetAtPath<TextAsset>(file);
            AssetDatabase.CreateAsset(bed, $"{folder}/PoppyBed.asset");
            return bed;
        }

        /// <summary>
        /// The field from far off (YBR/OzPoppyCarpet): the ground's shape on a 2 m grid, three layers at the height of the heads,
        /// tinted as PoppyField tints its plants, thinning with the field at its edges and gone from the road. It comes
        /// in where the plants thin out. Not solid, ignored layer, one draw each.
        /// </summary>
        static void BuildPoppyCarpet(Transform parent, string folder, Material plants)
        {
            const float cell = 2f;
            int across = Mathf.CeilToInt(2f * k_FieldEast / cell) + 1, deep = Mathf.CeilToInt((k_FieldNorth - Ch5NorthBank + 3f) / cell) + 1;
            float west = -k_FieldEast, south = Ch5NorthBank - 3f;
            var vertices = new Vector3[across * deep];
            var colours = new Color32[across * deep];
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    float x = west + i * cell, z = south + j * cell;
                    vertices[j * across + i] = OnGround5(x, z);
                    float tint = Mathf.Clamp01(0.62f * Mathf.PerlinNoise(x * 0.07f + 3f, z * 0.07f + 8f) + 0.19f);
                    float full = Mathf.InverseLerp(0.15f, 0.8f, PoppyDensity(x, z)) * Mathf.InverseLerp(2.4f, 3.6f, OzLand.DistanceToPolyline(new Vector2(x, z), s_Ch5RoadNorth, out _));
                    colours[j * across + i] = new Color(tint, full, 0f, 1f);
                }
            var triangles = new List<int>();
            for (int j = 0; j < deep - 1; j++)
                for (int i = 0; i < across - 1; i++)
                {
                    int a = j * across + i, c = a + across;
                    // Not down the river bank: on a slope that steep its cells, laid out by x and z, stand up as tall red blocks (seen across the water from 20 m on). The plants hold the bank.
                    float lowest = Mathf.Min(vertices[a].y, vertices[a + 1].y, vertices[c].y, vertices[c + 1].y), highest = Mathf.Max(vertices[a].y, vertices[a + 1].y, vertices[c].y, vertices[c + 1].y);
                    bool byTheRiver = south + j * cell < RiverCentre5(west + i * cell) + k_Ch5RiverHalf + 3f;
                    if ((byTheRiver && highest - lowest > 0.5f) || colours[a].g + colours[a + 1].g + colours[c].g + colours[c + 1].g == 0)
                        continue;
                    triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ch5_PoppyCarpet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vertices, colors32 = colours };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.up * 2f);
            AssetDatabase.CreateAsset(mesh, $"{folder}/SM_PoppyCarpet.asset");
            foreach (var (name, lift, coverage, size) in new[] { ("Low", 0.38f, 1f, 0.72f), ("Mid", 0.5f, 0.7f, 0.72f), ("High", 0.62f, 0.42f, 0.72f) })
            {
                string path = Ch5Tile($"{k_MaterialDir}/Ch5_PoppyCarpet{name}.mat");
                AssetDatabase.DeleteAsset(path);
                var look = new Material(Shader.Find("YBR/OzPoppyCarpet"));
                look.SetColor("_Orange", plants.GetColor("_Orange"));
                look.SetColor("_Crimson", plants.GetColor("_Crimson"));
                look.SetFloat("_Coverage", coverage);
                look.SetFloat("_CellSize", size);
                look.renderQueue = 1993;
                AssetDatabase.CreateAsset(look, path);
                var layer = new GameObject("PoppyCarpet" + name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                layer.transform.SetParent(parent);
                layer.transform.position = Vector3.up * lift;
                layer.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = look;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// The same plant in fewer triangles, by gathering its vertices into cells of <paramref name="cellSize"/> m (petal,
        /// stamen and stem apart): same shape, same texture, same size. A triangle within one kind uses its cells' own vertices; one
        /// between kinds takes a single spot of the texture of its own, or the corners would streak across the map (black
        /// and green stripes in the shots). Vertices shared wherever they can be, since they are what the frame pays for. Only
        /// the triangles <paramref name="keep"/> allows, so the far one can be the head alone.
        /// </summary>
        static Mesh SimplerPoppy(Mesh source, float cellSize, Texture2D map, System.Func<Vector3, bool> keep, string name, string folder)
        {
            var vertices = source.vertices;
            var normals = source.normals;
            var uvs = source.uv;
            var cells = new Dictionary<(int, int, int, int), List<int>>();
            var kinds = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var colour = map.GetPixelBilinear(uvs[i].x, uvs[i].y);
                int kind = colour.r - Mathf.Max(colour.g, colour.b) > 0.08f ? 0 : colour.grayscale < 0.3f ? 1 : 2;
                kinds[i] = kind;
                var at = vertices[i] / cellSize;
                var key = (Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), Mathf.FloorToInt(at.z), kind);
                if (!cells.TryGetValue(key, out var list))
                    cells[key] = list = new List<int>();
                list.Add(i);
            }
            var outV = new List<Vector3>();
            var outN = new List<Vector3>();
            var map2 = new int[vertices.Length];
            var nearestUv = new List<Vector2>();
            foreach (var list in cells.Values)
            {
                var middle = Vector3.zero;
                var normal = Vector3.zero;
                foreach (int i in list)
                {
                    middle += vertices[i];
                    normal += normals[i];
                }
                middle /= list.Count;
                nearestUv.Add(uvs[list.OrderBy(i => (vertices[i] - middle).sqrMagnitude).First()]);
                foreach (int i in list)
                    map2[i] = outV.Count;
                outV.Add(middle);
                outN.Add(normal.sqrMagnitude > 1e-6f ? normal.normalized : Vector3.up);
            }
            var finalV = new List<Vector3>();
            var finalN = new List<Vector3>();
            var finalU = new List<Vector2>();
            var shared = new Dictionary<(int, int, int), int>();
            var corners = source.triangles;
            var kept = new List<int>();
            var seen = new HashSet<(int, int, int)>();
            for (int t = 0; t < corners.Length; t += 3)
            {
                if (!keep(vertices[corners[t]]) || !keep(vertices[corners[t + 1]]) || !keep(vertices[corners[t + 2]]))
                    continue;
                int a = map2[corners[t]], b = map2[corners[t + 1]], c = map2[corners[t + 2]];
                if (a == b || b == c || a == c)
                    continue;
                var ordered = new[] { a, b, c }.OrderBy(i => i).ToArray();
                if (!seen.Add((ordered[0], ordered[1], ordered[2])))
                    continue;
                bool oneKind = kinds[corners[t]] == kinds[corners[t + 1]] && kinds[corners[t + 1]] == kinds[corners[t + 2]];
                var spot = (uvs[corners[t]] + uvs[corners[t + 1]] + uvs[corners[t + 2]]) / 3f;
                foreach (int corner in new[] { a, b, c })
                {
                    var uv = oneKind ? nearestUv[corner] : spot;
                    var key = (corner, Mathf.RoundToInt(uv.x * 8192f), Mathf.RoundToInt(uv.y * 8192f));
                    if (!shared.TryGetValue(key, out int index))
                    {
                        shared[key] = index = finalV.Count;
                        finalV.Add(outV[corner]);
                        finalN.Add(outN[corner]);
                        finalU.Add(uv);
                    }
                    kept.Add(index);
                }
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(finalV);
            mesh.SetNormals(finalN);
            mesh.SetUVs(0, finalU);
            mesh.SetTriangles(kept, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, $"{folder}/{name}.asset");
            return mesh;
        }

        /// <summary>
        /// One poppy: the Tripo mesh with its FBX axis and scale baked in, and its head tipped back 50 degrees above
        /// the stem. Delivered, the flower looks straight out to the side, and a field of them seen from eye
        /// height is half edges; tipped, they look up at the sky as the painting's do. `bud`: the same plant with
        /// its open flower taken off, so the green stems and buds stand among the flowers (ART-085). The simpler models
        /// for further off are made from these (SimplerPoppy).
        /// </summary>
        static Mesh PoppyPlant(string folder, out Mesh bud, out Mesh midPlant, out Mesh midBud, out Mesh farHead, out Vector3 headCentre)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch5/SM_Poppy.fbx");
            var filter = model.GetComponentInChildren<MeshFilter>();
            var plant = new Mesh { name = "SM_PoppyField", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
            plant.CombineMeshes(Enumerable.Range(0, filter.sharedMesh.subMeshCount).Select(sub => new CombineInstance
            {
                mesh = filter.sharedMesh, subMeshIndex = sub,
                transform = model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix,
            }).ToArray(), true, true);
            var vertices = plant.vertices;
            var normals = plant.normals;
            var pivot = new Vector3(0f, 0.36f, 0f);
            for (int i = 0; i < vertices.Length; i++)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.33f, 0.42f, vertices[i].y));
                var tip = Quaternion.Euler(-50f * k, 0f, 0f);
                vertices[i] = pivot + tip * (vertices[i] - pivot);
                normals[i] = tip * normals[i];
            }
            plant.vertices = vertices;
            plant.normals = normals;
            plant.RecalculateBounds();
            AssetDatabase.CreateAsset(plant, $"{folder}/SM_PoppyField.asset");
            // The flower's middle: where its dark stamens are, the mean of the head's vertices that dark.
            var map = new Texture2D(2, 2);
            map.LoadImage(System.IO.File.ReadAllBytes("Assets/_Project/Art/Environment/Ch5/T_Poppy_BaseColor.png"));
            var uv = plant.uv;
            headCentre = Vector3.zero;
            int stamens = 0;
            for (int i = 0; i < vertices.Length; i++)
                if (vertices[i].y > 0.38f && map.GetPixelBilinear(uv[i].x, uv[i].y).grayscale < 0.3f)
                {
                    headCentre += vertices[i];
                    stamens++;
                }
            headCentre = stamens > 0 ? headCentre / stamens : pivot + Vector3.up * 0.1f;
            bud = Object.Instantiate(plant);
            bud.name = "SM_PoppyBud";
            var kept = new List<int>();
            var corners = plant.triangles;
            for (int t = 0; t < corners.Length; t += 3)
                if (vertices[corners[t]].y < 0.385f && vertices[corners[t + 1]].y < 0.385f && vertices[corners[t + 2]].y < 0.385f)
                    kept.AddRange(new[] { corners[t], corners[t + 1], corners[t + 2] });
            bud.triangles = kept.ToArray();
            bud.RecalculateBounds();
            AssetDatabase.CreateAsset(bud, $"{folder}/SM_PoppyBud.asset");
            midPlant = SimplerPoppy(plant, 0.06f, map, _ => true, "SM_PoppyField_Mid", folder);
            midBud = SimplerPoppy(bud, 0.07f, map, _ => true, "SM_PoppyBud_Mid", folder);
            farHead = SimplerPoppy(plant, 0.12f, map, p => p.y > 0.33f, "SM_PoppyField_Far", folder);
            Object.DestroyImmediate(map);
            return plant;
        }

        /// <summary>
        /// The river's banks, round its bends: stones along the waterline (solid) and ferns on the bank top
        /// (walked through), both sides, clear of the roads' crossing, the raft's mooring and its landing.
        /// </summary>
        static void BuildCh5Banks(Transform parent, int seed)
        {
            var root = new GameObject("Banks").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];
            bool Clear(Vector2 p) => Mathf.Abs(p.x) > 4.5f
                && Vector2.Distance(p, new Vector2(k_RaftAt.x, k_RaftAt.z)) > 5f
                && Vector2.Distance(p, k_Landing) > 5f
                && !(p.x > 34f && p.x < 46f && p.y > k_Ch5RiverCentre);       // where the raft is towed in
            GameObject Place(string model, Transform under, Vector2 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                go.transform.SetPositionAndRotation(OnGround5(p.x, p.y), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            foreach (float side in new[] { -1f, 1f })
                for (float x = -62f; x <= 62f; x += Range(1.8f, 3.6f))
                {
                    // Stones where the water meets the slope, a few in a cluster.
                    var stone = new Vector2(x, RiverCentre5(x) + side * Range(6.6f, 8.2f));
                    if (Clear(stone) && R() < 0.75f)
                    {
                        Ch5MossyRock(root, stone.x, stone.y, Range(0.6f, 1.2f), Range(0f, 360f));
                    }
                    // Ferns along the top of the bank.
                    var fern = new Vector2(x + Range(-1f, 1f), RiverCentre5(x) + side * Range(8.8f, 10.6f));
                    if (Clear(fern) && R() < 0.8f)
                        Place(Pick(NatureArt.Weeds), root, fern, Range(0.6f, 1.0f));
                }
        }

        static Mesh s_CubeMeshCache;
        static Mesh s_CubeMesh
        {
            get
            {
                if (s_CubeMeshCache == null)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    s_CubeMeshCache = cube.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(cube);
                }
                return s_CubeMeshCache;
            }
        }

        // ---------------------------------------------------------------- The woods on the south bank and beyond

        /// <summary>
        /// The forest the party came out of (Chapter 4's end): Quaternius trees south of
        /// <paramref name="thinTo"/>, thickening southward, and a far line of trees north of the field;
        /// bushes (solid) and ferns (walked through) on the south bank. Every trunk is a solid capsule.
        /// </summary>
        static void BuildCh5Woods(Transform parent, System.Func<Vector3, bool> bare, float thinTo, int seed)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];
            var trees = new GameObject("Trees").transform;
            trees.SetParent(root);
            // The shared forest (ForestPlanting.cs), as Chapters 1-4: this chapter still stood the old pack's trees, whose
            // leaf textures are the pale, washed-out green the commander saw (2026-11-03).
            var forest = new Forest(trees, seed, (x, z) => OnGround5(x, z).y, new[] { s_Ch5RoadSouth, s_Ch5RoadNorth }, bare);
            void Tree(Vector3 p, float scale) => forest.Tree(p, scale * 0.72f);
            // South: the forest's edge, thin at the bank and thick 20 m back.
            const float spacing = 4.5f;
            for (float z = -58f; z <= thinTo; z += spacing)
                for (float x = -58f; x <= 58f; x += spacing)
                {
                    var p = new Vector3(x + Range(-1.6f, 1.6f), 0f, z + Range(-1.6f, 1.6f));
                    if (bare(p))
                        continue;
                    float keep = Mathf.InverseLerp(thinTo, thinTo - 14f, p.z);
                    if (R() > 0.2f + 0.8f * keep)
                        continue;
                    Tree(p, Range(1.2f, 1.7f));
                }
            // North there are none now: the field has eaten them (the user, N-57); the woods stand past it (BuildCh5FarForest).
            GameObject Place(string model, Transform under, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                go.transform.SetPositionAndRotation(OnGround5(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            Vector3 OnSouthBank()
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    var p = new Vector3(Range(-40f, 40f), 0f, Range(-26f, Ch5SouthBank - 2f));
                    if (!bare(p))
                        return p;
                }
                return new Vector3(20f, 0f, -20f);
            }
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 22; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, OnSouthBank(), Range(0.3f, 0.5f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            var weeds = new GameObject("Ferns").transform;
            weeds.SetParent(root);
            for (int i = 0; i < 60; i++)
                Place(Pick(NatureArt.Weeds), weeds, OnSouthBank(), Range(0.5f, 0.9f));
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            for (int i = 0; i < 10; i++)
            {
                var bank = OnSouthBank();
                Ch5MossyRock(rocks, bank.x, bank.z, Range(1.2f, 2.2f), Range(0f, 360f));
            }
        }
    }
}
