using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        /// <summary>
        /// The seams' bare strip (the user, 2026-10-30: 「不同章节之间连接的地方很突兀，这一块没有草地，植物也比较稀疏」):
        /// each chapter planted its meadow and forest round its own middle, so the last stretch before a seam was
        /// thin on both sides. When a tile is saved, the <see cref="Band"/> metres next to each of its seams are
        /// filled up to a density that goes from the chapter's own (measured 40-100 m in from the seam) to the
        /// average of it and the neighbour's (on the seam): meadow grass topping up the chapter's own fields
        /// (<see cref="GrassField.TopUp"/>, never doubling them), trees and undergrowth from the shared
        /// <see cref="Forest"/>. Each chapter's measured densities are kept in ProjectSettings/YBR_SeamStats.json for its neighbours.
        /// RoadClearance runs after, so nothing ends up on the road.
        /// </summary>
        public const float SeamFillBand = 40f;

        // Outside Assets: inside, Unity kept the json mapped as a TextAsset and a rebuild's write failed with Win32
        // IO 1224, losing the tile (第三章, 2026-10-31). Unity leaves unknown files in ProjectSettings alone.
        const string k_SeamStatsPath = "ProjectSettings/YBR_SeamStats.json";
        const string k_OldSeamStatsPath = "Assets/_Project/Scenes/World/SeamStats.json";

        [Serializable]
        class SeamSide
        {
            public string Key;
            public float Trees, Under, Grass;
        }

        [Serializable]
        class SeamStats
        {
            public List<SeamSide> Sides = new();
        }

        /// <summary>Fills the seam bands of the chapter tile being saved (land coordinates, before it is posed).</summary>
        internal static string FillSeams(Scene scene, int chapter)
        {
            var c = WorldLayout.Get(chapter);
            var frame = WorldLayout.Frame(chapter);
            var roots = scene.GetRootGameObjects();
            var log = new StringBuilder();
            var stats = LoadSeamStats();

            // The yellow brick road and the other roads, in land coordinates (kept clear by the forest and grass).
            var roads = roots.SelectMany(r => r.GetComponentsInChildren<RoadPath>(true)).Select(r => r.Points).Where(p => p != null && p.Length > 1).ToArray();
            var meadows = roots.SelectMany(r => r.GetComponentsInChildren<GrassField>(true))
                .Where(f => !f.name.Contains("Wheat") && f.name != "SeamGrass").ToArray();
            var main = meadows.OrderByDescending(f => new SerializedObject(f).FindProperty("m_OuterRadius").floatValue).FirstOrDefault();
            var trees = Positions(roots, "SM_Tree_");
            var under = Positions(roots, "SM_UG_");

            var sides = new List<(Vector2 anchor, float inward, int neighbour, string key)>();
            if (c.HasEntry)
                sides.Add((c.Entry, Mathf.Sign(c.Travel.y), chapter - 1, $"{chapter}S"));
            if (c.HasExit)
                sides.Add((c.Exit, -Mathf.Sign(c.Travel.y), chapter + 1, $"{chapter}N"));

            // First what this chapter has a little way in from each seam, for the neighbours.
            foreach (var (anchor, inward, neighbour, key) in sides)
            {
                var near = Rect.MinMaxRect(anchor.x - 60f, Mathf.Min(anchor.y + inward * 40f, anchor.y + inward * 100f), anchor.x + 60f, Mathf.Max(anchor.y + inward * 40f, anchor.y + inward * 100f));
                float area = near.width * near.height;
                var side = new SeamSide
                {
                    Key = key,
                    Trees = trees.Count(p => near.Contains(p)) / area,
                    Under = under.Count(p => near.Contains(p)) / area,
                    Grass = main != null ? new SerializedObject(main).FindProperty("m_DenseDensity").floatValue : 9f,
                };
                stats.Sides.RemoveAll(s => s.Key == key);
                stats.Sides.Add(side);
            }
            SaveSeamStats(stats);

            foreach (var (anchor, inward, neighbour, key) in sides)
            {
                // A short seam has no bare strip to fill: each side's land is its own up to the line, and this sows on OzLand's height, over Chapter 5's river and
                // into Chapter 4's gulfs and bridge (N-133, N-130: the river under grass, trees in the poppies and on the cliff).
                if (neighbour < chapter ? c.ShortEntry : c.ShortExit)
                    continue;
                var own = stats.Sides.First(s => s.Key == key);
                string theirs = neighbour < chapter ? $"{neighbour}N" : $"{neighbour}S";
                var other = stats.Sides.FirstOrDefault(s => s.Key == theirs) ?? own;
                // 0 on the seam, 1 at the band's inner edge: on the seam the two chapters' average, inside their own.
                float Inside(Vector3 p) => Mathf.Clamp01((p.z - anchor.y) * inward / SeamFillBand);
                float Target(float mine, float yours, Vector3 p) => Mathf.Lerp((mine + yours) / 2f, mine, Inside(p));
                float zA = anchor.y, zB = anchor.y + inward * SeamFillBand;
                var band = Rect.MinMaxRect(anchor.x - 70f, Mathf.Min(zA, zB), anchor.x + 70f, Mathf.Max(zA, zB));

                var parent = new GameObject($"SeamFill_{key}").transform;
                SceneManager.MoveGameObjectToScene(parent.gameObject, scene);
                // Chapter 4's land has gulfs OzLand knows nothing of (N-130: four trees stood in them).
                var forest = chapter == 4
                    ? new Forest(parent, 7000 + chapter * 10 + (inward > 0 ? 1 : 2), Ch4FarGround, roads, Ch4Bare)
                    : new Forest(parent, 7000 + chapter * 10 + (inward > 0 ? 1 : 2), (x, z) => OzLand.GroundHeight(x, z, frame), roads, null);

                // Trees: a jittered grid as close as the thicker side wants, each slot kept by how much the spot is
                // short of its target (the trees already there count).
                float most = Mathf.Max(own.Trees, other.Trees);
                int planted = 0;
                if (most > 0.0005f)
                {
                    float spacing = 1f / Mathf.Sqrt(most);
                    var random = new System.Random(chapter * 31 + (inward > 0 ? 3 : 5));
                    float R() => (float)random.NextDouble();
                    for (float z = band.yMin + spacing / 2f; z < band.yMax; z += spacing)
                        for (float x = band.xMin + spacing / 2f; x < band.xMax; x += spacing)
                        {
                            var p = new Vector3(x + (R() - 0.5f) * 0.8f * spacing, 0f, z + (R() - 0.5f) * 0.8f * spacing);
                            if (!band.Contains(new Vector2(p.x, p.z)))
                                continue;
                            float want = Target(own.Trees, other.Trees, p);
                            float have = trees.Count(q => (q - new Vector2(p.x, p.z)).sqrMagnitude < 64f) / (Mathf.PI * 64f);
                            if (have >= want || R() > (want - have) / most)
                                continue;
                            float gap = 0.6f / Mathf.Sqrt(Mathf.Max(want, 1e-4f));
                            if (trees.Any(q => (q - new Vector2(p.x, p.z)).sqrMagnitude < gap * gap))
                                continue;
                            if (forest.Tree(p) == null)
                                continue;
                            trees.Add(new Vector2(p.x, p.z));
                            planted++;
                        }
                }

                // Undergrowth: four strips across the band, each topped up to its target.
                int tries = 0;
                for (int s = 0; s < 4; s++)
                {
                    float z0 = Mathf.Lerp(band.yMin, band.yMax, s / 4f), z1 = Mathf.Lerp(band.yMin, band.yMax, (s + 1) / 4f);
                    var strip = Rect.MinMaxRect(band.xMin, z0, band.xMax, z1);
                    float want = Target(own.Under, other.Under, new Vector3(0f, 0f, (z0 + z1) / 2f));
                    int missing = Mathf.RoundToInt(want * strip.width * strip.height) - under.Count(q => strip.Contains(q));
                    if (missing <= 0)
                        continue;
                    // About two in three tries place something (the forest's own thicket and pick odds).
                    int n = Mathf.RoundToInt(missing * 1.5f);
                    forest.Understorey(strip.min, strip.max, n);
                    tries += n;
                }

                // Meadow grass over the whole band, sowing only what the chapter's own fields leave short.
                if (main != null)
                {
                    var source = new SerializedObject(main);
                    var grassGo = new GameObject("SeamGrass");
                    grassGo.transform.SetParent(parent, false);
                    var grass = grassGo.AddComponent<GrassField>();
                    float dense = (own.Grass + other.Grass) / 2f;
                    grass.Shape(band.center, 500f, 510f, dense, dense, new[] { band },
                        source.FindProperty("m_DaisyChance").floatValue, source.FindProperty("m_ButtercupChance").floatValue, 9100 + chapter * 10 + (inward > 0 ? 1 : 2));
                    grass.TopUp(meadows);
                    grass.Configure((Material)source.FindProperty("m_Material").objectReferenceValue, main.Lanes, main.Clearings, main.Boxes, new Vector3[0]);
                }
                log.AppendLine($"  seam fill {key}: trees {planted} (target {own.Trees * 1000f:F1} -> {(own.Trees + other.Trees) * 500f:F1} per 1000 m2), undergrowth tries {tries}, meadow topped up to {(own.Grass + other.Grass) / 2f:F1}");
                log.AppendLine("  " + forest.Report($"seam {key}"));
            }
            return log.ToString();
        }

        /// <summary>Metres a cell of the ground cover's open-ground mask.</summary>
        const float k_CoverCell = 1f;
        /// <summary>The ground cover's density, as a share of the chapter's densest meadow.</summary>
        const float k_CoverShare = 0.7f;

        /// <summary>
        /// Grass on all the tile's open ground (the user, 2026-10-31: 「有些草地上面是没有长草的，就总是会有那么一两小块
        /// 地方……你看看要不要默认直接所有草地上面都平等的长草就好了」): the chapters' meadows are circles with clearings
        /// (farm yards, rings round houses and haystacks), so bare patches showed inside them and everything past
        /// their edge was bare. One more field over the whole ground tops them up (never doubles them) to an even
        /// share of the densest meadow, everywhere except where something solid stands on the ground (paving,
        /// buildings, rocks, trunks: a ray from above meets it before the ground, a 1 m mask), on the roads and
        /// water (the meadows' lanes) and in the crop fields. Before the tile is posed (land coordinates).
        /// </summary>
        internal static string FillGround(Scene scene, int chapter)
        {
            var frame = WorldLayout.Frame(chapter);
            var roots = scene.GetRootGameObjects();
            var all = roots.SelectMany(r => r.GetComponentsInChildren<GrassField>(true)).Where(f => f.name != "GroundCover").ToArray();
            var crops = all.Where(f => f.name.Contains("Wheat")).ToArray();
            var meadows = all.Except(crops).ToArray();
            var main = meadows.OrderByDescending(f => new SerializedObject(f).FindProperty("m_DenseDensity").floatValue).FirstOrDefault();
            if (main == null)
                return "  ground cover: no meadow to match\n";

            // The ground: every collider called Ground (the terrain and its strips) or Meadow (Chapter 4's far bank).
            bool IsGround(Collider c) => c.name.StartsWith("Ground") || c.name == "Meadow";
            var grounds = roots.SelectMany(r => r.GetComponentsInChildren<Collider>(true)).Where(c => c.enabled && !c.isTrigger && IsGround(c)).ToArray();
            if (grounds.Length == 0)
                return "  ground cover: no ground collider\n";
            var bounds = grounds[0].bounds;
            foreach (var g in grounds)
                bounds.Encapsulate(g.bounds);
            var area = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            int width = Mathf.CeilToInt(area.width / k_CoverCell), depth = Mathf.CeilToInt(area.height / k_CoverCell);

            // Open ground: the first solid thing a ray from above meets is the ground (characters and anything that
            // moves don't count: they would leave a bare spot where they stood at export).
            Physics.SyncTransforms();
            bool Moves(Collider c) => c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>(true) != null || c.GetComponentInParent<CastMember>(true) != null
                || c.GetComponentInParent<CharacterController>(true) != null || (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic);
            var mask = new byte[width * depth];
            int open = 0;
            float top = bounds.max.y + 60f;
            var hits = new RaycastHit[16];
            for (int iz = 0; iz < depth; iz++)
                for (int ix = 0; ix < width; ix++)
                {
                    float x = area.xMin + (ix + 0.5f) * k_CoverCell, z = area.yMin + (iz + 0.5f) * k_CoverCell;
                    if (!frame.Contains(z))
                        continue;
                    int n = Physics.RaycastNonAlloc(new Vector3(x, top, z), Vector3.down, hits, top - bounds.min.y + 10f, ~0, QueryTriggerInteraction.Ignore);
                    Collider first = null;
                    float nearest = float.MaxValue;
                    for (int h = 0; h < n; h++)
                        if (hits[h].distance < nearest && hits[h].collider.gameObject.scene == scene && !Moves(hits[h].collider))
                        {
                            nearest = hits[h].distance;
                            first = hits[h].collider;
                        }
                    if (first != null && IsGround(first))
                    {
                        mask[iz * width + ix] = 1;
                        open++;
                    }
                }

            var source = new SerializedObject(main);
            float dense = source.FindProperty("m_DenseDensity").floatValue * k_CoverShare;
            var cover = new GameObject("GroundCover").AddComponent<GrassField>();
            var parent = main.transform.parent;
            cover.transform.SetParent(parent, false);
            float reach = area.size.magnitude;
            cover.Shape(area.center, reach, reach + 5f, dense, dense, new[] { area },
                source.FindProperty("m_DaisyChance").floatValue, source.FindProperty("m_ButtercupChance").floatValue, 9300 + chapter);
            cover.Mask(area, k_CoverCell, width, mask);
            cover.TopUp(meadows);
            var lanes = meadows.SelectMany(f => f.Lanes ?? new GrassField.Lane[0]).ToArray();
            // The meadows' own no-grass boxes (the crop fields beside them) and the crop fields themselves.
            var boxes = new List<Rect>(meadows.SelectMany(f => f.Boxes ?? new Rect[0]));
            foreach (var crop in crops)
            {
                var onlyIn = new SerializedObject(crop).FindProperty("m_OnlyIn");
                for (int i = 0; i < onlyIn.arraySize; i++)
                    boxes.Add(onlyIn.GetArrayElementAtIndex(i).rectValue);
            }
            // The meadows' clearings that reach a road are paving with no collider (the plazas where roads start or
            // fork, the brick ends): those stay clear; the ones off the roads (farm yards, rings round houses and
            // haystacks) get grass.
            var paved = meadows.SelectMany(f => f.Clearings ?? new Vector3[0])
                .Where(c => lanes.Any(l => l.Points != null && l.Points.Length > 1 && OzLand.DistanceToPolyline(new Vector2(c.x, c.y), l.Points, out _) < l.HalfWidth + c.z + 0.3f))
                .Distinct().ToArray();
            cover.Configure((Material)source.FindProperty("m_Material").objectReferenceValue, lanes, paved, boxes.ToArray(), new Vector3[0]);
            return $"  ground cover: {open} m2 of open ground in {width * depth} m2, topped up to {dense:F1} a m2 (before the meadow factor), {cover.TuftCount} tufts; {lanes.Length} lanes, {paved.Length} paved clearings, {boxes.Count} crop/no-grass boxes kept clear\n";
        }

        /// <summary>Land (x, z) of every placed model whose name starts so (trees: "SM_Tree_", undergrowth: "SM_UG_").</summary>
        static List<Vector2> Positions(GameObject[] roots, string prefix)
        {
            var found = new List<Vector2>();
            foreach (var root in roots)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith(prefix) && (t.parent == null || !t.parent.name.StartsWith(prefix)) && !t.name.Contains("_LOD"))
                        found.Add(new Vector2(t.position.x, t.position.z));
            return found;
        }

        static SeamStats LoadSeamStats()
        {
            try
            {
                string path = System.IO.File.Exists(k_SeamStatsPath) ? k_SeamStatsPath : k_OldSeamStatsPath;
                if (System.IO.File.Exists(path))
                    return JsonUtility.FromJson<SeamStats>(System.IO.File.ReadAllText(path)) ?? new SeamStats();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[YBR] SeamStats unreadable, starting over: {e.Message}");
            }
            return new SeamStats();
        }

        static void SaveSeamStats(SeamStats stats)
        {
            stats.Sides.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            string json = JsonUtility.ToJson(stats, true);
            // A failed write only costs the neighbours' newest numbers, never the tile being saved.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    System.IO.File.WriteAllText(k_SeamStatsPath, json);
                    break;
                }
                catch (System.IO.IOException e)
                {
                    if (attempt >= 5)
                    {
                        Debug.LogWarning($"[YBR] SeamStats not saved ({e.Message}); the tile goes on with these numbers.");
                        break;
                    }
                    System.Threading.Thread.Sleep(200 * attempt);
                }
            }
        }
    }
}
