using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using YBR.Gameplay;
using Object = UnityEngine.Object;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        /// <summary>
        /// Shared forest planting for every chapter (the commander, 2026-10-28, from the user: "the trees all look
        /// the same and are used over and over... make the whole forest lusher; one or two new kinds just for
        /// it"). Docs: docs/reviews/forest-20261028/README.md.
        ///
        /// Species are mixed by zone: the Tripo trees (round, birch, fruit, pine; ART-188) everywhere, the old
        /// giant (ART-195) and the tall forest tree (ART-196) deep in once they are in. (The Quaternius low-poly
        /// trees that once filled in far from the road are gone: "why are there so many small trees on the map?",
        /// the user, 2026-10-30; the Tripo trees' billboards fill the distance.) Each tree: random height 0.8-1.3 of its kind's, random turn,
        /// one of three crown tints. Trees are lower at the forest's edge (by the road) and taller deep in;
        /// a noise field makes clumps and glades. Below them: ferns, shrubs, fallen logs, mossy stumps, mushrooms
        /// and (once the Tripo boulder is in) stones (the undergrowth pack, Art/Environment/Forest/Undergrowth).
        ///
        /// Rules every chapter gets for free: nothing within 0.5 m of the yellow brick road's edge (trunks,
        /// bushes, ferns, stones; crowns may arch over it); the chapter's own `bare` test (clearings, doors,
        /// interaction points, NavMesh lanes). Solid: tree trunks (capsule), shrubs, fallen logs, stumps, stones (box).
        /// Not solid: ferns, mushrooms (walked through, as grass). Far LODs as Chapter 1's: model, crossed billboards, culled; every change cross-fades.
        /// </summary>
        /// <summary>The most a tree is sunk to settle its roots on a slope (m); steeper than that, it is not placed.</summary>
        const float k_MaxTreeSink = 0.6f;

        /// <summary>
        /// Sinks a tree, already placed with its middle on the ground and scaled, until the whole bottom ring of its
        /// model (every vertex within 0.1 m of its lowest, LOD0 only) is 3 cm into the ground (the user, 2026-10-30:
        /// "a gap between the big tree and its grass"; the Tripo trees' roots spread 1-2 m, and on a slope the
        /// downhill side floated up to 0.45 m, the old giant's 1.9 m). False, and nothing moved, when that takes more
        /// than k_MaxTreeSink: a trunk buried deeper reads wrong, so the caller plants it elsewhere or smaller.
        /// </summary>
        static bool TreeOnGround(GameObject tree, Func<float, float, float> ground)
        {
            var filters = tree.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null).ToArray();
            var near = filters.Where(f => f.name.EndsWith("_LOD0")).ToArray();
            if (near.Length > 0)
                filters = near;
            var points = new List<Vector3>();
            foreach (var filter in filters)
            {
                var toWorld = filter.transform.localToWorldMatrix;
                points.AddRange(filter.sharedMesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)));
            }
            if (points.Count == 0)
                return true;
            float lowest = points.Min(v => v.y);
            float sink = points.Where(v => v.y < lowest + 0.1f).Max(v => v.y - ground(v.x, v.z)) + 0.03f;
            if (sink > k_MaxTreeSink)
                return false;
            if (sink > 0f)
                tree.transform.position += Vector3.down * sink;
            return true;
        }

        sealed class Forest
        {
            /// <summary>A kind of tree: its model, height at scale 1, trunk radius, and weights at the edge and deep in.</summary>
            sealed class Kind
            {
                public string Name, Path, Billboard;
                public float Height, Trunk, Solid, Edge, Core;
                public GameObject Asset;
                public Material[] Skins;
                public Material BillboardMaterial;
                /// <summary>The opaque far LODs' materials, [level 1 or 2 - 1][tint]; null when the kind still has billboards.</summary>
                public Material[][] FarSkins;
            }

            /// <summary>
            /// Where each kind's opaque far LODs are (SourceArt/blender/build/tree_far_lods.py): its own model as LOD0, then
            /// closed shells of the whole tree, about 600 and 110 triangles, with textures baked from the model. They replace
            /// the alpha billboards, which with the switches to them made 77% of the far-tree flicker measured in Play mode
            /// (the user, 2026-10-31: "just one thing: don't let those trees flicker any more").
            /// </summary>
            const string k_FarFolder = "Assets/_Project/Art/Environment/Forest/Far";

            /// <summary>The road's half width (the bricks) and the strip beside it kept clear of everything.</summary>
            public const float RoadHalfWidth = 1.6f, RoadClear = 0.5f;

            readonly Transform m_Trees, m_Under;
            readonly System.Random m_Random;
            /// <summary>Which kind each tree is and its size: a sequence of its own, so the slope retries (which use
            /// m_Random) cannot reshuffle the forest's mix of species from one build to the next.</summary>
            readonly System.Random m_KindRandom;
            float m_KindPhase;
            readonly Func<float, float, float> m_Ground;
            readonly Vector2[][] m_Roads;
            readonly Func<Vector3, bool> m_Bare;
            readonly List<Kind> m_Kinds = new();
            readonly float m_NoiseX, m_NoiseZ;
            readonly GameObject m_Boulder = AssetDatabase.LoadAssetAtPath<GameObject>(k_Boulder);

            /// <summary>Where the Tripo mossy boulder goes when the art pipeline has made it.</summary>
            const string k_Boulder = "Assets/_Project/Art/Environment/Forest/SM_Rock_Mossy.fbx";
            readonly Dictionary<string, int> m_Counts = new();
            readonly List<(Vector2 At, CapsuleCollider Capsule, float Floor)> m_Trunks = new();

            /// <summary>
            /// The narrowest gap the wider colliders may leave between two trunks (m): the walkers' mesh needs 0.72 and a
            /// little for its voxels. Where trees stand closer, their colliders stay nearer the old width (the commander,
            /// 2026-11-03: Chapter 4's east wood shut the companions out of gaps Dorothy could still take).
            /// </summary>
            const float k_PersonGap = 1.05f;

            /// <summary>Metres from the road over which trees grow from their edge height to their full height.</summary>
            public float EdgeDepth = 16f;

            // `solid` is the collider's radius at scale 1, measured from the models in Blender at knee height (r90 at about
            // 10% of the height; G-8, 2026-11-02): the capsules were the width of the trunk higher up, so legs, Dorothy's
            // and the companions', went into the flare and the roots. `trunk` still decides spacing, so no tree moves.
            static readonly (string name, string path, float height, float trunk, float edge, float core, float solid)[] k_Kinds =
            {
                ("Round", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Round.fbx", 7f, 0.35f, 0.34f, 0.36f, 0.95f),
                ("Birch", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Birch.fbx", 7.5f, 0.2f, 0.28f, 0.11f, 0.4f),   // a little less, for the giants and fruit trees
                ("Fruit", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Fruit.fbx", 5.5f, 0.45f, 0.24f, 0.08f, 0.65f),
                ("Pine", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Pine.fbx", 9f, 0.3f, 0.14f, 0.24f, 0.62f),
                // ART-195 the old giant and ART-196 the tall forest tree (the art pipeline puts them here).
                // Not planted for now (the user, 2026-10-31: the Tripo trees feel AI-made, "the biggest one is the oddest; leave it
                // out"); its share went to the tall and round trees. Weight back to 0.12 to bring it back.
                ("Ancient", "Assets/_Project/Art/Environment/Forest/SM_Tree_Ancient.fbx", 12f, 0.75f, 0f, 0f, 3.2f),
                ("Tall", "Assets/_Project/Art/Environment/Forest/SM_Tree_Tall.fbx", 14f, 0.4f, 0f, 0.24f, 0.85f),
            };

            /// <summary>Three crown tints per kind: as painted, a warmer gold-green, a deeper cool green.</summary>
            static readonly Color[] k_Tints = { Color.white, new(1.06f, 1.04f, 0.86f), new(0.84f, 0.92f, 0.88f) };

            /// <summary>
            /// `ground`: the land's height at (x, z) (each chapter has its own); `roads`: the yellow brick road's
            /// polylines (and any other path kept clear); `bare`: the chapter's own "nothing here" test.
            /// </summary>
            public Forest(Transform parent, int seed, Func<float, float, float> ground, Vector2[][] roads, Func<Vector3, bool> bare)
            {
                var root = new GameObject("Forest").transform;
                root.SetParent(parent);
                m_Trees = new GameObject("Trees").transform;
                m_Trees.SetParent(root);
                m_Under = new GameObject("Understorey").transform;
                m_Under.SetParent(root);
                m_Random = new System.Random(seed);
                m_KindRandom = new System.Random(seed * 31 + 7);
                m_KindPhase = (float)m_KindRandom.NextDouble();
                m_Ground = ground;
                m_Roads = roads ?? Array.Empty<Vector2[]>();
                m_Bare = bare ?? (_ => false);
                m_NoiseX = R() * 500f;
                m_NoiseZ = R() * 500f;
                // Trunks already in the scene (a chapter may plant two forests) count for the gaps too.
                foreach (var capsule in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None))
                    if (capsule.name == "Trunk" && capsule.transform.parent != null)
                        m_Trunks.Add((new Vector2(capsule.transform.position.x, capsule.transform.position.z), capsule, capsule.radius / SolidGrowth(capsule.transform.parent.name)));
                foreach (var k in k_Kinds)
                {
                    if (k.edge <= 0f && k.core <= 0f)
                        continue;
                    string farPath = $"{k_FarFolder}/SM_Tree_{k.name}.fbx";
                    bool far = AssetImporter.GetAtPath(farPath) is ModelImporter;
                    var asset = PropModel(far ? farPath : k.path);
                    if (asset == null)
                        continue;
                    var kind = new Kind { Name = k.name, Path = k.path, Height = k.height, Trunk = k.trunk, Solid = k.solid, Edge = k.edge, Core = k.core, Asset = asset };
                    string folder = System.IO.Path.GetDirectoryName(k.path).Replace('\\', '/');
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_Tree_{k.name}_BaseColor.png");
                    var skin = texture != null ? ForestSkin(k.name, folder, texture) : null;
                    kind.Skins = skin == null ? null : k_Tints.Select((tint, i) => Tinted(skin, $"Forest_Tree_{k.name}_{(char)('A' + i)}", tint)).ToArray();
                    if (far)
                        kind.FarSkins = new[] { 1, 2 }.Select(level => FarSkins(k.name, level)).ToArray();
                    else
                        kind.BillboardMaterial = ForestBillboard(k.name, folder);
                    m_Kinds.Add(kind);
                }
            }

            float R() => (float)m_Random.NextDouble();
            float Range(float a, float b) => a + (b - a) * R();
            Vector3 On(float x, float z) => new(x, m_Ground(x, z), z);

            /// <summary>Distance from `p` to the nearest kept-clear road's middle line.</summary>
            public float FromRoad(Vector3 p)
            {
                float best = float.MaxValue;
                var flat = new Vector2(p.x, p.z);
                foreach (var road in m_Roads)
                    if (road != null && road.Length > 1)
                        best = Mathf.Min(best, OzLand.DistanceToPolyline(flat, road, out _));
                return best;
            }

            /// <summary>Clear of the road (its bricks, then 0.5 m, then `footprint`) and of the chapter's bare places.</summary>
            public bool Clear(Vector3 p, float footprint) => FromRoad(p) >= RoadHalfWidth + RoadClear + footprint && !m_Bare(p);

            /// <summary>0 at the road's edge, 1 deep in the forest (EdgeDepth on).</summary>
            float Depth(Vector3 p) => Mathf.Clamp01((FromRoad(p) - RoadHalfWidth) / EdgeDepth);

            /// <summary>Clumps and glades: 0..1 from a slow noise field.</summary>
            public float Thicket(Vector3 p) => Mathf.PerlinNoise(m_NoiseX + p.x * 0.055f, m_NoiseZ + p.z * 0.055f);

            Kind PickKind(float depth)
            {
                float total = m_Kinds.Sum(k => Mathf.Lerp(k.Edge, k.Core, depth));
                // An evenly spread sequence (golden-ratio steps from a random start), not a fresh random number each
                // time: every kind's count lands close to its share instead of swinging by a third between builds.
                m_KindPhase = (m_KindPhase + 0.6180339887f) % 1f;
                float pick = m_KindPhase * total;
                foreach (var kind in m_Kinds)
                {
                    pick -= Mathf.Lerp(kind.Edge, kind.Core, depth);
                    if (pick <= 0f)
                        return kind;
                }
                return m_Kinds.Count > 0 ? m_Kinds[^1] : null;
            }

            /// <summary>
            /// One tree at `p` (if it may stand there), of a kind picked for how deep in the forest it is; `size`
            /// scales it on top of its own random 0.8-1.3. Returns null when the spot is not clear.
            /// </summary>
            public GameObject Tree(Vector3 p, float size = 1f)
            {
                float depth = Depth(p);
                var kind = m_Kinds.Count == 0 ? null : PickKind(depth);
                if (kind == null || !Clear(p, kind.Trunk))
                    return null;
                // Lower at the forest's edge, taller deep in.
                float scale = (0.8f + 0.5f * (float)m_KindRandom.NextDouble()) * Mathf.Lerp(0.85f, 1.12f, depth) * size;
                // Where the slope under its roots is too steep to settle it (TreeOnGround): the same kind on flatter ground
                // 2-8 m off (six tries), then a big tree with a smaller root spread near the spot; given up only when both
                // fail. Settling the roots must not thin the forest (the commander, 2026-10-30: the first version lost
                // 19 of Chapter 3's 27 old giants).
                var tree = Settle(kind, p, scale, 6);
                // The old giant's roots spread widest, so it fails most; a slightly smaller one first, still a giant.
                if (tree == null && kind.Name == "Ancient")
                    tree = Settle(kind, p, scale * 0.85f, 6);
                if (tree != null)
                    return tree;
                // Big trees first, so a giant that cannot stand stays a big tree; the birch, slimmest, only last (first, it
                // took nearly every swap and ran to 150% of its share).
                foreach (var other in new[] { "Tall", "Pine", "Round", "Birch" }.Select(n => m_Kinds.Find(k => k.Name == n)).Where(k => k != null && k != kind))
                {
                    tree = Settle(other, p, scale, 3);
                    if (tree != null)
                    {
                        Swapped++;
                        return tree;
                    }
                }
                Dropped++;
                return null;
            }

            /// <summary>`kind` at `p`, else at up to `tries` clear spots 2-8 m off; null when the ground is too steep at all of them.</summary>
            GameObject Settle(Kind kind, Vector3 p, float scale, int tries)
            {
                for (int attempt = 0; attempt <= tries; attempt++)
                {
                    var at = p;
                    if (attempt > 0)
                    {
                        float angle = Range(0f, Mathf.PI * 2f), distance = Range(2f, 8f);
                        at = p + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    }
                    if (!Clear(at, kind.Trunk))
                        continue;
                    var tree = Tripo(kind, at, scale);
                    if (tree == null)
                        continue;
                    if (attempt > 0)
                        Moved++;
                    Trunk(tree, kind.Solid * scale, kind.Trunk * scale);
                    return tree;
                }
                return null;
            }

            /// <summary>Trees moved off a too-steep first spot, swapped for a kind with smaller roots, and given up.</summary>
            public int Moved, Swapped, Dropped;

            GameObject Tripo(Kind kind, Vector3 p, float scale)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(kind.Asset, m_Trees);
                tree.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                var near = tree.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.EndsWith("_LOD0"))
                           ?? tree.GetComponentInChildren<Renderer>();
                float modelHeight = near != null && near.bounds.size.y > 0.1f ? near.bounds.size.y : kind.Height;
                tree.transform.localScale *= kind.Height / modelHeight * scale;
                if (!TreeOnGround(tree, m_Ground))
                {
                    Object.DestroyImmediate(tree);
                    return null;
                }
                int tint = kind.Skins == null ? 0 : m_Random.Next(kind.Skins.Length);
                var skin = kind.Skins?[tint];
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                {
                    int level = renderer.name.EndsWith("_LOD1") ? 1 : renderer.name.EndsWith("_LOD2") ? 2 : 0;
                    var material = level == 0 ? skin : kind.FarSkins != null ? kind.FarSkins[level - 1][tint] : kind.BillboardMaterial;
                    if (material != null)
                        renderer.sharedMaterial = material;
                    // The near shell keeps casting so the shadow does not pop at the switch; the far one is past the
                    // shadow distance anyway.
                    renderer.shadowCastingMode = level == 0 || (level == 1 && kind.FarSkins != null) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                if (tree.TryGetComponent<LODGroup>(out var lods))
                {
                    Renderer[] Level(string suffix) => tree.GetComponentsInChildren<Renderer>().Where(r => r.name.EndsWith(suffix)).ToArray();
                    if (kind.FarSkins != null)
                        // Model to about 20-25 m, the 600-triangle shell to about 60 m, the 110-triangle shell beyond: nothing
                        // with alpha (the switches between opaque shells did not add flicker in Play mode), and Chapter 4's
                        // densest view stays under the 1M budget.
                        lods.SetLODs(new[] { new LOD(kind.Name == "Tall" ? 0.5f : 0.35f, Level("_LOD0")), new LOD(0.12f, Level("_LOD1")), new LOD(0.006f, Level("_LOD2")) });
                    else if (kind.BillboardMaterial != null)
                        // The full model only within about 25 m (these trees are 7-14 m tall: at Chapter 1's 0.12 they stayed
                        // full to 65 m and a forest view drew over a million triangles), the billboards beyond. The ancient and
                        // tall trees (12-14 m, wide crowns) switch earlier: at 0.3 Chapter 4's densest view reached 970k.
                        lods.SetLODs(new[] { new LOD(kind.Name is "Ancient" or "Tall" ? 0.4f : 0.3f, Level("_LOD0")), new LOD(0.015f, Level("_LOD1")), new LOD(0.005f, Level("_LOD2")) });
                    else
                    {
                        lods.SetLODs(new[] { new LOD(0.025f, Level("_LOD0")) });
                        foreach (var renderer in Level("_LOD1").Concat(Level("_LOD2")))
                            renderer.enabled = false;
                    }
                    Fade(lods);
                }
                Count(kind.Name);
                return tree;
            }

            /// <summary>
            /// Every LOD change and the final cull dissolve over about half a second (dithered cross-fade; URP's LOD
            /// Cross Fade is on in both pipeline assets) instead of jumping, which read as flicker while running
            /// (the user, 2026-10-30: "rather they fade in and out than keep flickering").
            /// </summary>
            static void Fade(LODGroup lods)
            {
                lods.fadeMode = LODFadeMode.CrossFade;
                lods.animateCrossFading = true;
            }

            /// <summary>How much wider the kind's collider is now than it was (CompanionChecks, for scenes not yet rebuilt).</summary>
            public static float SolidGrowth(string treeName)
            {
                foreach (var k in k_Kinds)
                    if (treeName.Contains("SM_Tree_" + k.name))
                        return k.solid / k.trunk;
                return 1f;
            }

            /// <summary>The trunk's solid capsule on its own upright, unscaled child.</summary>
            void Trunk(GameObject tree, float radius, float floor)
            {
                var go = new GameObject("Trunk");
                go.transform.SetParent(tree.transform, false);
                go.transform.SetPositionAndRotation(tree.transform.position, Quaternion.identity);
                var lossy = tree.transform.lossyScale;
                go.transform.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = radius;
                capsule.height = 3.5f;
                capsule.center = new Vector3(0f, 1.75f, 0f);
                var at = new Vector2(tree.transform.position.x, tree.transform.position.z);
                KeepGaps(at, capsule, floor);
                m_Trunks.Add((at, capsule, floor));
            }

            /// <summary>Narrows this collider, then its neighbours', towards their old widths until a person's gap is left.</summary>
            void KeepGaps(Vector2 at, CapsuleCollider capsule, float floor)
            {
                foreach (var (otherAt, other, otherFloor) in m_Trunks)
                {
                    if (other == null)
                        continue;
                    float tooNarrow = k_PersonGap - (Vector2.Distance(at, otherAt) - capsule.radius - other.radius);
                    if (tooNarrow <= 0f)
                        continue;
                    float mine = Mathf.Min(tooNarrow, Mathf.Max(0f, capsule.radius - floor));
                    capsule.radius -= mine;
                    other.radius -= Mathf.Min(tooNarrow - mine, Mathf.Max(0f, other.radius - otherFloor));
                }
            }

            /// <summary>
            /// A jittered grid of trees over [min, max], `spacing` apart, thinned by the thicket noise into clumps
            /// and glades (`thin` 0: every slot, 1: half of them gone), skipping wherever `skip` says.
            /// </summary>
            public int Fill(Vector2 min, Vector2 max, float spacing, float thin = 0.55f, Func<Vector3, bool> skip = null, float size = 1f)
            {
                int planted = 0;
                for (float z = min.y; z <= max.y; z += spacing)
                    for (float x = min.x; x <= max.x; x += spacing)
                    {
                        var p = new Vector3(x + Range(-0.42f, 0.42f) * spacing, 0f, z + Range(-0.42f, 0.42f) * spacing);
                        if (skip != null && skip(p))
                            continue;
                        if (R() < thin * (1f - Thicket(p)))
                            continue;
                        if (Tree(p, size) != null)
                            planted++;
                    }
                return planted;
            }

            /// <summary>
            /// Below the trees in [min, max]: `count` tries at ferns, bushes, logs, stumps, mushrooms and stones, more where the
            /// trees are thick; all clear of the road and the chapter's bare places.
            /// </summary>
            public void Understorey(Vector2 min, Vector2 max, int count, Func<Vector3, bool> skip = null)
            {
                // The forest undergrowth (Quaternius, CC0; the art pipeline, Art/Environment/Forest/Undergrowth): ferns,
                // fallen logs, mossy stumps, mushrooms, a shrub and a mossy rock. The older meadow plants stand in
                // where a model is missing.
                bool undergrowth = ForestUndergrowthArt.Model(ForestUndergrowthArt.Ferns[0]) != null;
                for (int i = 0; i < count; i++)
                {
                    var p = new Vector3(Range(min.x, max.x), 0f, Range(min.y, max.y));
                    if (skip != null && skip(p))
                        continue;
                    if (R() > 0.35f + 0.65f * Thicket(p))
                        continue;
                    float pick = R();
                    if (pick < 0.42f)
                    {
                        // Ferns and leafy plants in little drifts; walked through.
                        if (!Clear(p, 1.2f))
                            continue;
                        int drift = 1 + m_Random.Next(3);
                        for (int j = 0; j < drift; j++)
                        {
                            var q = p + new Vector3(Range(-1.3f, 1.3f), 0f, Range(-1.3f, 1.3f));
                            if (!Clear(q, 1.2f))
                                continue;
                            if (undergrowth)
                                Undergrowth(R() < 0.55f ? "SM_UG_Fern" : R() < 0.6f ? "SM_UG_GroundLeaves" : "SM_UG_BroadPlant", q, Range(0.8f, 1.25f), false, "Fern");
                            else
                                Plant(R() < 0.55f ? "Plant_7_Big" : R() < 0.6f ? "Plant_7" : "Plant_1", q, Range(0.9f, 1.6f), false);
                        }
                    }
                    else if (pick < 0.56f)
                    {
                        // A shrub (solid, as every chapter's bushes).
                        if (!Clear(p, 1.8f))
                            continue;
                        if (undergrowth)
                            Undergrowth(ForestUndergrowthArt.Shrub, p, Range(0.85f, 1.3f), true, "Shrub");
                        else
                            Plant(NatureArt.Bush, p, Range(0.8f, 1.5f), true);
                    }
                    else if (pick < 0.66f && undergrowth)
                    {
                        // A fallen log (solid), mossy ones with a few mushrooms beside them.
                        if (!Clear(p, 2f))
                            continue;
                        string log = ForestUndergrowthArt.Logs[m_Random.Next(ForestUndergrowthArt.Logs.Length)];
                        var placed = Undergrowth(log, p, Range(0.85f, 1.2f), true, "Log");
                        if (placed != null && log.EndsWith("Moss"))
                            Mushrooms(p, 0.9f);
                    }
                    else if (pick < 0.72f && undergrowth)
                    {
                        // A mossy stump (solid), mushrooms at its foot.
                        if (Clear(p, 0.9f) && Undergrowth(ForestUndergrowthArt.Stump, p, Range(0.85f, 1.3f), true, "Stump") != null)
                            Mushrooms(p, 0.5f);
                    }
                    else if (pick < 0.8f && undergrowth)
                    {
                        // A ring of mushrooms on their own.
                        if (Clear(p, 0.6f))
                            Mushrooms(p, 0.3f);
                    }
                    // No saplings any more: up close they were the full tree, a few metres off a flat bright billboard
                    // that read as a crowd of small low-poly trees and shimmered ("why are there so many small trees
                    // on the map? and flickering", the user, 2026-10-30).
                    else if (pick >= 0.9f && Clear(p, 1.5f))
                    {
                        // A stone (solid) only when it is a textured one: the pack's mossy rock is flat grey with
                        // one green face and stood out among the Tripo trees (the same day). The art pipeline's Tripo
                        // mossy boulder goes at k_Boulder.
                        if (m_Boulder != null)
                            Boulder(p);
                        else if (!undergrowth)
                            Plant(NatureArt.Rocks[m_Random.Next(NatureArt.Rocks.Length)], p, Range(0.6f, 1.2f), true);
                    }
                }
            }

            /// <summary>Two to four small mushrooms within `spread` of `p` (not solid).</summary>
            void Mushrooms(Vector3 p, float spread)
            {
                int n = 2 + m_Random.Next(3);
                for (int i = 0; i < n; i++)
                {
                    var q = p + new Vector3(Range(-spread, spread) - 0.3f, 0f, Range(-spread, spread));
                    if (Clear(q, 0.3f))
                        Undergrowth("SM_UG_Mushroom", q, Range(0.8f, 1.4f), false, "Mushroom");
                }
            }

            /// <summary>
            /// One of the undergrowth models (real size, origin at the base, its own materials): turned at random,
            /// solid ones with a box from their own mesh (so a log's box lies along the log), culled when small.
            /// </summary>
            GameObject Undergrowth(string model, Vector3 p, float scale, bool solid, string what) =>
                Place(ForestUndergrowthArt.Model(model), p, scale, solid, what);

            /// <summary>
            /// The mossy boulder (Poly Haven's rock_moss_set_01, CC0: about 1 m across at scale 1, origin at its base), solid. Its size and turn come from where it is, not from the Random stream,
            /// so that bringing it in moved none of the trees already placed.
            /// </summary>
            GameObject Boulder(Vector3 p)
            {
                float hash = Mathf.Abs(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f) % 1f;
                return Place(m_Boulder, p, Mathf.Lerp(0.9f, 1.8f, hash), true, "Rock", hash * 7f * 360f % 360f);
            }

            GameObject Place(GameObject asset, Vector3 p, float scale, bool solid, string what, float? yaw = null)
            {
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, m_Under);
                go.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, yaw ?? Range(0f, 360f), 0f) * asset.transform.rotation);
                go.transform.localScale = asset.transform.localScale * scale;
                var renderers = go.GetComponentsInChildren<Renderer>();
                foreach (var renderer in renderers)
                    renderer.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                var lods = go.AddComponent<LODGroup>();
                lods.SetLODs(new[] { new LOD(solid ? 0.015f : 0.04f, renderers) });
                lods.RecalculateBounds();
                Fade(lods);
                if (solid && go.GetComponentInChildren<MeshFilter>() is { sharedMesh: { } mesh } filter)
                {
                    var box = filter.gameObject.AddComponent<BoxCollider>();
                    box.center = mesh.bounds.center;
                    box.size = mesh.bounds.size;
                }
                Count(what);
                return go;
            }

            void Plant(string model, Vector3 p, float scale, bool solid)
            {
                var asset = NatureArt.Model(model);
                if (asset == null)
                    return;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, m_Under);
                go.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                go.transform.localScale = Vector3.one * scale;
                NatureArt.PaintForOz(go);
                var lods = go.AddComponent<LODGroup>();
                lods.SetLODs(new[] { new LOD(solid ? 0.012f : 0.03f, go.GetComponentsInChildren<Renderer>()) });
                lods.RecalculateBounds();
                Fade(lods);
                if (solid)
                {
                    var box = go.AddComponent<BoxCollider>();
                    var bounds = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                    box.center = go.transform.InverseTransformPoint(bounds.center);
                    box.size = Vector3.Scale(bounds.size, new Vector3(0.8f / scale, 1f / scale, 0.8f / scale));
                }
                Count(solid ? "Bush/stone" : "Fern");
            }

            void Count(string what) => m_Counts[what] = m_Counts.TryGetValue(what, out int n) ? n + 1 : 1;

            /// <summary>What was planted, and what it costs: instances, renderers, materials and triangles at full detail.</summary>
            public string Report(string chapter)
            {
                var renderers = m_Trees.GetComponentsInChildren<Renderer>(true).Concat(m_Under.GetComponentsInChildren<Renderer>(true))
                    .Where(r => r.enabled && !r.name.EndsWith("_LOD1") && !r.name.EndsWith("_LOD2")).ToArray();
                long triangles = 0;
                foreach (var r in renderers)
                    if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                        triangles += filter.sharedMesh.triangles.LongLength / 3;
                int materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count();
                var kinds = string.Join(", ", m_Counts.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}"));
                return $"[YBR] Forest {chapter}: {kinds}; {renderers.Length} renderers at full detail, {materials} materials, {triangles:N0} triangles at full detail; slopes: {Moved} trees moved, {Swapped} swapped for a smaller-rooted kind, {Dropped} not planted";
            }

            /// <summary>The Tripo tree's own skin (its texture and normal map), shared by every chapter.</summary>
            static Material ForestSkin(string name, string folder, Texture2D texture)
            {
                var material = Mat("Forest_Tree_" + name, Color.white);
                material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Smoothness", 0.15f);
                string normalPath = $"{folder}/T_Tree_{name}_Normal.png";
                if (AssetImporter.GetAtPath(normalPath) is TextureImporter normalImporter)
                {
                    if (normalImporter.textureType != TextureImporterType.NormalMap)
                    {
                        normalImporter.textureType = TextureImporterType.NormalMap;
                        normalImporter.SaveAndReimport();
                    }
                    material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                    material.EnableKeyword("_NORMALMAP");
                }
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }

            static Material Tinted(Material skin, string name, Color tint)
            {
                if (tint == Color.white)
                    return skin;
                var material = Mat(name, Color.white);
                material.CopyPropertiesFromMaterial(skin);
                material.SetColor("_BaseColor", tint);
                material.SetColor("_Color", tint);     // the legacy mirror: the copy above made it the skin's white, and the file then differed after every rebuild
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }

            /// <summary>A far shell's material per tint, on its own baked texture, tinted as the model's skins so the switch
            /// does not change colour.</summary>
            static Material[] FarSkins(string name, int level)
            {
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_FarFolder}/T_Tree_{name}_Far{level}.png");
                return k_Tints.Select((tint, i) =>
                {
                    var material = Mat($"Forest_TreeFar_{name}_{level}_{(char)('A' + i)}", Color.white);
                    material.SetTexture("_BaseMap", picture);
                    material.SetColor("_BaseColor", tint);
                    material.SetFloat("_Smoothness", 0.15f);
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                    return material;
                }).ToArray();
            }

            static Material ForestBillboard(string name, string folder)
            {
                string picturePath = $"{folder}/T_Tree_{name}_Billboard.png";
                // Smaller mips keep as many leaf pixels over the 0.5 cut-off as the full picture has; without this a
                // far crown thinned into speckles that shimmered as it moved across the screen.
                if (AssetImporter.GetAtPath(picturePath) is TextureImporter importer && !importer.mipMapsPreserveCoverage)
                {
                    importer.mipmapEnabled = true;
                    importer.mipMapsPreserveCoverage = true;
                    importer.alphaTestReferenceValue = 0.5f;
                    importer.SaveAndReimport();
                }
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath);
                if (picture == null)
                    return null;
                var material = Mat("Forest_TreeBillboard_" + name, Color.white);
                material.SetTexture("_BaseMap", picture);
                material.SetFloat("_Smoothness", 0.05f);
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }
        }
    }
}
