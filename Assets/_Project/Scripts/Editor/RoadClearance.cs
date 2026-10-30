using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// Nothing stands on the yellow brick road (the user, 2026-10-28: 「以后不可以出现任何东西，包括树或者什么
    /// 其他的东西和这些砖块的表面重叠……黄砖路是翡翠城的意志延伸」). A build check for every scene with roads:
    /// a tree, rock, bush, prop or fence whose footprint comes within <see cref="Margin"/> of a road's bricks is
    /// moved straight off it (set back on the ground there), or taken out when it can't be; each one is reported.
    /// TileExport runs it on every tile; a chapter builder calls <see cref="Apply"/> before saving its own scene.
    /// Nor may anything hang low over the bricks (the commander, 2026-10-30): a branch, canopy or root less than
    /// <see cref="Headroom"/> above the road over its bricks moves the whole tree off by as much as it takes.
    /// Left alone: the roads and plazas themselves, grass, the ground, invisible walls, story figures and companions,
    /// what a director points at (story props the chapter put on the road on purpose), and <see cref="Allow"/>ed things.
    /// </summary>
    public static class RoadClearance
    {
        /// <summary>Clear space beside the bricks, each side (m).</summary>
        public const float Margin = 0.5f;

        /// <summary>Clear height over the bricks (m): nothing lower may hang over them.</summary>
        public const float Headroom = 3f;

        static readonly HashSet<GameObject> s_Allowed = new();

        /// <summary>
        /// A builder's deliberate exception (a story prop that belongs on the road). Kept for the whole build, so the
        /// chapter's own scene and its tile (TileExport.SaveTile runs Apply too) both see it; cleared when the next
        /// build begins (TileExport.Begin).
        /// </summary>
        public static void Allow(GameObject go)
        {
            if (go != null)
                s_Allowed.Add(go);
        }

        /// <summary>A new build begins: last build's exceptions no longer apply.</summary>
        internal static void ResetAllowed() => s_Allowed.Clear();

        struct Lane
        {
            public Vector2[] Points;
            public float Reach;     // half the road's width plus the margin
            public float Half;      // half the road's width: the bricks themselves
            public Rect Box;
        }

        /// <summary>Clears every road in the scene; returns the report (also logged).</summary>
        public static string Apply(Scene scene, ICollection<GameObject> keep = null)
        {
            var report = new StringBuilder();
            var roots = scene.GetRootGameObjects();
            var lanes = new List<Lane>();
            foreach (var road in roots.SelectMany(r => r.GetComponentsInChildren<RoadPath>(true)))
            {
                var points = road.Points;
                if (points == null || points.Length < 2)
                    continue;
                // The course is in world coordinates here: scenes are built at the origin, tiles before they are posed.
                var world = points;
                float reach = road.HalfWidth + Margin;
                var min = world[0];
                var max = world[0];
                foreach (var p in world)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                lanes.Add(new Lane { Points = world, Reach = reach, Half = road.HalfWidth, Box = Rect.MinMaxRect(min.x - reach, min.y - reach, max.x + reach, max.y + reach) });
            }
            if (lanes.Count == 0)
                return "";

            var keepSet = new HashSet<GameObject>(keep ?? new GameObject[0]);
            foreach (var director in roots.SelectMany(r => r.GetComponentsInChildren<StoryDirector>(true)))
                foreach (var target in DirectorTargets(director))
                    keepSet.Add(target);
            var grounds = TileExport.Grounds(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)));
            var groundColliders = grounds.Select(g => g.GetComponent<Collider>()).Where(c => c != null).ToArray();
            Physics.SyncTransforms();

            // The things to check: each tree, rock, bush, prop or fence piece, found from the top down. A group too
            // big to be one thing (a wood of trees, a field) is looked into; a big thing of its own (a house) is left.
            var units = new List<Transform>();
            void Visit(Transform t)
            {
                if ((t.hideFlags & HideFlags.DontSave) != 0 || Exempt(t, grounds, keepSet))
                    return;
                if (!Footprint(t, out var foot))
                    return;
                bool own = t.TryGetComponent<Renderer>(out _) || t.TryGetComponent<Collider>(out _);
                bool small = foot.width <= 14f && foot.height <= 14f;
                // An empty node holding several things is a group, never one thing (Chapter 1's 148 sunflowers and
                // Chapter 2's Flowers, Rocks and Sunflowers moved or went whole, 2026-10-29): it is always opened.
                // One thing is what has its own renderer or collider, or a model placed whole (a tree).
                bool oneThing = own || UnityEditor.PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) || t.childCount <= 1;
                if (!oneThing)
                {
                    foreach (Transform child in t)
                        Visit(child);
                    return;
                }
                if (small)
                {
                    // An unseen collider of its own is a wall unless it is trunk-sized (a tree's trunk beside its tree).
                    bool unseenOnly = !SeenBelow(t);
                    if (!unseenOnly || (foot.width <= 2f && foot.height <= 2f))
                        units.Add(t);
                    return;
                }
                if (own)
                    return;
                foreach (Transform child in t)
                    Visit(child);
            }
            foreach (var root in roots)
                Visit(root.transform);

            int moved = 0, removed = 0;
            foreach (var unit in units)
            {
                if (unit == null || !Footprint(unit, out var foot))
                    continue;
                if (!Overlap(lanes, foot, out var lane, out var nearest, out float gap))
                {
                    if (ClearOverhang(unit, lanes, groundColliders, report))
                        moved++;
                    else if (unit == null)
                        removed++;
                    continue;
                }
                // Push it straight off the bricks, away from the road's middle, then onto the ground there.
                var centre = foot.center;
                var away = centre - nearest;
                if (away.sqrMagnitude < 0.0001f)
                    away = RoadNormal(lane.Points, nearest);
                away.Normalize();
                float push = lane.Reach - gap + 0.1f;
                var shift = new Vector3(away.x, 0f, away.y) * push;
                var before = unit.position;
                var after = before + shift;
                after.y += GroundAt(groundColliders, after) - GroundAt(groundColliders, before);
                unit.position = after;
                foot.center += new Vector2(shift.x, shift.z);
                if (Overlap(lanes, foot, out _, out _, out _))
                {
                    report.AppendLine($"  road clear: removed {Path(unit)} (no room beside the road)");
                    Object.DestroyImmediate(unit.gameObject);
                    removed++;
                }
                else
                {
                    report.AppendLine($"  road clear: moved {Path(unit)} {push:F2} m off the road");
                    moved++;
                    ClearOverhang(unit, lanes, groundColliders, report);
                }
            }
            string text = $"  road clear: {moved} moved, {removed} removed\n" + report;
            string where = !string.IsNullOrEmpty(scene.name) ? scene.name : !string.IsNullOrEmpty(scene.path) ? scene.path : "the scene being built";
            Debug.Log($"[YBR] Road clearance in {where}:\n{text}");
            return text;
        }

        /// <summary>
        /// Moves a thing whose branches, canopy or roots hang over the bricks lower than <see cref="Headroom"/> on
        /// out from the road until none do (a few steps), or takes it out; true when it was moved. A canopy wider
        /// than the room beside the road can't be helped and goes.
        /// </summary>
        static bool ClearOverhang(Transform unit, List<Lane> lanes, Collider[] grounds, StringBuilder report)
        {
            float total = 0f;
            for (int step = 0; step < 6; step++)
            {
                float ground = GroundAt(grounds, unit.position);
                if (!LowOverBricks(unit, lanes, grounds, ground, out var lane, out var nearest, out float need))
                {
                    if (total <= 0f)
                        return false;
                    report.AppendLine($"  road clear: moved {Path(unit)} {total:F2} m out (it hung under {Headroom:F0} m over the road)");
                    return true;
                }
                var away = new Vector2(unit.position.x, unit.position.z) - nearest;
                if (away.sqrMagnitude < 0.0001f)
                    away = RoadNormal(lane.Points, nearest);
                away.Normalize();
                float push = need + 0.15f;
                var before = unit.position;
                var after = before + new Vector3(away.x, 0f, away.y) * push;
                after.y += GroundAt(grounds, after) - GroundAt(grounds, before);
                unit.position = after;
                total += push;
                if (total > 12f)
                    break;
            }
            report.AppendLine($"  road clear: removed {Path(unit)} (it hangs low over the road and no room beside it)");
            Object.DestroyImmediate(unit.gameObject);
            return false;
        }

        /// <summary>
        /// Does any part of it lower than the headroom (only the nearest level of detail) lie over a road's bricks?
        /// The road point under the worst of it, and how far that part must go to clear the bricks.
        /// </summary>
        static bool LowOverBricks(Transform unit, List<Lane> lanes, Collider[] grounds, float ground, out Lane hit, out Vector2 nearest, out float need)
        {
            hit = default;
            nearest = default;
            need = 0f;
            foreach (var r in unit.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null)
                    continue;
                var lod = r.GetComponentInParent<LODGroup>();
                if (lod != null)
                {
                    var lods = lod.GetLODs();
                    if (lods.Length > 0 && System.Array.IndexOf(lods[0].renderers, r) < 0)
                        continue;
                }
                var b = r.bounds;
                if (b.min.y - ground >= Headroom)
                    continue;
                var box = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
                if (!lanes.Any(l => l.Box.Overlaps(box)))
                    continue;
                var toWorld = r.localToWorldMatrix;
                using var data = Mesh.AcquireReadOnlyMeshData(mf.sharedMesh);
                var verts = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
                data[0].GetVertices(verts);
                foreach (var v in verts)
                {
                    var w = toWorld.MultiplyPoint3x4(v);
                    // Roughly first (the ground at its foot), then exactly over the road there (a tree up a bank
                    // reaches lower over the road below it: Chapter 4's pine at 2.3 m, 2026-10-30).
                    if (w.y - ground >= Headroom + 4f)
                        continue;
                    var q = new Vector2(w.x, w.z);
                    foreach (var lane in lanes)
                    {
                        if (!lane.Box.Contains(q))
                            continue;
                        var pts = lane.Points;
                        for (int i = 0; i + 1 < pts.Length; i++)
                        {
                            var a = pts[i];
                            var ab = pts[i + 1] - a;
                            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                            var on = a + ab * t;
                            float over = lane.Half - (q - on).magnitude;
                            if (over > need && w.y - GroundAt(grounds, w) < Headroom)
                            {
                                need = over;
                                nearest = on;
                                hit = lane;
                            }
                        }
                    }
                }
                verts.Dispose();
            }
            return need > 0f;
        }

        static IEnumerable<GameObject> DirectorTargets(StoryDirector director)
        {
            var p = new UnityEditor.SerializedObject(director).GetIterator();
            while (p.Next(true))
                if (p.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && p.objectReferenceValue != null)
                {
                    if (p.objectReferenceValue is GameObject g)
                        yield return g;
                    else if (p.objectReferenceValue is Component c)
                        yield return c.gameObject;
                }
        }

        static bool Exempt(Transform t, HashSet<GameObject> grounds, HashSet<GameObject> keep)
        {
            if (grounds.Contains(t.gameObject) || keep.Contains(t.gameObject) || s_Allowed.Contains(t.gameObject))
                return true;
            // Only its shadow is drawn (Chapter 4's shade canopies over the gulfs, 2026-10-30): nothing stands there.
            if (t.TryGetComponent<Renderer>(out var shadowOnly) && shadowOnly.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                return true;
            for (var p = t; p != null; p = p.parent)
            {
                if (keep.Contains(p.gameObject) || s_Allowed.Contains(p.gameObject))
                    return true;
                if (p.GetComponent<RoadPath>() != null || p.GetComponent<GrassField>() != null || p.GetComponent<StoryDirector>() != null
                    || p.GetComponent<CastMember>() != null || p.GetComponent<NavMeshAgent>() != null || p.GetComponent<Animator>() != null
                    || p.GetComponent<PlayerController>() != null || p.GetComponent<Camera>() != null || p.GetComponent<Light>() != null)
                    return true;
                string name = p.name;
                if (name.Contains("Road") || name.Contains("Plaza") || name.Contains("Brick") || name.Contains("Bridge")
                    || name.Contains("Boundary") || name.Contains("Clouds") || name.Contains("Sky"))
                    return true;
            }
            return false;
        }

        /// <summary>Where it stands on the ground (x, z): its solid parts if it has any (a tree's trunk), else what is seen.</summary>
        static bool Footprint(Transform unit, out Rect foot)
        {
            Bounds? bounds = null;
            void Add(Bounds b) => bounds = bounds.HasValue ? Encapsulated(bounds.Value, b) : b;
            foreach (var c in unit.GetComponentsInChildren<Collider>())
                if (!c.isTrigger && c.enabled)
                    Add(c.bounds);
            if (!bounds.HasValue)
                foreach (var r in unit.GetComponentsInChildren<Renderer>())
                    if (r.enabled)
                        Add(r.bounds);
            if (!bounds.HasValue)
            {
                foot = default;
                return false;
            }
            var b = bounds.Value;
            // A tall thing with nothing solid (a canopy over its trunk): only a metre at its middle stands on the
            // ground, about where its trunk is (so a tree and its trunk collider, kept apart, move alike).
            // Only a single model is a tree: an empty node over many things on a slope is as tall, and is a group
            // (Chapter 1's sunflowers measured 1 m that way and moved as one, 2026-10-29).
            var size = new Vector2(b.size.x, b.size.z);
            bool single = unit.TryGetComponent<Renderer>(out _) || UnityEditor.PrefabUtility.IsAnyPrefabInstanceRoot(unit.gameObject);
            if (single && b.size.y > 3f && unit.GetComponentInChildren<Collider>() == null)
                size = Vector2.Min(size, Vector2.one);
            foot = new Rect(new Vector2(b.center.x, b.center.z) - size / 2f, size);
            return true;
        }

        static bool SeenBelow(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                if (r.enabled)
                    return true;
            return false;
        }

        static Bounds Encapsulated(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }

        /// <summary>Does the footprint come within a road's reach? The nearest road point and how far off it is.</summary>
        static bool Overlap(List<Lane> lanes, Rect foot, out Lane hit, out Vector2 nearest, out float gap)
        {
            hit = default;
            nearest = default;
            gap = float.MaxValue;
            bool any = false;
            foreach (var lane in lanes)
            {
                if (!lane.Box.Overlaps(foot))
                    continue;
                var pts = lane.Points;
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    // Along each stretch of the course, a few points (they are about half a metre apart).
                    for (int k = 0; k <= 2; k++)
                    {
                        var p = Vector2.Lerp(pts[i], pts[i + 1], k / 2f);
                        float d = DistanceToRect(p, foot);
                        if (d < lane.Reach && d < gap)
                        {
                            gap = d;
                            nearest = p;
                            hit = lane;
                            any = true;
                        }
                    }
                }
            }
            return any;
        }

        static float DistanceToRect(Vector2 p, Rect r)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static Vector2 RoadNormal(Vector2[] pts, Vector2 at)
        {
            int best = 0;
            for (int i = 0; i + 1 < pts.Length; i++)
                if ((pts[i] - at).sqrMagnitude < (pts[best] - at).sqrMagnitude)
                    best = i;
            var along = pts[Mathf.Min(best + 1, pts.Length - 1)] - pts[Mathf.Max(best - 1, 0)];
            return new Vector2(-along.y, along.x);
        }

        static float GroundAt(Collider[] grounds, Vector3 at)
        {
            var ray = new Ray(new Vector3(at.x, at.y + 60f, at.z), Vector3.down);
            float best = at.y;
            float bestDistance = float.MaxValue;
            foreach (var g in grounds)
                if (g.Raycast(ray, out var hit, 200f) && hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    best = hit.point.y;
                }
            return best;
        }

        static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
