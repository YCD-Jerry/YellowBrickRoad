using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 4's own props and ground (docs/chapters/ch4_cowardly_lion.md), kept apart from the earlier
    /// chapters' files: the forest floor with two real gulfs cut into it and the river at its end, the
    /// bank walls, the Lion, the Tin Woodman and the Kalidahs as the plainest boxes (the user's rule of
    /// 2026-10-27: no hand-made figures, boxes until Tripo), the great tree that becomes the bridge, the
    /// dead branches on the bricks, and a denser, darker forest. Only new code; OzLand, OzProps and the
    /// shared helpers are called, never changed.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        // ---------------------------------------------------------------- The land with its gulfs

        /// <summary>A gulf across the road, running the whole width of the land: full depth over BedHalf, banks out to HalfWidth.</summary>
        struct Gulf
        {
            public float Centre, HalfWidth, BedHalf, Depth;
        }

        static readonly Gulf k_Gulf1 = new() { Centre = -10f, HalfWidth = 3.5f, BedHalf = 2f, Depth = 7f };
        static readonly Gulf k_Gulf2 = new() { Centre = 18f, HalfWidth = 5f, BedHalf = 3.5f, Depth = 8f };
        /// <summary>The river bed's height; the water stands a little above it.</summary>
        const float k_RiverBed = -2.6f;
        const float k_RiverWater = -1.7f;
        const float k_RiverNear = 44f, k_RiverFull = 47f, k_RiverFarBank = 57f, k_RiverFar = 60f;

        static float GulfDip(Gulf gulf, float z)
        {
            float distance = Mathf.Abs(z - gulf.Centre);
            if (distance >= gulf.HalfWidth)
                return 0f;
            return gulf.Depth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gulf.BedHalf, gulf.HalfWidth, distance)));
        }

        /// <summary>
        /// Chapter 4's ground: OzLand's meadow (so the roads, bent at load onto OzLand, still fit where
        /// there is no gulf) with the two gulfs cut out of it and the land running down into the river at
        /// the north. Everything in the chapter stands on this, not on OzLand.
        /// </summary>
        static float Ch4Ground(float x, float z)
        {
            float g = OzLand.GroundHeight(x, z) - GulfDip(k_Gulf1, z) - GulfDip(k_Gulf2, z);
            if (z <= k_RiverNear)
                return g;
            if (z < k_RiverFull)
                return Mathf.Lerp(g, k_RiverBed, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_RiverNear, k_RiverFull, z)));
            if (z <= k_RiverFarBank)
                return k_RiverBed;
            if (z < k_RiverFar)
                return Mathf.Lerp(k_RiverBed, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_RiverFarBank, k_RiverFar, z)));
            return 0f;
        }

        static Vector3 OnGround4(float x, float z, float lift = 0f) => new(x, Ch4Ground(x, z) + lift, z);

        /// <summary>
        /// The ground mesh (Ch4Ground on a 1 m grid over OzLand's whole rectangle), solid, on the camera's
        /// layer so the view never sinks below it; the Dog NavMesh is baked from its collider, and the
        /// gulfs' steep banks keep the companions out of them.
        /// </summary>
        static void BuildCh4Ground(Transform parent, string material)
        {
            const int across = OzLand.GroundEast - OzLand.GroundWest, deep = OzLand.GroundNorth - OzLand.GroundSouth;
            var vertices = new Vector3[(across + 1) * (deep + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int j = 0; j <= deep; j++)
                for (int i = 0; i <= across; i++)
                {
                    float x = OzLand.GroundWest + i, z = OzLand.GroundSouth + j;
                    vertices[j * (across + 1) + i] = OnGround4(x, z);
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
            var mesh = new Mesh { name = "Ch4_Ground", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials[material];

            // The land's edges: invisible walls west, east and south (the river stops the north).
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(parent);
            Slab("WestWall", boundary, new Vector3(OzLand.GroundWest + 1.5f, 3f, -5f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("EastWall", boundary, new Vector3(OzLand.GroundEast - 1.5f, 3f, -5f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("SouthWall", boundary, new Vector3(0f, 3f, -59f), new Vector3(140f, 10f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
        }

        /// <summary>
        /// A gulf's dressing: jagged dark rocks on its bed (not solid) and an invisible wall along each
        /// bank so nobody walks off the edge (default layer: baked into the NavMesh, so the companions
        /// stop there too). <paramref name="gapX"/> and <paramref name="gapWidth"/> leave an opening where
        /// the bridge will lie, closed by two "Gate" pieces (returned) until the tree is down.
        /// </summary>
        static GameObject[] BuildGulf(Transform parent, string name, Gulf gulf, float gapX, float gapWidth, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            root.position = Vector3.zero;        // children are placed in world units
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            // Look round two (ART-142): sharp spires on the bed and rock faces up both walls, so the gulf
            // reads as a stone chasm, not a grassy dip. Quaternius rocks (CC0), none solid: nobody can
            // reach them past the bank walls. Near the crossing (the road, the leaps, the bridge) the wall
            // rocks stay below the rim, so the way over is never in their way.
            float crossing = gapWidth > 0f ? gapX : 1f;
            GameObject Stone(Vector3 at, Vector3 scale, float tilt)
            {
                var asset = NatureArt.Model(NatureArt.Rocks[random.Next(NatureArt.Rocks.Length)]);
                if (asset == null)
                    return Box("Rock", rocks, at, scale, "Ch4_Rock", collider: false);
                // scale is in metres: the model's own size at scale 1 is measured and divided out.
                var stone = (GameObject)PrefabUtility.InstantiatePrefab(asset, rocks);
                stone.transform.SetPositionAndRotation(at, Quaternion.identity);
                stone.transform.localScale = Vector3.one;
                var size = stone.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).size;
                stone.transform.localScale = new Vector3(scale.x / Mathf.Max(0.01f, size.x), scale.y / Mathf.Max(0.01f, size.y), scale.z / Mathf.Max(0.01f, size.z));
                stone.transform.rotation = Quaternion.Euler(Range(-tilt, tilt), Range(0f, 360f), Range(-tilt, tilt));
                // The pack's desert texture reads orange; ART-142's chasm is grey stone.
                foreach (var renderer in stone.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = s_Materials[random.NextDouble() < 0.7 ? "Ch4_Cliff" : "Ch4_CliffDark"];
                foreach (var collider in stone.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(collider);
                return stone;
            }
            for (int i = 0; i < 90; i++)
            {
                float x = Range(-44f, 44f), z = gulf.Centre + Range(-gulf.BedHalf, gulf.BedHalf);
                float w = Range(0.6f, 1.3f);
                Stone(OnGround4(x, z, -0.2f), new Vector3(w, Range(1.6f, 4.2f), w * Range(0.8f, 1.2f)), 12f);
            }
            foreach (float side in new[] { -1f, 1f })
                for (float x = -46f; x <= 46f; x += Range(1.4f, 2.2f))
                {
                    bool nearCrossing = Mathf.Abs(x - crossing) < 5f;
                    float d = Range(gulf.BedHalf, gulf.HalfWidth - 0.4f);
                    float z = gulf.Centre + side * d;
                    float rim = Ch4Ground(x, gulf.Centre + side * gulf.HalfWidth);
                    var at = OnGround4(x, z, -0.3f);
                    float height = (rim - at.y) + (nearCrossing ? -0.6f : Range(-0.5f, 1.0f));
                    float w = Range(1.0f, 1.8f);
                    Stone(at, new Vector3(w, Mathf.Max(1f, height), w), 8f);
                }
            var gates = new List<GameObject>();
            var walls = new GameObject("BankWalls").transform;
            walls.SetParent(root);
            foreach (float side in new[] { -1f, 1f })
            {
                float z = gulf.Centre + side * (gulf.HalfWidth + 0.25f);
                float y = OzLand.GroundHeight(0f, z) + 1.5f;
                if (gapWidth <= 0f)
                {
                    Slab("BankWall", walls, new Vector3(0f, y, z), new Vector3(140f, 3.4f, 0.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                    continue;
                }
                float left = gapX - gapWidth / 2f, right = gapX + gapWidth / 2f;
                Slab("BankWall", walls, new Vector3((left + OzLand.GroundWest) / 2f, y, z), new Vector3(left - OzLand.GroundWest, 3.4f, 0.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                Slab("BankWall", walls, new Vector3((right + OzLand.GroundEast) / 2f, y, z), new Vector3(OzLand.GroundEast - right, 3.4f, 0.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
                var gate = Slab("Gate", walls, new Vector3(gapX, y, z), new Vector3(gapWidth + 0.2f, 3.4f, 0.5f), null, null, collider: true);
                gate.GetComponent<Renderer>().enabled = false;
                gates.Add(gate);
            }
            return gates.ToArray();
        }

        /// <summary>
        /// The broad river at the forest's end: water over the sunken bed (OzWater, not solid), an
        /// invisible wall on the near bank, and the far side's meadow with the yellow brick road running
        /// on toward the green glint (a flat plane past the land's edge, not solid).
        /// </summary>
        static void BuildRiver(Transform parent)
        {
            var river = new GameObject("River").transform;
            river.SetParent(parent);
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(river);
            water.transform.position = new Vector3(0f, k_RiverWater, (k_RiverNear + k_RiverFar) / 2f + 0.5f);
            water.transform.localScale = new Vector3(14.4f, 1f, (k_RiverFar - k_RiverNear + 1f) / 10f);
            water.GetComponent<Renderer>().sharedMaterial = s_Materials["Brook"];
            water.layer = k_IgnoreRaycastLayer;
            Slab("RiverWall", river, new Vector3(0f, OzLand.GroundHeight(0f, k_RiverNear) + 1.5f, k_RiverNear + 0.6f), new Vector3(140f, 3.4f, 0.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;

            var far = new GameObject("FarBank").transform;
            far.SetParent(river);
            var meadow = Slab("Meadow", far, new Vector3(0f, -0.05f, 120f), new Vector3(220f, 0.1f, 120f), "Ch4_FarMeadow");
            meadow.layer = k_IgnoreRaycastLayer;
            var road = Slab("FarRoad", far, new Vector3(0f, 0.02f, 110f), new Vector3(3.2f, 0.04f, 100f), "YellowBrick");
            road.layer = k_IgnoreRaycastLayer;
            // The shared forest's Tripo trees (ForestPlanting.cs), not the pack's low-poly ones: those were another set
            // and switched to billboards with a hard cut (the Chapter 3 session's forest pass, 2026-10-30). Out of reach
            // over the river, so off the NavMesh like the rest of the far bank.
            var random = new System.Random(77);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var farRoad = new[] { new Vector2(0f, 60f), new Vector2(0f, 160f) };
            var trees = new Forest(far, 77, Ch4Ground, new[] { farRoad }, p => Mathf.Abs(p.x) < 3.5f);
            for (int i = 0; i < 26; i++)
            {
                float x = Range(-45f, 45f);
                if (Mathf.Abs(x) < 3.5f) x += 8f * Mathf.Sign(x == 0f ? 1f : x);
                var tree = trees.Tree(new Vector3(x, 0f, Range(66f, 130f)), Range(1.1f, 1.4f));
                if (tree != null)
                    foreach (var child in tree.GetComponentsInChildren<Transform>())
                        child.gameObject.layer = k_IgnoreRaycastLayer;
            }
        }

        /// <summary>
        /// The Emerald City far beyond the river: a cluster of tall glowing green blocks on the horizon
        /// (emissive; the director pulses them when the friends first see it). Chapter 4's own copy of what
        /// Chapter 3 used to build (the sighting moved here, the user, 2026-10-29). Not solid, no shadows.
        /// </summary>
        static List<Renderer> BuildFarEmeraldCity(Transform parent, Vector3 at)
        {
            var city = new GameObject("EmeraldCityFar").transform;
            city.SetParent(parent);
            city.position = at;
            var renderers = new List<Renderer>();
            foreach (var (dx, dz, w, h) in new[] { (0f, 0f, 3.2f, 13f), (-4.5f, 2f, 2.6f, 8f), (5f, -1f, 2.8f, 9f), (-9f, -2f, 2.2f, 6f), (9.5f, 2.5f, 2.4f, 7f), (2f, 5f, 2f, 5f) })
            {
                var tower = Slab("Tower", city, new Vector3(dx, h / 2f, dz), new Vector3(w, h, w), "Ch4_Emerald");
                tower.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderers.Add(tower.GetComponent<Renderer>());
                var spire = Slab("Spire", city, new Vector3(dx, h + 1.2f, dz), new Vector3(w * 0.4f, 2.4f, w * 0.4f), "Ch4_Emerald");
                spire.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderers.Add(spire.GetComponent<Renderer>());
            }
            return renderers;
        }

        // ---------------------------------------------------------------- Figures (boxes until Tripo)

        const string k_LionFolder = "Assets/_Project/Art/Characters/CowardlyLion";
        const string k_KalidahFolder = "Assets/_Project/Art/Characters/Kalidah";

        /// <summary>
        /// A Tripo beast under <paramref name="under"/>: SK_<name>.fbx (rigged, once it comes; its Animator
        /// is kept, with no controller until its clips do) or else the static SM_<name>.fbx, head along +z,
        /// origin at the middle of its underside, at its own size; T_<name>_BaseColor on a material of
        /// Chapter 4's own. Its colliders are removed: the figure's capsule is the solid. Null when
        /// neither file is in, so the caller builds boxes. <paramref name="size"/> is its measured size.
        /// </summary>
        static GameObject Ch4Model(Transform under, string folder, string name, out Vector3 size) => Ch4Model(under, folder, name, out size, out _);

        static GameObject Ch4Model(Transform under, string folder, string name, out Vector3 size, out Animator animator)
        {
            size = Vector3.zero;
            animator = null;
            var rigged = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/SK_{name}.fbx");
            var asset = rigged != null ? rigged : AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/SM_{name}.fbx");
            if (asset == null)
                return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, asset.transform.localRotation);
            // The rigged one walks (Tripo's quadruped Walk preset): a controller of Chapter 4's own with
            // that one looping state; BeastGait sets its rate from how fast the figure moves.
            var controller = rigged != null ? BeastController(folder, name) : null;
            float lift = 0f;
            if (controller != null)
            {
                // Not `??`: a missing component is Unity's fake null, which `??` takes for an object.
                if (!model.TryGetComponent(out animator))
                    animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                lift = StandOnWalk(model, controller.animationClips.FirstOrDefault());
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{name}_BaseColor.png");
            Material material = null;
            if (texture != null)
            {
                material = Mat("Ch4_" + name, Color.white);
                material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Smoothness", 0.15f);
                EditorUtility.SetDirty(material);
            }
            var renderers = model.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
                if (material != null)
                    renderer.sharedMaterial = material;
            foreach (var collider in model.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            if (renderers.Length > 0)
            {
                // Measured unturned at the origin (the figure's root may already face elsewhere), then put back.
                var parent = model.transform.parent;
                model.transform.SetParent(null, false);
                model.transform.SetPositionAndRotation(Vector3.zero, asset.transform.localRotation);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                    bounds.Encapsulate(renderer.bounds);
                size = bounds.size;
                model.transform.SetParent(parent, false);
                model.transform.SetLocalPositionAndRotation(Vector3.zero, asset.transform.localRotation);
            }
            model.transform.localPosition = Vector3.up * lift;
            return model;
        }

        /// <summary>
        /// Chapter 4's controller for a Tripo beast (Art/Graybox/Ch4_<name>.controller): one state playing
        /// Animations/A_<name>_Walk.fbx, set to loop in its importer. Null when the clip is not in.
        /// </summary>
        static UnityEditor.Animations.AnimatorController BeastController(string folder, string name)
        {
            string clipPath = $"{folder}/Animations/A_{name}_Walk.fbx";
            if (AssetImporter.GetAtPath(clipPath) is ModelImporter importer)
            {
                var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
                if (clips.Length > 0 && clips.Any(c => !c.loopTime))
                {
                    foreach (var c in clips)
                        c.loopTime = true;
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
            var source = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (source == null)
                return null;
            var clip = WithoutScaleCurves(source, $"Assets/_Project/Art/Graybox/Ch4_{name}_Walk.anim");
            string path = $"Assets/_Project/Art/Graybox/Ch4_{name}.controller";
            // Kept, not recreated, so its GUID (and every scene's reference to it) stays put across builds.
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path)
                ?? UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var state = machine.states.Select(c => c.state).FirstOrDefault(st => st.name == "Walk") ?? machine.AddState("Walk");
            state.motion = clip;
            machine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>
        /// A copy of a Tripo beast clip saved at <paramref name="path"/> with every scale curve left out (the
        /// user, 2026-10-28: the Lion walked smaller than Dorothy). Tripo's quadruped preset was made on the
        /// 1 m model and keys every bone's scale at 1, but our SK_ model's root bone carries its real size
        /// (x2.36 for the Lion), so playing the clip shrank him to 0.83 m. Rotations and positions are kept.
        /// Rewritten in place each build, so its GUID (and the controller's reference) stays.
        /// </summary>
        static AnimationClip WithoutScaleCurves(AnimationClip source, string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = source.frameRate;
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
                if (!binding.propertyName.StartsWith("m_LocalScale"))
                    AnimationUtility.SetEditorCurve(clip, binding, AnimationUtility.GetEditorCurve(source, binding));
            var settings = AnimationUtility.GetAnimationClipSettings(source);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Lifts a rigged beast so its feet are on the ground while it walks: the clip is sampled across a
        /// cycle with the model unturned at the origin, the skin's lowest point averaged, and the model's
        /// local height to give it returned (Tripo's walk carries the legs lower than the bind pose: the Lion
        /// sank 0.08-0.13 m, the Kalidah 0.23 m). The pose is put back to the clip's first frame.
        /// </summary>
        static float StandOnWalk(GameObject model, AnimationClip clip)
        {
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (clip == null || skins.Length == 0)
                return 0f;
            var parent = model.transform.parent;
            var local = model.transform.localRotation;
            model.transform.SetParent(null, false);
            model.transform.SetPositionAndRotation(Vector3.zero, local);
            var baked = new Mesh();
            float sum = 0f;
            const int samples = 8;
            for (int i = 0; i < samples; i++)
            {
                clip.SampleAnimation(model, clip.length * i / samples);
                float lowest = float.MaxValue;
                foreach (var skin in skins)
                {
                    skin.BakeMesh(baked, false);
                    foreach (var v in baked.vertices)
                        lowest = Mathf.Min(lowest, (skin.transform.position + skin.transform.rotation * v).y);
                }
                sum += lowest;
            }
            Object.DestroyImmediate(baked);
            clip.SampleAnimation(model, 0f);
            model.transform.SetParent(parent, false);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, local);
            return -(sum / samples);
        }

        /// <summary>The rig's head bone: the first bone named "head" (not its end or top marker).</summary>
        static Transform HeadBone(GameObject model) => model.GetComponentsInChildren<Transform>()
            .FirstOrDefault(t => t.name.ToLowerInvariant().Contains("head") && !t.name.ToLowerInvariant().Contains("end") && !t.name.ToLowerInvariant().Contains("top"));

        struct LionParts
        {
            public Transform Visual, Head, Saddle, Nose;
            public Renderer HeadRenderer, BodyRenderer;
        }

        /// <summary>
        /// The Cowardly Lion as the plainest stand-in (ART-140 brings the model): a long tawny box for the
        /// body, a darker box for the mane, a box head; as big as a small horse (book VI). Pivot at his
        /// feet; solid (capsule along his length, kinematic), a Dog-type NavMesh agent and follower that
        /// stay off until he joins, on the ignored layer. The saddle marker on his back is where riders
        /// sit; the nose marker is what Dorothy slaps.
        /// </summary>
        static Transform LionFigure(Transform parent, Vector3 feet, float yaw, out LionParts parts)
        {
            var root = new GameObject("Lion") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.center = new Vector3(0f, 0.95f, 0.1f);
            capsule.radius = 0.55f;
            capsule.height = 2.6f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();
            agent.radius = 0.55f;
            agent.height = 1.9f;
            agent.speed = 3.0f;
            agent.acceleration = 14f;
            agent.angularSpeed = 300f;
            agent.stoppingDistance = 2.4f;
            agent.enabled = false;
            var follower = root.AddComponent<CompanionFollower>();
            SetFloat(follower, "m_FollowDistance", 4.4f);
            SetFloat(follower, "m_CatchUpDistance", 9f);
            SetFloat(follower, "m_WalkSpeed", 3.0f);
            SetFloat(follower, "m_RunSpeed", 5.5f);
            follower.enabled = false;

            // SM_CowardlyLion: the placeholder the Tripo lion (ART-140) replaces; sizes in docs/chapters/ch4_cowardly_lion.md.
            var visual = new GameObject("SM_CowardlyLion").transform;
            visual.SetParent(root.transform, false);
            var head = new GameObject("Head").transform;
            head.SetParent(visual, false);
            // The Tripo lion (ART-140) when it is in, else the boxes. Its markers sit at shares of its
            // measured size: the head marker turns nothing on the static mesh (only the nose marker with
            // it) until the rigged SK_ version brings a head bone.
            var model = Ch4Model(visual, k_LionFolder, "CowardlyLion", out var size, out var animator);
            if (model != null)
            {
                var renderer = model.GetComponentInChildren<Renderer>();
                head.localPosition = new Vector3(0f, size.y * 0.74f, size.z * 0.34f);
                if (animator != null)
                {
                    // Rigged: the head pivot sits on the head bone and its turns are laid onto it.
                    var bone = HeadBone(model);
                    if (bone != null)
                        head.position = bone.position;
                    root.AddComponent<BeastGait>().Configure(animator, 2.0f, head, bone);
                }
                parts = new LionParts { Visual = visual, Head = head, HeadRenderer = renderer, BodyRenderer = renderer };
                parts.Saddle = Marker("Saddle", visual, Vector3.zero);
                parts.Saddle.localPosition = new Vector3(0f, size.y * 0.6f, -size.z * 0.12f);
                parts.Nose = Marker("Nose", head, Vector3.zero);
                parts.Nose.localPosition = new Vector3(0f, -size.y * 0.08f, size.z * 0.15f);
            }
            else
            {
                var body = Slab("Body", visual, new Vector3(0f, 0.95f, -0.2f), new Vector3(0.9f, 0.9f, 1.9f), "Ch4_LionFur");
                Slab("Mane", visual, new Vector3(0f, 1.3f, 0.75f), new Vector3(1.1f, 1.0f, 0.5f), "Ch4_Mane");
                head.localPosition = new Vector3(0f, 1.45f, 1.0f);
                var face = Slab("Face", head, new Vector3(0f, 0f, 0.2f), new Vector3(0.62f, 0.62f, 0.6f), "Ch4_LionFur");
                parts = new LionParts
                {
                    Visual = visual,
                    Head = head,
                    Saddle = Marker("Saddle", visual, Vector3.zero),
                    Nose = Marker("Nose", head, Vector3.zero),
                    HeadRenderer = face.GetComponent<Renderer>(),
                    BodyRenderer = body.GetComponent<Renderer>(),
                };
                parts.Saddle.localPosition = new Vector3(0f, 1.4f, -0.1f);
                parts.Nose.localPosition = new Vector3(0f, -0.05f, 0.55f);
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }

        /// <summary>
        /// The Tin Woodman as a box body and a box head (Chapter 3's jointed stand-in is not reused: the
        /// user's rule is the plainest boxes until ART-134 arrives). Pivot at his feet; solid (capsule,
        /// kinematic); Dog-type agent and follower on from the start; ignored layer.
        /// </summary>
        static Transform TinBoxFigure(Transform parent, Vector3 feet, float yaw, out Renderer bodyRenderer)
        {
            var root = new GameObject("TinWoodman") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.radius = 0.32f;
            capsule.height = 1.8f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();
            agent.radius = 0.32f;
            agent.height = 1.8f;
            agent.speed = 2.2f;
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 1.8f;
            var follower = root.AddComponent<CompanionFollower>();
            SetFloat(follower, "m_FollowDistance", 3.6f);
            SetFloat(follower, "m_CatchUpDistance", 8f);
            SetFloat(follower, "m_WalkSpeed", 2.2f);
            SetFloat(follower, "m_RunSpeed", 4.2f);
            // The Tripo model when it is in (OzProps.TinWoodmanModel, shared with Chapter 3), else two boxes.
            var model = TinWoodmanModel(root.transform);
            if (model != null)
            {
                bodyRenderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
                TinAxe(model.GetComponent<Animator>());
            }
            else
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                var body = Slab("Body", visual, new Vector3(0f, 0.8f, 0f), new Vector3(0.5f, 1.2f, 0.3f), "Ch4_Tin");
                Slab("Head", visual, new Vector3(0f, 1.62f, 0f), new Vector3(0.32f, 0.34f, 0.32f), "Ch4_TinDark");
                bodyRenderer = body.GetComponent<Renderer>();
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }

        const string k_TinAxePath = "Assets/_Project/Art/Props/SM_TinAxe.fbx";

        /// <summary>
        /// His axe in his right fist: the Tripo SM_TinAxe (0.9 m, haft foot at its origin, haft up +y,
        /// blades along ±x) when it is in, else a haft and a head of boxes. Held a third of the way up
        /// the haft, the head below the fist, a blade facing forward, in Chapter 3's grip frame (hand
        /// bone turned 180° about z: the haft runs down its -y, forward is its +z). Not solid.
        /// </summary>
        static void TinAxe(Animator animator)
        {
            var hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
                return;
            var grip = BoneMount("AxeGrip", hand, hand.position, hand.rotation * Quaternion.Euler(0f, 0f, 180f));
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(k_TinAxePath);
            Transform axe;
            if (asset != null)
            {
                axe = ((GameObject)PrefabUtility.InstantiatePrefab(asset, grip)).transform;
                axe.name = "SM_TinAxe";
                // The model's +y onto the grip's -y and its +x (a blade) onto the grip's +z; foot 0.3 m above the fist.
                // The fist is about 8 cm down the fingers from the hand bone.
                axe.SetLocalPositionAndRotation(new Vector3(0f, 0.22f, 0f), Quaternion.LookRotation(Vector3.right, Vector3.down));
                axe.localScale = Vector3.one;
                // The FBX's own material comes in without its texture: Chapter 4's carries T_TinAxe_BaseColor.
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Props/T_TinAxe_BaseColor.png");
                if (texture != null)
                {
                    var material = Mat("Ch4_TinAxe", Color.white);
                    material.SetTexture("_BaseMap", texture);
                    EditorUtility.SetDirty(material);
                    foreach (var renderer in axe.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = material;
                }
            }
            else
            {
                axe = new GameObject("SM_TinAxe").transform;
                axe.SetParent(grip, false);
                Cyl("Haft", axe, new Vector3(0f, -0.23f, 0f), 0.025f, 0.9f, "Ch4_Bark");
                Slab("AxeHead", axe, new Vector3(0f, -0.6f, 0.07f), new Vector3(0.05f, 0.2f, 0.26f), "Ch4_TinDark");
            }
            foreach (var t in axe.GetComponentsInChildren<Transform>())
            {
                t.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var c in t.GetComponents<Collider>())
                    Object.DestroyImmediate(c);
            }
        }

        /// <summary>
        /// A Kalidah (book VII: "bodies like bears and heads like tigers") as a dark bear-box body and an
        /// orange box head; ART-141 brings the design. Pivot at its feet; solid (capsule along its length,
        /// kinematic, no agent: the director moves it); ignored layer; starts inactive, hidden in the trees.
        /// </summary>
        static Transform KalidahFigure(Transform parent, string name, Vector3 feet, float yaw)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.center = new Vector3(0f, 0.8f, 0f);
            capsule.radius = 0.5f;
            capsule.height = 2.4f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            // SM_Kalidah: the placeholder the Tripo Kalidah (ART-141) replaces; sizes in docs/chapters/ch4_cowardly_lion.md.
            var visual = new GameObject("SM_Kalidah").transform;
            visual.SetParent(root.transform, false);
            var model = Ch4Model(visual, k_KalidahFolder, "Kalidah", out _, out var animator);
            if (animator != null)
                root.AddComponent<BeastGait>().Configure(animator, 2.0f, null, null);
            if (model == null)     // the Tripo Kalidah (ART-141), else boxes
            {
                Slab("Body", visual, new Vector3(0f, 0.85f, -0.15f), new Vector3(1.0f, 1.0f, 1.8f), "Ch4_KalidahFur");
                Slab("Head", visual, new Vector3(0f, 1.3f, 0.95f), new Vector3(0.6f, 0.55f, 0.6f), "Ch4_KalidahHead");
            }
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            root.SetActive(false);
            return root.transform;
        }

        // ---------------------------------------------------------------- The bridge tree

        struct BridgeParts
        {
            public Transform Tree;
            public Collider TrunkCollider;
            public GameObject Deck;
            public Transform SouthEnd, NorthEnd;
            public Interactable ChopTree, ChopRoot;
            public Transform ChopStand, PushStand, RootStand;
        }

        /// <summary>
        /// "A great tree, standing close to the ditch" (book VII), <paramref name="length"/> m tall on the
        /// gulf's south bank: a solid trunk (capsule, kinematic root so the director can tip it) with its
        /// crown split to either side so the walkway between is clear once it lies across. The deck it
        /// becomes (a flat walking box on top of the lying trunk, ramps at both ends, invisible rails along
        /// both sides, all solid on the default layer) is built lying in place and kept inactive until the
        /// tree is down; nothing here is in the NavMesh bake (ignored layer, or inactive), the companions
        /// are walked across by the director.
        /// </summary>
        static BridgeParts BuildBridgeTree(Transform parent, Vector3 baseAt, float length, Gulf gulf, UnityEngine.Localization.LocalizedString chopPrompt, UnityEngine.Localization.LocalizedString rootPrompt)
        {
            var ground = OnGround4(baseAt.x, baseAt.z);
            var tree = new GameObject("BridgeTree") { layer = k_IgnoreRaycastLayer };
            tree.transform.SetParent(parent);
            tree.transform.position = ground;
            tree.AddComponent<Rigidbody>().isKinematic = true;
            const float radius = 0.5f;
            var trunk = Cyl("Trunk", tree.transform, new Vector3(0f, length / 2f, 0f), radius, length, "Ch4_Bark");
            var capsule = tree.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, length / 2f, 0f);
            capsule.radius = radius + 0.1f;
            capsule.height = length + 0.2f;
            // Roots at the foot, a notch where he chops (south side), the crown split left and right up top.
            foreach (float a in new[] { 20f, 110f, 200f, 290f })
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Cyl("Root", tree.transform, dir * 0.55f + Vector3.up * 0.15f, 0.14f, 0.9f, "Ch4_Bark", new Vector3(75f, a, 0f));
            }
            Slab("Notch", tree.transform, new Vector3(0f, 1.0f, -radius * 0.75f), new Vector3(0.7f, 0.34f, 0.3f), "Ch3_HeartWood");
            foreach (var (dx, dy, d) in new[] { (1.6f, length - 1.8f, 3.2f), (-1.5f, length - 1.4f, 2.9f), (1.9f, length - 0.2f, 2.4f), (-1.8f, length + 0.3f, 2.2f) })
                Ball("Crown", tree.transform, new Vector3(dx, dy, 0f), d, "Ch4_Leaves");
            foreach (var child in tree.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // The deck, lying where the trunk will: its top a little above the lying trunk's top (the
            // trunk's axis ends up 0.45 m above the bank, see Ch4Director.TreeFalls).
            float deckTop = ground.y + 0.45f + radius + 0.08f;
            var deck = new GameObject("BridgeDeck");
            deck.transform.SetParent(parent);
            deck.transform.position = Vector3.zero;     // its pieces are placed in world units
            float z0 = ground.z, z1 = ground.z + length;
            Slab("Walk", deck.transform, new Vector3(ground.x, deckTop - 0.06f, (z0 + z1) / 2f), new Vector3(1.3f, 0.12f, length), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            void Ramp(string name, float zStart, float hStart, float zEnd, float hEnd)
            {
                float dz = zEnd - zStart, dh = hEnd - hStart;
                float run = Mathf.Sqrt(dz * dz + dh * dh);
                var ramp = Slab(name, deck.transform, new Vector3(ground.x, (hStart + hEnd) / 2f - 0.06f, (zStart + zEnd) / 2f), new Vector3(1.3f, 0.12f, run + 0.15f), null, new Vector3(-Mathf.Atan2(dh, dz) * Mathf.Rad2Deg, 0f, 0f), collider: true);
                ramp.GetComponent<Renderer>().enabled = false;
            }
            float southGround = Ch4Ground(ground.x, z0 - 2.4f), northGround = Ch4Ground(ground.x, z1 + 2.4f);
            Ramp("RampSouth", z0 - 2.4f, southGround, z0 + 0.05f, deckTop);
            Ramp("RampNorth", z1 - 0.05f, deckTop, z1 + 2.4f, northGround);
            foreach (float side in new[] { -1f, 1f })
                Slab("Rail", deck.transform, new Vector3(ground.x + side * 0.85f, deckTop + 0.6f, (z0 + z1) / 2f), new Vector3(0.2f, 1.4f, length + 5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            deck.SetActive(false);

            var parts = new BridgeParts { Tree = tree.transform, TrunkCollider = capsule, Deck = deck };
            parts.SouthEnd = Marker("BridgeSouth", parent, OnGround4(ground.x, z0 - 2.6f));
            parts.NorthEnd = Marker("BridgeNorth", parent, OnGround4(ground.x, z1 + 2.6f));
            parts.ChopStand = Marker("ChopStand", parent, OnGround4(ground.x - 1.5f, z0 - 1.2f));
            parts.ChopStand.LookAt(new Vector3(ground.x, parts.ChopStand.position.y, ground.z));
            parts.PushStand = Marker("PushStand", parent, OnGround4(ground.x, z0 - 1.6f));
            parts.PushStand.LookAt(new Vector3(ground.x, parts.PushStand.position.y, ground.z));
            parts.RootStand = Marker("RootStand", parent, OnGround4(ground.x + 1.6f, gulf.Centre + gulf.HalfWidth + 2.2f));
            parts.ChopTree = Spot("ChopTree", parent, ground + new Vector3(0f, 1.2f, -1.6f), chopPrompt, 3.2f, trunk.GetComponent<Renderer>());
            parts.ChopRoot = Spot("ChopRoot", parent, OnGround4(ground.x, gulf.Centre + gulf.HalfWidth + 3.6f, 1.0f), rootPrompt, 2.6f, trunk.GetComponent<Renderer>());
            return parts;
        }

        // ---------------------------------------------------------------- Dead branches and the forest

        static readonly string[] k_DeadLeafColours = { "Ch4_DeadLeaf", "Ch4_DeadLeafRed", "Ch4_DeadLeafGold" };

        /// <summary>
        /// "Covered by dried branches and dead leaves" (book VI): thin sticks and dry leaves in drifts along both
        /// verges, never on the bricks themselves (the user, 2026-10-28: nothing may lie on the yellow brick
        /// road; the build's RoadClearance used to move or delete hundreds of them). Not solid.
        /// </summary>
        static void BuildDeadBranches(Transform parent, Vector2[] road, int count, int seed)
        {
            var root = new GameObject("DeadBranches") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                int k = random.Next(2, road.Length - 2);
                var at = road[k];
                var along = (road[k + 1] - road[k - 1]).normalized;
                var side = new Vector2(along.y, -along.x) * (random.NextDouble() < 0.5 ? -1f : 1f);
                // Off the bricks (half width 1.6) and their 0.5 m margin, with room for the drift's own spread.
                var spot = at + side * Range(2.9f, 4.2f);
                float x = spot.x, z = spot.y;
                // Look round two (ART-142, panel 1): the bricks read as leaf-strewn, so fewer and thinner
                // sticks, and a drift of dry leaves in three autumn colours around each spot.
                if (random.NextDouble() < 0.5)
                {
                    var stick = Cyl("Branch", root.transform, Vector3.zero, Range(0.02f, 0.04f), Range(0.4f, 1.3f), "Ch4_DeadWood", new Vector3(90f, Range(0f, 360f), 0f));
                    stick.transform.position = OnGround4(x, z, 0.08f);
                    stick.layer = k_IgnoreRaycastLayer;
                }
                int leaves = random.Next(4, 9);
                for (int l = 0; l < leaves; l++)
                {
                    string colour = k_DeadLeafColours[random.Next(k_DeadLeafColours.Length)];
                    var leaf = Slab("Leaf", root.transform, OnGround4(x + Range(-0.7f, 0.7f), z + Range(-0.6f, 0.6f), 0.065f + Range(0f, 0.01f)), new Vector3(Range(0.1f, 0.18f), 0.008f, Range(0.07f, 0.12f)), colour, new Vector3(Range(-6f, 6f), Range(0f, 360f), Range(-6f, 6f)));
                    leaf.layer = k_IgnoreRaycastLayer;
                }
            }
        }

        /// <summary>
        /// Look round two (ART-142, panels 1 and 2): the road's verges dressed like a garden edge, flower
        /// clumps and ferns (walked through) and a few small boulders (solid, kept 3 m or more off the
        /// road's line so they never narrow it). Nothing within <paramref name="keepClear"/>'s spots.
        /// </summary>
        static void BuildRoadsideDressing(Transform parent, Vector2[][] roads, System.Func<Vector2, bool> keepClear, int seed)
        {
            var root = new GameObject("Roadside").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            GameObject Place(string model, Vector2 at, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
                go.transform.SetPositionAndRotation(OnGround4(at.x, at.y), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                return go;
            }
            foreach (var road in roads)
                for (int i = 1; i < road.Length; i++)
                {
                    var a = road[i - 1];
                    var along = road[i] - a;
                    float length = along.magnitude;
                    if (length < 0.01f)
                        continue;
                    var dir = along / length;
                    var side = new Vector2(dir.y, -dir.x);
                    for (float s = 0f; s < length; s += Range(0.6f, 1.4f))
                    {
                        float sign = random.NextDouble() < 0.5 ? -1f : 1f;
                        double kind = random.NextDouble();
                        float off = kind < 0.08 ? Range(3.2f, 4.4f) : Range(2.0f, 4.0f);
                        var at = a + dir * s + side * sign * off;
                        if (keepClear(at) || roads.Any(r => OzLand.DistanceToPolyline(at, r, out _) < off - 0.2f))
                            continue;
                        if (kind < 0.08)
                        {
                            // Solid: the pack's rocks carry their own MeshCollider.
                            var rock = Place(NatureArt.Rocks[random.Next(NatureArt.Rocks.Length)], at, Range(0.35f, 0.6f));
                            if (rock != null)
                                foreach (var renderer in rock.GetComponentsInChildren<Renderer>())
                                    renderer.sharedMaterial = s_Materials["Ch4_MossyRock"];
                        }
                        else if (kind < 0.55)
                            Place(NatureArt.Flowers[random.Next(NatureArt.Flowers.Length)], at, Range(0.12f, 0.2f));      // 0.25-0.4 m tall (were twice that: the user, 2026-10-30)
                        else
                            Place(NatureArt.Weeds[random.Next(NatureArt.Weeds.Length)], at, Range(0.6f, 1.1f));
                    }
                }
        }

        /// <summary>
        /// The deep forest: the shared Forest (ForestPlanting.cs) on a jittered grid, closer and bigger than Chapter
        /// 3's, none where <paramref name="bare"/> says so (roads, gulfs, the bridge tree, the start),
        /// thinning past <paramref name="thinFrom"/> and gone 8 m later; bushes (solid), ferns and flowers
        /// (walked through) and rocks (solid) below. Every trunk is a solid capsule.
        /// </summary>
        static void BuildDeepForest(Transform parent, System.Func<Vector3, bool> bare, float southEdge, float thinFrom, Vector2[] nearRoad, int seed)
        {
            var root = new GameObject("Plants").transform;
            root.SetParent(parent);
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            float Range(float min, float max) => min + (max - min) * R();
            string Pick(string[] names) => names[random.Next(names.Length)];

            // The shared forest (ForestPlanting.cs, the commander's forest pass, 2026-10-29): Tripo trees mixed by
            // depth, random size and turn, three crown tints, clumps and glades, ferns, bushes, saplings and stones
            // below, nothing within 0.5 m of the road's bricks. Chapter 4's land and its bare places as before.
            var forest = new Forest(root, seed, Ch4Ground, new[] { nearRoad }, bare);
            const float spacing = 4.0f;
            for (float z = southEdge; z <= thinFrom + 8f; z += spacing)
                for (float x = -56f; x <= 56f; x += spacing)
                {
                    var p = new Vector3(x + Range(-1.5f, 1.5f), 0f, z + Range(-1.5f, 1.5f));
                    if (bare(p))
                        continue;
                    if (p.z > thinFrom && R() < Mathf.InverseLerp(thinFrom, thinFrom + 8f, p.z) + 0.3f)
                        continue;
                    // South of the second gulf the crowns close over (the commander, 2026-10-29: the dark woods
                    // as in the book); from the bridge on they open out towards the river.
                    bool dark = p.z < k_Gulf2.Centre - k_Gulf2.HalfWidth;
                    if (R() < (dark ? 0.18f : 0.4f) * (1f - forest.Thicket(p)))
                        continue;
                    // Closer and bigger than chapter 3's: the deep forest; taller still in the dark part.
                    forest.Tree(p, dark ? 1.5f : 1.3f);
                }
            forest.Understorey(new Vector2(-56f, southEdge), new Vector2(56f, thinFrom + 4f), 1500, p => p.z > thinFrom + 4f);
            Debug.Log(forest.Report("Ch4"));

            // No trunks stand within a few metres of the gulfs, so the sun came down on those strips in full and they
            // shone out of the dark woods (the user's playtest, 2026-10-30). Crowns leaning over from both banks:
            // shadow-only discs high up, with gaps, so the strips are dappled like the rest. No collider, no renderer seen.
            var shade = new GameObject("GulfCanopyShade").transform;
            shade.SetParent(root);
            var shadeMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var shadeMaterial = s_Materials["Ch4_Leaves"];
            foreach (var (from, to) in new[] { (k_Gulf1.Centre - k_Gulf1.HalfWidth - 2.6f, k_Gulf1.Centre + k_Gulf1.HalfWidth + 2.6f),
                                               (k_Gulf2.Centre - k_Gulf2.HalfWidth - 2.6f, k_Gulf2.Centre - k_Gulf2.HalfWidth + 1f) })
                for (float z = from; z <= to; z += 3.2f)
                    for (float x = -56f; x <= 56f; x += 3.2f)
                    {
                        if (R() < 0.3f)
                            continue;       // a gap: a sun fleck
                        var crown = new GameObject("Crown");
                        crown.transform.SetParent(shade);
                        float y = Ch4Ground(x, z) + Range(11f, 15f);
                        crown.transform.SetPositionAndRotation(new Vector3(x + Range(-1.2f, 1.2f), y, z + Range(-1.2f, 1.2f)), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                        crown.transform.localScale = new Vector3(Range(3.5f, 5f), Range(1f, 1.6f), Range(3.5f, 5f));
                        crown.AddComponent<MeshFilter>().sharedMesh = shadeMesh;
                        var renderer = crown.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = shadeMaterial;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                        renderer.receiveShadows = false;
                    }

            GameObject Place(string model, Transform under, Vector3 p, float scale)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
                go.transform.SetPositionAndRotation(OnGround4(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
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
                    var p = new Vector3(Mathf.Cos(angle) * distance, 0f, -8f + Mathf.Sin(angle) * distance);
                    if (!bare(p) && p.z < thinFrom + 4f && p.z > southEdge)
                        return p;
                }
                return new Vector3(radius, 0f, -radius);
            }
            var bushes = new GameObject("Bushes").transform;
            bushes.SetParent(root);
            for (int i = 0; i < 40; i++)
            {
                var bush = Place(NatureArt.Bush, bushes, InForest(48f), Range(0.3f, 0.55f));
                if (bush != null)
                    AddBoundsCapsule(bush, 0.8f);
            }
            var weeds = new GameObject("Ferns").transform;
            weeds.SetParent(root);
            for (int i = 0; i < 110; i++)
                Place(Pick(NatureArt.Weeds), weeds, InForest(50f), Range(0.5f, 1.0f));
            var flowers = new GameObject("Flowers").transform;
            flowers.SetParent(root);
            for (int i = 0; i < 14; i++)
                Place(Pick(NatureArt.Flowers), flowers, InForest(46f), Range(0.14f, 0.22f));
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(root);
            for (int i = 0; i < 16; i++)
            {
                var rock = Place(Pick(NatureArt.Rocks), rocks, InForest(46f), Range(0.5f, 1.1f));
                if (rock != null)       // round two: grey-green, not the pack's desert orange
                    foreach (var renderer in rock.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = s_Materials["Ch4_MossyRock"];
            }
        }
    }
}
