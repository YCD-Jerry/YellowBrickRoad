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
        /// giant (ART-195) and the tall forest tree (ART-196) deep in once they are in; the Quaternius low-poly
        /// trees only far from the road as filler. Each tree: random height 0.8-1.3 of its kind's, random turn,
        /// one of three crown tints. Trees are lower at the forest's edge (by the road) and taller deep in;
        /// a noise field makes clumps and glades. Below them: ferns, shrubs, fallen logs, mossy stumps, mushrooms,
        /// saplings and stones (the undergrowth pack, Art/Environment/Forest/Undergrowth).
        ///
        /// Rules every chapter gets for free: nothing within 0.5 m of the yellow brick road's edge (trunks,
        /// bushes, ferns, stones; crowns may arch over it); the chapter's own `bare` test (clearings, doors,
        /// interaction points, NavMesh lanes). Solid: tree trunks (capsule), shrubs, fallen logs, stumps, stones (box).
        /// Not solid: ferns, mushrooms, saplings (walked through, as grass). Far LODs as Chapter 1's: model, crossed billboards, culled.
        /// </summary>
        sealed class Forest
        {
            /// <summary>A kind of tree: its model, height at scale 1, trunk radius, and weights at the edge and deep in.</summary>
            sealed class Kind
            {
                public string Name, Path, Billboard;
                public float Height, Trunk, Edge, Core;
                public GameObject Asset;
                public Material[] Skins;
                public Material BillboardMaterial;
            }

            /// <summary>The road's half width (the bricks) and the strip beside it kept clear of everything.</summary>
            public const float RoadHalfWidth = 1.6f, RoadClear = 0.5f;

            readonly Transform m_Trees, m_Under;
            readonly System.Random m_Random;
            readonly Func<float, float, float> m_Ground;
            readonly Vector2[][] m_Roads;
            readonly Func<Vector3, bool> m_Bare;
            readonly List<Kind> m_Kinds = new();
            readonly float m_NoiseX, m_NoiseZ;
            readonly Dictionary<string, int> m_Counts = new();

            /// <summary>Metres from the road over which trees grow from their edge height to their full height.</summary>
            public float EdgeDepth = 16f;
            /// <summary>Past this distance from the road a share of the trees are the old low-poly ones (filler).</summary>
            public float FillerFrom = 34f;
            public float FillerShare = 0.3f;

            static readonly (string name, string path, float height, float trunk, float edge, float core)[] k_Kinds =
            {
                ("Round", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Round.fbx", 7f, 0.35f, 0.34f, 0.30f),
                ("Birch", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Birch.fbx", 7.5f, 0.2f, 0.32f, 0.14f),
                ("Fruit", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Fruit.fbx", 5.5f, 0.45f, 0.20f, 0.06f),
                ("Pine", "Assets/_Project/Art/Environment/Ch1/SM_Tree_Pine.fbx", 9f, 0.3f, 0.14f, 0.24f),
                // ART-195 the old giant and ART-196 the tall forest tree (the art pipeline puts them here).
                ("Ancient", "Assets/_Project/Art/Environment/Forest/SM_Tree_Ancient.fbx", 12f, 0.75f, 0f, 0.08f),
                ("Tall", "Assets/_Project/Art/Environment/Forest/SM_Tree_Tall.fbx", 14f, 0.4f, 0f, 0.18f),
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
                m_Ground = ground;
                m_Roads = roads ?? Array.Empty<Vector2[]>();
                m_Bare = bare ?? (_ => false);
                m_NoiseX = R() * 500f;
                m_NoiseZ = R() * 500f;
                foreach (var k in k_Kinds)
                {
                    var asset = PropModel(k.path);
                    if (asset == null)
                        continue;
                    var kind = new Kind { Name = k.name, Path = k.path, Height = k.height, Trunk = k.trunk, Edge = k.edge, Core = k.core, Asset = asset };
                    string folder = System.IO.Path.GetDirectoryName(k.path).Replace('\\', '/');
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_Tree_{k.name}_BaseColor.png");
                    var skin = texture != null ? ForestSkin(k.name, folder, texture) : null;
                    kind.Skins = skin == null ? null : k_Tints.Select((tint, i) => Tinted(skin, $"Forest_Tree_{k.name}_{(char)('A' + i)}", tint)).ToArray();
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
                float pick = R() * total;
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
                bool filler = FromRoad(p) > FillerFrom && R() < FillerShare;
                var kind = filler || m_Kinds.Count == 0 ? null : PickKind(depth);
                float trunk = kind?.Trunk ?? 0.32f;
                if (!Clear(p, trunk))
                    return null;
                // Lower at the forest's edge, taller deep in.
                float scale = Range(0.8f, 1.3f) * Mathf.Lerp(0.85f, 1.12f, depth) * size;
                var tree = kind != null ? Tripo(kind, p, scale) : Filler(p, scale, out trunk);
                if (tree == null)
                    return null;
                Trunk(tree, trunk * scale);
                return tree;
            }

            GameObject Tripo(Kind kind, Vector3 p, float scale)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(kind.Asset, m_Trees);
                tree.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                var near = tree.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.EndsWith("_LOD0"))
                           ?? tree.GetComponentInChildren<Renderer>();
                float modelHeight = near != null && near.bounds.size.y > 0.1f ? near.bounds.size.y : kind.Height;
                tree.transform.localScale *= kind.Height / modelHeight * scale;
                var skin = kind.Skins?[m_Random.Next(kind.Skins.Length)];
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                {
                    bool far = renderer.name.EndsWith("_LOD1") || renderer.name.EndsWith("_LOD2");
                    var material = far ? kind.BillboardMaterial : skin;
                    if (material != null)
                        renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = far ? ShadowCastingMode.Off : ShadowCastingMode.On;
                }
                if (tree.TryGetComponent<LODGroup>(out var lods))
                {
                    Renderer[] Level(string suffix) => tree.GetComponentsInChildren<Renderer>().Where(r => r.name.EndsWith(suffix)).ToArray();
                    if (kind.BillboardMaterial != null)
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
                }
                Count(kind.Name);
                return tree;
            }

            /// <summary>An old low-poly tree for the far filler, culled when small on screen.</summary>
            GameObject Filler(Vector3 p, float scale, out float trunk)
            {
                trunk = 0.32f;
                bool pine = R() < 0.35f;
                var names = pine ? NatureArt.Pines : NatureArt.LeafyTrees.Where(n => n.StartsWith("Tree")).ToArray();
                string name = names[m_Random.Next(names.Length)];
                var asset = NatureArt.TreeModel(name);
                if (asset == null)
                    return null;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, m_Trees);
                tree.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                tree.transform.localScale = asset.transform.localScale * scale * 1.45f;
                var lods = tree.AddComponent<LODGroup>();
                lods.SetLODs(new[] { new LOD(0.02f, tree.GetComponentsInChildren<Renderer>()) });
                lods.RecalculateBounds();
                Count("Filler " + name);
                return tree;
            }

            /// <summary>The trunk's solid capsule on its own upright, unscaled child.</summary>
            static void Trunk(GameObject tree, float radius)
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
            /// Below the trees in [min, max]: `count` tries at ferns, bushes, saplings and stones, more where the
            /// trees are thick; all clear of the road and the chapter's bare places.
            /// </summary>
            public void Understorey(Vector2 min, Vector2 max, int count, Func<Vector3, bool> skip = null)
            {
                var saplingKinds = m_Kinds.Where(k => k.Name is "Round" or "Birch" or "Pine").ToArray();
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
                    else if (pick < 0.9f && saplingKinds.Length > 0)
                    {
                        // A sapling: a young tree of the forest's own kinds, chest to head high; walked through.
                        if (Clear(p, 0.4f))
                            Sapling(saplingKinds[m_Random.Next(saplingKinds.Length)], p);
                    }
                    else if (Clear(p, 1.5f))
                    {
                        if (undergrowth)
                            Undergrowth(ForestUndergrowthArt.Rock, p, Range(0.8f, 1.6f), true, "Rock");
                        else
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
            GameObject Undergrowth(string model, Vector3 p, float scale, bool solid, string what)
            {
                var asset = ForestUndergrowthArt.Model(model);
                if (asset == null)
                    return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, m_Under);
                go.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f) * asset.transform.rotation);
                go.transform.localScale = asset.transform.localScale * scale;
                var renderers = go.GetComponentsInChildren<Renderer>();
                foreach (var renderer in renderers)
                    renderer.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                var lods = go.AddComponent<LODGroup>();
                lods.SetLODs(new[] { new LOD(solid ? 0.015f : 0.04f, renderers) });
                lods.RecalculateBounds();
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
                if (solid)
                {
                    var box = go.AddComponent<BoxCollider>();
                    var bounds = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                    box.center = go.transform.InverseTransformPoint(bounds.center);
                    box.size = Vector3.Scale(bounds.size, new Vector3(0.8f / scale, 1f / scale, 0.8f / scale));
                }
                Count(solid ? "Bush/stone" : "Fern");
            }

            void Sapling(Kind kind, Vector3 p)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(kind.Asset, m_Under);
                tree.transform.SetPositionAndRotation(On(p.x, p.z), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                var near = tree.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.EndsWith("_LOD0"))
                           ?? tree.GetComponentInChildren<Renderer>();
                float modelHeight = near != null && near.bounds.size.y > 0.1f ? near.bounds.size.y : kind.Height;
                tree.transform.localScale *= Range(1.2f, 2.1f) / modelHeight;
                var skin = kind.Skins?[m_Random.Next(kind.Skins.Length)];
                // The full model (7,600 triangles) only close up; the crossed billboard (12) a few metres off.
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                {
                    bool far = renderer.name.EndsWith("_LOD1") || renderer.name.EndsWith("_LOD2");
                    var material = far ? kind.BillboardMaterial : skin;
                    if (material != null)
                        renderer.sharedMaterial = material;
                    renderer.enabled = !renderer.name.EndsWith("_LOD2") && (!far || kind.BillboardMaterial != null);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                if (tree.TryGetComponent<LODGroup>(out var lods))
                {
                    Renderer[] Level(string suffix) => tree.GetComponentsInChildren<Renderer>().Where(r => r.name.EndsWith(suffix)).ToArray();
                    lods.SetLODs(kind.BillboardMaterial != null
                        ? new[] { new LOD(0.35f, Level("_LOD0")), new LOD(0.03f, Level("_LOD1")) }
                        : new[] { new LOD(0.2f, Level("_LOD0")) });
                }
                Count("Sapling");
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
                return $"[YBR] Forest {chapter}: {kinds}; {renderers.Length} renderers at full detail, {materials} materials, {triangles:N0} triangles at full detail";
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
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }

            static Material ForestBillboard(string name, string folder)
            {
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_Tree_{name}_Billboard.png");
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
