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

        /// <summary>A gulf across the road, bending away either side of it (GulfShift): full depth over BedHalf, banks out to HalfWidth.
        /// As good as bottomless (the user, 2026-11-02: 「万丈深渊」): the cut goes far below where the walls have faded to black.</summary>
        struct Gulf
        {
            public float Centre, HalfWidth, BedHalf, Depth;
        }

        static readonly Gulf k_Gulf1 = new() { Centre = -10f, HalfWidth = 3.5f, BedHalf = 2.7f, Depth = 26f };
        static readonly Gulf k_Gulf2 = new() { Centre = 18f, HalfWidth = 5f, BedHalf = 4.2f, Depth = 26f };
        /// <summary>The river bed's height; the water stands a little above it.</summary>
        const float k_RiverBed = -2.6f;
        const float k_RiverWater = -1.7f;
        const float k_RiverNear = 44f, k_RiverFull = 47f, k_RiverFarBank = 57f, k_RiverFar = 60f;

        static float GulfDip(Gulf gulf, float x, float z)
        {
            float keeps = GulfKeeps(x), narrow = GulfNarrows(x);
            float distance = Mathf.Abs(z - gulf.Centre - GulfShift(x));
            if (keeps <= 0f || distance >= gulf.HalfWidth * narrow)
                return 0f;
            return keeps * gulf.Depth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gulf.BedHalf * narrow, gulf.HalfWidth * narrow, distance)));
        }

        /// <summary>
        /// Chapter 4's ground: OzLand's meadow (so the roads, bent at load onto OzLand, still fit where
        /// there is no gulf) with the two gulfs cut out of it and the land running down into the river at
        /// the north. Everything in the chapter stands on this, not on OzLand.
        /// </summary>
        static float Ch4Ground(float x, float z)
        {
            float g = OzLand.GroundHeight(x, z) - GulfDip(k_Gulf1, x, z) - GulfDip(k_Gulf2, x, z);
            if (z <= k_RiverNear)
                return g;
            if (z < k_RiverFull)
                return Mathf.Lerp(g, k_RiverBed, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_RiverNear, k_RiverFull, z)));
            // The far waterline wanders towards the river, so it is no ruled line.
            float bank = z + 2.5f * Mathf.PerlinNoise(x * 0.045f + 11f, 3.1f);
            if (bank <= k_RiverFarBank)
                return k_RiverBed;
            if (bank < k_RiverFar)
                return Mathf.Lerp(k_RiverBed, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_RiverFarBank, k_RiverFar, bank)));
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
            // The cells that fall into a gulf are a mesh of their own, solid but not drawn: the rock walls (Ch4Landscape) are what is
            // seen there, and these long streaked faces showed through them.
            var triangles = new List<int>(across * deep * 6);
            var cut = new List<int>();
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, c = a + across + 1;
                    float x = OzLand.GroundWest + i, z = OzLand.GroundSouth + j;
                    bool falls = GulfDip(k_Gulf1, x, z) + GulfDip(k_Gulf1, x + 1f, z) + GulfDip(k_Gulf1, x, z + 1f) + GulfDip(k_Gulf1, x + 1f, z + 1f)
                        + GulfDip(k_Gulf2, x, z) + GulfDip(k_Gulf2, x + 1f, z) + GulfDip(k_Gulf2, x, z + 1f) + GulfDip(k_Gulf2, x + 1f, z + 1f) > 0.2f;
                    (falls ? cut : triangles).AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ch4_Ground", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vertices, uv = uvs, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
            var cutMesh = new Mesh { name = "Ch4_GroundCut", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vertices, triangles = cut.ToArray() };
            cutMesh.RecalculateBounds();
            var cutSolid = new GameObject("GroundGulfCut", typeof(MeshCollider));
            cutSolid.transform.SetParent(parent);
            cutSolid.layer = k_HouseLayer;
            cutSolid.GetComponent<MeshCollider>().sharedMesh = cutMesh;

            // The land's edges: invisible walls west, east and south (the river stops the north).
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(parent);
            Slab("WestWall", boundary, new Vector3(OzLand.GroundWest + 1.5f, 3f, -5f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("EastWall", boundary, new Vector3(OzLand.GroundEast - 1.5f, 3f, -5f), new Vector3(0.6f, 10f, 140f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            Slab("SouthWall", boundary, new Vector3(0f, 3f, -59f), new Vector3(140f, 10f, 0.6f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
        }

        /// <summary>
        /// A gulf's invisible wall along each bank, following its bend, so nobody walks off the edge (default layer: baked into the NavMesh, so the companions
        /// stop there too). <paramref name="gapX"/> and <paramref name="gapWidth"/> leave an opening where
        /// the bridge will lie, closed by two "Gate" pieces (returned) until the tree is down.
        /// </summary>
        static GameObject[] BuildGulf(Transform parent, string name, Gulf gulf, float gapX, float gapWidth, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            root.position = Vector3.zero;        // children are placed in world units
            var gates = new List<GameObject>();
            var walls = new GameObject("BankWalls").transform;
            walls.SetParent(root);
            foreach (float side in new[] { -1f, 1f })
            {
                // In straight pieces along the bank, short where it bends.
                void Run(float from, float to)
                {
                    int pieces = Mathf.Max(1, Mathf.CeilToInt((to - from) / 3f));
                    for (int i = 0; i < pieces; i++)
                    {
                        float x0 = Mathf.Lerp(from, to, (float)i / pieces), x1 = Mathf.Lerp(from, to, (i + 1f) / pieces);
                        Vector3 At(float x) { float z = gulf.Centre + GulfShift(x) + side * (gulf.HalfWidth + 0.25f); return new Vector3(x, OzLand.GroundHeight(x, z) + 1.5f, z); }
                        var (a, b) = (At(x0), At(x1));
                        var along = b - a;
                        Slab("BankWall", walls, (a + b) / 2f, new Vector3(new Vector2(along.x, along.z).magnitude + 0.3f, 3.4f, 0.5f), null, new Vector3(0f, -Mathf.Atan2(along.z, along.x) * Mathf.Rad2Deg, 0f), collider: true).GetComponent<Renderer>().enabled = false;
                    }
                }
                if (gapWidth <= 0f)
                {
                    Run(OzLand.GroundWest, OzLand.GroundEast);
                    continue;
                }
                float left = gapX - gapWidth / 2f, right = gapX + gapWidth / 2f, gateZ = gulf.Centre + side * (gulf.HalfWidth + 0.25f);
                Run(OzLand.GroundWest, left);
                Run(right, OzLand.GroundEast);
                var gate = Slab("Gate", walls, new Vector3(gapX, OzLand.GroundHeight(gapX, gateZ) + 1.5f, gateZ), new Vector3(gapWidth + 0.2f, 3.4f, 0.5f), null, null, collider: true);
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
            water.GetComponent<Renderer>().sharedMaterial = s_Materials["Ch4_River"];
            water.layer = k_IgnoreRaycastLayer;
            Slab("RiverWall", river, new Vector3(0f, OzLand.GroundHeight(0f, k_RiverNear) + 1.5f, k_RiverNear + 0.6f), new Vector3(140f, 3.4f, 0.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;

            var far = new GameObject("FarBank").transform;
            far.SetParent(river);
            // The shared forest's Tripo trees (ForestPlanting.cs), not the pack's low-poly ones: those were another set
            // and switched to billboards with a hard cut (the Chapter 3 session's forest pass, 2026-10-30). Out of reach
            // over the river, so off the NavMesh like the rest of the far bank.
            var random = new System.Random(77);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var trees = new Forest(far, 77, Ch4FarGround, null, p => InFarCorridor(p.x, p.z));
            for (int i = 0; i < 150; i++)
            {
                // Whole trees from the water back: this is the chapter's one open view, and shells showed their facets across the river.
                float x = Range(-74f, 74f), z = 63f + 72f * (float)random.NextDouble() * (float)random.NextDouble();
                if (InFarCorridor(x, z)) x += 18f * Mathf.Sign(x == 0f ? 1f : x);
                var tree = trees.Tree(new Vector3(x, 0f, z), Range(1.1f, 1.4f));
                if (tree != null)
                {
                    foreach (var child in tree.GetComponentsInChildren<Transform>())
                        child.gameObject.layer = k_IgnoreRaycastLayer;
                    // Near model as long as anyone can see it across the water.
                    if (tree.TryGetComponent<LODGroup>(out var lods))
                    {
                        var levels = lods.GetLODs();
                        float[] heights = { 0.04f, 0.012f, 0.004f };
                        for (int l = 0; l < levels.Length && l < heights.Length; l++)
                            levels[l].screenRelativeTransitionHeight = heights[l];
                        lods.SetLODs(levels);
                    }
                }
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
            // Chapter 6's own Tripo models, one glowing green at this distance, so the first sight of it is the city she will reach: walls and
            // towers round the palace, its dome above them. Fitted by height; not solid, no shadows.
            void Piece(string model, float dx, float dz, float height, float yaw, float slim)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Environment/Ch6/{model}.fbx");
                if (asset == null)
                    return;
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(asset, city);
                piece.transform.SetPositionAndRotation(at + new Vector3(dx, 0f, dz), Quaternion.Euler(0f, yaw, 0f) * asset.transform.rotation);
                piece.transform.localScale = asset.transform.localScale;
                foreach (var collider in piece.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(collider);
                var parts = piece.GetComponentsInChildren<Renderer>();
                var box = parts.Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
                // Slimmed in the world's level axes through a holder, whichever way the model's own axes lie.
                var holder = new GameObject(model).transform;
                holder.SetParent(city);
                holder.position = at + new Vector3(dx, 0f, dz);
                piece.transform.SetParent(holder, true);
                float fit = height / Mathf.Max(0.01f, box.size.y);
                holder.localScale = new Vector3(fit * slim, fit, fit * slim);
                box = parts.Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
                holder.position += Vector3.up * (at.y - box.min.y);
                foreach (var part in parts)
                {
                    part.sharedMaterials = Enumerable.Repeat(s_Materials["Ch4_Emerald"], part.sharedMaterials.Length).ToArray();
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderers.Add(part);
                }
            }
            // Tall and close together, as a city looks a long way off: towers climbing to the middle, the palace's dome a slim crown among them.
            Piece("SM_EC_ThroneDome", 0f, 8f, 20f, 0f, 0.3f);
            Piece("SM_EC_PalaceFacade", 0f, 2f, 11f, 180f, 0.75f);
            foreach (var (dx, dz, height) in new[] { (-3.5f, 3f, 17f), (3.5f, 4f, 15f), (-7f, 1f, 14f), (7f, 0f, 16f), (-11f, -2f, 11f), (11.5f, -2f, 12f), (-15f, -4f, 9f), (15.5f, -4f, 9.5f), (-20f, -5f, 7f), (20f, -5f, 7.5f) })
                Piece("SM_EC_WallTower", dx, dz, height, dx * 7f, 0.6f);
            foreach (var dx in new[] { -18f, -9f, 9f, 18f })
                Piece("SM_EC_WallSegment", dx, -7f, 4.5f, 180f, 1f);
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

        /// <summary>
        /// The neck: Tripo's quadruped rig runs its "Head" chain from the middle of the body, with the fore legs hanging off it, so the bone to bend for the
        /// head alone is the first of the chain past the shoulders. Head_0 bent his whole front half down over crumpled legs (the user, 2026-11-03).
        /// </summary>
        static Transform HeadBone(GameObject model)
        {
            var bones = model.GetComponentsInChildren<Transform>();
            var leg = bones.FirstOrDefault(t => t.name.EndsWith("0_Left_Limb_0"));
            var shoulder = leg != null ? leg.parent : null;
            while (shoulder != null && !shoulder.name.Contains("Head") && !shoulder.name.Contains("Spine"))
                shoulder = shoulder.parent;
            if (shoulder != null)
                foreach (Transform child in shoulder)
                    if (child.name.Contains("Head"))
                        return child;
            return bones.FirstOrDefault(t => t.name.Contains("Head"));
        }

        /// <summary>Where in the Lion's walk cycle his four legs stand most nearly under him (measured, docs/reviews/n15-20261103/).</summary>
        static readonly float[] k_LionStandPhases = { 0.25f, 0.6f };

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
                    var gait = root.AddComponent<BeastGait>();
                    gait.Configure(animator, 2.0f, head, bone);
                    gait.ConfigureStand(k_LionStandPhases);
                    // Tripo's quadruped rig: 0 the fore legs, 1 the hind; bone 0 of each the upper leg, bone 1 the lower.
                    Transform[] Limb(int leg, int bonePart) => model.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith($"{leg}_Left_Limb_{bonePart}") || t.name.EndsWith($"{leg}_Right_Limb_{bonePart}")).ToArray();
                    var leapPose = root.AddComponent<BeastLeapPose>();
                    leapPose.Configure(Limb(0, 0), Limb(0, 1), Limb(1, 0), Limb(1, 1));
                    // The bone the shoulders hang from bows; the shoulders turn back against it, so the legs still stand.
                    var shoulder = Limb(0, 0).Select(t => t.parent).ToArray();
                    if (shoulder.Length > 0 && shoulder[0].parent != null)
                        leapPose.ConfigureChest(new[] { shoulder[0].parent }, shoulder);
                }
                parts = new LionParts { Visual = visual, Head = head, HeadRenderer = renderer, BodyRenderer = renderer };
                parts.Saddle = Marker("Saddle", visual, Vector3.zero);
                parts.Saddle.localPosition = new Vector3(0f, size.y * 0.635f, -size.z * 0.06f);    // on his back, just behind the mane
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
        const float k_KalidahScale = 1.3f;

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
            {
                root.AddComponent<BeastGait>().Configure(animator, 2.0f, null, null);
                Transform[] Limb(int leg, int bonePart) => model.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith($"{leg}_Left_Limb_{bonePart}") || t.name.EndsWith($"{leg}_Right_Limb_{bonePart}")).ToArray();
                var pose = root.AddComponent<BeastLeapPose>();
                pose.Configure(Limb(0, 0), Limb(0, 1), Limb(1, 0), Limb(1, 1));
                pose.ConfigureHead(HeadBone(model));
            }
            // "They were bigger than the Lion" (book VII).
            visual.localScale = Vector3.one * k_KalidahScale;
            capsule.center *= k_KalidahScale;
            capsule.radius *= k_KalidahScale;
            capsule.height *= k_KalidahScale;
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
            public MeshFilter TreeNear;
            public Mesh TreeLying;
            public Transform SouthEnd, NorthEnd;
            public Interactable ChopTree, ChopRoot;
            public Transform ChopStand, PushStand, RootStand, LandsAt;
        }

        /// <summary>
        /// "A great tree, standing close to the ditch" (book VII), <paramref name="length"/> m tall on the
        /// gulf's south bank: the forest's Tall tree (BridgeTreeModel) with a solid trunk (capsule, kinematic root
        /// so the director can tip it), cut at the blade's height: a stump stays, the rest falls. The deck it
        /// becomes (a flat walking box on top of the lying trunk, ramps at both ends, invisible rails along
        /// both sides, all solid on the default layer) is built lying in place and kept inactive until the
        /// tree is down; nothing here is in the NavMesh bake (ignored layer, or inactive), the companions
        /// are walked across by the director.
        /// </summary>
        static BridgeParts BuildBridgeTree(Transform parent, Vector3 baseAt, float length, Gulf gulf, UnityEngine.Localization.LocalizedString chopPrompt, UnityEngine.Localization.LocalizedString rootPrompt)
        {
            var ground = OnGround4(baseAt.x, baseAt.z);
            // It stands beside the line of the walk: falling, its butt kicks sideways off the stump and lies next to it, as a felled
            // trunk does, with both cut faces in plain sight. It used to lie through its own stump.
            var standing = OnGround4(baseAt.x + k_StumpAside.x, baseAt.z + k_StumpAside.y);
            var tree = new GameObject("BridgeTree") { layer = k_IgnoreRaycastLayer };
            tree.transform.SetParent(parent);
            tree.transform.position = standing;
            tree.AddComponent<Rigidbody>().isKinematic = true;
            var model = BridgeTreeModel(tree.transform, standing, length, out float radius, out var near, out var lyingMesh, out var stumpMesh, out var logMesh);
            var capsule = tree.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, k_BridgeTreeHeight / 2f, 0f);
            capsule.radius = radius + 0.1f;
            capsule.height = k_BridgeTreeHeight + 0.2f;
            // What stays when it falls: a solid stump, solid below the ramp's height, and the log above it: real solids
            // with the same rim and the same splintered cut (TrunkRim), so one looks broken from the other. Bark on one material, rings on the other.
            var stump = new GameObject("BridgeStump") { layer = k_IgnoreRaycastLayer };
            stump.transform.SetParent(parent);
            stump.transform.position = standing;
            stump.AddComponent<MeshFilter>().sharedMesh = stumpMesh;
            stump.AddComponent<MeshRenderer>().sharedMaterials = new[] { s_Materials["Ch4_StumpBark"], s_Materials["Ch4_CutWood"] };
            var log = new GameObject("BridgeLog") { layer = k_IgnoreRaycastLayer };
            log.transform.SetParent(tree.transform, false);
            log.AddComponent<MeshFilter>().sharedMesh = logMesh;
            log.AddComponent<MeshRenderer>().sharedMaterials = new[] { s_Materials["Ch4_StumpBark"], s_Materials["Ch4_CutWood"] };
            var stumpSolid = new GameObject("BridgeStumpSolid") { layer = k_IgnoreRaycastLayer };
            stumpSolid.transform.SetParent(parent);
            stumpSolid.transform.position = standing;
            var stumpCapsule = stumpSolid.AddComponent<CapsuleCollider>();
            stumpCapsule.direction = 1;
            stumpCapsule.radius = Mathf.Min(radius + 0.1f, (k_BridgeCut - 0.25f) / 2f);
            stumpCapsule.height = k_BridgeCut - 0.25f;
            stumpCapsule.center = new Vector3(0f, (k_BridgeCut - 0.25f) / 2f, 0f);
            foreach (var child in tree.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // The deck, lying where the trunk will: its top just on the lying trunk's top (the trunk's axis ends
            // up k_BridgeLift above the bank, Ch4Director.TreeFalls), so nobody stands in it or floats over it.
            float deckTop = ground.y + k_BridgeLift + radius + 0.03f;
            var deck = new GameObject("BridgeDeck");
            deck.transform.SetParent(parent);
            deck.transform.position = Vector3.zero;     // its pieces are placed in world units
            float z0 = ground.z, z1 = ground.z + length;
            // It lies a little downhill: the far bank is lower, and the trunk rests on its rim (k_BridgeTilt), so the walk follows the trunk.
            float deckEnd = deckTop - Mathf.Tan(k_BridgeTilt * Mathf.Deg2Rad) * length;
            Slab("Walk", deck.transform, new Vector3(ground.x, (deckTop + deckEnd) / 2f - 0.06f, (z0 + z1) / 2f), new Vector3(1.3f, 0.12f, length / Mathf.Cos(k_BridgeTilt * Mathf.Deg2Rad)), null, new Vector3(k_BridgeTilt, 0f, 0f), collider: true).GetComponent<Renderer>().enabled = false;
            void Ramp(string name, float zStart, float hStart, float zEnd, float hEnd)
            {
                float dz = zEnd - zStart, dh = hEnd - hStart;
                float run = Mathf.Sqrt(dz * dz + dh * dh);
                var ramp = Slab(name, deck.transform, new Vector3(ground.x, (hStart + hEnd) / 2f - 0.06f, (zStart + zEnd) / 2f), new Vector3(1.3f, 0.12f, run + 0.15f), null, new Vector3(-Mathf.Atan2(dh, dz) * Mathf.Rad2Deg, 0f, 0f), collider: true);
                ramp.GetComponent<Renderer>().enabled = false;
            }
            float southGround = Ch4Ground(ground.x, z0 - 2.4f), northGround = Ch4Ground(ground.x, z1 + 3.4f);
            Ramp("RampSouth", z0 - 2.4f, southGround, z0 + 0.05f, deckTop);
            Ramp("RampNorth", z1 - 0.05f, deckEnd, z1 + 3.4f, northGround);
            foreach (float side in new[] { -1f, 1f })
                Slab("Rail", deck.transform, new Vector3(ground.x + side * 0.85f, deckTop, (z0 + z1) / 2f), new Vector3(0.2f, 3.4f, length + 5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
            deck.SetActive(false);
            // The ramp up has something under it: two mossy stones, their tops just below it. Solid, on the ignored layer
            // (out of the NavMesh; the ramp lies above them once the deck is on).
            foreach (var (back, high, wide) in new[] { (1.75f, 0.26f, 1.0f), (0.95f, 0.56f, 1.15f) })
            {
                var asset = NatureArt.Model(NatureArt.Rocks[back > 1f ? 0 : 1]);
                if (asset == null)
                    continue;
                var stone = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                stone.name = "BridgeStep";
                stone.transform.localScale = Vector3.one;
                stone.transform.SetPositionAndRotation(OnGround4(ground.x, z0 - back), Quaternion.identity);
                var box = stone.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                stone.transform.localScale = new Vector3(wide / box.size.x, high / box.size.y, wide / box.size.z);
                // A box, no higher than the stone: a capsule would stand up through the ramp over it.
                box = stone.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                var solid = stone.AddComponent<BoxCollider>();
                solid.center = stone.transform.InverseTransformPoint(box.center);
                solid.size = new Vector3(box.size.x / stone.transform.lossyScale.x, box.size.y / stone.transform.lossyScale.y, box.size.z / stone.transform.lossyScale.z);
                foreach (var part in stone.GetComponentsInChildren<Transform>())
                    part.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var renderer in stone.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = s_Materials["Ch4_MossyRock"];
            }

            var parts = new BridgeParts { Tree = tree.transform, TrunkCollider = capsule, Deck = deck, TreeNear = near, TreeLying = lyingMesh };
            parts.SouthEnd = Marker("BridgeSouth", parent, OnGround4(ground.x, z0 - 2.6f));
            parts.NorthEnd = Marker("BridgeNorth", parent, OnGround4(ground.x, z1 + 2.6f));
            parts.ChopStand = Marker("ChopStand", parent, OnGround4(standing.x - 1.5f, standing.z - 1.2f));
            parts.ChopStand.LookAt(new Vector3(standing.x, parts.ChopStand.position.y, standing.z));
            // Square behind the way it falls: he drives his head into it from the south.
            parts.PushStand = Marker("PushStand", parent, OnGround4(standing.x + 0.2f, standing.z - 2.6f));
            parts.PushStand.LookAt(new Vector3(standing.x, parts.PushStand.position.y, standing.z));
            // Where its foot ends up: the butt just on the bank where the walk starts, the axis over the walk's line.
            parts.LandsAt = Marker("TreeLandsAt", parent, new Vector3(ground.x, ground.y + k_BridgeLift, z0 + 0.05f - k_BridgeCut));
            parts.RootStand = Marker("RootStand", parent, OnGround4(ground.x + 1.3f, gulf.Centre + gulf.HalfWidth + 2.2f));     // in the lane cut through the lying crown
            parts.ChopTree = Spot("ChopTree", parent, standing + new Vector3(0f, 1.2f, -1.6f), chopPrompt, 3.2f, near.GetComponent<Renderer>());
            parts.ChopRoot = Spot("ChopRoot", parent, OnGround4(ground.x, gulf.Centre + gulf.HalfWidth + 3.6f, 1.0f), rootPrompt, 2.6f, near.GetComponent<Renderer>());
            return parts;
        }

        /// <summary>The trunk's edge round the cut, as a share of its radius: both the stump and the log are drawn from this, so they fit.</summary>
        static float TrunkRim(float angle) => 1f + 0.03f * Mathf.Sin(3f * angle + 1f) + 0.015f * Mathf.Sin(7f * angle);

        /// <summary>How far the cut's surface stands off flat, m, at a share of the radius: axe-flat in the middle, torn in long splinters towards the bark.</summary>
        static float CutSplinter(float angle, float share)
        {
            float tears = Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 4.5f + 1.3f)), 5f) + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 11f + 0.4f)), 7f);
            return 0.06f * tears * share * share * share;
        }

        /// <summary>A solid end on a trunk: rings of the cut's surface out to the rim, the ring-texture laid flat on it. Submesh 1 of its mesh.</summary>
        static void CutFace(List<Vector3> vertices, List<Vector2> uvs, List<int> faces, Vector3 centre, float radius, int sides, bool facingUp)
        {
            const int rings = 6;
            int first = vertices.Count;
            vertices.Add(new Vector3(centre.x, k_BridgeCut, centre.z));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int r = 1; r <= rings; r++)
                for (int a = 0; a <= sides; a++)
                {
                    float angle = a % sides * Mathf.PI * 2f / sides, share = (float)r / rings;
                    float wide = radius * TrunkRim(angle) * share;
                    vertices.Add(new Vector3(centre.x + Mathf.Cos(angle) * wide, k_BridgeCut + CutSplinter(angle, share), centre.z + Mathf.Sin(angle) * wide));
                    uvs.Add(new Vector2(0.5f + 0.48f * Mathf.Cos(angle) * share, 0.5f + 0.48f * Mathf.Sin(angle) * share));
                }
            void Tri(int i, int j, int k)
            {
                faces.Add(i);
                faces.Add(facingUp ? j : k);
                faces.Add(facingUp ? k : j);
            }
            for (int a = 0; a < sides; a++)
                Tri(first, first + 1 + a + 1, first + 1 + a);
            for (int r = 0; r + 1 < rings; r++)
                for (int a = 0; a < sides; a++)
                {
                    int i = first + 1 + r * (sides + 1) + a, j = i + 1, k = i + sides + 1, l = k + 1;
                    Tri(i, j, k);
                    Tri(j, l, k);
                }
        }

        /// <summary>
        /// The stump the fallen tree leaves, a lathe in the ground's axes round its foot: the trunk's rim at the cut, swelling
        /// to five blunt root buttresses low down, in a tiling bark (the tree's own texture is an atlas: corners looked up on the
        /// trunk came out as a patchwork, or as one stretched smear), its top closed by the cut face.
        /// </summary>
        static Mesh BridgeStumpMesh(float radius)
        {
            const int sides = 40;
            float[] heights = { -0.08f, 0.1f, 0.26f, 0.45f, 0.62f, k_BridgeCut };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int r = 0; r < heights.Length; r++)
                for (int a = 0; a <= sides; a++)
                {
                    float angle = a % sides * Mathf.PI * 2f / sides, y = heights[r];
                    float swell = 1f - Mathf.SmoothStep(0f, 1f, y / 0.62f);
                    float buttress = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(5f * angle + 0.7f + 1.5f * Mathf.Sin(2f * angle))), 2f);
                    float wide = radius * TrunkRim(angle) + swell * radius * (0.3f + 0.75f * buttress);
                    if (r == heights.Length - 1)
                        y += CutSplinter(angle, 1f);
                    vertices.Add(new Vector3(Mathf.Cos(angle) * wide, y, Mathf.Sin(angle) * wide));
                    uvs.Add(new Vector2(a * 2f / sides, y * 0.8f));     // two whole repeats round, so the ends meet
                }
            for (int r = 0; r + 1 < heights.Length; r++)
                for (int a = 0; a < sides; a++)
                {
                    int i = r * (sides + 1) + a, j = i + 1, k = i + sides + 1, l = k + 1;
                    triangles.AddRange(new[] { i, k, j, j, k, l });
                }
            var cut = new List<int>();
            CutFace(vertices, uvs, cut, Vector3.zero, radius, sides, true);
            var mesh = new Mesh { name = "BridgeTree_Stump", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(cut, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The bare part of the trunk as a real log, up to where the model's own trunk takes over: a lathe through the middles of the model's trunk
        /// (<paramref name="middles"/>, height, x, z, radius, bottom up), its foot the same rim and cut as the stump's, closed by its own cut face.
        /// The model's trunk is a thin shell with its inside showing; this is solid to look at from any end.
        /// </summary>
        static Mesh BridgeLogMesh(List<Vector4> middles, float radius)
        {
            const int sides = 40;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int r = 0; r < middles.Count; r++)
            {
                var m = middles[r];
                float top = (float)r / (middles.Count - 1);
                float wobble = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.4f, top));       // round enough at the top to run into the model's trunk
                for (int a = 0; a <= sides; a++)
                {
                    float angle = a % sides * Mathf.PI * 2f / sides;
                    float wide = (r == 0 ? radius : m.w) * Mathf.Lerp(1f, TrunkRim(angle), wobble);
                    float y = r == 0 ? m.x + CutSplinter(angle, 1f) : m.x;
                    vertices.Add(new Vector3(m.y + Mathf.Cos(angle) * wide, y, m.z + Mathf.Sin(angle) * wide));
                    uvs.Add(new Vector2(a * 2f / sides, y * 0.8f));
                }
            }
            for (int r = 0; r + 1 < middles.Count; r++)
                for (int a = 0; a < sides; a++)
                {
                    int i = r * (sides + 1) + a, j = i + 1, k = i + sides + 1, l = k + 1;
                    triangles.AddRange(new[] { i, k, j, j, k, l });
                }
            var cut = new List<int>();
            CutFace(vertices, uvs, cut, new Vector3(middles[0].y, 0f, middles[0].z), radius, sides, false);
            var mesh = new Mesh { name = "BridgeTree_Log", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(cut, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Where the tree stands from the walk's start: to the side the butt kicks off from, and back from the rim. x, z.</summary>
        static readonly Vector2 k_StumpAside = new(2f, -0.9f);
        /// <summary>The log's top, past every step of the walk: from here up it is the model's own trunk and crown, m above the ground; its branches below this stand out of the log.</summary>
        const float k_BridgeLogTop = 15f;

        /// <summary>Where he cuts it (m above the ground): the blade's height, and the top of the stump that stays.</summary>
        const float k_BridgeCut = 0.8f;
        /// <summary>How far above the bank the lying trunk's axis ends up (Ch4Director.k_TreeLift is the same number).</summary>
        const float k_BridgeLift = 0.35f;
        /// <summary>The tree's height; the walk along it is k_BridgeTreeLength.</summary>
        const float k_BridgeTreeHeight = 20f;
        /// <summary>Degrees past level it lies at (Ch4Director.k_TreeLies is 90 plus this): the far bank's rim is 0.6 m lower than the near one.</summary>
        const float k_BridgeTilt = 2f;
        const string k_BridgeMeshPath = "Assets/_Project/Art/Environment/Ch4/SM_BridgeTree.asset";

        /// <summary>
        /// The bridge tree is the forest's own Tall tree (ForestPlanting.cs, its materials, far shells and cross-fades),
        /// scaled to <paramref name="length"/>; the cylinder with green balls on top is gone (the user, 2026-11-02: "this
        /// stupid tree"). Tall because its trunk is bare and fairly straight for half its height; turned so the trunk's
        /// lean goes least sideways across the walkway. Its near model loses what is below the cut (BridgeStumpMesh stands there)
        /// and its long spiky roots are drawn in; a copy has a lane through the crown where the deck runs, which the director
        /// swaps in as it lands: standing it keeps its whole crown, lying nobody walks through leaves.
        /// </summary>
        static GameObject BridgeTreeModel(Transform tree, Vector3 ground, float length, out float radius, out MeshFilter near, out Mesh lying, out Mesh stump, out Mesh log)
        {
            // Forest.Tree picks the kind by its own dice; ask until it deals a Tall (a throwaway forest, far from everything).
            var holder = new GameObject("BridgeForestTmp").transform;
            var forest = new Forest(holder, 91, Ch4Ground, null, _ => false);
            GameObject model = null;
            for (int i = 0; i < 400 && model == null; i++)
            {
                var dealt = forest.Tree(new Vector3(2000f + i * 40f, 0f, 2000f));
                if (dealt != null && dealt.name.StartsWith("SM_Tree_Tall"))
                    model = dealt;
            }
            if (model == null)
                throw new System.InvalidOperationException("The forest dealt no Tall tree for the bridge");
            model.transform.SetParent(tree, true);
            model.name = "SM_Tree_Tall";
            Object.DestroyImmediate(holder.gameObject);
            var solid = model.transform.Find("Trunk");
            if (solid != null)
                Object.DestroyImmediate(solid.gameObject);

            near = model.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0"));
            var nearFilter = near;
            var source = near.sharedMesh;
            var sourceVertices = source.vertices;

            // Size and place: its height to the bridge's length, its foot on the ground, the bare trunk's axis over the base.
            model.transform.rotation = Quaternion.identity;
            Vector3[] World()
            {
                var m = nearFilter.transform.localToWorldMatrix;
                return sourceVertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
            }
            // Taller than the walk is long: a Tall tree's trunk is bare for about half its height, and it has to span the
            // gulf (10.8 m from the base to the far rim), or they would walk over thin branches. The crown lies on the far bank.
            var sized = World();
            model.transform.localScale *= k_BridgeTreeHeight / (sized.Max(v => v.y) - sized.Min(v => v.y));
            float bestYaw = 0f, bestLean = float.MaxValue;
            for (float yaw = 0f; yaw < 360f; yaw += 15f)
            {
                model.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var points = World();
                float y0 = points.Min(v => v.y), lean = 0f, firstX = 0f;
                bool first = true;
                for (float h = 1.5f; h < 7.5f; h += 1f)
                {
                    var band = points.Where(v => v.y >= y0 + h && v.y < y0 + h + 1f).ToArray();
                    if (band.Length == 0)
                        continue;
                    float x = band.Average(v => v.x);
                    if (first)
                        firstX = x;
                    first = false;
                    lean += Mathf.Abs(x - firstX);
                }
                if (lean < bestLean)
                {
                    bestLean = lean;
                    bestYaw = yaw;
                }
            }
            model.transform.rotation = Quaternion.Euler(0f, bestYaw, 0f);
            var settled = World();
            float bottom = settled.Min(v => v.y);
            var trunk = settled.Where(v => v.y >= bottom + 2f && v.y < bottom + 7f).ToArray();
            var axis = new Vector3(trunk.Average(v => v.x), 0f, trunk.Average(v => v.z));
            model.transform.position += new Vector3(ground.x - axis.x, ground.y - bottom - 0.03f, ground.z - axis.z);
            settled = World();
            trunk = settled.Where(v => v.y >= ground.y + 2f && v.y < ground.y + 7f).ToArray();
            radius = trunk.Average(v => Vector2.Distance(new Vector2(v.x, v.z), new Vector2(ground.x, ground.z)));

            // Its roots are flat spikes as wide as 2.4 m at the cut: drawn in to the trunk, so neither the butt nor the stump wears them.
            var relative = settled.Select(v => v - ground).ToArray();
            float stumpRadius = radius * 1.25f;
            var toLocal = nearFilter.transform.worldToLocalMatrix;
            for (int v = 0; v < relative.Length; v++)
            {
                var c = relative[v];
                float from = new Vector2(c.x, c.z).magnitude, limit = stumpRadius * (c.y < 4f ? 1f : 1000f);
                if (from > limit)
                {
                    float kept = (limit + (from - limit) * 0.1f) / from;
                    relative[v] = new Vector3(c.x * kept, c.y, c.z * kept);
                    sourceVertices[v] = toLocal.MultiplyPoint3x4(relative[v] + ground);
                }
            }

            // The trunk's middles and widths up to the log's top, branches ignored (only what lies near the axis counts).
            var middles = new List<Vector4>();
            float cutRadius = radius * 1.08f, trunkRadius = radius;
            // The trunk bends on the way up: each band is looked for round the middle found just below it.
            Vector2 axisHere = Vector2.zero;
            for (float h = k_BridgeCut; h < k_BridgeLogTop + 0.01f; h += 0.7f)
            {
                var near0 = axisHere;
                var band = relative.Where(v => Mathf.Abs(v.y - h) < 0.6f && Vector2.Distance(new Vector2(v.x, v.z), near0) < trunkRadius * 1.5f).ToArray();
                float x = band.Length > 0 ? band.Average(v => v.x) : axisHere.x, z = band.Length > 0 ? band.Average(v => v.z) : axisHere.y;
                axisHere = new Vector2(x, z);
                float wide = band.Length > 0 ? band.Average(v => Vector2.Distance(new Vector2(v.x, v.z), new Vector2(x, z))) : trunkRadius;
                // At the foot it stands on the stump, axis and all; by 3 m it follows the model.
                float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_BridgeCut, 3f, h));
                // A plain taper, a little outside the model's trunk: its low-poly faces must end up inside the log, and bands near the crown are too thin on vertices to measure.
                float taper = cutRadius * Mathf.Lerp(1f, 0.74f, Mathf.InverseLerp(k_BridgeCut, k_BridgeLogTop, h));
                middles.Add(new Vector4(h, x * follow, z * follow, Mathf.Max(taper, wide * 1.04f * follow)));
            }
            bool InLog(Vector3 c)
            {
                if (c.y >= k_BridgeLogTop)
                    return false;
                int ring = Mathf.Clamp(Mathf.RoundToInt((c.y - k_BridgeCut) / 0.7f), 0, middles.Count - 1);
                return Vector2.Distance(new Vector2(c.x, c.z), new Vector2(middles[ring].y, middles[ring].z)) < Mathf.Max(middles[ring].w * 1.5f, trunkRadius * 1.3f);
            }

            // The meshes, by where each triangle's middle is, measured from the tree's foot.
            var triangles = source.triangles;
            int[] Keep(System.Func<Vector3, bool> keep)
            {
                var kept = new List<int>();
                for (int t = 0; t < triangles.Length; t += 3)
                    if (keep((relative[triangles[t]] + relative[triangles[t + 1]] + relative[triangles[t + 2]]) / 3f))
                        kept.AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
                return kept.ToArray();
            }
            Mesh Part(string name, int[] kept)
            {
                var mesh = new Mesh { name = name, indexFormat = source.indexFormat, vertices = sourceVertices, normals = source.normals, tangents = source.tangents, uv = source.uv };
                mesh.SetTriangles(kept, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
            // The lying tree's "up" is its local -z when standing (the fall turns +y to +z and +z down). The lane: everything
            // above the axis within 1.9 m of the deck's line, where the crown begins; what is below the deck stays under it.
            // The trunk itself stays, and on the road's side (it comes in from the west, at x 0.5-1) the crown goes down to the ground.
            const float laneFrom = 9.5f, laneEast = 1.9f, laneWest = -1.9f, trunkKeep = 0.62f;
            bool InLane(Vector3 c)
            {
                if (c.y <= laneFrom || new Vector2(c.x, c.z).magnitude < trunkKeep)
                    return false;
                return c.x < laneWest || (c.z < 0.1f && c.x < laneEast);
            }
            var standing = Part("BridgeTree_Standing", Keep(c => c.y >= k_BridgeCut && !InLog(c)));
            lying = Part("BridgeTree_Lying", Keep(c => c.y >= k_BridgeCut && !InLog(c) && !InLane(c)));
            stump = BridgeStumpMesh(cutRadius);
            log = BridgeLogMesh(middles, cutRadius);
            AssetDatabase.DeleteAsset(k_BridgeMeshPath);
            AssetDatabase.CreateAsset(standing, k_BridgeMeshPath);
            AssetDatabase.AddObjectToAsset(lying, k_BridgeMeshPath);
            AssetDatabase.AddObjectToAsset(stump, k_BridgeMeshPath);
            AssetDatabase.AddObjectToAsset(log, k_BridgeMeshPath);
            AssetDatabase.SaveAssets();
            near.sharedMesh = standing;

            // The one tree the story looks at: the model further out than the forest's, then its far shells.
            if (model.TryGetComponent<LODGroup>(out var lods))
            {
                var levels = lods.GetLODs();
                float[] heights = { 0.25f, 0.06f, 0.006f };
                for (int l = 0; l < levels.Length && l < heights.Length; l++)
                    levels[l].screenRelativeTransitionHeight = heights[l];
                lods.SetLODs(levels);
                lods.RecalculateBounds();
            }
            Debug.Log($"[YBR] Bridge tree: Tall, yaw {bestYaw}, trunk radius {radius:F2}, kept {lying.triangles.Length / 3} of {standing.triangles.Length / 3} triangles lying, stump {stump.triangles.Length / 3}, its radius {cutRadius:F2}, log {log.triangles.Length / 3} ({middles.Count} rings)");
            return model;
        }

        // ---------------------------------------------------------------- Where the road gives out

        /// <summary>What the road's whole modules leave, from the last whole brick out to the rim: BuildRoadEnds lays it.</summary>
        static readonly List<Vector2[]> s_Ch4RoadEnds = new();

        static float LineLength(Vector2[] line)
        {
            float length = 0f;
            for (int i = 1; i < line.Length; i++)
                length += Vector2.Distance(line[i - 1], line[i]);
            return length;
        }

        /// <summary>The stretch of a line between two distances along it.</summary>
        static Vector2[] LineSlice(Vector2[] line, float from, float to)
        {
            var points = new List<Vector2>();
            float run = 0f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                float step = Vector2.Distance(line[i], line[i + 1]);
                if (run + step > from && run < to)
                {
                    if (points.Count == 0)
                        points.Add(Vector2.Lerp(line[i], line[i + 1], Mathf.Clamp01((from - run) / step)));
                    points.Add(Vector2.Lerp(line[i], line[i + 1], Mathf.Clamp01((to - run) / step)));
                }
                run += step;
            }
            return points.ToArray();
        }

        /// <summary>
        /// A road line running out to a rim at either end or both: returns the part made of whole 4 m modules, so the road comes out the same
        /// in the scene and on the map, and keeps what is left at each marked end for BuildRoadEnds, measured from the last whole brick.
        /// </summary>
        static Vector2[] WholeModules(Vector2[] line, bool brokenStart, bool brokenEnd)
        {
            const float module = 4f, least = 1.5f;
            float length = LineLength(line);
            int broken = (brokenStart ? 1 : 0) + (brokenEnd ? 1 : 0);
            int whole = Mathf.FloorToInt((length - broken * least) / module);
            float each = (length - whole * module) / Mathf.Max(1, broken);
            float from = brokenStart ? each : 0f, to = brokenEnd ? length - each - 0.002f : length;
            if (brokenStart)
            {
                var off = LineSlice(line, 0f, from);
                System.Array.Reverse(off);
                s_Ch4RoadEnds.Add(off);
            }
            if (brokenEnd)
                s_Ch4RoadEnds.Add(LineSlice(line, to, length));
            return LineSlice(line, from, to);
        }

        /// <summary>
        /// The last of the road at each rim, with no whole module on it: the same brick module, bent the same way, but going to pieces as it nears the
        /// edge: a few bricks left, some loosened, the kerbs lasting longest, the mortar bed ending raggedly (the user, 2026-11-03: a road copied till it
        /// ran out looks copied; "在一块整的里头留下几小块"). Bricks are only ground dressing, not solid; feet stand on the ground just under them.
        /// </summary>
        static void BuildRoadEnds(Transform parent, Material[] materials, Mesh module, Material[] slots, List<Object> saved)
        {
            var source = module.vertices;
            var uv = module.uv;
            var bounds = module.bounds;
            var size = bounds.size;
            int alongAxis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int upAxis = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            int acrossAxis = 3 - alongAxis - upAxis;
            float moduleLength = size[alongAxis];
            float upSign = Mathf.Abs(bounds.max[upAxis]) < Mathf.Abs(bounds.min[upAxis]) ? 1f : -1f;
            bool evenPermutation = (acrossAxis, upAxis, alongAxis) is (0, 1, 2) or (1, 2, 0) or (2, 0, 1);
            float acrossSign = evenPermutation ? upSign : -upSign;

            // Each brick is one island of the module's triangles (vertices welded by place, as the import may split them).
            var parent2 = new int[source.Length];
            for (int i = 0; i < parent2.Length; i++)
                parent2[i] = i;
            int Find(int i)
            {
                while (parent2[i] != i)
                    i = parent2[i] = parent2[parent2[i]];
                return i;
            }
            var byPlace = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < source.Length; i++)
            {
                var key = Vector3Int.RoundToInt(source[i] * 5000f);
                if (byPlace.TryGetValue(key, out int same))
                    parent2[Find(i)] = Find(same);
                else
                    byPlace[key] = i;
            }
            var subTriangles = new int[module.subMeshCount][];
            for (int sub = 0; sub < subTriangles.Length; sub++)
            {
                subTriangles[sub] = module.GetTriangles(sub);
                for (int t = 0; t < subTriangles[sub].Length; t += 3)
                {
                    parent2[Find(subTriangles[sub][t + 1])] = Find(subTriangles[sub][t]);
                    parent2[Find(subTriangles[sub][t + 2])] = Find(subTriangles[sub][t]);
                }
            }
            string Slot(int sub) => slots[sub] != null ? slots[sub].name : "";

            var alongMin = bounds.min[alongAxis];
            var acrossMid = bounds.center[acrossAxis];
            for (int e = 0; e < s_Ch4RoadEnds.Count; e++)
            {
                var line = s_Ch4RoadEnds[e];
                float length = LineLength(line);
                var random = new System.Random(4100 + e);
                float Dice() => (float)random.NextDouble();
                Vector3 Bent(float along, float across, float up)
                {
                    float run = 0f;
                    int i = 0;
                    while (i < line.Length - 2 && run + Vector2.Distance(line[i], line[i + 1]) < along)
                    {
                        run += Vector2.Distance(line[i], line[i + 1]);
                        i++;
                    }
                    var direction = (line[i + 1] - line[i]).normalized;
                    var middle = line[i] + direction * (along - run);
                    var right = new Vector2(direction.y, -direction.x);
                    var at = middle + right * across;
                    return new Vector3(at.x, OzLand.GroundHeight(at.x, at.y) + up + 0.055f, at.y);
                }
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>[subTriangles.Length];
                for (int sub = 0; sub < triangles.Length; sub++)
                    triangles[sub] = new List<int>();
                int reps = Mathf.CeilToInt(length / moduleLength);
                for (int rep = 0; rep < reps; rep++)
                {
                    // Decide each island: keep it? how loosened?
                    var fate = new Dictionary<int, (bool keep, float lift, float yaw, float slide)>();
                    var islandMiddle = new Dictionary<int, Vector3>();
                    var islandCount = new Dictionary<int, int>();
                    for (int v = 0; v < source.Length; v++)
                    {
                        int island = Find(v);
                        islandMiddle[island] = (islandMiddle.TryGetValue(island, out var sum) ? sum : Vector3.zero) + source[v];
                        islandCount[island] = (islandCount.TryGetValue(island, out int n) ? n : 0) + 1;
                    }
                    for (int sub = 0; sub < subTriangles.Length; sub++)
                    {
                        bool mortar = Slot(sub).EndsWith("Mortar"), kerb = Slot(sub).EndsWith("Kerb");
                        var tris = subTriangles[sub];
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            var c = (source[tris[t]] + source[tris[t + 1]] + source[tris[t + 2]]) / 3f;
                            int island = Find(tris[t]);
                            if (!mortar && !fate.ContainsKey(island))
                            {
                                var m = islandMiddle[island] / islandCount[island];
                                float run = rep * moduleLength + m[alongAxis] - alongMin;
                                float share = run / length;
                                float patch = Mathf.PerlinNoise(run * 1.1f + e * 7.3f, (m[acrossAxis] - acrossMid) * 2.3f + rep);
                                var flat = Bent(run, (m[acrossAxis] - acrossMid) * acrossSign, 0f);
                                bool onLand = run < length - 0.05f && GulfDip(k_Gulf1, flat.x, flat.z) + GulfDip(k_Gulf2, flat.x, flat.z) < 0.01f;
                                float chance = (kerb ? Mathf.Lerp(1f, 0.45f, share) : Mathf.Lerp(0.85f, 0.1f, Mathf.Pow(share, 0.7f))) * (0.5f + patch);
                                fate[island] = (onLand && Dice() < chance, -0.012f * share * Dice(), (Dice() - 0.5f) * 26f * share, (Dice() - 0.5f) * 0.05f * share);
                            }
                            bool keep;
                            if (mortar)
                            {
                                float run = rep * moduleLength + c[alongAxis] - alongMin;
                                float share = run / length;
                                float across = (c[acrossAxis] - acrossMid) * acrossSign;
                                float patch = Mathf.PerlinNoise(run * 1.6f + e * 3.1f, across * 2.8f);
                                var flat = Bent(run, across, 0f);
                                keep = share + (patch - 0.5f) * 0.9f < 0.5f && run < length && GulfDip(k_Gulf1, flat.x, flat.z) + GulfDip(k_Gulf2, flat.x, flat.z) < 0.01f;
                            }
                            else
                                keep = fate[island].keep;
                            if (!keep)
                                continue;
                            var f = mortar ? default : fate[island];
                            var pivot = mortar ? Vector3.zero : islandMiddle[island] / islandCount[island];
                            int start = vertices.Count;
                            for (int corner = 0; corner < 3; corner++)
                            {
                                var s = source[tris[t + corner]];
                                float across = s[acrossAxis] - acrossMid, along = s[alongAxis] - alongMin;
                                if (!mortar)
                                {
                                    // Loosened: turned a little about its own middle, shifted, sunk.
                                    float da = s[alongAxis] - pivot[alongAxis], dc = s[acrossAxis] - pivot[acrossAxis];
                                    float cos = Mathf.Cos(f.yaw * Mathf.Deg2Rad), sin = Mathf.Sin(f.yaw * Mathf.Deg2Rad);
                                    along = pivot[alongAxis] - alongMin + da * cos - dc * sin + f.slide;
                                    across = pivot[acrossAxis] - acrossMid + da * sin + dc * cos;
                                }
                                vertices.Add(Bent(rep * moduleLength + along, across * acrossSign, s[upAxis] * upSign + (mortar ? 0f : f.lift)));
                                uvs.Add(uv.Length == source.Length ? uv[tris[t + corner]] : Vector2.zero);
                            }
                            triangles[sub].Add(start);
                            triangles[sub].Add(start + 1);
                            triangles[sub].Add(start + 2);
                        }
                    }
                }
                var mesh = new Mesh { name = $"Ch4_RoadEnd_{e}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, subMeshCount = subTriangles.Length };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                for (int sub = 0; sub < subTriangles.Length; sub++)
                    mesh.SetTriangles(triangles[sub], sub);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var end = Show(mesh.name, parent, mesh, materials[0], saved);
                var renderer = end.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            s_Ch4RoadEnds.Clear();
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
                            var rock = Place(NatureArt.Rocks[random.Next(NatureArt.Rocks.Length)], at, Range(0.35f, 0.6f));
                            if (rock != null)
                            {
                                foreach (var renderer in rock.GetComponentsInChildren<Renderer>())
                                    renderer.sharedMaterial = s_Materials["Ch4_MossyRock"];
                                SolidRock(rock, roads, Ch4Ground);
                            }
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
                        if (R() < 0.5f)
                            continue;       // a gap: a sun fleck
                        var crown = new GameObject("Crown");
                        crown.transform.SetParent(shade);
                        float bent = z + GulfShift(x);
                        float y = OzLand.GroundHeight(x, bent) + Range(11f, 15f);
                        crown.transform.SetPositionAndRotation(new Vector3(x + Range(-1.2f, 1.2f), y, bent + Range(-1.2f, 1.2f)), Quaternion.Euler(0f, Range(0f, 360f), 0f));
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
                {
                    foreach (var renderer in rock.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = s_Materials["Ch4_MossyRock"];
                    SolidRock(rock, new[] { nearRoad }, Ch4Ground);
                }
            }
        }
    }
}
