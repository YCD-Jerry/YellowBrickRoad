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
        const float k_Ch5RiverBed = -2.6f, k_Ch5Water = -1.7f;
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
        /// moored and built (x -1..14) and where it is towed ashore (x 34..48), so those stay where the
        /// story puts them.
        /// </summary>
        static float RiverCentre5(float x)
        {
            float Calm(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.Max(Mathf.InverseLerp(from, from - 6f, x), Mathf.InverseLerp(to, to + 6f, x)));
            float bend = 1.2f * Mathf.Sin(0.11f * x + 0.6f) + 0.6f * Mathf.Sin(0.29f * x + 2.1f);
            return k_Ch5RiverCentre + bend * Mathf.Min(Calm(-1f, 14f), Calm(34f, 48f));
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
            if (away >= k_Ch5RiverHalf)
                return hills;
            if (away <= k_Ch5RiverBedHalf)
                return k_Ch5RiverBed;
            return Mathf.Lerp(k_Ch5RiverBed, hills, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Ch5RiverBedHalf, k_Ch5RiverHalf, away)));
        }

        static Vector3 OnGround5(float x, float z, float lift = 0f) => new(x, Ch5Ground(x, z) + lift, z);

        /// <summary>
        /// The ground mesh (Ch5Ground on a 1 m grid over OzLand's rectangle from z -60 north), solid,
        /// on the camera's layer so the view never sinks below it; the Dog NavMesh is baked from its
        /// collider, and the river's slopes keep the companions out of the water.
        /// </summary>
        static void BuildCh5Ground(Transform parent, string material)
        {
            const int south = -60, north = OzLand.GroundNorth;
            const int across = OzLand.GroundEast - OzLand.GroundWest, deep = north - south;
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
            water.transform.localScale = new Vector3(14.2f, 1f, (k_Ch5RiverHalf * 2f + 5f) / 10f);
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

        // ---------------------------------------------------------------- Trees for the raft

        struct RaftTree
        {
            public Transform Tree;
            public Collider Trunk;
            public Interactable Chop;
            public Transform Stand;
        }

        /// <summary>
        /// A small tree on the south bank the Tin Woodman fells for the raft: a solid trunk (capsule,
        /// kinematic root so the director can tip it) with a round crown. Pivot at its foot; ignored
        /// layer (the NavMesh is baked from the ground only, and it goes away once it is chopped).
        /// </summary>
        static RaftTree BuildRaftTree(Transform parent, string name, Vector3 at, float height, UnityEngine.Localization.LocalizedString prompt)
        {
            var ground = OnGround5(at.x, at.z);
            var tree = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            tree.transform.SetParent(parent);
            tree.transform.position = ground;
            tree.AddComponent<Rigidbody>().isKinematic = true;
            const float radius = 0.22f;
            var trunk = Cyl("Trunk", tree.transform, new Vector3(0f, height / 2f, 0f), radius, height, "Ch5_Bark");
            var capsule = tree.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height / 2f, 0f);
            capsule.radius = radius + 0.08f;
            capsule.height = height + 0.2f;
            Ball("Crown", tree.transform, new Vector3(0f, height + 0.6f, 0f), 2.6f, "Ch5_Leaves");
            Ball("Crown", tree.transform, new Vector3(0.7f, height - 0.3f, 0.4f), 1.8f, "Ch5_Leaves");
            foreach (var child in tree.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            var toRoad = new Vector3(-Mathf.Sign(at.x == 0f ? 1f : at.x) * 1.6f, 0f, 0.4f);
            var stand = Marker(name + "Stand", parent, OnGround5(ground.x + toRoad.x, ground.z + toRoad.z));
            stand.LookAt(new Vector3(ground.x, stand.position.y, ground.z));
            var chop = Spot("Chop" + name, parent, ground + new Vector3(0f, 1.0f, 0f), prompt, 3.2f, trunk.GetComponent<Renderer>());
            return new RaftTree { Tree = tree.transform, Trunk = capsule, Chop = chop, Stand = stand };
        }

        // ---------------------------------------------------------------- The raft and the poles

        struct RaftParts
        {
            public Transform Root;
            public GameObject[] Logs;
            public Transform[] Seats;
            public Interactable Board;
        }

        /// <summary>
        /// SM_Raft (3 x 2 m, docs/chapters/ch5_poppy_field.md): six logs lashed side by side, pivot at
        /// the bottom centre, floating with its underside at the water. Solid (one box, kinematic: the
        /// director moves it) on the ignored layer. The logs start hidden and appear one by one as the
        /// trees come down. Seats are where the party stands aboard.
        /// </summary>
        static RaftParts BuildRaft(Transform parent, Vector3 at, UnityEngine.Localization.LocalizedString boardPrompt)
        {
            var root = new GameObject("SM_Raft") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = at;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.15f, 0f);
            box.size = new Vector3(3f, 0.3f, 2f);
            var logs = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                float z = -0.83f + i * 0.33f;
                var log = Cyl("Log", root.transform, new Vector3(0f, 0.16f, z), 0.16f, 3f, "Ch5_Raft", new Vector3(0f, 0f, 90f));
                logs.Add(log);
            }
            foreach (float x in new[] { -1.1f, 1.1f })
                Slab("Lashing", root.transform, new Vector3(x, 0.33f, 0f), new Vector3(0.08f, 0.04f, 2f), "Ch5_Rope");
            var seats = new[]
            {
                Marker("SeatDorothy", root.transform, Vector3.zero),
                Marker("SeatToto", root.transform, Vector3.zero),
                Marker("SeatScarecrow", root.transform, Vector3.zero),
                Marker("SeatTin", root.transform, Vector3.zero),
                Marker("SeatLion", root.transform, Vector3.zero),
            };
            seats[0].localPosition = new Vector3(0.1f, 0.32f, -0.1f);
            seats[1].localPosition = new Vector3(0.7f, 0.32f, -0.5f);
            seats[2].localPosition = new Vector3(-1.1f, 0.32f, 0.55f);     // the Scarecrow poles at the bow, left
            seats[3].localPosition = new Vector3(1.1f, 0.32f, 0.55f);      // the Tin Woodman at the bow, right
            seats[4].localPosition = new Vector3(-0.3f, 0.32f, -0.75f);    // the Lion lies across the stern
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            var board = Spot("BoardRaft", root.transform, at + new Vector3(0f, 0.6f, -0.6f), boardPrompt, 3.6f, logs[0].GetComponent<Renderer>());
            board.transform.SetParent(root.transform, true);
            return new RaftParts { Root = root.transform, Logs = logs.ToArray(), Seats = seats, Board = board };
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
        /// SM_Stork (book VIII): a white box body on two stick legs with a long beak, 1.2 m tall, pivot at
        /// its feet; not solid (it only flies and lands for a moment), ignored layer, inactive until it comes.
        /// Returns its root; the "Grip" marker under its body is where it carries the Scarecrow.
        /// </summary>
        static Transform BuildStork(Transform parent, out Transform grip)
        {
            var root = new GameObject("SM_Stork") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(40f, 30f, 45f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            if (!Ch5Model(visual, "SM_Stork"))
                StorkBoxes(visual);
            grip = Marker("Grip", visual, Vector3.zero);
            grip.localPosition = new Vector3(0f, 0.55f, 0f);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            root.SetActive(false);
            return root.transform;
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
        /// SM_MouseTruck (book IX): the little truck the Tin Woodman makes, 1.2 x 2.2 m, a board on four
        /// wheels, pivot at the bottom centre (the wheels' underside), not solid (the director drives it,
        /// the Lion rides it); ignored layer; inactive until it is built. "Bed" is where the Lion lies.
        /// </summary>
        static Transform BuildMouseTruck(Transform parent, Vector3 at, out Transform bed)
        {
            var root = new GameObject("SM_MouseTruck") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.position = at;
            Slab("Board", root.transform, new Vector3(0f, 0.36f, 0f), new Vector3(1.2f, 0.1f, 2.2f), "Ch5_Truck");
            foreach (var (x, z) in new[] { (-0.62f, -0.75f), (0.62f, -0.75f), (-0.62f, 0.75f), (0.62f, 0.75f) })
                Cyl("Wheel", root.transform, new Vector3(x, 0.2f, z), 0.2f, 0.1f, "Ch5_TruckDark", new Vector3(0f, 0f, 90f)).layer = k_IgnoreRaycastLayer;
            Slab("Axle", root.transform, new Vector3(0f, 0.2f, -0.75f), new Vector3(1.3f, 0.05f, 0.05f), "Ch5_TruckDark");
            Slab("Axle", root.transform, new Vector3(0f, 0.2f, 0.75f), new Vector3(1.3f, 0.05f, 0.05f), "Ch5_TruckDark");
            Slab("Shaft", root.transform, new Vector3(0f, 0.3f, 1.6f), new Vector3(0.06f, 0.06f, 1.0f), "Ch5_Truck");
            bed = Marker("Bed", root.transform, Vector3.zero);
            bed.localPosition = new Vector3(0f, 0.41f, 0f);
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
        /// How thick the poppies stand at (x, z), flowers per square metre: none south of the north bank
        /// or west of the meadow by the road, thicker toward the north (the user's brief) and toward the
        /// west, where the party walks back to the road and falls asleep (book VIII: "the farther they
        /// went the more poppies").
        /// </summary>
        static float PoppyDensity(float x, float z)
        {
            float bank = Ch5NorthBank + 0.8f;
            if (z < bank || x < 5f || x > 62f || z > 52f)
                return 0f;
            float north = Mathf.InverseLerp(bank, 42f, z);
            float west = 1f - Mathf.InverseLerp(14f, 56f, x);
            float edge = Mathf.InverseLerp(5f, 8f, x) * Mathf.InverseLerp(52f, 48f, z) * Mathf.InverseLerp(62f, 58f, x);
            return (0.25f + 1.25f * (0.45f * north + 0.55f * west)) * edge;
        }

        /// <summary>
        /// The field (book VIII: "great clusters of scarlet poppies... so bright in colour they almost
        /// dazzled Dorothy's eyes"): one plant, SM_Poppy (origin on its base's centre, 0.6 m), copied and
        /// combined into one mesh per 16 m chunk saved under Assets/_Project/Art/Graybox/Ch5_Poppies, so
        /// the scene stays small. SM_Poppy is the Tripo model at Art/Environment/Ch5/SM_Poppy.fbx when it
        /// is in (its texture T_Poppy_BaseColor.png), else the placeholder: a red cube head on a thin green
        /// stem. Not solid, ignored layer. Returns how many flowers were sown.
        /// Three levels by distance from the road and the story's spots (the commander, 2026-10-28: 1.42 M
        /// vertices was too heavy for the web): the full plant within k_PoppyNear, SM_Poppy_LOD1 (about 200
        /// triangles, the petals' outline kept) out to k_PoppyMid, SM_Poppy_LOD2 (about 64) beyond; all one
        /// texture. Each chunk drops out past k_PoppyCull metres.
        /// </summary>
        static int BuildPoppies(Transform parent, System.Func<Vector3, bool> bare, int seed)
        {
            const string folder = "Assets/_Project/Art/Graybox/Ch5_Poppies";
            ProjectSetup.EnsureFolder(folder);
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { folder }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var plant = PoppyPlant(folder, out var materials, out var lighter);
            var counts = new int[3];
            long vertices = 0;
            var root = new GameObject("Poppies") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float a, float b) => a + (b - a) * R();
            int total = 0, chunkIndex = 0;
            const float chunk = 16f;
            for (float cz = Ch5NorthBank; cz < 52f; cz += chunk)
                for (float cx = 4f; cx < 64f; cx += chunk)
                {
                    var plants = new List<CombineInstance>();
                    // Sample the chunk on a half-metre grid and keep each cell with the local density's odds.
                    for (float z = cz; z < cz + chunk; z += 0.5f)
                        for (float x = cx; x < cx + chunk; x += 0.5f)
                        {
                            float density = PoppyDensity(x, z);
                            if (density <= 0f || R() > density * 0.25f)
                                continue;
                            var p = new Vector3(x + Range(-0.25f, 0.25f), 0f, z + Range(-0.25f, 0.25f));
                            if (bare(p))
                                continue;
                            var ground = OnGround5(p.x, p.z);
                            var lean = Quaternion.Euler(Range(-10f, 10f), Range(0f, 360f), Range(-10f, 10f));
                            float size = Range(0.75f, 1.25f);       // 0.45-0.75 m
                            float story = StoryDistance5(p);
                            int level = lighter.Count < 2 || story < k_PoppyNear ? 0 : story < k_PoppyMid ? 1 : 2;
                            var one = level == 0 ? plant : lighter[level - 1];
                            counts[level]++;
                            for (int sub = 0; sub < one.subMeshCount; sub++)
                                plants.Add(new CombineInstance { mesh = one, subMeshIndex = sub, transform = Matrix4x4.TRS(ground, lean, Vector3.one * size) });
                            total++;
                        }
                    if (plants.Count == 0)
                        continue;
                    // One renderer per chunk; the plant's submeshes (head, stem) stay apart for their materials.
                    var parts = new List<CombineInstance>();
                    for (int sub = 0; sub < plant.subMeshCount; sub++)
                    {
                        var piece = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                        piece.CombineMeshes(plants.Where(c => c.subMeshIndex == sub).ToArray(), true, true);
                        parts.Add(new CombineInstance { mesh = piece, transform = Matrix4x4.identity });
                    }
                    var mesh = new Mesh { name = $"Ch5_Poppies_{chunkIndex}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(parts.ToArray(), false, false);
                    foreach (var part in parts)
                        Object.DestroyImmediate(part.mesh);
                    mesh.RecalculateBounds();
                    vertices += mesh.vertexCount;
                    AssetDatabase.CreateAsset(mesh, $"{folder}/{mesh.name}.asset");
                    var go = new GameObject($"PoppyChunk_{chunkIndex}", typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
                    go.transform.SetParent(root.transform);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // Culled by distance: one LOD, gone once the chunk is about k_PoppyCull metres off (a 50 degree view).
                    var lods = go.AddComponent<LODGroup>();
                    lods.localReferencePoint = mesh.bounds.center;
                    lods.size = chunk;
                    lods.SetLODs(new[] { new LOD(chunk / (2f * k_PoppyCull * Mathf.Tan(25f * Mathf.Deg2Rad)), new Renderer[] { renderer }) });
                    chunkIndex++;
                }
            Debug.Log($"[YBR] Ch5 poppies: {total} plants ({counts[0]} full, {counts[1]} LOD1, {counts[2]} LOD2), {chunkIndex} chunks, {vertices} vertices");
            return total;
        }

        /// <summary>A poppy is the full model within k_PoppyNear of the road or a story spot, LOD1 out to k_PoppyMid, LOD2 beyond; a chunk is culled past k_PoppyCull.</summary>
        const float k_PoppyNear = 7f, k_PoppyMid = 17f, k_PoppyCull = 70f;

        /// <summary>How far from where the player looks closely: the north road, where the stork sets him down, where Toto, Dorothy and the Lion sleep, the meadow and the truck.</summary>
        static float StoryDistance5(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            float nearest = OzLand.DistanceToPolyline(flat, s_Ch5RoadNorth, out _);
            foreach (var spot in new[] { k_StorkDrop, k_TotoSleeps, k_LionSleeps, k_WakeSpot, k_TruckAt, new Vector2(k_DrowsyTo, 17f) })
                nearest = Mathf.Min(nearest, Vector2.Distance(flat, spot));
            return nearest;
        }

        /// <summary>
        /// One poppy, SM_Poppy: the Tripo mesh when Art/Environment/Ch5/SM_Poppy.fbx is in, else a mesh
        /// made here and saved as the placeholder (submesh 0 the head, 1 the stem; 0.6 m, origin on its base).
        /// </summary>
        static Mesh PoppyPlant(string folder, out Material[] materials, out List<Mesh> lighter)
        {
            lighter = new List<Mesh>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch5/SM_Poppy.fbx");
            var filter = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            if (filter != null && filter.sharedMesh != null)
            {
                var skin = Mat("Ch5_PoppyTripo", Color.white);
                skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch5/T_Poppy_BaseColor.png"));
                skin.SetFloat("_Smoothness", 0.3f);
                EditorUtility.SetDirty(skin);
                materials = Enumerable.Repeat(skin, filter.sharedMesh.subMeshCount).ToArray();
                // The model's own transform under its root (FBX axis and scale) goes into the mesh once.
                var baked = new Mesh { name = "SM_Poppy", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                var pieces = Enumerable.Range(0, filter.sharedMesh.subMeshCount).Select(sub => new CombineInstance
                {
                    mesh = filter.sharedMesh, subMeshIndex = sub,
                    transform = model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix,
                }).ToArray();
                baked.CombineMeshes(pieces, false, true);
                AssetDatabase.CreateAsset(baked, $"{folder}/SM_Poppy.asset");
                // The lighter plants (SourceArt/blender/build/poppy_lod.py): the same texture, the same submeshes.
                foreach (var name in new[] { "SM_Poppy_LOD1", "SM_Poppy_LOD2" })
                {
                    var lod = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Environment/Ch5/{name}.fbx");
                    var lodFilter = lod != null ? lod.GetComponentInChildren<MeshFilter>() : null;
                    if (lodFilter == null || lodFilter.sharedMesh == null || lodFilter.sharedMesh.subMeshCount != baked.subMeshCount)
                        break;
                    var light = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    light.CombineMeshes(Enumerable.Range(0, lodFilter.sharedMesh.subMeshCount).Select(sub => new CombineInstance
                    {
                        mesh = lodFilter.sharedMesh, subMeshIndex = sub,
                        transform = lod.transform.worldToLocalMatrix * lodFilter.transform.localToWorldMatrix,
                    }).ToArray(), false, true);
                    AssetDatabase.CreateAsset(light, $"{folder}/{name}.asset");
                    lighter.Add(light);
                }
                return baked;
            }
            materials = new[] { s_Materials["Ch5_Poppy"], s_Materials["Ch5_PoppyStem"] };
            const float height = 0.6f, head = 0.18f;
            var plant = new Mesh { name = "SM_Poppy" };
            plant.CombineMeshes(new[]
            {
                new CombineInstance { mesh = s_CubeMesh, transform = Matrix4x4.TRS(Vector3.up * (height + head * 0.4f), Quaternion.identity, new Vector3(head, head * 0.8f, head)) },
                new CombineInstance { mesh = s_CubeMesh, transform = Matrix4x4.TRS(Vector3.up * height / 2f, Quaternion.identity, new Vector3(0.03f, height, 0.03f)) },
            }, false, true);
            AssetDatabase.CreateAsset(plant, $"{folder}/SM_Poppy.asset");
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
                        var rock = Place(Pick(NatureArt.Rocks), root, stone, Range(0.35f, 0.8f));
                        if (rock != null)
                            AddBoundsCapsule(rock, 0.8f);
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
            void PlaceTree(string model, Vector3 p, float scale)
            {
                var asset = NatureArt.TreeModel(model) ?? NatureArt.Model(model);
                if (asset == null)
                    return;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, trees);
                tree.transform.SetPositionAndRotation(OnGround5(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                tree.transform.localScale = asset.transform.localScale * scale;
                var trunkGo = new GameObject("Trunk");
                trunkGo.transform.SetParent(tree.transform, false);
                trunkGo.transform.SetPositionAndRotation(tree.transform.position, Quaternion.identity);
                var lossy = tree.transform.lossyScale;
                trunkGo.transform.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
                var trunk = trunkGo.AddComponent<CapsuleCollider>();
                trunk.radius = 0.34f * scale;
                trunk.height = 4f;
                trunk.center = new Vector3(0f, 2f, 0f);
            }
            void Tree(Vector3 p, float scale)
            {
                float pick = R();
                if (pick < 0.3f)
                    PlaceTree(Pick(NatureArt.Pines), p, scale * 1.15f);
                else
                    PlaceTree(Pick(NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray()), p, scale * 1.1f);
            }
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
            // North: woods past the field, the country beyond; staggered rows with gaps, not one line.
            for (float z = 49f; z <= 59f; z += 3.4f)
                for (float x = -62f; x <= 62f; x += Range(3.5f, 7f))
                {
                    var p = new Vector3(x + Range(-1.5f, 1.5f), 0f, z + Range(-1.6f, 1.6f));
                    // Clumps: thicker where a slow wave along x says so.
                    if (bare(p) || R() > 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin(0.17f * x + z)))
                        continue;
                    Tree(p, Range(1.1f, 1.9f));
                }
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
                Place(Pick(NatureArt.Rocks), rocks, OnSouthBank(), Range(0.5f, 1.0f));
        }
    }
}
