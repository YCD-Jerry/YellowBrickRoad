using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 6's own props and ground (docs/chapters/ch6_emerald_city.md; book chapters X and XI): the
    /// green land outside the walls, the city wall ring with its one gate, the Guardian's room with the
    /// chest of spectacles, the main street of green marble with its houses, shops, lamps, carts and
    /// citizens, the palace square, the palace with its hall, a guest room and the round throne room, the
    /// throne and the four shapes of Oz. Every building and figure is the plainest box, named after
    /// docs/EMERALD_CITY_ASSETS.md (its section G): the Tripo models replace them at the same path. Only
    /// new code; OzLand, OzProps, OzProps4, OzProps5 and the shared helpers are called, never changed.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        // ---------------------------------------------------------------- The plan

        /// <summary>The walls stand at z = 0 (the gate), x = ±44 and z = 120; the rebuilt city (OzProps6City) goes out to x = ±136, z = 154. She only ever walks the middle of it (KeepToStreet).</summary>
        static float k_CityHalfWidth => City2Ready ? 136f : 44f;
        static float k_CityDepth => City2Ready ? 154f : 120f;
        /// <summary>The part of the city's floor that is solid: all that can be reached. A floor of the whole city would slow the runtime NavMesh bake for nothing.</summary>
        const float k_SolidFloorHalf = 44f, k_SolidFloorDepth = 120f;
        const float k_WallHeight = 8f, k_WallThick = 2f;
        /// <summary>The city floor's top (green marble everywhere inside the walls) and the paved street's top.</summary>
        const float k_CityFloorTop = 0.1f, k_StreetTop = 0.14f;
        /// <summary>The main street: x ±5 from the gate passage to the square; the square: x ±22, z 52..72.</summary>
        const float k_StreetHalf = 5f, k_StreetFrom = 10f, k_StreetEnd = 52f, k_SquareHalf = 22f, k_SquareEnd = 72f;
        /// <summary>The palace footprint (40 x 20, z 72..92) and the round throne room behind it (24 m, z 93..117).</summary>
        static readonly Vector3 k_PalaceCentre = new(0f, 0f, 82f);
        static readonly Vector3 k_ThroneRoomCentre = new(0f, 0f, 105f);
        const float k_ThroneRoomRadius = 12f, k_ThroneRoomHeight = 18f;
        /// <summary>The guest room (7 x 6 x 4) off the hall's west side.</summary>
        static readonly Vector3 k_GuestRoomCentre = new(-14.5f, 0f, 77f);

        /// <summary>
        /// Chapter 6's ground: flat from the walls out to 2 m before them, OzLand's hills fading in
        /// farther south, flat under the whole city (its floors lie on top).
        /// </summary>
        static float Ch6Ground(float x, float z)
        {
            if (z >= -2f)
                return 0f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, -18f, z));
            return OzLand.GroundHeight(x, z) * k;
        }

        static UnityEngine.Localization.LocalizedString Ch6(string key) => Loc.Get("Ch6", key);

        static Vector3 OnGround6(float x, float z, float lift = 0f) => new(x, Ch6Ground(x, z) + lift, z);
        /// <summary>On the paved street, the square, the gate passage or a room floor (they share one height).</summary>
        static Vector3 OnStreet6(float x, float z, float lift = 0f) => new(x, k_StreetTop + lift, z);
        /// <summary>On the plain city floor between the houses.</summary>
        static Vector3 OnCity6(float x, float z) => new(x, k_CityFloorTop, z);

        // ---------------------------------------------------------------- Materials

        /// <summary>Chapter 6's own colours (sRGB), named so they never overwrite another chapter's materials.</summary>
        static void Ch6Materials()
        {
            // The green land outside the walls: Chapter 1's meadow texture, calm green.
            var meadow = Mat("Ch6_Meadow", new Color(0.42f, 0.62f, 0.3f));
            if (s_Materials.TryGetValue("OzGround", out var oz) && oz.GetTexture("_BaseMap") != null)
            {
                meadow.SetTexture("_BaseMap", oz.GetTexture("_BaseMap"));
                meadow.SetTextureScale("_BaseMap", new Vector2(120f / 6f, 200f / 6f));
                meadow.SetColor("_BaseColor", new Color(0.82f, 0.88f, 0.76f));
                EditorUtility.SetDirty(meadow);
            }
            // EMERALD_CITY_ASSETS.md section G: every placeholder is EmeraldStone, its windows EmeraldGlass.
            var stone = WorldTile(Mat("EmeraldStone", new Color(0.16f, 0.5f, 0.36f)), "T_EC_Marble", 5f, 0.5f, new Color(0.62f, 0.78f, 0.7f));
            var glass = Mat("EmeraldGlass", new Color(0.5f, 0.92f, 0.72f));
            glass.SetFloat("_Smoothness", 0.92f);
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor", new Color(0.12f, 0.4f, 0.26f));
            EditorUtility.SetDirty(glass);
            var paving = WorldTile(Mat("EmeraldPaving", new Color(0.2f, 0.46f, 0.36f)), "T_EC_Marble", 6f, 0.55f, new Color(0.68f, 0.8f, 0.74f));
            var street = WorldTile(Mat("EmeraldStreet", new Color(0.3f, 0.6f, 0.46f)), "T_EC_Paving", 3.2f, 0.62f, new Color(0.92f, 1f, 0.95f));
            var dark = Mat("EmeraldDark", new Color(0.09f, 0.3f, 0.22f));
            dark.SetFloat("_Smoothness", 0.4f);
            EditorUtility.SetDirty(dark);
            Metal("EmeraldGold", new Color(0.95f, 0.8f, 0.32f), 0.8f, 0.9f);
            WorldTile(Mat("Ch6_Carpet", new Color(0.14f, 0.44f, 0.26f)), "T_EC_Paving", 2.4f, City2Ready ? 0.42f : 0.7f, City2Ready ? new Color(0.14f, 0.42f, 0.25f) : new Color(0.72f, 0.86f, 0.76f));
            if (City2Ready)
            {
                City2Pave(paving);
                City2Pave(street);
            }
            var halo = Mat("Ch6_OzHalo", new Color(0.7f, 1f, 0.8f));
            halo.shader = Shader.Find("YBR/OzHalo");
            EditorUtility.SetDirty(halo);
            Mat("Ch6_GreenCloth", new Color(0.22f, 0.6f, 0.32f));
            Mat("Ch6_GreenClothDark", new Color(0.14f, 0.42f, 0.24f));
            Mat("Ch6_GreenSkin", new Color(0.62f, 0.8f, 0.58f));
            Mat("Ch6_Beard", new Color(0.12f, 0.5f, 0.2f));
            Mat("Ch6_Lemonade", new Color(0.72f, 0.95f, 0.5f));
            Mat("Ch6_Candy", new Color(0.55f, 0.92f, 0.45f));
            Mat("Ch6_Wood", new Color(0.36f, 0.5f, 0.3f));
            Mat("Ch6_Leaves", new Color(0.24f, 0.5f, 0.2f));
            Mat("Ch6_Bark", new Color(0.36f, 0.26f, 0.16f));
            var water = Mat("Ch6_FountainWater", new Color(0.4f, 0.8f, 0.7f));
            water.SetFloat("_Smoothness", 0.95f);
            EditorUtility.SetDirty(water);
            // Oz's shapes (book XI).
            Mat("Ch6_OzSkin", new Color(0.9f, 0.78f, 0.66f));
            Mat("Ch6_OzEye", new Color(0.1f, 0.1f, 0.12f));
            var glow = Mat("Ch6_OzGlow", new Color(0.7f, 1f, 0.8f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(0.6f, 1.2f, 0.8f));
            EditorUtility.SetDirty(glow);
            Mat("Ch6_Veil", new Color(0.78f, 0.96f, 0.84f));
            // The green curtain's silk: seen from both sides.
            var silk = Mat("Ch6_GreenCurtain", new Color(0.1f, 0.42f, 0.24f));
            silk.SetFloat("_Cull", 0f);
            // Its green, not the room's light off a mirror: at any shine the pleats read white.
            silk.SetFloat("_Smoothness", 0.2f);
            silk.SetFloat("_EnvironmentReflections", 0f);
            silk.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(silk);
            Mat("Ch6_Fur", new Color(0.42f, 0.3f, 0.2f));
            var fire = Mat("Ch6_Fire", new Color(1f, 0.6f, 0.2f));
            fire.EnableKeyword("_EMISSION");
            fire.SetColor("_EmissionColor", new Color(3f, 1.4f, 0.3f));
            EditorUtility.SetDirty(fire);
            var lamp = Mat("Ch6_LampGlow", new Color(0.8f, 1f, 0.85f));
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(0.5f, 1.0f, 0.6f));
            EditorUtility.SetDirty(lamp);
        }

        /// <summary>The material on the world-metre stone shader (OzWorldTile) with its tile, when the texture is in.</summary>
        static Material WorldTile(Material look, string texture, float metres, float smoothness, Color tint)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch6Art}/{texture}_BaseColor.png");
            if (map == null)
                return look;
            look.shader = Shader.Find("YBR/OzWorldTile");
            look.SetTexture("_BaseMap", map);
            look.SetColor("_BaseColor", tint);
            look.SetFloat("_TileSize", metres);
            look.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(look);
            return look;
        }

        // ---------------------------------------------------------------- The ground and the floors

        /// <summary>
        /// The ground mesh (Ch6Ground on a 1 m grid, x -60..60, z -70..130), solid, on the camera's layer;
        /// the Dog NavMesh is baked from it. Invisible walls close the land outside the city.
        /// </summary>
        static void BuildCh6Ground(Transform parent, string material)
        {
            const int west = -60, east = 60, south = -70, north = 130;
            const int across = east - west, deep = north - south;
            var vertices = new Vector3[(across + 1) * (deep + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int j = 0; j <= deep; j++)
                for (int i = 0; i <= across; i++)
                {
                    float x = west + i, z = south + j;
                    vertices[j * (across + 1) + i] = OnGround6(x, z);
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
            var mesh = new Mesh { name = "Ch6_Ground", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials[material];

            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(parent);
            Slab("WestWall", boundary, new Vector3(west + 1.5f, 4f, -35f), new Vector3(0.6f, 12f, 72f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("EastWall", boundary, new Vector3(east - 1.5f, 4f, -35f), new Vector3(0.6f, 12f, 72f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("SouthWall", boundary, new Vector3(0f, 4f, south + 1.5f), new Vector3(120f, 12f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            // Outside the walls to east and west the land is closed off level with the wall's face.
            Slab("WestOuter", boundary, new Vector3(-k_CityHalfWidth - 8f, 4f, 0f), new Vector3(16f, 12f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("EastOuter", boundary, new Vector3(k_CityHalfWidth + 8f, 4f, 0f), new Vector3(16f, 12f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            if (City2Ready)
                BuildCh6FarGround(parent, material);
        }

        /// <summary>
        /// The city's floors: green marble over the whole walled ground, the paved main street from the
        /// gate passage to the square (book XI: "the pavement was of the same green marble"), all solid,
        /// on the camera's layer. Everything that walks in the city stands at k_StreetTop.
        /// </summary>
        static void BuildCh6Floors(Transform city)
        {
            var floors = new GameObject("Floors").transform;
            floors.SetParent(city);
            foreach (var slab in new[]
            {
                Slab("CityFloor", floors, new Vector3(0f, k_CityFloorTop / 2f, k_SolidFloorDepth / 2f), new Vector3(k_SolidFloorHalf * 2f, k_CityFloorTop, k_SolidFloorDepth), "EmeraldPaving", null, collider: true),
                Slab("CityFloorFar", floors, new Vector3(0f, k_CityFloorTop / 2f - 0.01f, k_CityDepth / 2f), new Vector3(k_CityHalfWidth * 2f, k_CityFloorTop, k_CityDepth), "EmeraldPaving"),
                Slab("GatePassage", floors, new Vector3(0f, (k_CityFloorTop + k_StreetTop) / 2f, k_StreetFrom / 2f), new Vector3(8f, k_StreetTop - k_CityFloorTop, k_StreetFrom), "EmeraldStreet", null, collider: true),
                Slab("MainStreet", floors, new Vector3(0f, (k_CityFloorTop + k_StreetTop) / 2f, (k_StreetFrom + k_StreetEnd) / 2f), new Vector3(k_StreetHalf * 2f, k_StreetTop - k_CityFloorTop, k_StreetEnd - k_StreetFrom), "EmeraldStreet", null, collider: true),
                Slab("PalaceSquare", floors, new Vector3(0f, (k_CityFloorTop + k_StreetTop) / 2f, (k_StreetEnd + k_SquareEnd) / 2f), new Vector3(k_SquareHalf * 2f, k_StreetTop - k_CityFloorTop, k_SquareEnd - k_StreetEnd), "EmeraldStreet", null, collider: true),
                // Under the palace and the throne room, so their floors are one with the street.
                Slab("PalaceFloor", floors, new Vector3(0f, (k_CityFloorTop + k_StreetTop) / 2f, 96f), new Vector3(40f, k_StreetTop - k_CityFloorTop, 48f), "Ch6_Carpet", null, collider: true),
            })
                slab.layer = k_HouseLayer;
            DressCity2Pave(floors);
        }

        // ---------------------------------------------------------------- The Tripo models (EMERALD_CITY_ASSETS.md)

        const string k_Ch6Art = "Assets/_Project/Art/Environment/Ch6";

        /// <summary>
        /// The Tripo model Art/Environment/Ch6/SM_<paramref name="file"/>.fbx (no rig, origin on its base's
        /// centre, its front to +Z) under <paramref name="under"/> at the local origin, turned by
        /// <paramref name="yaw"/> and scaled by <paramref name="scale"/>, wearing T_<paramref name="texture"/>_BaseColor.png
        /// (the file's own name when not given) on a material of Chapter 6's own. Its own colliders are
        /// removed (the caller decides), its layer is <paramref name="under"/>'s. Null when the file isn't in:
        /// the caller keeps its boxes.
        /// </summary>
        static GameObject Ch6Model(Transform under, string file, float yaw = 0f, Vector3? scale = null, string texture = null)
        {
            var model = PropModel($"{k_Ch6Art}/SM_{file}.fbx");
            if (model == null)
                return null;
            texture ??= file;
            var skin = Mat($"Ch6_{texture}Tripo", Color.white);
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch6Art}/T_{texture}_BaseColor.png");
            if (map != null)
                skin.SetTexture("_BaseMap", map);
            skin.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(skin);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, under);
            go.name = "SM_" + file;
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale ?? Vector3.one;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            foreach (var collider in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            foreach (var child in go.GetComponentsInChildren<Transform>())
                child.gameObject.layer = under.gameObject.layer;
            return go;
        }

        /// <summary>A Tripo model's size at scale 1 (its mesh bounds), or zero when the file isn't in.</summary>
        static Vector3 Ch6ModelSize(string file)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_Ch6Art}/SM_{file}.fbx");
            var filter = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            return filter != null && filter.sharedMesh != null ? Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale) : Vector3.zero;
        }

        /// <summary>A box collider on <paramref name="root"/> round everything <paramref name="model"/> draws (in the root's own axes).</summary>
        static BoxCollider FitBox(Transform root, GameObject model, float shrink = 1f)
        {
            var toRoot = root.worldToLocalMatrix;
            var bounds = new Bounds();
            bool first = true;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var b = filter.sharedMesh.bounds;
                var m = toRoot * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (first) { bounds = new Bounds(corner, Vector3.zero); first = false; }
                    else bounds.Encapsulate(corner);
                }
            }
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = new Vector3(bounds.size.x * shrink, bounds.size.y, bounds.size.z * shrink);
            return box;
        }

        // ---------------------------------------------------------------- Placeholders (EMERALD_CITY_ASSETS.md section G)

        /// <summary>
        /// A building placeholder named after its asset: one EmeraldStone box of the listed size, its
        /// origin at the bottom centre, its door (EmeraldDark) and windows (EmeraldGlass) on the +Z face,
        /// turned by <paramref name="yaw"/>. Solid, on the camera's layer.
        /// </summary>
        static Transform Building(string name, Transform under, Vector3 ground, float yaw, Vector3 size, int floors = 2, bool door = true)
        {
            var root = new GameObject(name) { layer = k_HouseLayer };
            root.transform.SetParent(under);
            root.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            // The city's own house or shop (OzProps6City), built to this plot, when it is in.
            if (City2Building(root.transform, name, ground) != null)
                return root.transform;
            // The Tripo house when it is in: as wide as the plot along the street (the commander: House_A may be
            // stretched to the frontage), its own height and depth. Solid: one box round it. House_C has no model of its
            // own yet: House_A at its plot's width stands in, so no bare block shows between the fronts.
            var native = Ch6ModelSize(name);
            if (native == Vector3.zero && name == "EC_House_C" && Ch6ModelSize("EC_House_A") != Vector3.zero)
            {
                name = "EC_House_A";
                native = Ch6ModelSize(name);
            }
            if (native != Vector3.zero)
            {
                var model = Ch6Model(root.transform, name, 0f, new Vector3(size.x / native.x, 1f, 1f));
                var box = FitBox(root.transform, model);
                // Its front on the plot's front, in line with the street (the sweet shop is 2.9 deep on a 5 m plot).
                float forward = size.z / 2f - (box.center.z + box.size.z / 2f);
                model.transform.localPosition += new Vector3(0f, 0f, forward);
                box.center += new Vector3(0f, 0f, forward);
                return root.transform;
            }
            var body = Slab("Body", root.transform, new Vector3(0f, size.y / 2f, 0f), size, "EmeraldStone", null, collider: true);
            body.layer = k_HouseLayer;
            float face = size.z / 2f + 0.03f;
            if (door)
                Slab("Door", root.transform, new Vector3(0f, 1.2f, face), new Vector3(1.3f, 2.4f, 0.06f), "EmeraldDark").layer = k_HouseLayer;
            for (int f = 0; f < floors; f++)
            {
                float y = 1.6f + f * Mathf.Max(2.6f, (size.y - 1.6f) / Mathf.Max(1, floors));
                if (y > size.y - 0.8f)
                    break;
                for (float x = -size.x / 2f + 1.4f; x <= size.x / 2f - 1.4f; x += 2.2f)
                {
                    if (door && f == 0 && Mathf.Abs(x) < 1.2f)
                        continue;
                    Slab("Window", root.transform, new Vector3(x, y, face), new Vector3(0.9f, 1.2f, 0.06f), "EmeraldGlass").layer = k_HouseLayer;
                }
            }
            return root.transform;
        }

        /// <summary>A plain solid EmeraldStone prop of the listed size, origin at the bottom centre.</summary>
        static Transform StoneProp(string name, Transform under, Vector3 ground, float yaw, Vector3 size, string material = "EmeraldStone", bool solid = true)
        {
            var root = new GameObject(name) { layer = solid ? k_HouseLayer : k_IgnoreRaycastLayer };
            root.transform.SetParent(under);
            root.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            Slab("Body", root.transform, new Vector3(0f, size.y / 2f, 0f), size, material, null, collider: solid).layer = root.layer;
            return root.transform;
        }

        struct Townsperson
        {
            public Transform Root;
            public Transform Head;
            public Renderer Body;
        }

        /// <summary>
        /// A citizen of the Emerald City as the plainest boxes (asset list section E; Tripo replaces): legs,
        /// body, head, in green; <paramref name="height"/> tall, origin at the feet. Solid (capsule,
        /// kinematic); with <paramref name="walks"/> a Dog-type agent and follower (off) so the director
        /// can send them about; ignored layer. The Head marker is where spectacles sit.
        /// </summary>
        static Townsperson Person6(string name, Transform under, Vector3 feet, float yaw, float height, string cloth, bool walks, bool beard = false)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(under);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height / 2f, 0f);
            capsule.radius = 0.26f * height / 1.7f;
            capsule.height = height;
            root.AddComponent<Rigidbody>().isKinematic = true;
            if (walks)
            {
                var agent = root.AddComponent<NavMeshAgent>();
                agent.agentTypeID = NavAgents.Dog();
                agent.radius = 0.3f;
                agent.height = height;
                agent.speed = 1.6f;
                agent.acceleration = 10f;
                agent.angularSpeed = 300f;
                agent.stoppingDistance = 0.6f;
                var follower = root.AddComponent<CompanionFollower>();
                SetFloat(follower, "m_FollowDistance", 2.5f);
                SetFloat(follower, "m_CatchUpDistance", 6f);
                SetFloat(follower, "m_WalkSpeed", 1.6f);
                SetFloat(follower, "m_RunSpeed", 3f);
                follower.enabled = false;
            }
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            float w = 0.42f * height / 1.7f;
            Slab("Legs", visual, new Vector3(0f, height * 0.15f, 0f), new Vector3(w * 0.7f, height * 0.3f, w * 0.5f), "Ch6_GreenClothDark");
            var body = Slab("Body", visual, new Vector3(0f, height * 0.525f, 0f), new Vector3(w, height * 0.45f, w * 0.6f), cloth);
            Slab("Head", visual, new Vector3(0f, height * 0.85f, 0f), new Vector3(w * 0.55f, height * 0.14f, w * 0.55f), "Ch6_GreenSkin");
            if (beard)
                Slab("Beard", visual, new Vector3(0f, height * 0.7f, w * 0.3f), new Vector3(w * 0.3f, height * 0.26f, 0.08f), "Ch6_Beard");
            var head = Marker("HeadMount", visual, Vector3.zero);
            head.localPosition = new Vector3(0f, height * 0.86f, w * 0.29f);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return new Townsperson { Root = root.transform, Head = head, Body = body.GetComponent<Renderer>() };
        }

        /// <summary>
        /// The Tripo figure in place of a person's boxes once its model is in (e.g. "Guardian/SK_Guardian"):
        /// feet on the root, the shared Idle / Walk / Run driven by how the root moves (its agent or the
        /// director), the HeadMount riding the head bone, the capsule as tall as the figure (kinematic, solid
        /// as before). Without the model the boxes stay.
        /// </summary>
        static Townsperson WithFigure6(Townsperson person, string model, float height)
        {
            var asset = FigureModel($"{k_CharacterArt}/{model}.fbx");
            if (asset == null)
                return person;
            var figure = (GameObject)PrefabUtility.InstantiatePrefab(asset, person.Root);
            figure.name = "Figure";
            figure.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ConfigureStoryFigureAnimation(person.Root.gameObject, figure);
            var skin = FigureMaterial(model);
            foreach (var renderer in figure.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            foreach (var child in figure.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            var headBone = figure.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            if (headBone != null)
                person.Head.SetParent(headBone, true);
            Object.DestroyImmediate(person.Root.Find("Visual").gameObject);
            var capsule = person.Root.GetComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height / 2f, 0f);
            capsule.height = height;
            if (person.Root.TryGetComponent<NavMeshAgent>(out var agent))
                agent.height = height;
            person.Body = figure.GetComponentInChildren<Renderer>();
            return person;
        }

        /// <summary>A pair of hinged leaves: each pivots at its hinge; the director swings them. Solid (box each), ignored layer (dynamic: not baked into the NavMesh).</summary>
        static Transform[] DoorLeaves(string name, Transform under, Vector3 centreGround, float opening, float height, float thickness, string material)
        {
            var leaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hinge = new GameObject(name + (i == 0 ? "_Left" : "_Right")) { layer = k_IgnoreRaycastLayer };
                hinge.transform.SetParent(under);
                hinge.transform.position = centreGround + new Vector3(side * opening / 2f, 0f, 0f);
                var leaf = Slab("Leaf", hinge.transform, new Vector3(-side * opening / 4f, height / 2f, 0f), new Vector3(opening / 2f - 0.005f, height, thickness), material, null, collider: true);   // shut, the two meet: no slit of light between them
                leaf.layer = k_IgnoreRaycastLayer;
                CarveLeaf(leaf.transform);
                Slab("Emerald", hinge.transform, new Vector3(-side * opening / 4f, height * 0.6f, thickness / 2f + 0.02f), new Vector3(0.3f, 0.3f, 0.04f), "EmeraldGlass").layer = k_IgnoreRaycastLayer;
                leaves[i] = hinge.transform;
            }
            return leaves;
        }

        /// <summary>
        /// A leaf's solid boxes also cut the NavMesh where they stand, shut or open: the leaves are on the
        /// ignored layer (they move), so without this the companions, the Guardian and the townspeople walked
        /// through shut gates and open leaves alike (the user, 2026-10-30). Cuts once the leaf stops swinging.
        /// </summary>
        /// <summary>An arched band round a door opening: `outBand` out over the frame, `inBand` in over the leaves; its face looks south, its reveal in.</summary>
        static void DoorArch(Transform parent, float half, float spring, float top, float zFront, float zBack, float outBand, float inBand, string material)
        {
            Vector2 Line(int i, float off)
            {
                if (i == 0)
                    return new Vector2(-(half + off), 0f);
                if (i == 26)
                    return new Vector2(half + off, 0f);
                float a = Mathf.PI * (i - 1) / 24f;
                return new Vector2(-(half + off) * Mathf.Cos(a), spring + (top - spring + off) * Mathf.Sin(a));
            }
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(Vector3.Dot(Vector3.Cross(b - a, c - a), facing) > 0f ? new[] { n, n + 1, n + 2, n, n + 2, n + 3 } : new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            for (int i = 0; i < 26; i++)
            {
                Vector2 o0 = Line(i, outBand), o1 = Line(i + 1, outBand), n0 = Line(i, -inBand), n1 = Line(i + 1, -inBand);
                Quad(new Vector3(o0.x, o0.y, zFront), new Vector3(o1.x, o1.y, zFront), new Vector3(n1.x, n1.y, zFront), new Vector3(n0.x, n0.y, zFront), Vector3.back);
                var inward = (Vector3)(new Vector2(0f, spring * 0.5f) - (n0 + n1) * 0.5f);
                Quad(new Vector3(n0.x, n0.y, zFront), new Vector3(n1.x, n1.y, zFront), new Vector3(n1.x, n1.y, zBack), new Vector3(n0.x, n0.y, zBack), inward);
            }
            Unshared("DoorArch", parent, vertices, triangles, material);
        }

        /// <summary>The half arch of a shut door, inside a leaf, so no hole in the leaf's cut shell shows the sky. Hangs on the leaf's hinge; both faces drawn.</summary>
        static void LeafPlate(Transform hinge, float side, float half, float spring, float top, float z, string material)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int columns = 16;
            for (int i = 0; i < columns; i++)
            {
                float x0 = half * i / columns, x1 = half * (i + 1) / columns;
                float Height(float x) => spring + (top - spring) * Mathf.Sqrt(Mathf.Max(0f, 1f - x / half * (x / half)));
                // Each face its own corners: shared, the two faces' normals would cancel and it would draw black.
                foreach (float face in new[] { 0f, 1f })
                {
                    int n = vertices.Count;
                    foreach (var p in new[] { new Vector3(side * x0, 0f, z), new Vector3(side * x1, 0f, z), new Vector3(side * x1, Height(x1) - 0.02f, z), new Vector3(side * x0, Height(x0) - 0.02f, z) })
                        vertices.Add(hinge.InverseTransformPoint(p));
                    triangles.AddRange(face == 0f ? new[] { n, n + 1, n + 2, n, n + 2, n + 3 } : new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                }
            }
            Unshared("LeafPlate", hinge, vertices, triangles, material);
        }

        static void Unshared(string name, Transform parent, List<Vector3> vertices, List<int> triangles, string material)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
        }

        static void CarveLeaf(Transform leaf)
        {
            foreach (var box in leaf.GetComponents<BoxCollider>())
            {
                var obstacle = leaf.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = box.center;
                obstacle.size = box.size;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
            }
        }

        /// <summary>A trigger box that pulls the player's orbit camera in close while she is inside a room.</summary>
        static void RoomZone6(string name, Transform under, Vector3 centre, Vector3 size, CameraLookDriver look, float radius, float maxPitch)
        {
            var zone = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            zone.transform.SetParent(under);
            zone.transform.position = centre;
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = size;
            var radiusZone = zone.AddComponent<CameraRadiusZone>();
            Set(radiusZone, "m_Driver", look);
            SetFloat(radiusZone, "m_Radius", radius);
            SetFloat(radiusZone, "m_MaxPitch", maxPitch);
        }

        static Light RoomLight6(string name, Transform under, Vector3 at, float range, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under);
            go.transform.position = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
            return light;
        }

        // ---------------------------------------------------------------- The walls and the gate (book X)

        struct GateParts
        {
            public Transform[] Leaves;
            public Interactable Bell;
            public Renderer BellRenderer;
            /// <summary>What swings, and the rope when it is a part of its own (建模's split, N-107).</summary>
            public Transform BellSwing, BellRope;
        }

        /// <summary>
        /// The wall ring: EC_WallSegment (10 x 8 x 2) repeated along all four sides, EC_WallTower (5 m
        /// round, 12 high) at the corners, EC_CityGate (8 x 9, a 4 x 6 opening with two leaves, the
        /// bell and its rope on the east pillar) in the middle of the south wall. All solid, camera layer.
        /// </summary>
        static GateParts BuildCityWalls(Transform city)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(city);
            var segmentSize = new Vector3(10f, k_WallHeight, k_WallThick);
            // The Tripo wall piece (18.6 x 8 x 4.25) when it is in: each straight run is split into whole
            // pieces, each stretched a little along its length to fill the run exactly. One box each.
            var piece = Ch6ModelSize("EC_WallSegment");
            void Run(Vector3 from, Vector3 to, float yaw)
            {
                float length = Vector3.Distance(from, to);
                int count = Mathf.Max(1, Mathf.RoundToInt(length / piece.x));
                for (int i = 0; i < count; i++)
                {
                    var at = Vector3.Lerp(from, to, (i + 0.5f) / count);
                    var segment = new GameObject("EC_WallSegment") { layer = k_HouseLayer };
                    segment.transform.SetParent(walls);
                    segment.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                    // The city's own wall (OzProps6City) when it is in; its piece is the same length as the Tripo one.
                    var model = City2Wall(segment.transform, at, yaw, length / count / piece.x)
                        ?? Ch6Model(segment.transform, "EC_WallSegment", 0f, new Vector3(length / count / piece.x, 1f, 1f));
                    // Solid only along the stretch outside that she can reach.
                    if (!City2Ready || (Mathf.Abs(at.x) < 62f && at.z < 1f))
                        FitBox(segment.transform, model);
                }
            }
            void Segment(Vector3 at, float yaw)
            {
                var segment = StoneProp("EC_WallSegment", walls, at, yaw, segmentSize);
                // A row of emeralds along the top and a walkway parapet.
                for (float x = -4f; x <= 4f; x += 2f)
                    Slab("Emerald", segment, new Vector3(x, k_WallHeight - 0.6f, k_WallThick / 2f + 0.02f), new Vector3(0.5f, 0.5f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
                Slab("Parapet", segment, new Vector3(0f, k_WallHeight + 0.3f, k_WallThick / 2f - 0.2f), new Vector3(10f, 0.6f, 0.4f), "EmeraldDark", null, collider: true).layer = k_HouseLayer;
            }
            var gateFrameSize = Ch6ModelSize("EC_CityGate_Frame");
            if (piece != Vector3.zero)
            {
                // The city's wall runs in to the plates behind the gate's wings, or daylight shows between them.
                float gateHalf = City2GateIn ? k_City2GateNotch : City2Ready ? 5.3f : gateFrameSize != Vector3.zero ? gateFrameSize.x / 2f : 4f;
                Run(new Vector3(-k_CityHalfWidth, 0f, 0f), new Vector3(-gateHalf, 0f, 0f), 180f);
                Run(new Vector3(gateHalf, 0f, 0f), new Vector3(k_CityHalfWidth, 0f, 0f), 180f);
                // The city's wall is drawn open at its ends, for pieces to meet: closed here, beside the gate, or you see through it.
                // (The modelled gate closes them itself.)
                if (City2Ready && !City2GateIn)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var end = Slab("WallEnd", walls, new Vector3(side * (gateHalf + 0.25f), 4.1f, 0f), new Vector3(0.5f, 8.2f, 5.2f), "EmeraldDark", null, collider: true);
                        end.GetComponent<Renderer>().sharedMaterial = City2Material("EC_Ivory");
                        end.layer = k_HouseLayer;
                    }
                Run(new Vector3(-k_CityHalfWidth, 0f, k_CityDepth), new Vector3(k_CityHalfWidth, 0f, k_CityDepth), 0f);
                Run(new Vector3(-k_CityHalfWidth, 0f, 0f), new Vector3(-k_CityHalfWidth, 0f, k_CityDepth), -90f);
                Run(new Vector3(k_CityHalfWidth, 0f, 0f), new Vector3(k_CityHalfWidth, 0f, k_CityDepth), 90f);
            }
            else
            {
                // South wall, either side of the gate (x ±4 is the gate's).
                for (float x = 9f; x <= 39f; x += 10f)
                {
                    Segment(new Vector3(-x, 0f, 0f), 180f);
                    Segment(new Vector3(x, 0f, 0f), 180f);
                }
                // North wall.
                for (float x = -40f; x <= 40f; x += 10f)
                    Segment(new Vector3(x, 0f, k_CityDepth), 0f);
                // West and east walls.
                for (float z = 5f; z <= 115f; z += 10f)
                {
                    Segment(new Vector3(-k_CityHalfWidth, 0f, z), -90f);
                    Segment(new Vector3(k_CityHalfWidth, 0f, z), 90f);
                }
            }
            foreach (var (x, z) in new[] { (-k_CityHalfWidth, 0f), (k_CityHalfWidth, 0f), (-k_CityHalfWidth, k_CityDepth), (k_CityHalfWidth, k_CityDepth) })
            {
                // The new towers along the wall stand in the city's layout (BuildCity2Skyline).
                if (City2Ready)
                    break;
                var tower = new GameObject("EC_WallTower") { layer = k_HouseLayer };
                tower.transform.SetParent(walls);
                tower.transform.position = new Vector3(x, 0f, z);
                var drum = Cyl("Drum", tower.transform, new Vector3(0f, 6f, 0f), 2.5f, 12f, "EmeraldStone");
                drum.layer = k_HouseLayer;
                var capsule = tower.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 6f, 0f);
                capsule.radius = 2.5f;
                capsule.height = 12f;
                var spire = Ball("Spire", tower.transform, new Vector3(0f, 12.6f, 0f), 2.2f, "EmeraldGlass");
                spire.layer = k_HouseLayer;
                // The Tripo tower (ART-202, 5 round x 12) when it is in: the drum and spire give way, the capsule stays.
                if (Ch6Model(tower.transform, "EC_WallTower") != null)
                {
                    drum.GetComponent<Renderer>().enabled = false;
                    spire.GetComponent<Renderer>().enabled = false;
                }
            }

            // The gate.
            var gate = new GameObject("EC_CityGate") { layer = k_HouseLayer };
            gate.transform.SetParent(city);
            gate.transform.position = Vector3.zero;
            // The Tripo gate when it is in, its door cut out by SourceArt/blender/build/ec_door_cut.py: the
            // frame turned to face the road (south), solid by its own mesh (the opening stays clear); its two
            // leaves on hinges at the opening's edges, opening inward as the boxes did. Its bells hang on the
            // pillars, so the box bell goes; the bell's F spot stays by the east pillar.
            // The Guardian's gatehouse (SM_EC_GateRoom, 7 x 5.1 x 3.8, its little door never opens) against the
            // wall's outer face west of the gate, facing the road. It can't be the gate room itself: its door is
            // 0.8 x 1.5 m and it is 3.8 m deep (the commander's call: an outside look only). One box.
            var gatehouse = new GameObject("EC_GateRoom_Lodge") { layer = k_HouseLayer };
            gatehouse.transform.SetParent(walls);
            // West of the modelled gate's turret, and modelled itself (ec_gate.gate_lodge, its back on the wall) when that is in.
            gatehouse.transform.SetPositionAndRotation(City2GateIn ? OnGround6(-14.6f, -4f) : OnGround6(-10.5f, -(k_WallThick + 0.25f) - 1.9f), Quaternion.Euler(0f, 180f, 0f));
            var lodge = City2GateIn ? City2Model(gatehouse.transform, "EC2_Lodge", gatehouse.transform.position, 0f) : Ch6Model(gatehouse.transform, "EC_GateRoom");
            if (lodge != null)
                FitBox(gatehouse.transform, lodge);
            else
                Object.DestroyImmediate(gatehouse);
            if (City2GateIn)
                return BuildCity2Gate(gate.transform);
            var frame = Ch6Model(gate.transform, "EC_CityGate_Frame", 180f, texture: "EC_CityGate");
            if (frame != null)
            {
                foreach (var filter in frame.GetComponentsInChildren<MeshFilter>())
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                // Each leaf is fitted to exactly half the opening (2.15 m; drawn they were 2.41 and crossed in the
                // middle) and 0.5 m thick, closed against the frame's back face. Its hinge is its front edge on
                // the jamb, so swung open 90 degrees its thickness goes into the jamb's back and the leaf lies
                // flat along the passage wall: no slit of light between leaf and frame (the user, 2026-10-30).
                const float half = 2.15f, leafThick = 0.5f;
                float back = frame.GetComponentInChildren<Renderer>().bounds.max.z - 0.04f;
                var tripoLeaves = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    var hinge = new GameObject("GateLeaf" + (i == 0 ? "_Left" : "_Right")) { layer = k_IgnoreRaycastLayer };
                    hinge.transform.SetParent(gate.transform);
                    hinge.transform.position = new Vector3(side * half, 0f, back - leafThick);
                    // Turned to face south, the model's right leaf is the world's left.
                    var leaf = Ch6Model(hinge.transform, i == 0 ? "EC_CityGate_LeafR" : "EC_CityGate_LeafL", 180f, texture: "EC_CityGate");
                    // Hung by what it draws, not its file origin: its outer edge on the hinge, the rest across the opening.
                    var drawn = leaf.GetComponentInChildren<Renderer>().bounds;
                    leaf.transform.localScale = Vector3.Scale(leaf.transform.localScale, new Vector3(half / drawn.size.x, 1f, leafThick / drawn.size.z));
                    drawn = leaf.GetComponentInChildren<Renderer>().bounds;
                    leaf.transform.position += new Vector3(side * half - side * half / 2f - drawn.center.x, 0f, back - leafThick / 2f - drawn.center.z);
                    FitBox(hinge.transform, leaf);
                    CarveLeaf(hinge.transform);
                    tripoLeaves[i] = hinge.transform;
                }
                // Until the rebuilt gate (ART-235): the door cut left the frame's edge and the leaves' meeting edge jagged, and the
                // frame's low wings a gap to the wall. A plain arch round the opening covers the first, a plate inside each leaf
                // and a strip down its meeting edge the second, and wall behind the wings the third. Solid: the wall pieces, boxes
                // (the arch has none: the frame's mesh is the jamb).
                DoorArch(gate.transform, half, 5.4f, 7.5f, -0.35f, back - leafThick - 0.01f, 0.3f, 0.05f, "EmeraldDark");
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    LeafPlate(tripoLeaves[i], side, half, 5.4f, 7.5f, back - leafThick / 2f, "EmeraldDark");
                    Slab("MeetingStrip", tripoLeaves[i], new Vector3(-side * (half - 0.05f), 3.68f, 0.25f), new Vector3(0.1f, 7.36f, leafThick + 0.04f), "EmeraldGold");
                    var fill = Slab("WallBehindWing", walls, new Vector3(side * 4.46f, 4f, 1.56f), new Vector3(1.92f, 8f, 1.14f), "EmeraldDark", null, collider: true);
                    fill.layer = k_HouseLayer;
                }
                var tripoRing = Spot("RingBell", gate.transform, new Vector3(2.0f, 1.2f, -2.2f), Ch6("ch6_prompt_bell"), 3.5f, null);
                return new GateParts { Leaves = tripoLeaves, Bell = tripoRing, BellRenderer = null };
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var pillar = Slab("Pillar", gate.transform, new Vector3(side * 3f, 4.5f, 0f), new Vector3(2f, 9f, k_WallThick + 0.4f), "EmeraldStone", null, collider: true);
                pillar.layer = k_HouseLayer;
                for (float y = 1.5f; y <= 8f; y += 1.6f)
                    Slab("Emerald", gate.transform, new Vector3(side * 3f, y, -(k_WallThick + 0.4f) / 2f - 0.02f), new Vector3(0.6f, 0.6f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
            }
            var lintel = Slab("Lintel", gate.transform, new Vector3(0f, 7.5f, 0f), new Vector3(4f, 3f, k_WallThick + 0.4f), "EmeraldStone", null, collider: true);
            lintel.layer = k_HouseLayer;
            Slab("Emerald", gate.transform, new Vector3(0f, 7.5f, -(k_WallThick + 0.4f) / 2f - 0.02f), new Vector3(1.2f, 1.2f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
            var leaves = DoorLeaves("GateLeaf", gate.transform, Vector3.zero, 4f, 6f, 0.3f, "EmeraldDark");
            // The bell (EC_GateBell, 0.3) hangs on the east pillar with its rope; press F to ring it.
            var bell = new GameObject("EC_GateBell") { layer = k_IgnoreRaycastLayer };
            bell.transform.SetParent(gate.transform);
            bell.transform.position = new Vector3(2.6f, 0f, -(k_WallThick + 0.4f) / 2f - 0.2f);
            var cup = Cyl("Bell", bell.transform, new Vector3(0f, 2.3f, 0f), 0.15f, 0.3f, "EmeraldGold");
            cup.layer = k_IgnoreRaycastLayer;
            Slab("Rope", bell.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.03f, 1.2f, 0.03f), "Ch6_Wood").layer = k_IgnoreRaycastLayer;
            Slab("Bracket", bell.transform, new Vector3(0f, 2.5f, 0.15f), new Vector3(0.1f, 0.1f, 0.3f), "EmeraldDark").layer = k_IgnoreRaycastLayer;
            var ring = Spot("RingBell", gate.transform, new Vector3(2.0f, 1.2f, -2.2f), Ch6("ch6_prompt_bell"), 3.5f, cup.GetComponent<Renderer>());
            return new GateParts { Leaves = leaves, Bell = ring, BellRenderer = cup.GetComponent<Renderer>() };
        }

        struct GateRoomParts
        {
            public Transform Room;
            public Transform[] InnerLeaves;
            public Interactable PassCurtain;
            public Transform[] CurtainHalves;
        }

        /// <summary>
        /// One half of the green curtain till 建模's comes: a hanging length of pleats, its pivot at the outer top corner, running toward
        /// the door's middle along +x times <paramref name="side"/>; squeezed in x when drawn aside. Double-sided. Not solid.
        /// </summary>
        static Transform CurtainHalf6(string name, Transform under, Vector3 top, float side, float wide, float high)
        {
            var hinge = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            hinge.transform.SetParent(under);
            hinge.transform.position = top;
            var model = City2Model(hinge.transform, side < 0f ? "EC2_CurtainR" : "EC2_CurtainL", top, 0f);
            if (model != null)
            {
                foreach (var part in model.GetComponentsInChildren<Transform>())
                    part.gameObject.layer = k_IgnoreRaycastLayer;
                return hinge.transform;
            }
            const int across = 48, down = 8;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, v = j / (float)down;
                    // Nine deep pleats, gathered tight at the rail and falling open toward the hem.
                    vertices.Add(new Vector3(side * u * wide, -v * high, Mathf.Sin(u * Mathf.PI * 18f) * Mathf.Lerp(0.05f, 0.11f, v)));
                    uvs.Add(new Vector2(u * 3f, v * 4f));
                }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, c = a + across + 1;
                    if (side > 0f)
                        triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                    else
                        triangles.AddRange(new[] { a, a + 1, c, a + 1, c + 1, c });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = $"Assets/_Project/Art/Graybox/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            hinge.AddComponent<MeshFilter>().sharedMesh = mesh;
            hinge.AddComponent<MeshRenderer>().sharedMaterial = s_Materials["Ch6_GreenCurtain"];
            return hinge.transform;
        }

        /// <summary>
        /// EC_GateRoom (book X: "a small room... the walls of which were studded with emeralds"), 6 x 6 x 7
        /// inside, just behind the gate: floor is the passage, four walls (a 3 m door north to the street
        /// with two leaves), a roof, a table, and across the door the green curtain on its gold rail (the commander,
        /// N-109: in place of the book's chest of spectacles). Walls solid on the camera's layer; the curtain and rail are not solid.
        /// </summary>
        static GateRoomParts BuildGateRoom(Transform city)
        {
            var room = new GameObject("EC_GateRoom") { layer = k_HouseLayer };
            room.transform.SetParent(city);
            room.transform.position = new Vector3(0f, 0f, 4.75f);
            // With the Tripo gate the room is 8 m high: its leaves (7.6 m) open into it.
            bool tripoGate = Ch6ModelSize("EC_CityGate_Frame") != Vector3.zero;
            const float half = 3f, thick = 0.5f;
            float height = tripoGate ? 8f : 7f;
            GameObject Wall(string name, Vector3 local, Vector3 size)
            {
                var wall = Slab(name, room.transform, local, size, "EmeraldStone", null, collider: true);
                wall.layer = k_HouseLayer;
                // Unseen, but it still keeps the sun out.
                if (City2GateIn)
                    wall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                return wall;
            }
            // With the Tripo gate its frame (back face z 0.99) is the room's south wall: the side walls and roof
            // run up to it, and the box south walls go (the open leaves stand where they were).
            float south = tripoGate ? 0.95f - room.transform.position.z : -half - thick;
            float north = half + thick, length = north - south, middle = (north + south) / 2f;
            Wall("WestWall", new Vector3(-half - thick / 2f, height / 2f, middle), new Vector3(thick, height, length));
            Wall("EastWall", new Vector3(half + thick / 2f, height / 2f, middle), new Vector3(thick, height, length));
            if (!tripoGate)
            {
                // South: either side of the gate's 4 m opening (the gate's own pillars stand just south of it).
                Wall("SouthWallW", new Vector3(-2.6f, height / 2f, -half - thick / 2f), new Vector3(1.3f, height, thick));
                Wall("SouthWallE", new Vector3(2.6f, height / 2f, -half - thick / 2f), new Vector3(1.3f, height, thick));
                Wall("SouthLintel", new Vector3(0f, height - 0.5f, -half - thick / 2f), new Vector3(4f, 1f, thick));
            }
            // North: a 3 m door to the street.
            Wall("NorthWallW", new Vector3(-2.25f, height / 2f, half + thick / 2f), new Vector3(1.5f, height, thick));
            Wall("NorthWallE", new Vector3(2.25f, height / 2f, half + thick / 2f), new Vector3(1.5f, height, thick));
            Wall("NorthLintel", new Vector3(0f, (height + 4f) / 2f, half + thick / 2f), new Vector3(3f, height - 4f, thick));
            Wall("Roof", new Vector3(0f, height + thick / 2f, middle), new Vector3(half * 2f + thick * 2f, thick, length));
            for (float y = 1.5f; y <= 6f && !City2GateIn; y += 1.5f)
                foreach (float side in new[] { -1f, 1f })
                    for (float z = -2f; z <= 2f; z += 2f)
                        Slab("Emerald", room.transform, new Vector3(side * (half - 0.02f), y, z), new Vector3(0.04f, 0.4f, 0.4f), "EmeraldGlass").layer = k_HouseLayer;
            var innerLeaves = DoorLeaves("InnerLeaf", room.transform, room.transform.position + new Vector3(0f, k_StreetTop, half + thick / 2f), 3f, 4f, 0.2f, "EmeraldDark");
            RoomLight6("Light", room.transform, room.transform.position + new Vector3(0f, City2GateIn ? 5.2f : 4.5f, 0f), 9f, 1.4f, new Color(0.75f, 1f, 0.85f));

            // The table (asset list: 一张桌) and the chest.
            var table = StoneProp("Table", room.transform, OnStreet6(-2.1f, 4.9f), 0f, new Vector3(1.2f, 0.8f, 0.8f), "Ch6_Wood");
            if (City2GateIn)
            {
                foreach (var part in table.GetComponentsInChildren<Renderer>())
                    part.enabled = false;
                DressCity2Room(room.transform, innerLeaves);
            }
            // The curtain, just south of the wall with the door. Green silk on a gold rail; not solid, F parts it.
            float curtainZ = room.transform.position.z + half - 0.25f, curtainTop = k_StreetTop + 4.5f;
            var halves = new[]
            {
                CurtainHalf6("Ch6_CurtainWest", room.transform, new Vector3(-1.75f, curtainTop, curtainZ), 1f, 1.75f, 4.45f),
                CurtainHalf6("Ch6_CurtainEast", room.transform, new Vector3(1.75f, curtainTop, curtainZ), -1f, 1.75f, 4.45f),
            };
            if (City2Model(room.transform, "EC2_CurtainRail", new Vector3(0f, curtainTop, curtainZ), 0f) == null)
            {
                var rail = Cyl("CurtainRail", room.transform, room.transform.InverseTransformPoint(new Vector3(0f, curtainTop + 0.04f, curtainZ)), 0.035f, 3.7f, "EmeraldGold", new Vector3(0f, 0f, 90f));
                rail.layer = k_IgnoreRaycastLayer;
            }
            var pass = Spot("PassCurtain", city, OnStreet6(0f, curtainZ - 1.2f, 0.9f), Ch6("ch6_prompt_curtain"), 3f, halves[0].GetComponent<Renderer>());
            return new GateRoomParts { Room = room.transform, InnerLeaves = innerLeaves, PassCurtain = pass, CurtainHalves = halves };
        }


        // ---------------------------------------------------------------- The street and the square (book XI)

        struct StreetParts
        {
            public Transform[] Lamps;
            public List<Townsperson> Citizens;
            public Townsperson Child, Seller;
            public Transform Cart;
            public Transform[] Walks;
            public Transform[] Standers;
            public Interactable[] Hellos;
            public Interactable Lemonade;
        }

        /// <summary>Where the people who have stopped stand (x, z, facing, man, can be greeted). The walkers keep clear of them.</summary>
        static readonly (float x, float z, float yaw, bool male, bool greet)[] k_Standers6 =
        {
            (-4.1f, 21.6f, -90f, false, true), (-4.1f, 23.6f, -90f, false, false),      // the sweet shop's window
            (4.1f, 29.6f, 90f, true, false), (4.1f, 31.6f, 90f, false, true),           // the clothes shop's window
            (-10.2f, 56.2f, 60f, true, true), (-9.2f, 56.8f, -120f, false, false),      // by the pop-corn
            (10.2f, 64.6f, -50f, false, false), (9.4f, 65.4f, 130f, false, true),       // by the hats
            (-3.6f, 37.2f, 40f, true, true), (-3f, 38f, 220f, true, false),             // two old friends on the street
        };

        /// <summary>
        /// The main street (x ±5, z 10..52) and the palace square: houses A/B/C and the two shops facing
        /// the street, an archway at its mouth, lamps, benches, planter trees, the street fountain and the
        /// courtyard fountain on the square, the lemonade cart with its seller and a child, a handcart,
        /// citizens, and rows of background houses filling the walled city for the skyline. Invisible
        /// walls keep the player to the street and the square. Buildings solid; citizens kinematic capsules.
        /// </summary>
        static StreetParts BuildStreet(Transform city, int seed)
        {
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var houses = new GameObject("Houses").transform;
            houses.SetParent(city);
            var houseA = new Vector3(8f, 9f, 8f);
            var houseB = new Vector3(8f, 12f, 8f);
            var houseC = new Vector3(7f, 7f, 7f);
            var shop = new Vector3(6f, 6f, 5f);
            // Facing the street: a house on the west side faces +X (yaw 90), on the east side -X (yaw -90).
            Transform West(string name, float z, Vector3 size, int floors) => Building(name, houses, OnCity6(-k_StreetHalf - size.z / 2f, z), 90f, size, floors);
            Transform East(string name, float z, Vector3 size, int floors) => Building(name, houses, OnCity6(k_StreetHalf + size.z / 2f, z), -90f, size, floors);
            West("EC_House_A", 15f, houseA, 2);
            var sweets = West("EC_Shop_Sweets", 22.5f, shop, 1);
            West("EC_House_B", 30f, houseB, 3);
            West("EC_House_C", 38.5f, houseC, 1);
            West("EC_House_A", 47f, houseA, 2);
            East("EC_House_C", 14f, houseC, 1);
            East("EC_House_A", 22.5f, houseA, 2);
            var clothes = East("EC_Shop_Clothes", 30.5f, shop, 1);
            East("EC_House_B", 38f, houseB, 3);
            East("EC_House_A", 47f, houseA, 2);
            // Shop fronts: an awning and the goods in the window (green candy, green hats).
            // (The Tripo shops, ART-158 and ART-205, bring their own.)
            if (sweets.Find("Body") != null)
            {
                Slab("Awning", sweets, new Vector3(0f, 3.1f, 3.1f), new Vector3(5f, 0.1f, 1.2f), "Ch6_GreenClothDark").layer = k_HouseLayer;
                for (float x = -1.8f; x <= 1.8f; x += 0.6f)
                    Ball("Candy", sweets, new Vector3(x, 1.4f, 2.62f), 0.3f, "Ch6_Candy").layer = k_HouseLayer;
            }
            if (clothes.Find("Body") != null)
            {
                Slab("Awning", clothes, new Vector3(0f, 3.1f, 3.1f), new Vector3(5f, 0.1f, 1.2f), "Ch6_GreenClothDark").layer = k_HouseLayer;
                for (float x = -1.8f; x <= 1.8f; x += 0.9f)
                    Slab("Hat", clothes, new Vector3(x, 2.3f, 2.7f), new Vector3(0.5f, 0.3f, 0.5f), "Ch6_GreenCloth").layer = k_HouseLayer;
            }
            // Round the square: houses facing in.
            Building("EC_House_B", houses, OnCity6(-18f, 58f), 90f, houseB, 3);
            Building("EC_House_A", houses, OnCity6(-18f, 67f), 90f, houseA, 2);
            Building("EC_House_B", houses, OnCity6(18f, 58f), -90f, houseB, 3);
            Building("EC_House_A", houses, OnCity6(18f, 67f), -90f, houseA, 2);
            // Background rows for the skyline, inside the walls, off the street, the square and the palace.
            var skyline = new GameObject("Skyline").transform;
            skyline.SetParent(city);
            int background = 0;
            if (City2Ready)
                BuildCity2Skyline(city);
            else for (float z = 16f; z <= 114f; z += 12f)
                for (float x = -38f; x <= 38f; x += 12f)
                {
                    if (Mathf.Abs(x) < 16f && z < k_StreetEnd + 2f) continue;        // the street and its houses
                    if (Mathf.Abs(x) < 25f && z > 48f && z < 76f) continue;          // the square
                    if (Mathf.Abs(x) < 23f && z > 70f && z < 120f) continue;         // the palace and the throne room
                    int pick = random.Next(3);
                    var size = pick == 0 ? houseA : pick == 1 ? houseB : houseC;
                    string name = pick == 0 ? "EC_House_A" : pick == 1 ? "EC_House_B" : "EC_House_C";
                    Building(name, skyline, OnCity6(x + Range(-1.5f, 1.5f), z + Range(-1.5f, 1.5f)), 90f * random.Next(4), size, pick == 1 ? 3 : 2, door: false);
                    background++;
                }

            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(city);
            // EC_Archway at the street's mouth: two pillars and a lintel, 6 x 1 x 7.
            var arch = new GameObject("EC_Archway") { layer = k_HouseLayer };
            arch.transform.SetParent(furniture);
            arch.transform.position = OnStreet6(0f, k_StreetFrom + 0.5f);
            foreach (float side in new[] { -1f, 1f })
                Slab("Pillar", arch.transform, new Vector3(side * 2.7f, 3f, 0f), new Vector3(0.6f, 6f, 1f), "EmeraldStone", null, collider: true).layer = k_HouseLayer;
            Slab("Lintel", arch.transform, new Vector3(0f, 6.5f, 0f), new Vector3(6f, 1f, 1f), "EmeraldStone", null, collider: true).layer = k_HouseLayer;
            Slab("Emerald", arch.transform, new Vector3(0f, 6.5f, -0.52f), new Vector3(0.8f, 0.8f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
            // The palace's own carved gate frame over the boxes, which stay solid and go unseen.
            if (City2Ready)
                City2StreetArch(arch.transform);
            else if (Ch6Model(arch.transform, "EC_PalaceGate_Frame", 180f, new Vector3(1.15f, 1f, 1f), "EC_PalaceGate") != null)
                foreach (Transform part in arch.transform)
                    if (part.name != "SM_EC_PalaceGate_Frame" && part.GetComponent<Renderer>() is { } flat)
                        flat.enabled = false;
            // Lamps (EC_StreetLamp, 0.4 x 3.5): a stone post and a glowing emerald cap. Solid post.
            var lamps = new List<Transform>();
            for (float z = 14f; z <= 50f; z += 12f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var lamp = new GameObject("EC_StreetLamp") { layer = k_HouseLayer };
                    lamp.transform.SetParent(furniture);
                    lamp.transform.position = OnStreet6(side * (k_StreetHalf - 0.5f), z);
                    var post = Cyl("Post", lamp.transform, new Vector3(0f, 1.5f, 0f), 0.12f, 3f, "EmeraldStone");
                    post.layer = k_HouseLayer;
                    var capsule = lamp.AddComponent<CapsuleCollider>();
                    capsule.center = new Vector3(0f, 1.75f, 0f);
                    capsule.radius = 0.2f;
                    capsule.height = 3.5f;
                    var lampGlow = Ball("Glow", lamp.transform, new Vector3(0f, 3.2f, 0f), 0.4f, "Ch6_LampGlow");
                    lampGlow.layer = k_HouseLayer;
                    if (City2Dress(lamp.transform, "EC2_StreetLamp"))
                        lampGlow.GetComponent<Renderer>().enabled = false;
                    lamps.Add(lamp.transform);
                }
            // Benches, planter trees, the street fountain.
            foreach (var (x, z) in new[] { (-4.4f, 27f), (4.4f, 35f), (-4.4f, 43f) })
                City2Dress(StoneProp("EC_Bench", furniture, OnStreet6(x, z), 90f, new Vector3(1.8f, 0.5f, 0.5f)), "EC2_Bench");
            // Clear of the lamps at z 50 and the handcart at 47. A low stone tub with a gold rim and a young tree of the
            // forest's own in it. Tub and trunk solid.
            var grove = new Forest(furniture, seed + 5, (x, z) => OnStreet6(x, z).y + 0.55f, null, null);
            int planted = 0;
            foreach (var (x, z) in new[] { (-4.4f, 20f), (4.4f, 20f), (-4.4f, 32f), (4.4f, 44f), (-4.4f, 45.5f), (4.4f, 45.5f) })
            {
                var planter = StoneProp("EC_PlanterTree", furniture, OnStreet6(x, z), 0f, new Vector3(1.1f, 0.55f, 1.1f));
                Slab("Rim", planter, new Vector3(0f, 0.57f, 0f), new Vector3(1.16f, 0.05f, 1.16f), "EmeraldGold").layer = k_HouseLayer;
                // Clipped trees (ART-150) rather than wild ones in tubs: the same solid tub, and nothing else solid.
                if (!City2Dress(planter, planted++ % 3 == 1 ? "EC2_TopiaryBall" : "EC2_TopiaryCone"))
                {
                    City2Dress(planter, "EC2_TreeTub");
                    grove.Tree(OnStreet6(x, z), 0.42f);
                }
            }
            Fountain6("EC_Fountain_Street", furniture, OnStreet6(0f, 30f), 1.5f, 2f);
            Fountain6("EC_CourtyardFountain", furniture, OnStreet6(0f, 62f), 3f, 4f);

            // The lemonade cart (EC_LemonadeCart 1.6 x 0.9 x 1.4), its seller and the child with the green penny; a handcart.
            var cart = StoneProp("EC_LemonadeCart", furniture, OnStreet6(3.4f, 40f), 90f, new Vector3(1.6f, 0.9f, 0.9f), "Ch6_Wood");
            // The Tripo cart (1.6 x 1.5 x 1.0) when it is in: the box's look gives way to it, one box round it.
            // The modelled cart before it: its selling side to the street, one box round it the same way.
            var cartModel = City2Model(cart, "EC2_LemonadeCart", cart.position, -90f) ?? Ch6Model(cart, "EC_LemonadeCart");
            if (cartModel != null)
            {
                var placeholder = cart.Find("Body");
                Object.DestroyImmediate(placeholder.GetComponent<Collider>());
                placeholder.GetComponent<Renderer>().enabled = false;
                FitBox(cart, cartModel);
            }
            else
            foreach (float z in new[] { -0.5f, 0.5f })
                Cyl("Wheel", cart, new Vector3(0f, 0.3f, z), 0.3f, 0.1f, "EmeraldDark", new Vector3(0f, 0f, 90f)).layer = k_HouseLayer;
            if (cartModel == null)
            {
                Slab("Jug", cart, new Vector3(0.3f, 1.15f, 0f), new Vector3(0.3f, 0.5f, 0.3f), "Ch6_Lemonade").layer = k_HouseLayer;
                for (float x = -0.5f; x <= 0f; x += 0.25f)
                    Slab("Cup", cart, new Vector3(x, 1.0f, 0.2f), new Vector3(0.1f, 0.2f, 0.1f), "Ch6_Lemonade").layer = k_HouseLayer;
            }
            var seller = WithFigure6(Person6("EC_LemonadeSeller", furniture, OnStreet6(4.4f, 40f), -90f, 1.7f, "Ch6_GreenCloth", false), "Citizen/SK_CitizenM", 1.7f);
            var child = WithFigure6(Person6("EC_Child", furniture, OnStreet6(2.2f, 40.4f), 90f, 1.1f, "Ch6_GreenCloth", false), "Citizen/SK_Child", 1.1f);
            var handcart = StoneProp("EC_Handcart", furniture, OnStreet6(-3.8f, 47f), 0f, new Vector3(1.4f, 0.6f, 0.8f), "Ch6_Wood");
            foreach (float x in new[] { -0.5f, 0.5f })
                Cyl("Wheel", handcart, new Vector3(x, 0.3f, 0f), 0.3f, 0.1f, "EmeraldDark", new Vector3(0f, 0f, 90f)).layer = k_HouseLayer;
            // Book XI: "men and women... some selling, green pop-corn..." Until the handcart's own model: more of the cart model.
            void CartLook(Transform box, float yaw, string modelled)
            {
                var look = City2Model(box, modelled, box.position, -box.eulerAngles.y) ?? Ch6Model(box, "EC_LemonadeCart", yaw);
                if (look == null)
                    return;
                foreach (var child in box.GetComponentsInChildren<Renderer>())
                    if (child.name == "Body" || child.name == "Wheel")
                        child.enabled = false;
            }
            CartLook(handcart, 0f, "EC2_Handcart");
            CartLook(StoneProp("EC_PopcornCart", furniture, OnStreet6(-9f, 55f), 40f, new Vector3(1.6f, 0.9f, 0.9f), "Ch6_Wood"), 0f, "EC2_PopcornCart");
            CartLook(StoneProp("EC_HatCart", furniture, OnStreet6(9.5f, 66f), -130f, new Vector3(1.6f, 0.9f, 0.9f), "Ch6_Wood"), 0f, "EC2_HatCart");
            // Each kind of person at most once in the city (the user, N-110): every model in the folder but the seller's and the child's, as they are delivered (ART-247 to 258).
            // SK_CitizenF stays out till the hand on her back is gone (建模审查 A1); take it off this list then.
            var folk = new Queue<string>(System.IO.Directory.GetFiles($"{k_CharacterArt}/Citizen", "SK_*.fbx").Select(System.IO.Path.GetFileNameWithoutExtension)
                .Where(n => n != "SK_Child" && n != "SK_CitizenM" && n != "SK_CitizenF").OrderBy(n => n).Select(n => "Citizen/" + n));
            // Citizens (EC_Citizen_M / _F), about the street and the square; the director moves them off when the Lion comes.
            var people = new GameObject("Citizens").transform;
            people.SetParent(city);
            var citizens = new List<Townsperson>();
            foreach (var (x, z, male) in new[] { (-2.5f, 18f, true), (3f, 25f, false), (-3.2f, 34f, false), (1.5f, 46f, true), (-8f, 57f, true), (9f, 60f, false), (-6f, 66f, false), (12f, 56f, true),
                (3.2f, 14f, false), (-3.3f, 25f, true), (2.4f, 33f, true), (-2.4f, 42f, false), (3.3f, 49f, false), (-3.3f, 49f, true),
                (-11f, 62f, false), (13f, 60f, true), (-12f, 58f, true), (7f, 55f, false), (-7f, 60.5f, false), (10.5f, 62.5f, true), (-10.5f, 64f, true), (12f, 62f, false) })
            {
                // They walk (the commander, 2026-10-30): an agent each at an easy 1 m/s; the director sends them about.
                // Whoever stands comes first; walkers only once there are more kinds than standing places.
                if (folk.Count <= k_Standers6.Length)
                    break;
                var citizen = Person6(male ? "EC_Citizen_M" : "EC_Citizen_F", people, OnStreet6(x, z), Range(0f, 360f), male ? 1.7f : 1.6f, male ? "Ch6_GreenClothDark" : "Ch6_GreenCloth", true);
                SetFloat(citizen.Root.GetComponent<CompanionFollower>(), "m_WalkSpeed", 1f);
                citizen.Root.GetComponent<NavMeshAgent>().speed = 1f;
                citizens.Add(WithFigure6(citizen, folk.Dequeue(), male ? 1.7f : 1.6f));
            }

            // People who have stopped: at a shop window, in twos on the square. They turn to look as she passes and, as
            // in the book, say nothing to her ("no one spoke to them"); F to greet one gets a look. Kinematic capsules.
            var standers = new List<Transform>();
            var hellos = new List<Interactable>();
            foreach (var (x, z, yaw, male, greet) in k_Standers6)
            {
                if (folk.Count == 0)
                    break;
                var person = WithFigure6(Person6(male ? "EC_Stander_M" : "EC_Stander_F", people, OnStreet6(x, z), yaw, male ? 1.7f : 1.6f, male ? "Ch6_GreenClothDark" : "Ch6_GreenCloth", false), folk.Dequeue(), male ? 1.7f : 1.6f);
                standers.Add(person.Root);
                if (greet)
                    hellos.Add(Spot("Hello", people, OnStreet6(x, z, 1.1f), Ch6("ch6_prompt_hello"), 2.4f, person.Body));
            }
            var drink = Spot("BuyLemonade", furniture, OnStreet6(3f, 41.2f, 1f), Ch6("ch6_prompt_lemonade"), 2.6f, null);

            // Invisible walls: the street's sides (hidden by the house fronts; they close the gaps), the square's sides.
            var keep = new GameObject("KeepToStreet").transform;
            keep.SetParent(city);
            foreach (float side in new[] { -1f, 1f })
            {
                Slab("StreetSide", keep, new Vector3(side * (k_StreetHalf + 0.6f), 3f, (k_StreetFrom + k_StreetEnd) / 2f), new Vector3(0.3f, 6f, k_StreetEnd - k_StreetFrom + 1f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                Slab("SquareSide", keep, new Vector3(side * (k_SquareHalf - 0.3f), 3f, (k_StreetEnd + k_SquareEnd) / 2f), new Vector3(0.3f, 6f, k_SquareEnd - k_StreetEnd), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                Slab("SquareBack", keep, new Vector3(side * (k_StreetHalf + 8.5f), 3f, k_StreetEnd), new Vector3(17f, 6f, 0.3f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                Slab("SquareFront", keep, new Vector3(side * (k_SquareHalf - 1f), 3f, k_SquareEnd), new Vector3(2.6f, 6f, 0.3f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            }
            Debug.Log($"[YBR] Emerald City: {background} skyline houses");
            return new StreetParts { Lamps = lamps.ToArray(), Citizens = citizens, Child = child, Seller = seller, Cart = cart, Walks = CitizenWalks6(city), Standers = standers.ToArray(), Hellos = hellos.ToArray(), Lemonade = drink };
        }

        /// <summary>
        /// Where the citizens may walk and stop (the commander, 2026-10-30: they stroll about the street and the
        /// square, never stand about on the way the party walks, never block a door). A grid over the street's
        /// sides and the square, minus the middle lane, the palace steps, the fountains, the house and shop
        /// doors and anything solid. Markers only.
        /// </summary>
        static Transform[] CitizenWalks6(Transform city)
        {
            Physics.SyncTransforms();
            var root = new GameObject("CitizenWalks").transform;
            root.SetParent(city);
            var doors = new List<Vector2>();
            foreach (var z in new[] { 15f, 22.5f, 30f, 38.5f, 47f })
                doors.Add(new Vector2(-k_StreetHalf, z));
            foreach (var z in new[] { 14f, 22.5f, 30.5f, 38f, 47f })
                doors.Add(new Vector2(k_StreetHalf, z));
            foreach (var z in new[] { 58f, 67f })
            {
                doors.Add(new Vector2(-18f + 4f, z));
                doors.Add(new Vector2(18f - 4f, z));
            }
            bool Clear(Vector3 p)
            {
                var flat = new Vector2(p.x, p.z);
                foreach (var (x, z, _, _, _) in k_Standers6)
                    if (Vector2.Distance(flat, new Vector2(x, z)) < 1.6f)
                        return false;                               // someone has stopped here
                if (Mathf.Abs(p.x) < (p.z < k_StreetEnd ? 1.8f : 3f))
                    return false;                                   // the way down the middle
                if (p.z > 63f && Mathf.Abs(p.x) < 7f)
                    return false;                                   // before the palace steps and door
                if (City2Ready && p.z > 64f && Mathf.Abs(p.x) < 17f)
                    return false;                                   // the portal and its towers, not built yet at this point
                if (Vector2.Distance(flat, new Vector2(0f, 30f)) < 2.8f || Vector2.Distance(flat, new Vector2(0f, 62f)) < 4.8f)
                    return false;                                   // the fountains
                foreach (var door in doors)
                    if (Mathf.Abs(flat.y - door.y) < 2.2f && Mathf.Abs(flat.x - door.x) < 3.2f)
                        return false;                               // a door
                return !Physics.CheckSphere(p + Vector3.up * 0.9f, 0.6f, ~(1 << k_IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
            }
            var walks = new List<Transform>();
            void Try(float x, float z)
            {
                var p = OnStreet6(x, z);
                if (Clear(p))
                    walks.Add(Marker("Walk", root, p));
            }
            for (float z = 13f; z <= 50f; z += 2.5f)
                foreach (float x in new[] { -3.3f, -2.4f, 2.4f, 3.3f })
                    Try(x, z);
            for (float z = 54f; z <= 70f; z += 3f)
                for (float x = -19f; x <= 19f; x += 3f)
                    Try(x, z);
            return walks.ToArray();
        }

        /// <summary>A round green marble basin (solid) with a column and a sheet of still water.</summary>
        const float k_PerfumeFountainSize = 0.5f;

        static Transform Fountain6(string name, Transform under, Vector3 ground, float radius, float height)
        {
            var root = new GameObject(name) { layer = k_HouseLayer };
            root.transform.SetParent(under);
            root.transform.position = ground;
            Cyl("Basin", root.transform, new Vector3(0f, height * 0.2f, 0f), radius, height * 0.4f, "EmeraldStone").layer = k_HouseLayer;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height / 2f, 0f);
            capsule.radius = radius;
            capsule.height = height;
            Cyl("Water", root.transform, new Vector3(0f, height * 0.38f, 0f), radius * 0.9f, 0.04f, "Ch6_FountainWater").layer = k_HouseLayer;
            Cyl("Column", root.transform, new Vector3(0f, height * 0.6f, 0f), radius * 0.15f, height * 0.8f, "EmeraldStone").layer = k_HouseLayer;
            Ball("Top", root.transform, new Vector3(0f, height, 0f), radius * 0.4f, "EmeraldGlass").layer = k_HouseLayer;
            // The city's own fountain (OzProps6City) when it is in: its bowls are drawn empty, and Chapter 5's water goes in them.
            // The capsule's straight side runs from the ground to the crystal, as wide as the plinth, so nobody's feet go into the stone.
            string kit = name == "EC_CourtyardFountain" ? "EC2_FountainCourt" : "EC2_FountainStreet";
            bool perfume = name == "EC_PerfumeFountain";
            if (City2Dress(root.transform, kit))
            {
                // The guest room's is the book's small one, the street's at the size of its own capsule, with water of its own: green perfume.
                if (perfume)
                    root.transform.Find(kit).localScale = Vector3.one * k_PerfumeFountainSize;
                root.transform.Find("Water").gameObject.SetActive(false);
                capsule.center = new Vector3(0f, height * 0.75f, 0f);
                capsule.height = height * 1.5f + radius * 2f;
                const string waterData = "Assets/_Project/Art/Environment/Ch6/City/EC2_Fountains.json";
                if (System.IO.File.Exists(waterData))
                    FountainWater(root.transform, kit, System.IO.File.ReadAllText(waterData), perfume ? k_PerfumeFountainSize : 1f, perfume ? "EC2_FountainPerfume" : kit, perfume);
            }
            // The Tripo fountain (ART-203 / 204, the stone only) when it is in: the stone boxes give way, the
            // water and the capsule stay.
            else if (Ch6Model(root.transform, name) != null)
            {
                foreach (var part in new[] { "Basin", "Column", "Top" })
                    root.transform.Find(part).GetComponent<Renderer>().enabled = false;
                // The water inside the drawn basin's rim, not over it.
                var water = root.transform.Find("Water");
                water.localPosition = new Vector3(0f, height * 0.22f, 0f);
                water.localScale = Vector3.Scale(water.localScale, new Vector3(0.78f, 1f, 0.78f));
            }
            return root.transform;
        }

        // ---------------------------------------------------------------- The palace (book XI)

        struct PalaceParts
        {
            public Transform Facade, Hall, GuestRoom, ThroneRoom;
            public Transform[] GateLeaves;
            public Transform Throne;
            public Transform GreatHead, OzEyes, OzJaw, LovelyLady, TerribleBeast, BallOfFire;
            public Light OzLight;
            public Camera Tableau;
            /// <summary>The Throne Room's door, always shut but for someone going through (the user, N-113, N-117), and what keeps her from slipping in.</summary>
            public Transform[] ThroneLeaves;
            public Interactable AskThrone;
            public GameObject ThroneBar;
            public ParticleSystem OzFire, OzSmoke;
            public Light OzFireLight;
            /// <summary>Invisible, round the screen until Oz is found out (the user, N-118); where the emerald behind it goes.</summary>
            public GameObject ScreenWall;
            public Transform EmeraldBehindScreen;
        }

        /// <summary>
        /// EC_PalaceFacade (40 x 20 x 25) as a hollow shell on the square's north side, its gate
        /// (EC_PalaceGate, 5 x 7, two leaves) facing south; inside, EC_PalaceHall (20 x 12 x 10: carpet,
        /// columns, the doormat) and EC_GuestRoom (7 x 6 x 4: EC_GreenBed, EC_PerfumeFountain, EC_Wardrobe,
        /// a window) off its west side; a corridor north to EC_ThroneRoom (24 m round, 18 high: 24 wall
        /// slabs, a ceiling, an orb on top), EC_Throne (2 x 2 x 3.5) on a dais at the back, EC_Screen
        /// beside it, and the four shapes of Oz over and beside the throne, hidden until each audience;
        /// a tableau camera (off) that paints the other three audiences for the storybook pages. Walls and
        /// furniture solid, camera layer; the shapes of Oz not solid (the Beast's box is).
        /// </summary>
        static PalaceParts BuildPalace(Transform city)
        {
            var parts = new PalaceParts();
            var palace = new GameObject("EC_PalaceFacade") { layer = k_HouseLayer };
            palace.transform.SetParent(city);
            palace.transform.position = OnCity6(k_PalaceCentre.x, k_PalaceCentre.z);
            parts.Facade = palace.transform;
            const float width = 40f, depth = 20f, height = 25f, thick = 0.6f;
            GameObject Wall(string name, Transform under, Vector3 world, Vector3 size, string material = "EmeraldStone")
            {
                var wall = Slab(name, under, Vector3.zero, size, material, null, collider: true);
                wall.transform.position = world;
                wall.layer = k_HouseLayer;
                return wall;
            }
            float front = k_PalaceCentre.z - depth / 2f, back = k_PalaceCentre.z + depth / 2f;
            // The front: either side of the 5 m gate, the lintel above it, emeralds, a colonnade and steps.
            Wall("FrontWallW", palace.transform, new Vector3(-(width / 4f + 1.25f), height / 2f, front), new Vector3(width / 2f - 2.5f, height, thick));
            Wall("FrontWallE", palace.transform, new Vector3(width / 4f + 1.25f, height / 2f, front), new Vector3(width / 2f - 2.5f, height, thick));
            Wall("FrontLintel", palace.transform, new Vector3(0f, (height + 7f) / 2f, front), new Vector3(5f, height - 7f, thick));
            Wall("WestWall", palace.transform, new Vector3(-width / 2f, height / 2f, k_PalaceCentre.z), new Vector3(thick, height, depth));
            Wall("EastWall", palace.transform, new Vector3(width / 2f, height / 2f, k_PalaceCentre.z), new Vector3(thick, height, depth));
            // The back: either side of the 4 m corridor to the throne room.
            Wall("BackWallW", palace.transform, new Vector3(-(width / 4f + 1f), height / 2f, back), new Vector3(width / 2f - 2f, height, thick));
            Wall("BackWallE", palace.transform, new Vector3(width / 4f + 1f, height / 2f, back), new Vector3(width / 2f - 2f, height, thick));
            Wall("BackLintel", palace.transform, new Vector3(0f, (height + 10f) / 2f, back), new Vector3(4f, height - 10f, thick));
            Wall("Roof", palace.transform, new Vector3(0f, height, k_PalaceCentre.z), new Vector3(width, thick, depth));
            for (float x = -16f; x <= 16f; x += 4f)
            {
                if (Mathf.Abs(x) < 3f) continue;
                var column = Cyl("Column", palace.transform, palace.transform.InverseTransformPoint(new Vector3(x, 6f, front - 2.5f)), 0.5f, 12f, "EmeraldStone");
                column.layer = k_HouseLayer;
                var solid = column.AddComponent<CapsuleCollider>();
                solid.radius = 0.5f;
                solid.height = 2f;
                for (float y = 14f; y <= 22f; y += 4f)
                    Slab("Emerald", palace.transform, palace.transform.InverseTransformPoint(new Vector3(x, y, front - thick / 2f - 0.02f)), new Vector3(1f, 1f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
            }
            Wall("Entablature", palace.transform, new Vector3(0f, 12.5f, front - 2.5f), new Vector3(width, 1f, 1.6f));
            Wall("Steps", palace.transform, new Vector3(0f, k_StreetTop / 2f + 0.06f, front - 1.5f), new Vector3(12f, 0.12f, 3f), "EmeraldPaving");
            Ball("Dome", palace.transform, palace.transform.InverseTransformPoint(new Vector3(0f, height + 2f, k_PalaceCentre.z)), 14f, "EmeraldGlass").layer = k_HouseLayer;
            // The Tripo palace (35 x 33 x 40, its door cut out by ec_door_cut.py) when it is in. Its door is at
            // the top of its own steps (sill 4.39 m, 6.94 m behind its front), so it is sunk until the sill is
            // the street and turned to face the square: the door plane is the hall's front (z 72), the steps go
            // under the square, and it still stands 29 m over it. The box shell above keeps its colliders and
            // loses its look; the hall, guest room, corridor and throne room inside are as they were.
            const float tripoSill = 4.39f, tripoDoorDepth = 6.94f, tripoDoorWidth = 2.7f, tripoDoorHeight = 9.4f;
            // The palace modelled by code (OzProps6City) when it is in; the Tripo shell otherwise. Its door is wider, in a portal
            // that stands out over the square, so the old columns, steps and entablature in front of the hall lose their colliders.
            bool city2 = City2Ready;
            float doorWidth = city2 ? k_City2DoorWidth : tripoDoorWidth, doorHeight = city2 ? k_City2DoorHeight : tripoDoorHeight;
            var shell = city2 ? null : Ch6Model(palace.transform, "EC_PalaceFacade_Frame", 180f, texture: "EC_PalaceFacade");
            if (shell != null || city2)
            {
                if (shell != null)
                    shell.transform.position = new Vector3(0f, k_StreetTop - tripoSill, front + tripoDoorDepth);
                foreach (Transform child in palace.transform)
                    if (child.GetComponent<Renderer>() is { } look && (shell == null || child != shell.transform))
                        look.enabled = false;
                if (city2)
                {
                    foreach (Transform child in palace.transform)
                        if (child.name is "Column" or "Steps" or "Entablature" && child.GetComponent<Collider>() is { } old)
                            Object.DestroyImmediate(old);
                    BuildCity2Palace(palace.transform);
                }
                // The box front left a 5 m gap; the drawn door is narrower: solid jambs either side of it.
                foreach (float side in new[] { -1f, 1f })
                    Wall("DoorJamb", palace.transform, new Vector3(side * (doorWidth / 2f + 0.6f), doorHeight / 2f, front), new Vector3(1.2f, doorHeight, thick)).GetComponent<Renderer>().enabled = false;
                // Inside, the hall's south wall is seen from the hall only (the Tripo shell's inside is not
                // drawn): an inward-facing skin either side of the door and over it.
                void Skin(float x0, float x1, float y0, float y1)
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = "HallSouthSkin";
                    Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.transform.SetParent(palace.transform);
                    quad.transform.SetPositionAndRotation(new Vector3((x0 + x1) / 2f, k_StreetTop + (y0 + y1) / 2f, front + thick / 2f + 0.02f), Quaternion.Euler(0f, 180f, 0f));
                    quad.transform.localScale = new Vector3(x1 - x0, y1 - y0, 1f);
                    quad.GetComponent<Renderer>().sharedMaterial = s_Materials["EmeraldStone"];
                    quad.layer = k_HouseLayer;
                }
                if (!City2InsideIn)
                {
                    Skin(-10f, -doorWidth / 2f, 0f, 7.6f);
                    Skin(doorWidth / 2f, 10f, 0f, 7.6f);
                }
            }
            // Its leaves: boxes the size of the drawn door with the Tripo shell (the commander), else the old 5 x 7.
            parts.GateLeaves = city2 ? City2PalaceLeaves(palace.transform, OnStreet6(0f, front))
                : shell != null
                ? DoorLeaves("PalaceLeaf", palace.transform, OnStreet6(0f, front), tripoDoorWidth, tripoDoorHeight, 0.25f, "EmeraldDark")
                : DoorLeaves("PalaceLeaf", palace.transform, OnStreet6(0f, front), 5f, 7f, 0.3f, "EmeraldDark");
            // Hall light and the gate's own.
            RoomLight6("HallLight", palace.transform, new Vector3(0f, 6f, k_PalaceCentre.z - 3f), 20f, 2.4f, new Color(0.8f, 1f, 0.88f));

            // EC_PalaceHall: inside the front half, x ±10, z 72.6..85; its west wall opens to the guest room.
            var hall = new GameObject("EC_PalaceHall") { layer = k_HouseLayer };
            hall.transform.SetParent(palace.transform);
            hall.transform.position = OnCity6(0f, (front + back) / 2f);
            parts.Hall = hall.transform;
            // 7.6 m: at 10 its top stood out over the façade's arcade, a hollow green box seen from the square.
            const float hallHalf = 10f, hallHeight = 7.6f;
            float hallBack = back - 0.3f, hallFront = front + 0.3f;
            Wall("HallWestS", hall.transform, new Vector3(-hallHalf, hallHeight / 2f, (hallFront + 76f) / 2f), new Vector3(thick, hallHeight, 76f - hallFront));
            Wall("HallWestN", hall.transform, new Vector3(-hallHalf, hallHeight / 2f, (78f + hallBack) / 2f), new Vector3(thick, hallHeight, hallBack - 78f));
            Wall("HallWestLintel", hall.transform, new Vector3(-hallHalf, (hallHeight + 2.4f) / 2f, 77f), new Vector3(thick, hallHeight - 2.4f, 2f));
            Wall("HallEast", hall.transform, new Vector3(hallHalf, hallHeight / 2f, (hallFront + hallBack) / 2f), new Vector3(thick, hallHeight, hallBack - hallFront));
            Wall("HallBackW", hall.transform, new Vector3(-(hallHalf / 2f + 1f), hallHeight / 2f, hallBack), new Vector3(hallHalf - 2f, hallHeight, thick));
            Wall("HallBackE", hall.transform, new Vector3(hallHalf / 2f + 1f, hallHeight / 2f, hallBack), new Vector3(hallHalf - 2f, hallHeight, thick));
            Wall("HallCeiling", hall.transform, new Vector3(0f, hallHeight, (hallFront + hallBack) / 2f), new Vector3(hallHalf * 2f + thick, thick, hallBack - hallFront));
            Slab("Carpet", hall.transform, hall.transform.InverseTransformPoint(new Vector3(0f, k_StreetTop + 0.01f, (hallFront + hallBack) / 2f)), new Vector3(hallHalf * 2f - 1f, 0.02f, hallBack - hallFront - 1f), "Ch6_Carpet").layer = k_HouseLayer;
            foreach (var (x, z) in new[] { (-6f, 76f), (6f, 76f), (-6f, 82f), (6f, 82f) })
            {
                var column = Cyl("Column", hall.transform, hall.transform.InverseTransformPoint(new Vector3(x, hallHeight / 2f, z)), 0.45f, hallHeight, "EmeraldStone");
                column.layer = k_HouseLayer;
                var capsule = column.AddComponent<CapsuleCollider>();
                capsule.radius = 0.5f;
                capsule.height = 2f;
            }
            // The throne room's carved bays round the hall too, pressed to its height and thin against the walls (no collider:
            // the walls behind them stop her, and they stand within 0.5 m of those).
            var hallBay = Ch6ModelSize("EC_ThroneWallBay");
            if (hallBay != Vector3.zero && !City2InsideIn)
            {
                void HallBay(float x, float z, float yaw, float wide)
                {
                    var bay = Ch6Model(hall.transform, "EC_ThroneWallBay", 0f, new Vector3(wide / Mathf.Abs(hallBay.x), hallHeight / Mathf.Abs(hallBay.y), Mathf.Min(1f, 0.5f / Mathf.Abs(hallBay.z))));
                    bay.transform.SetPositionAndRotation(OnStreet6(x, z), Quaternion.Euler(0f, yaw, 0f));
                }
                foreach (float z in new[] { 74.8f, 78.8f, 82.8f })
                    HallBay(hallHalf - 0.3f, z, -90f, 4.1f);
                foreach (float z in new[] { 74.1f, 79.9f, 83.4f })
                    HallBay(-hallHalf + 0.3f, z, 90f, z < 76f ? 3.4f : 3.6f);
                foreach (float x in new[] { -8f, -4f, 4f, 8f })
                {
                    HallBay(x, hallBack - 0.3f, 180f, 4.1f);
                    HallBay(x, hallFront + 0.3f, 0f, 4.1f);
                    // And outside, facing the square: the hall's front shows over the façade's arcade. Not behind the city's own
                    // portal, which has a face of its own there: they would stick through its glass.
                    if (!City2Ready)
                        HallBay(x, front - 0.32f, 180f, 4.1f);
                }
            }
            // On the carpet, where it starts inside the door. Not solid.
            if (!City2InsideIn || City2Model(hall.transform, "EC2_Doormat", new Vector3(0f, k_StreetTop + 0.021f, 74.2f), 0f) == null)
                StoneProp("EC_Doormat", hall.transform, OnStreet6(0f, front + 1.2f), 0f, new Vector3(1f, 0.03f, 0.6f), "Ch6_GreenClothDark", solid: false);
            foreach (var (x, z) in new[] { (-8f, 80f), (8f, 80f) })
                StoneProp("Settle", hall.transform, OnStreet6(x, z), City2InsideIn ? 90f : 0f, new Vector3(2f, 0.5f, 0.7f), "Ch6_GreenClothDark");
            if (City2InsideIn)
                DressCity2Hall(hall.transform);

            // The corridor from the hall's back wall to the throne room's door, roofed.
            var corridor = new GameObject("Corridor") { layer = k_HouseLayer };
            corridor.transform.SetParent(palace.transform);
            float corridorFrom = hallBack, corridorTo = k_ThroneRoomCentre.z - k_ThroneRoomRadius;
            foreach (float side in new[] { -1f, 1f })
                Wall("CorridorWall", corridor.transform, new Vector3(side * (City2DoorIn ? 2.3f : 2f), 5f, (corridorFrom + corridorTo) / 2f), new Vector3(thick, 10f, corridorTo - corridorFrom + 0.6f));
            Wall("CorridorRoof", corridor.transform, new Vector3(0f, 10f, (corridorFrom + corridorTo) / 2f), new Vector3(City2DoorIn ? 5.2f : 4.6f, thick, corridorTo - corridorFrom + 0.6f));
            // The drawn corridor (ec_door.py): its old slabs stay solid, 4 m apart now as both doors are, and keep the sun out.
            if (City2DoorIn)
            {
                foreach (var look in corridor.GetComponentsInChildren<Renderer>())
                    look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                City2Model(corridor.transform, "EC2_Corridor", Vector3.zero, 0f);
            }
            RoomLight6("CorridorLight", corridor.transform, new Vector3(0f, 5f, (corridorFrom + corridorTo) / 2f), 8f, 1.2f, new Color(0.8f, 1f, 0.88f));

            // EC_GuestRoom (7 x 6 x 4) west of the hall, its door the hall's west opening at z 76..78.
            var room = new GameObject("EC_GuestRoom") { layer = k_HouseLayer };
            room.transform.SetParent(palace.transform);
            room.transform.position = OnCity6(k_GuestRoomCentre.x, k_GuestRoomCentre.z);
            parts.GuestRoom = room.transform;
            const float roomHalfX = 3.5f, roomHalfZ = 3f, roomHeight = 4f;
            float roomWest = k_GuestRoomCentre.x - roomHalfX;
            // South and north walls run on into the hall's west wall, so there is no slot beside the door.
            Wall("RoomSouth", room.transform, new Vector3(k_GuestRoomCentre.x + 0.5f, roomHeight / 2f, k_GuestRoomCentre.z - roomHalfZ), new Vector3(roomHalfX * 2f + thick + 1f, roomHeight, thick));
            Wall("RoomNorth", room.transform, new Vector3(k_GuestRoomCentre.x + 0.5f, roomHeight / 2f, k_GuestRoomCentre.z + roomHalfZ), new Vector3(roomHalfX * 2f + thick + 1f, roomHeight, thick));
            Wall("RoomWestS", room.transform, new Vector3(roomWest, roomHeight / 2f, k_GuestRoomCentre.z - 2f), new Vector3(thick, roomHeight, 2f));
            Wall("RoomWestN", room.transform, new Vector3(roomWest, roomHeight / 2f, k_GuestRoomCentre.z + 2f), new Vector3(thick, roomHeight, 2f));
            Wall("RoomWestSill", room.transform, new Vector3(roomWest, 0.5f, k_GuestRoomCentre.z), new Vector3(thick, 1f, 2f));
            Wall("RoomWestLintel", room.transform, new Vector3(roomWest, 3.5f, k_GuestRoomCentre.z), new Vector3(thick, 1f, 2f));
            Slab("Window", room.transform, room.transform.InverseTransformPoint(new Vector3(roomWest, 2f, k_GuestRoomCentre.z)), new Vector3(0.1f, 2f, 2f), "EmeraldGlass").layer = k_HouseLayer;
            Wall("RoomCeiling", room.transform, new Vector3(k_GuestRoomCentre.x, roomHeight, k_GuestRoomCentre.z), new Vector3(roomHalfX * 2f + thick, thick, roomHalfZ * 2f + thick));
            Slab("Rug", room.transform, room.transform.InverseTransformPoint(new Vector3(k_GuestRoomCentre.x, k_StreetTop + 0.01f, k_GuestRoomCentre.z)), new Vector3(roomHalfX * 2f - 0.6f, 0.02f, roomHalfZ * 2f - 0.6f), "Ch6_Carpet").layer = k_HouseLayer;
            var bed = StoneProp("EC_GreenBed", room.transform, OnStreet6(k_GuestRoomCentre.x - 1.5f, k_GuestRoomCentre.z + 1.9f), 90f, new Vector3(2f, 0.6f, 1.2f), "Ch6_GreenCloth");
            Slab("Pillow", bed, new Vector3(-0.7f, 0.72f, 0f), new Vector3(0.5f, 0.2f, 0.8f), "Ch6_Veil").layer = k_HouseLayer;
            Slab("Headboard", bed, new Vector3(-1.05f, 0.5f, 0f), new Vector3(0.1f, 1f, 1.2f), "EmeraldStone").layer = k_HouseLayer;
            Fountain6("EC_PerfumeFountain", room.transform, OnStreet6(k_GuestRoomCentre.x + 1.8f, k_GuestRoomCentre.z - 1.6f), 0.75f, 1.5f);
            var wardrobe = StoneProp("EC_Wardrobe", room.transform, OnStreet6(k_GuestRoomCentre.x - 2.6f, k_GuestRoomCentre.z - 1.8f), 90f, new Vector3(1.5f, 2.2f, 0.6f), "Ch6_Wood");
            Slab("Gown", wardrobe, new Vector3(0f, 1.2f, 0.34f), new Vector3(0.5f, 1.4f, 0.06f), "Ch6_GreenCloth").layer = k_HouseLayer;
            RoomLight6("RoomLight", room.transform, new Vector3(k_GuestRoomCentre.x, 3.2f, k_GuestRoomCentre.z), 7f, 1.2f, new Color(0.85f, 1f, 0.9f));
            if (City2InsideIn)
                DressCity2Guest(room.transform);

            // EC_ThroneRoom: 24 slabs on a 12 m circle, 18 m high, the door to the south; ceiling and orb.
            var throneRoom = new GameObject("EC_ThroneRoom") { layer = k_HouseLayer };
            throneRoom.transform.SetParent(city);
            throneRoom.transform.position = OnCity6(k_ThroneRoomCentre.x, k_ThroneRoomCentre.z);
            parts.ThroneRoom = throneRoom.transform;
            const int segments = 24;
            float segmentLength = 2f * Mathf.PI * k_ThroneRoomRadius / segments + 0.12f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 360f / segments;
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 180f)) < 1f)
                    continue;       // the door, due south
                var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var wall = Slab("Wall", throneRoom.transform, Vector3.zero, new Vector3(segmentLength, k_ThroneRoomHeight, thick), "EmeraldStone", null, collider: true);
                wall.transform.SetPositionAndRotation(throneRoom.transform.position + dir * k_ThroneRoomRadius + Vector3.up * k_ThroneRoomHeight / 2f, Quaternion.Euler(0f, angle, 0f));
                wall.layer = k_HouseLayer;
                for (float y = 3f; y <= 15f; y += 4f)
                {
                    var gem = Slab("Emerald", throneRoom.transform, Vector3.zero, new Vector3(0.8f, 0.8f, 0.04f), "EmeraldGlass");
                    gem.transform.SetPositionAndRotation(throneRoom.transform.position + dir * (k_ThroneRoomRadius - thick / 2f - 0.02f) + Vector3.up * y, Quaternion.Euler(0f, angle, 0f));
                    gem.layer = k_HouseLayer;
                }
            }
            var doorLintel = Wall("DoorLintel", throneRoom.transform, throneRoom.transform.position + new Vector3(0f, (k_ThroneRoomHeight + 10f) / 2f, -k_ThroneRoomRadius), new Vector3(segmentLength, k_ThroneRoomHeight - 10f, thick));
            // The throne room's door: SM_EC_PalaceGate (5.4 x 7, cut by ec_door_cut.py) facing the corridor, its
            // leaves standing open into the room (nothing in the story shuts them); the wall over it closed.
            var throneGate = new GameObject("EC_PalaceGate") { layer = k_HouseLayer };
            throneGate.transform.SetParent(throneRoom.transform);
            throneGate.transform.position = OnStreet6(0f, k_ThroneRoomCentre.z - k_ThroneRoomRadius);
            var gateFrame = City2DoorIn ? null : Ch6Model(throneGate.transform, "EC_PalaceGate_Frame", 180f, texture: "EC_PalaceGate");
            if (City2DoorIn)
            {
                Wall("DoorTop", throneRoom.transform, throneRoom.transform.position + new Vector3(0f, 8.5f, -k_ThroneRoomRadius), new Vector3(segmentLength, 3f, thick));
                DressCity2ThroneDoor(throneGate.transform);
            }
            if (gateFrame != null)
            {
                foreach (var filter in gateFrame.GetComponentsInChildren<MeshFilter>())
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                Wall("DoorTop", throneRoom.transform, throneRoom.transform.position + new Vector3(0f, 8.5f, -k_ThroneRoomRadius), new Vector3(segmentLength, 3f, thick));
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    var hinge = new GameObject("ThroneDoorLeaf" + (i == 0 ? "_Left" : "_Right")) { layer = k_HouseLayer };
                    hinge.transform.SetParent(throneGate.transform);
                    hinge.transform.position = throneGate.transform.position + new Vector3(side * 1.85f, 0f, 0f);
                    var leaf = Ch6Model(hinge.transform, i == 0 ? "EC_PalaceGate_LeafR" : "EC_PalaceGate_LeafL", 180f, texture: "EC_PalaceGate");
                    var drawn = leaf.GetComponentInChildren<Renderer>().bounds;
                    leaf.transform.position += new Vector3(hinge.transform.position.x - side * drawn.size.x / 2f - drawn.center.x, 0f, 0f);
                    FitBox(hinge.transform, leaf, 0.95f);
                    CarveLeaf(hinge.transform);
                    hinge.transform.localRotation = Quaternion.Euler(0f, side * 100f, 0f);
                }
            }
            // The leaves: built standing open so the NavMesh is baked clear through the doorway, and left out of the bake; the director shuts them at the start.
            parts.ThroneLeaves = new[] { throneGate.transform.Find("ThroneDoorLeaf_Left"), throneGate.transform.Find("ThroneDoorLeaf_Right") };
            foreach (var leaf in parts.ThroneLeaves)
                leaf.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            // Solid to her only (a physics collider on the ignored layer is not baked and the agents don't feel it): on except while she herself goes in.
            var throneBar = Slab("ThroneBar", throneGate.transform, new Vector3(0f, 2f, -0.7f), new Vector3(5f, 4f, 0.3f), null, null, collider: true);
            throneBar.GetComponent<Renderer>().enabled = false;
            throneBar.layer = k_IgnoreRaycastLayer;
            parts.ThroneBar = throneBar;
            parts.AskThrone = Spot("AskThrone", throneGate.transform, throneGate.transform.position + new Vector3(0f, 0.9f, -1.6f), Ch6("ch6_prompt_throne"), 2.8f, null);
            var ceiling = Cyl("Ceiling", throneRoom.transform, new Vector3(0f, k_ThroneRoomHeight + 0.2f, 0f), k_ThroneRoomRadius + 0.4f, 0.4f, "EmeraldDark");
            ceiling.layer = k_HouseLayer;
            var ceilingBox = ceiling.AddComponent<BoxCollider>();
            ceilingBox.size = new Vector3(1f, 1f, 1f);
            var throneFloor = Cyl("Floor", throneRoom.transform, new Vector3(0f, k_StreetTop - 0.01f, 0f), k_ThroneRoomRadius - 0.2f, 0.03f, "EmeraldPaving");
            throneFloor.layer = k_HouseLayer;
            // Book XI: "the walls and ceiling and floor were covered with large emeralds set closely together".
            // T_EC_ThroneFloor (SourceArt/blender/build/throne_floor.py: close-set emeralds, a ring in a gold band, an
            // eight-pointed star, on Poly Haven's CC0 Marble 01 tinted green) is the disc seen from above, which
            // is how a cylinder's top cap is mapped.
            var inlay = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_Ch6Art}/T_EC_ThroneFloor_BaseColor.png");
            if (inlay != null)
            {
                var floorLook = Mat("Ch6_ThroneFloor", Color.white);
                floorLook.SetColor("_BaseColor", Color.white);
                floorLook.SetTexture("_BaseMap", inlay);
                floorLook.SetFloat("_Smoothness", 0.78f);       // polished stones, not plastic (the commander)
                EditorUtility.SetDirty(floorLook);
                throneFloor.GetComponent<Renderer>().sharedMaterial = floorLook;
            }
            var orb = Ball("Orb", throneRoom.transform, new Vector3(0f, k_ThroneRoomHeight + 4f, 0f), 8f, "EmeraldGlass");
            orb.layer = k_HouseLayer;
            // The Tripo room when it is in (the commander, 2026-10-30): EC_ThroneWallBay (ART-206, 4.7 x 12, its
            // inside on +z) sixteen times round the circle facing in, the south bay left for the door, and
            // EC_ThroneDome (ART-207, 24 across, 6 high) on top at 12 m. The slabs and the ceiling keep their
            // colliders and lose their look.
            var baySize = City2ThroneIn ? Vector3.zero : Ch6ModelSize("EC_ThroneWallBay");
            if (baySize != Vector3.zero)
            {
                foreach (Transform part in throneRoom.transform)
                    if ((part.name == "Wall" || part.name == "Emerald") && part.GetComponent<Renderer>() is { } look)
                        look.enabled = false;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * 22.5f;
                    if (Mathf.Abs(Mathf.DeltaAngle(angle, 180f)) < 1f)
                        continue;
                    // Drawn 6.9 wide: narrowed to the 4.7 m a sixteenth of the circle is, and 4% over, so neighbours
                    // overlap and no sky shows between them.
                    var bay = Ch6Model(throneRoom.transform, "EC_ThroneWallBay", 0f, new Vector3(1.04f * 2f * Mathf.PI * k_ThroneRoomRadius / 16f / Mathf.Abs(baySize.x), 1f, 1f));
                    var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    bay.transform.SetPositionAndRotation(throneRoom.transform.position + dir * k_ThroneRoomRadius + Vector3.up * k_StreetTop, Quaternion.Euler(0f, angle + 180f, 0f));
                }
                // The bays' stone is drawn very dark; book XI's room is bright: a faint glow of their own colours
                // lifts them, so the carving reads (the commander, 2026-10-30).
                var baySkin = throneRoom.transform.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("SM_EC_ThroneWallBay")).sharedMaterial;
                baySkin.EnableKeyword("_EMISSION");
                baySkin.SetTexture("_EmissionMap", baySkin.GetTexture("_BaseMap"));
                baySkin.SetColor("_EmissionColor", new Color(0.55f, 0.7f, 0.6f));
                baySkin.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(baySkin);
                // The sun found the seams between the bays and the ceiling and drew thin yellow streaks on the
                // floor (the commander, 2026-10-30): a drum round the room, 14 m across and 14 high with its
                // lid, that only casts shadows. Not seen, not solid.
                var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shade.name = "SunShade";
                Object.DestroyImmediate(shade.GetComponent<Collider>());
                shade.transform.SetParent(throneRoom.transform, false);
                shade.transform.localPosition = new Vector3(0f, 6.6f, 0f);
                shade.transform.localScale = new Vector3(2f * 14.2f, 7.2f, 2f * 14.2f);
                var shadeLook = shade.GetComponent<Renderer>();
                shadeLook.sharedMaterial = s_Materials["EmeraldStone"];
                shadeLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                shade.layer = k_HouseLayer;
                // The bays are 12 m: the ceiling comes down onto them (until a dome caps them), the orb goes.
                ceiling.transform.localPosition = new Vector3(0f, k_StreetTop + baySize.y + 0.2f, 0f);
                orb.GetComponent<Renderer>().enabled = false;
            }
            // The whole dome (ART-207 v2, 2b0d90f: closed all round, open underneath, 24 across, 8.5 high) caps
            // the bays, pressed to the 6 m the spec asks so the room is not a tower. The first piece (13f9cfe, 14 m
            // high, a part of a round room open on one side) is never used.
            var domeSize = City2ThroneIn ? Vector3.zero : Ch6ModelSize("EC_ThroneDome");
            // 8% wider and sunk 1.2 m, its rim outside and below the bays' pointed crowns, so no sky shows between
            // them; lit faintly by its own colours, as the bays are.
            var dome = domeSize != Vector3.zero && domeSize.y < 12f ? Ch6Model(throneRoom.transform, "EC_ThroneDome", 0f, new Vector3(1.08f, 6f / domeSize.y, 1.08f)) : null;
            if (dome != null)
            {
                float bayTop = k_StreetTop + (baySize != Vector3.zero ? baySize.y : k_ThroneRoomHeight);
                var drawn = dome.GetComponentInChildren<Renderer>().bounds;
                dome.transform.position += new Vector3(throneRoom.transform.position.x - drawn.center.x, throneRoom.transform.position.y + bayTop - 1.2f - drawn.min.y, throneRoom.transform.position.z - drawn.center.z);
                var domeSkin = dome.GetComponentInChildren<Renderer>().sharedMaterial;
                domeSkin.EnableKeyword("_EMISSION");
                domeSkin.SetTexture("_EmissionMap", domeSkin.GetTexture("_BaseMap"));
                domeSkin.SetColor("_EmissionColor", new Color(0.4f, 0.5f, 0.44f));
                domeSkin.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(domeSkin);
                ceiling.GetComponent<Renderer>().enabled = false;
                orb.GetComponent<Renderer>().enabled = false;
            }
            RoomLight6("ThroneLightS", throneRoom.transform, throneRoom.transform.position + new Vector3(0f, 8f, -4f), 26f, 2.8f, new Color(0.8f, 1f, 0.88f));
            RoomLight6("ThroneLightN", throneRoom.transform, throneRoom.transform.position + new Vector3(0f, 9f, 6f), 26f, 2.8f, new Color(0.8f, 1f, 0.88f));
            // Book XI: the room is bright. A soft light down from where the dome's skylight will be, and four
            // green fills low round the walls so the carved bays read (eight lights in all with the Head's, the
            // most URP gives one object).
            var skylight = new GameObject("Skylight").AddComponent<Light>();
            skylight.transform.SetParent(throneRoom.transform);
            skylight.transform.SetPositionAndRotation(throneRoom.transform.position + Vector3.up * (City2ThroneIn ? 17.4f : 11.6f), Quaternion.Euler(90f, 0f, 0f));
            skylight.type = LightType.Spot;
            skylight.spotAngle = 150f;
            skylight.innerSpotAngle = 60f;
            skylight.range = City2ThroneIn ? 22f : 16f;
            skylight.intensity = City2ThroneIn ? 4.5f : 9f;
            skylight.color = new Color(1f, 0.97f, 0.88f);
            skylight.shadows = LightShadows.None;
            foreach (float angle in new[] { 45f, 135f, 225f, 315f })
            {
                var towards = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                RoomLight6("WallFill", throneRoom.transform, throneRoom.transform.position + towards * 7.8f + Vector3.up * 6f, 9f, 4.5f, new Color(0.62f, 1f, 0.76f));
            }

            // The dais (the commander: round steps, green marble, gold edges) and EC_Throne (facing the door).
            float throneZ = k_ThroneRoomCentre.z + 8f;
            const float tierHeight = 0.18f, daisTop = 2f * tierHeight;
            float[] tierRadius = { 2.3f, 1.85f };
            for (int i = 0; i < tierRadius.Length; i++)
            {
                var step = OnStreet6(0f, throneZ) + Vector3.up * (tierHeight * (i + 0.5f));
                var tier = Cyl("DaisStep", throneRoom.transform, throneRoom.transform.InverseTransformPoint(step), tierRadius[i], tierHeight, "EmeraldStone");
                tier.layer = k_HouseLayer;
                tier.AddComponent<MeshCollider>();
                Cyl("DaisRim", throneRoom.transform, throneRoom.transform.InverseTransformPoint(step + Vector3.up * (tierHeight / 2f - 0.02f)), tierRadius[i] + 0.03f, 0.05f, "EmeraldGold").layer = k_HouseLayer;
            }
            var throne = new GameObject("EC_Throne") { layer = k_HouseLayer };
            throne.transform.SetParent(throneRoom.transform);
            throne.transform.SetPositionAndRotation(OnStreet6(0f, throneZ, daisTop), Quaternion.Euler(0f, 180f, 0f));
            parts.Throne = throne.transform;
            // The Tripo throne (3 x 3.5 x 2.9) when it is in: one box round it.
            var throneModel = City2ThroneIn ? City2Model(throne.transform, "EC2_Throne", throne.transform.position, 0f) : Ch6Model(throne.transform, "EC_Throne");
            if (City2ThroneIn)
                DressCity2Throne(throneRoom.transform);
            if (throneModel != null)
                FitBox(throne.transform, throneModel);
            else
            {
            Slab("Seat", throne.transform, new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f), "EmeraldStone", null, collider: true).layer = k_HouseLayer;
            Slab("Back", throne.transform, new Vector3(0f, 2f, -0.8f), new Vector3(2f, 3f, 0.4f), "EmeraldStone", null, collider: true).layer = k_HouseLayer;
            foreach (float side in new[] { -1f, 1f })
                Slab("Arm", throne.transform, new Vector3(side * 0.85f, 1.25f, 0.2f), new Vector3(0.3f, 0.5f, 1.6f), "EmeraldStone", null, collider: true).layer = k_HouseLayer;
            for (float y = 1.2f; y <= 3.2f; y += 1f)
                Slab("Emerald", throne.transform, new Vector3(0f, y, -0.58f), new Vector3(0.5f, 0.5f, 0.04f), "EmeraldGlass").layer = k_HouseLayer;
            }
            // EC_Screen: Oz's screen (book XI, the soldier: "he sat behind his screen"; XV, Toto knocks it over).
            // It stands north-east of the throne, its face to the room, far enough out from the wall for a man to sit behind it (N-116; book XV).
            var screenAt = Quaternion.Euler(0f, 40f, 0f) * Vector3.forward * 7.4f;
            var screen = StoneProp("EC_Screen", throneRoom.transform, OnStreet6(screenAt.x, k_ThroneRoomCentre.z + screenAt.z), 220f, new Vector3(3f, 2.5f, 0.1f), "Ch6_GreenClothDark");
            // The Tripo screen (ART-164) when it is in: the box keeps its collider, its look goes.
            if ((City2DoorIn ? City2Model(screen, "EC2_Screen", screen.position, 180f - screen.eulerAngles.y) : Ch6Model(screen, "EC_Screen")) != null)
                screen.Find("Body").GetComponent<Renderer>().enabled = false;
            // His chair behind it, its back to the wall, looking at the back of the screen: solid (its box), the model not.
            var chair = StoneProp("EC_OzChair", throneRoom.transform, screen.position + screenAt.normalized * 1.05f, screen.eulerAngles.y, new Vector3(0.62f, 1.17f, 0.62f), "Ch6_Wood");
            if (City2Model(chair, "EC2_OzChair", chair.position, 180f - chair.eulerAngles.y) != null)
                chair.Find("Body").GetComponent<Renderer>().enabled = false;
            // She can't go near it till Oz is found out (the user, N-118): an invisible wall round it, on her layer only, and behind it the place for the emerald.
            var screenWall = new GameObject("ScreenWall") { layer = k_IgnoreRaycastLayer };
            screenWall.transform.SetParent(throneRoom.transform);
            screenWall.transform.SetPositionAndRotation(screen.position, screen.rotation);
            var screenBox = screenWall.AddComponent<BoxCollider>();
            // From a little before its face back to the wall: the screen has come out into the room, and the dais and the stand before it stay free.
            screenBox.center = new Vector3(0f, 2f, -0.8f);
            screenBox.size = new Vector3(5f, 4f, 5.4f);
            parts.ScreenWall = screenWall;
            // Beside his chair, on the throne's side: from the door and the stand the screen still hides it.
            parts.EmeraldBehindScreen = Marker("EmeraldBehindScreen", throneRoom.transform, screen.position + screenAt.normalized * 1f - screen.right * 0.95f);

            // The four shapes of Oz (book XI), each hidden until its day.
            var oz = new GameObject("Oz").transform;
            oz.SetParent(throneRoom.transform);
            var head = new GameObject("OZ_GreatHead") { layer = k_IgnoreRaycastLayer };
            head.transform.SetParent(oz);
            head.transform.position = OnStreet6(0f, throneZ - 0.2f, 3.2f);
            // The light behind the face: soft, no edge.
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "Glow";
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.transform.SetParent(head.transform, false);
            halo.transform.localPosition = new Vector3(0f, 1.6f, 1.9f);
            halo.transform.localScale = new Vector3(9f, 9f, 1f);
            halo.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch6_OzHalo"];
            halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            halo.layer = k_IgnoreRaycastLayer;
            Slab("Head", head.transform, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 3f, 2.2f), "Ch6_OzSkin").layer = k_IgnoreRaycastLayer;
            var eyes = new GameObject("Eyes").transform;
            eyes.SetParent(head.transform, false);
            eyes.localPosition = new Vector3(0f, 2.1f, -1.1f);
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                Ball("Eye", eyes, new Vector3(x, 0f, 0f), 0.5f, "Ch6_Veil").layer = k_IgnoreRaycastLayer;
                Ball("Pupil", eyes, new Vector3(x, 0f, -0.18f), 0.22f, "Ch6_OzEye").layer = k_IgnoreRaycastLayer;
            }
            Slab("Nose", head.transform, new Vector3(0f, 1.5f, -1.2f), new Vector3(0.35f, 0.7f, 0.3f), "Ch6_OzSkin").layer = k_IgnoreRaycastLayer;
            var jaw = new GameObject("Jaw").transform;
            jaw.SetParent(head.transform, false);
            jaw.localPosition = new Vector3(0f, 0.75f, -1.12f);
            Slab("Mouth", jaw, new Vector3(0f, 0f, 0f), new Vector3(1.2f, 0.28f, 0.1f), "Ch6_OzEye").layer = k_IgnoreRaycastLayer;
            // The Tripo head (2.4 x 3 x 2.8, one mesh) when it is in, its face to the door (south). Its eyes
            // and mouth are painted on, so the box features go; the Eyes and Jaw pivots stay for the director.
            var headModel = Ch6Model(head.transform, "OZ_GreatHead", 180f);
            if (headModel != null)
            {
                // A faint glow of its own colours (the commander): emission from its base map.
                var skin = headModel.GetComponentInChildren<Renderer>().sharedMaterial;
                skin.EnableKeyword("_EMISSION");
                skin.SetTexture("_EmissionMap", skin.GetTexture("_BaseMap"));
                skin.SetColor("_EmissionColor", new Color(0.35f, 0.5f, 0.4f));
                skin.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(skin);
                headModel.transform.localPosition = new Vector3(0f, 0f, 0f);
                foreach (var feature in new[] { "Head", "Nose" })
                    head.transform.Find(feature).gameObject.SetActive(false);
                foreach (Transform eye in eyes)
                    eye.gameObject.SetActive(false);
                foreach (Transform part in jaw)
                    part.gameObject.SetActive(false);
            }
            parts.GreatHead = head.transform;
            parts.OzEyes = eyes;
            parts.OzJaw = jaw;
            parts.OzLight = RoomLight6("OzLight", head.transform, head.transform.position + new Vector3(0f, 1.6f, -1.5f), 16f, 3f, new Color(0.75f, 1f, 0.8f));
            head.SetActive(false);
            // What he comes and goes in (the user, N-113): a great fire high over the throne, then smoke round the Head. Neither solid.
            var ozFire = WitchSmoke(oz, "Ch6_OzFlame");
            ozFire.name = "OzFire";
            ozFire.transform.position = OnStreet6(0f, throneZ - 1.5f, 5.4f);
            var flame = ozFire.main;
            flame.loop = true;
            flame.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            flame.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            flame.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.9f);
            flame.startColor = new ParticleSystem.MinMaxGradient(new Color(1.6f, 0.62f, 0.1f, 1f), new Color(1.3f, 0.3f, 0.04f, 1f));
            flame.gravityModifier = -0.12f;
            flame.maxParticles = 800;
            var flameRate = ozFire.emission;
            flameRate.SetBursts(new ParticleSystem.Burst[0]);
            flameRate.rateOverTime = 520f;
            var flameShape = ozFire.shape;
            flameShape.shapeType = ParticleSystemShapeType.Sphere;
            flameShape.radius = 2.1f;
            var flameFade = ozFire.colorOverLifetime;
            var flameKeys = new Gradient();
            flameKeys.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.62f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            flameFade.color = flameKeys;
            // Added light, small and many, so it reads as flames and not as a cloud: on the alpha-blended blob the grade turned it mud yellow.
            var flameLook = ozFire.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            flameLook.SetFloat("_Blend", 2f);
            flameLook.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            flameLook.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            EditorUtility.SetDirty(flameLook);
            parts.OzFire = ozFire;
            parts.OzFireLight = RoomLight6("OzFireLight", ozFire.transform, ozFire.transform.position, 22f, 0f, new Color(1f, 0.6f, 0.25f));
            var ozSmoke = WitchSmoke(oz, "Ch6_OzSmoke");
            ozSmoke.name = "OzSmoke";
            ozSmoke.transform.position = OnStreet6(0f, throneZ - 0.6f, 1.6f);
            var smokeMain = ozSmoke.main;
            smokeMain.loop = true;
            smokeMain.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3f);
            smokeMain.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.4f);
            smokeMain.maxParticles = 300;
            var smokeRate = ozSmoke.emission;
            smokeRate.SetBursts(new ParticleSystem.Burst[0]);
            smokeRate.rateOverTime = 45f;
            var smokeShape = ozSmoke.shape;
            smokeShape.radius = 1.6f;
            parts.OzSmoke = ozSmoke;

            var lady = Person6("OZ_LovelyLady", oz, OnStreet6(0f, throneZ - 1.2f, daisTop), 180f, 1.8f, "Ch6_Veil", false);
            foreach (float side in new[] { -1f, 1f })
                Slab("Wing", lady.Root, new Vector3(side * 0.6f, 1.25f, -0.22f), new Vector3(0.9f, 1.2f, 0.05f), "Ch6_Veil", new Vector3(0f, 0f, side * 20f)).layer = k_IgnoreRaycastLayer;
            Cyl("Crown", lady.Root, new Vector3(0f, 1.72f, 0f), 0.16f, 0.14f, "EmeraldGold").layer = k_IgnoreRaycastLayer;
            Ball("Jewel", lady.Root, new Vector3(0f, 1.82f, 0.1f), 0.12f, "EmeraldGlass").layer = k_IgnoreRaycastLayer;
            Object.DestroyImmediate(lady.Root.GetComponent<Rigidbody>());
            Object.DestroyImmediate(lady.Root.GetComponent<CapsuleCollider>());
            parts.LovelyLady = lady.Root;
            lady.Root.gameObject.SetActive(false);

            var beast = new GameObject("OZ_TerribleBeast") { layer = k_IgnoreRaycastLayer };
            beast.transform.SetParent(oz);
            beast.transform.SetPositionAndRotation(OnStreet6(0f, throneZ - 1.4f, daisTop), Quaternion.Euler(0f, 180f, 0f));
            var beastBox = beast.AddComponent<BoxCollider>();
            beastBox.center = new Vector3(0f, 1.25f, 0f);
            beastBox.size = new Vector3(1.8f, 2.5f, 3f);
            Slab("Body", beast.transform, new Vector3(0f, 1.55f, -0.3f), new Vector3(1.6f, 1.5f, 2.2f), "Ch6_Fur").layer = k_IgnoreRaycastLayer;
            Slab("Head", beast.transform, new Vector3(0f, 1.9f, 1.1f), new Vector3(1.2f, 1.0f, 1.0f), "Ch6_Fur").layer = k_IgnoreRaycastLayer;
            Slab("Horn", beast.transform, new Vector3(0f, 2.2f, 1.7f), new Vector3(0.25f, 0.6f, 0.25f), "Ch6_OzSkin").layer = k_IgnoreRaycastLayer;
            for (int i = 0; i < 5; i++)
                Ball("Eye", beast.transform, new Vector3(-0.44f + i * 0.22f, 2.2f + (i % 2) * 0.12f, 1.62f), 0.14f, "Ch6_OzEye").layer = k_IgnoreRaycastLayer;
            for (int i = 0; i < 5; i++)
            {
                float x = -0.6f + (i % 3) * 0.6f, z = i < 3 ? 0.4f : -1.0f;
                Cyl("Leg", beast.transform, new Vector3(x, 0.4f, z), 0.14f, 0.8f, "Ch6_Fur").layer = k_IgnoreRaycastLayer;
                Slab("Arm", beast.transform, new Vector3(-0.9f + i * 0.45f, 1.6f, 0.95f), new Vector3(0.14f, 0.9f, 0.14f), "Ch6_Fur", new Vector3(-40f, 0f, 0f)).layer = k_IgnoreRaycastLayer;
            }
            parts.TerribleBeast = beast.transform;
            beast.SetActive(false);

            var fire = new GameObject("OZ_BallOfFire") { layer = k_IgnoreRaycastLayer };
            fire.transform.SetParent(oz);
            fire.transform.position = OnStreet6(0f, throneZ, 4.6f);
            Ball("Core", fire.transform, Vector3.zero, 1.5f, "Ch6_Fire").layer = k_IgnoreRaycastLayer;
            Ball("Halo", fire.transform, new Vector3(0.3f, 0.5f, 0f), 0.9f, "Ch6_Fire").layer = k_IgnoreRaycastLayer;
            Ball("Halo", fire.transform, new Vector3(-0.4f, 0.6f, 0.2f), 0.7f, "Ch6_Fire").layer = k_IgnoreRaycastLayer;
            RoomLight6("FireLight", fire.transform, fire.transform.position, 18f, 4f, new Color(1f, 0.6f, 0.25f));
            parts.BallOfFire = fire.transform;
            fire.SetActive(false);

            // The tableau camera, off: the director renders the other three audiences through it onto the pages.
            var tableau = new GameObject("TableauCamera");
            tableau.transform.SetParent(throneRoom.transform);
            tableau.transform.position = OnStreet6(0f, k_ThroneRoomCentre.z - 9f, 2.8f);
            tableau.transform.LookAt(OnStreet6(0f, throneZ, 2.6f));
            var camera = tableau.AddComponent<Camera>();
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.15f, 0.1f);
            camera.enabled = false;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
            parts.Tableau = camera;
            return parts;
        }

        // ---------------------------------------------------------------- Outside the walls

        /// <summary>The green country outside the walls: a scatter of Quaternius trees (solid trunks), bushes and ferns, thin near the road and the gate.</summary>
        static void BuildCh6Country(Transform parent, System.Func<Vector3, bool> bare, int seed)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];
            var trees = new GameObject("Trees").transform;
            trees.SetParent(root);
            int placed = 0;
            void PlaceTree(string model, Vector3 p, float scale)
            {
                var asset = NatureArt.TreeModel(model) ?? NatureArt.Model(model);
                if (asset == null)
                    return;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, trees);
                tree.transform.SetPositionAndRotation(OnGround6(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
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
                placed++;
            }
            for (float z = -66f; z <= -14f; z += 7f)
                for (float x = -56f; x <= 56f; x += 7f)
                {
                    var p = new Vector3(x + Range(-2.5f, 2.5f), 0f, z + Range(-2.5f, 2.5f));
                    if (bare(p))
                        continue;
                    // Thin near the road (the view of the walls), thicker toward the edges.
                    float keep = Mathf.InverseLerp(10f, 40f, Mathf.Abs(p.x)) * 0.6f + Mathf.InverseLerp(-20f, -60f, p.z) * 0.4f;
                    if (R() > 0.15f + 0.7f * keep)
                        continue;
                    PlaceTree(Pick(NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray()), p, Range(1.2f, 1.7f));
                }
            // Past the boundary, only ever seen from the road: thinner, and not solid.
            int nearTrees = placed;
            for (float z = -190f; City2Ready && z <= -8f; z += 9f)
                for (float x = -250f; x <= 250f; x += 9f)
                {
                    var p = new Vector3(x + Range(-3.5f, 3.5f), 0f, z + Range(-3.5f, 3.5f));
                    if (Mathf.Abs(p.x) < 60f && p.z > -70f)
                        continue;
                    if (R() > 0.2f + 0.35f * Mathf.InverseLerp(-8f, -60f, p.z))
                        continue;
                    PlaceTree(Pick(NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray()), p, Range(1.3f, 1.9f));
                    if (trees.childCount > 0 && trees.GetChild(trees.childCount - 1).Find("Trunk") is { } trunkFar)
                        Object.DestroyImmediate(trunkFar.gameObject);
                }
            Debug.Log($"[YBR] Chapter 6 country: {placed - nearTrees} far trees");
            GameObject Place(string model, Transform under, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                go.transform.SetPositionAndRotation(OnGround6(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            Vector3 Outside()
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    var p = new Vector3(Range(-50f, 50f), 0f, Range(-62f, -6f));
                    if (!bare(p))
                        return p;
                }
                return new Vector3(20f, 0f, -30f);
            }
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 18; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, Outside(), Range(0.3f, 0.5f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            var weeds = new GameObject("Ferns").transform;
            weeds.SetParent(root);
            for (int i = 0; i < 40; i++)
                Place(Pick(NatureArt.Weeds), weeds, Outside(), Range(0.5f, 0.9f));
            Debug.Log($"[YBR] Chapter 6 country: {placed} trees");
        }
    }
}
