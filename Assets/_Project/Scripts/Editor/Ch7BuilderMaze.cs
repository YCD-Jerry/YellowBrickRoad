using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Narrative;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        // The castle 30 m longer to the west (N-195): x -250 to -190. The maze fills the new half, x -250 to -222.
        public const float k_CastleWestEnd = -250f;
        const float k_MazeEast = -222f, k_MazeCell = 2f, k_MazeWallThick = 0.5f, k_MazeWallHigh = 2.6f;
        const int k_MazeColumns = 14, k_MazeRows = 14;           // x from -250, z from -14
        const string k_SlicedDir = "Assets/_Project/Art/Graybox/Ch7Castle";

        /// <summary>
        /// Until the 建模 session's SM_CastleWalls_v2 comes (ordered 2026-11-06): the wall model twice, the original without its west side and a copy 30 m west without its east side,
        /// so the ring runs 60 m in the same stone; and the yard's paving copied into the new half. Sliced meshes are saved under Graybox/Ch7Castle.
        /// </summary>
        static void Ch7CastleWest(Transform castle, GameObject walls, GameObject yard)
        {
            if (!AssetDatabase.IsValidFolder(k_SlicedDir))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Graybox", "Ch7Castle");
            var copy = Object.Instantiate(walls, walls.transform.parent);
            copy.name = walls.name + "West";
            copy.transform.position = walls.transform.position + Vector3.left * 30f;
            // What each keeps, by where each triangle's middle is: the old west wall with everything on it (hoarding, pilasters) and its towers go, and of the copy only the west part
            // stays. Along the north and south walls the two meet at x -219.6; inside them (|z| under 13) the old one keeps east of -216.5 and the copy west of -223.5.
            foreach (var renderer in walls.GetComponentsInChildren<MeshFilter>(true))
                Slice(renderer, "East", renderer.name is "Towers" or "TowerRoofs" ? -1000f : -219.6f, true);   // its west towers stay, halfway along the longer walls, over the seam
            foreach (var renderer in copy.GetComponentsInChildren<MeshFilter>(true))
            {
                if (renderer.name == "Banners")
                {
                    Object.DestroyImmediate(renderer.gameObject);
                    continue;
                }
                Slice(renderer, "West", renderer.name is "Towers" or "TowerRoofs" ? -235f : -219.6f, false);
            }
            var paving = yard.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Paving");
            var west = new GameObject("PavingWest");
            west.transform.SetParent(paving.transform.parent, false);
            west.transform.SetPositionAndRotation(paving.transform.position + Vector3.left * 30f, paving.transform.rotation);
            west.transform.localScale = paving.transform.localScale;
            west.layer = paving.gameObject.layer;
            west.AddComponent<MeshFilter>().sharedMesh = paving.sharedMesh;
            west.AddComponent<MeshRenderer>().sharedMaterials = paving.GetComponent<MeshRenderer>().sharedMaterials;
        }

        /// <summary>N-266: the yard model's pillars are one mesh; this keeps every triangle whose middle is more than 0.9 m (across the ground) from the given spot, saved beside the sliced walls.</summary>
        static void DropPillar(MeshFilter filter, Vector2 spot)
        {
            var source = filter.sharedMesh;
            if (source == null)
                return;
            if (!AssetDatabase.IsValidFolder(k_SlicedDir))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Graybox", "Ch7Castle");
            var toWorld = filter.transform.localToWorldMatrix;
            var vertices = source.vertices;
            var mesh = Object.Instantiate(source);
            mesh.name = $"{source.name}_N266";
            int dropped = 0;
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var triangles = source.GetTriangles(s);
                var kept = new List<int>(triangles.Length);
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    var middle = (toWorld.MultiplyPoint3x4(vertices[triangles[t]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 1]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 2]])) / 3f;
                    if (Vector2.Distance(new Vector2(middle.x, middle.z), spot) > 0.9f)
                        kept.AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
                    else
                        dropped++;
                }
                mesh.SetTriangles(kept, s);
            }
            mesh.RecalculateBounds();
            string path = $"{k_SlicedDir}/{filter.name}_N266.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, path);
            filter.sharedMesh = mesh;
            Debug.Log($"[YBR] Chapter 7: the pillar at {spot} cut from the yard ({dropped} triangles)");
        }

        /// <summary>Keeps the triangles whose middle is east (or west) of the cut, per sub-mesh, in a mesh saved beside the others.</summary>
        static void Slice(MeshFilter filter, string side, float cut, bool keepEast)
        {
            var source = filter.sharedMesh;
            if (source == null)
                return;
            var toWorld = filter.transform.localToWorldMatrix;
            var vertices = source.vertices;
            var mesh = Object.Instantiate(source);
            mesh.name = $"{source.name}_{side}";
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var triangles = source.GetTriangles(s);
                var kept = new List<int>(triangles.Length);
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    var middle = (toWorld.MultiplyPoint3x4(vertices[triangles[t]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 1]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 2]])) / 3f;
                    float x = middle.x;
                    bool inside = Mathf.Abs(middle.z) < 13f && cut > -230f && cut < -210f;
                    if (keepEast ? x > (inside ? -216.5f : cut) : x < (inside ? -223.5f : cut))
                        kept.AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
                }
                mesh.SetTriangles(kept, s);
            }
            mesh.RecalculateBounds();
            string path = $"{k_SlicedDir}/{filter.name}_{side}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, path);
            filter.sharedMesh = mesh;
        }

        /// <summary>
        /// The Witch's maze (N-195 ②): a 14 by 14 grid of 2 m cells over the west half, a recursive-backtracker maze from a fixed seed with a few walls taken out so there is more than one way,
        /// an open square of nine cells round her dais in the middle (N-213), the entrance in its east side and the rain barrel at the far west. Walls 2.6 m: higher than her eye, so the beam
        /// and the bolt stop at them. Every piece solid (BoxCollider, house layer, so the camera stays on her side); the barrel solid. 建模's modules (N-213), grey boxes where one is missing.
        /// </summary>
        static void Ch7MazeBuild(Ch7Director director, Transform castle)
        {
            var root = new GameObject("Maze").transform;
            root.SetParent(castle, true);
            var scale = castle.lossyScale;
            root.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            float floor = 0.048f;      // the flagstones' top (PavingWalk)

            // Cells: open[i, j, d] for the four ways out of each (0 east +x, 1 north +z, 2 west, 3 south).
            int nx = k_MazeColumns, nz = k_MazeRows;
            var east = new bool[nx + 1, nz];     // a wall on the line x = i between (i-1, j) and (i, j); i = 0 and nx are the outside
            var north = new bool[nx, nz + 1];    // a wall on the line z = j between (i, j-1) and (i, j)
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j < nz; j++)
                    east[i, j] = true;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j <= nz; j++)
                    north[i, j] = true;
            var seen = new bool[nx, nz];
            // The corners hold the castle's towers (the west ones, and the old west ones halfway along): not part of the maze. The dais's square is carved open first.
            foreach (var (i, j) in new[] { (0, 0), (0, nz - 1), (nx - 1, 0), (nx - 1, nz - 1) })
                seen[i, j] = true;
            // The dais's square: three cells by three (N-213: two by two left a quarter metre round 建模's 3 m dais), cells 6 to 8 both ways; centre x -235, z 1.
            int di = 6, dj = 6, room = 3;
            for (int a = di; a < di + room; a++)
                for (int b = dj; b < dj + room; b++)
                {
                    if (a > di)
                        east[a, b] = false;
                    if (b > dj)
                        north[a, b] = false;
                }
            var random = new System.Random(1900 + 7);
            var stack = new Stack<(int, int)>();
            stack.Push((nx - 1, 7));
            seen[nx - 1, 7] = true;
            while (stack.Count > 0)
            {
                var (ci, cj) = stack.Peek();
                var ways = new List<(int, int, int)>();
                if (ci + 1 < nx && !seen[ci + 1, cj]) ways.Add((ci + 1, cj, 0));
                if (cj + 1 < nz && !seen[ci, cj + 1]) ways.Add((ci, cj + 1, 1));
                if (ci - 1 >= 0 && !seen[ci - 1, cj]) ways.Add((ci - 1, cj, 2));
                if (cj - 1 >= 0 && !seen[ci, cj - 1]) ways.Add((ci, cj - 1, 3));
                if (ways.Count == 0)
                {
                    stack.Pop();
                    continue;
                }
                var (ni, nj, d) = ways[random.Next(ways.Count)];
                Open(ci, cj, d);
                seen[ni, nj] = true;
                // The dais's square is one room: walking into any of it sees all of it.
                if (ni >= di && ni < di + room && nj >= dj && nj < dj + room)
                    for (int a = di; a < di + room; a++)
                        for (int b = dj; b < dj + room; b++)
                            seen[a, b] = true;
                stack.Push((ni, nj));
            }
            void Open(int i, int j, int d)
            {
                switch (d)
                {
                    case 0: east[i + 1, j] = false; break;
                    case 1: north[i, j + 1] = false; break;
                    case 2: east[i, j] = false; break;
                    default: north[i, j] = false; break;
                }
            }
            // A few loops, so a wrong turn is not always a dead end (inner walls only).
            for (int n = 0; n < 14; n++)
            {
                int i = 1 + random.Next(nx - 1), j = random.Next(nz);
                if (random.Next(2) == 0)
                    east[i, j] = false;
                else if (j > 0)
                    north[random.Next(nx), j] = false;
            }
            // The outside: north, south and west are the castle's walls; the east side is the maze's own, open at the entrance (row 7).
            for (int j = 0; j < nz; j++)
                east[0, j] = false;
            for (int i = 0; i < nx; i++)
                north[i, 0] = north[i, nz] = false;
            east[nx, 7] = false;
            for (int j = 0; j < nz; j++)
                if (j != 7)
                    east[nx, j] = true;

            // How far it is, in cells, from the mouth to the barrel and to the dais (logged; a maze whose barrel can't be reached throws).
            var steps = new int[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    steps[i, j] = -1;
            var queue = new Queue<(int, int)>();
            steps[nx - 1, 7] = 0;
            queue.Enqueue((nx - 1, 7));
            while (queue.Count > 0)
            {
                var (ci, cj) = queue.Dequeue();
                void Step(int ni, int nj, bool wall)
                {
                    if (wall || ni < 0 || nj < 0 || ni >= nx || nj >= nz || steps[ni, nj] >= 0)
                        return;
                    steps[ni, nj] = steps[ci, cj] + 1;
                    queue.Enqueue((ni, nj));
                }
                Step(ci + 1, cj, ci + 1 >= nx || east[ci + 1, cj]);
                Step(ci - 1, cj, east[ci, cj]);
                Step(ci, cj + 1, cj + 1 >= nz || north[ci, cj + 1]);
                Step(ci, cj - 1, north[ci, cj]);
            }
            if (steps[0, 7] < 0)
                throw new System.Exception("Chapter 7 maze: the barrel can't be reached");
            Debug.Log($"[YBR] Chapter 7 maze: mouth to barrel {steps[0, 7]} cells, mouth to dais {steps[di + 1, dj + 1]} cells, barrel to dais {Mathf.Abs(steps[0, 7] - steps[di + 1, dj + 1])}+ cells");
            // N-264: the ways out of each cell (the castle's walls round the outside are no way out; nor is the mouth, for this).
            bool Way(int i, int j, int d) => d switch
            {
                0 => i + 1 < nx && !east[i + 1, j],
                1 => j + 1 < nz && !north[i, j + 1],
                2 => i > 0 && !east[i, j],
                _ => j > 0 && !north[i, j],
            };
            int[,] Walk(int si, int sj)
            {
                var far = new int[nx, nz];
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                        far[i, j] = -1;
                far[si, sj] = 0;
                var open = new Queue<(int, int)>();
                open.Enqueue((si, sj));
                while (open.Count > 0)
                {
                    var (ci, cj) = open.Dequeue();
                    for (int d = 0; d < 4; d++)
                    {
                        if (!Way(ci, cj, d))
                            continue;
                        int ni = ci + (d == 0 ? 1 : d == 2 ? -1 : 0), nj = cj + (d == 1 ? 1 : d == 3 ? -1 : 0);
                        if (far[ni, nj] >= 0)
                            continue;
                        far[ni, nj] = far[ci, cj] + 1;
                        open.Enqueue((ni, nj));
                    }
                }
                return far;
            }
            var fromMouth = Walk(nx - 1, 7);
            var fromBarrel = Walk(0, 7);
            int deepI = nx - 1, deepJ = 7, deepWay = 2, deepScore = -1;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (fromMouth[i, j] < 0 || fromBarrel[i, j] < 0 || (i >= di && i < di + room && j >= dj && j < dj + room))
                        continue;
                    int ways = 0, only = 0;
                    for (int d = 0; d < 4; d++)
                        if (Way(i, j, d))
                        {
                            ways++;
                            only = d;
                        }
                    if (ways != 1)
                        continue;
                    // The nearer of the two counts most; the farther breaks ties.
                    int score = Mathf.Min(fromMouth[i, j], fromBarrel[i, j]) * 100 + Mathf.Max(fromMouth[i, j], fromBarrel[i, j]);
                    if (score > deepScore)
                        (deepI, deepJ, deepWay, deepScore) = (i, j, only, score);
                }
            Debug.Log($"[YBR] Chapter 7 maze: the deepest dead end is cell ({deepI}, {deepJ}), {fromMouth[deepI, deepJ]} cells from the mouth and {fromBarrel[deepI, deepJ]} from the barrel");

            var pieces = new List<Transform>();
            var delay = new List<float>();
            var dais = new Vector3(k_CastleWestEnd + (di + room * 0.5f) * k_MazeCell, floor, -14f + (dj + room * 0.5f) * k_MazeCell);
            float farthest = 30f;
            void Add(GameObject piece)
            {
                piece.transform.SetParent(root, true);
                pieces.Add(piece.transform);
                delay.Add(Mathf.Clamp01(Vector2.Distance(new Vector2(piece.transform.position.x, piece.transform.position.z), new Vector2(dais.x, dais.z)) / farthest));
            }
            // Size in the piece's own frame, a wall's length along its z; yaw 90 lays it along x.
            GameObject Piece(string name, string model, Vector3 at, Vector3 size, float yaw)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/{model}.fbx");
                GameObject piece;
                if (prefab != null)
                {
                    piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    piece.name = name;
                    piece.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                    foreach (var c in piece.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(c);
                    // In the piece's own frame: it turns with it.
                    var solid = piece.AddComponent<BoxCollider>();
                    solid.center = Vector3.up * size.y * 0.5f;
                    solid.size = size;
                }
                else
                {
                    piece = Ch7Solid(name, castle, at, yaw == 0f ? size : new Vector3(size.z, size.y, size.x), "Ch7_Stone");
                }
                foreach (var t in piece.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = k_HouseLayer;
                return piece;
            }
            // N-217: a few inner walls round the dais are glass: as solid as stone to walk into, but her eye and her green bolt go through them, so hiding behind one
            // doesn't help. N-235: one to each twelfth of the circle round her, the inner wall there nearest 7 m from her (not the dais's own square).
            var glass = new HashSet<(bool, int, int)>();
            var daisMiddle = new Vector2(k_CastleWestEnd + (di + room * 0.5f) * k_MazeCell, -14f + (dj + room * 0.5f) * k_MazeCell);
            var bestGlass = new (bool, int, int)?[12];
            var bestOff = new float[12];
            // The walls and posts as flat shapes: a wall is a segment 0.5 m thick, a post a 0.3 m circle at each end of a wall.
            var segments = new List<(Vector2, Vector2, bool, int, int)>();
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j < nz; j++)
                    if (east[i, j])
                        segments.Add((new Vector2(k_CastleWestEnd + i * k_MazeCell, -14f + j * k_MazeCell), new Vector2(k_CastleWestEnd + i * k_MazeCell, -14f + (j + 1) * k_MazeCell), true, i, j));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j <= nz; j++)
                    if (north[i, j])
                        segments.Add((new Vector2(k_CastleWestEnd + i * k_MazeCell, -14f + j * k_MazeCell), new Vector2(k_CastleWestEnd + (i + 1) * k_MazeCell, -14f + j * k_MazeCell), false, i, j));
            static float SegmentGap(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                // Closest distance between segments ab and cd, by sampling (short segments, plenty).
                float best = float.MaxValue;
                for (int n = 0; n <= 40; n++)
                {
                    var p = Vector2.Lerp(a, b, n / 40f);
                    var cd = d - c;
                    float t = Mathf.Clamp01(Vector2.Dot(p - c, cd) / cd.sqrMagnitude);
                    best = Mathf.Min(best, (p - (c + cd * t)).magnitude);
                }
                return best;
            }
            // Her eye to a point 0.8 m behind the wall's middle: nothing but this wall (and its own end posts, which the line misses by the middle) on the way.
            bool OnlyThis(bool alongZ, int i, int j, Vector2 middle, Vector2 behind)
            {
                foreach (var (a, b, z, si, sj) in segments)
                {
                    if (z == alongZ && si == i && sj == j)
                        continue;
                    if (SegmentGap(daisMiddle, behind, a, b) < 0.45f)
                        return false;
                }
                return true;
            }
            void Consider(bool alongZ, int i, int j, Vector2 middle)
            {
                var off = middle - daisMiddle;
                float far = off.magnitude;
                if (far < 2.9f || far > 10f)
                    return;
                var across = alongZ ? new Vector2(Mathf.Sign(off.x), 0f) : new Vector2(0f, Mathf.Sign(off.y));
                // Square enough to her that the pane, not its end posts, is what she looks through.
                if (Mathf.Abs(Vector2.Dot(off.normalized, across)) < 0.6f || !OnlyThis(alongZ, i, j, middle, middle + across * 0.8f))
                    return;
                int sector = Mathf.Clamp(Mathf.FloorToInt((Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg + 180f) / 30f), 0, 11);
                float miss = Mathf.Abs(far - 7f);
                if (bestGlass[sector] == null || miss < bestOff[sector])
                {
                    bestGlass[sector] = (alongZ, i, j);
                    bestOff[sector] = miss;
                }
            }
            for (int i = 1; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (east[i, j])
                        Consider(true, i, j, new Vector2(k_CastleWestEnd + i * k_MazeCell, -14f + (j + 0.5f) * k_MazeCell));
            for (int i = 0; i < nx; i++)
                for (int j = 1; j < nz; j++)
                    if (north[i, j])
                        Consider(false, i, j, new Vector2(k_CastleWestEnd + (i + 0.5f) * k_MazeCell, -14f + j * k_MazeCell));
            foreach (var chosen in bestGlass)
                if (chosen != null)
                    glass.Add(chosen.Value);
            // N-276 (replaces N-265's spaced-out panes): a third of the inner walls glass, so that lost anywhere she may be lit. Picked one at a time for what her eye gains: sight
            // lines from the dais to five spots in each cell, a line being open when every wall it crosses is glass and it misses every post. Each pick favours the cells in the
            // biggest connected stretch still dark, and lines needing few more panes. Still solid to walk into, so the maze's ways are unchanged. None round a tower's corner cell or
            // the deep dead end.
            bool Corner(int i, int j) => (i == 0 || i == nx - 1) && (j == 0 || j == nz - 1);
            // Nor round the deep dead end (N-264): a glass end there reads as a way on.
            bool Deep(int i, int j) => i == deepI && j == deepJ;
            glass.RemoveWhere(w => w.Item1 ? Deep(w.Item2 - 1, w.Item3) || Deep(w.Item2, w.Item3) : Deep(w.Item2, w.Item3 - 1) || Deep(w.Item2, w.Item3));
            var inner = new List<(bool, int, int)>();
            for (int i = 1; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (east[i, j] && !Corner(i - 1, j) && !Corner(i, j) && !Deep(i - 1, j) && !Deep(i, j))
                        inner.Add((true, i, j));
            for (int i = 0; i < nx; i++)
                for (int j = 1; j < nz; j++)
                    if (north[i, j] && !Corner(i, j - 1) && !Corner(i, j) && !Deep(i, j - 1) && !Deep(i, j))
                        inner.Add((false, i, j));
            int wantGlass = Mathf.CeilToInt(inner.Count / 3f);
            var canGlaze = new HashSet<(bool, int, int)>(inner);
            var allWalls = segments.Select(w => (w.Item3, w.Item4, w.Item5, w.Item1, w.Item2)).ToList();
            // A wall's two ends, as grid nodes; a post stands on each.
            static ((int, int), (int, int)) Ends((bool, int, int) w) => w.Item1 ? ((w.Item2, w.Item3), (w.Item2, w.Item3 + 1)) : ((w.Item2, w.Item3), (w.Item2 + 1, w.Item3));
            var nodeWalls = new Dictionary<(int, int), List<(bool, int, int)>>();
            foreach (var (alongZ, wi, wj, _, _) in allWalls)
            {
                var ends = Ends((alongZ, wi, wj));
                foreach (var node in new[] { ends.Item1, ends.Item2 })
                {
                    if (!nodeWalls.TryGetValue(node, out var list))
                        nodeWalls[node] = list = new List<(bool, int, int)>();
                    list.Add((alongZ, wi, wj));
                }
            }
            // A post can only let light by if one of its walls can be glass.
            var clearable = new HashSet<(int, int)>(nodeWalls.Where(kv => kv.Value.Any(canGlaze.Contains)).Select(kv => kv.Key));
            var clearNodes = new HashSet<(int, int)>();
            foreach (var w in glass)
            {
                clearNodes.Add(Ends(w).Item1);
                clearNodes.Add(Ends(w).Item2);
            }
            // For each spot: the walls its line crosses and the posts it passes; no line at all when something that must stay stone stops it.
            var cellLines = new Dictionary<(int, int), List<(List<(bool, int, int)> walls, List<(int, int)> posts)>>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (fromMouth[i, j] < 0 || (i >= di && i < di + room && j >= dj && j < dj + room))
                        continue;
                    var lines = new List<(List<(bool, int, int)> walls, List<(int, int)> posts)>();
                    var middle = new Vector2(k_CastleWestEnd + (i + 0.5f) * k_MazeCell, -14f + (j + 0.5f) * k_MazeCell);
                    foreach (var off in new[] { Vector2.zero, new Vector2(0.55f, 0.55f), new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f), new Vector2(-0.55f, -0.55f) })
                    {
                        var spot = middle + off;
                        var along = spot - daisMiddle;
                        var crossed = new List<(bool, int, int)>();
                        var passed = new List<(int, int)>();
                        bool stopped = false;
                        foreach (var node in nodeWalls.Keys)
                        {
                            var post = new Vector2(k_CastleWestEnd + node.Item1 * k_MazeCell, -14f + node.Item2 * k_MazeCell);
                            float t = Mathf.Clamp01(Vector2.Dot(post - daisMiddle, along) / along.sqrMagnitude);
                            if ((daisMiddle + along * t - post).magnitude < 0.36f)
                            {
                                if (!clearable.Contains(node))
                                {
                                    stopped = true;
                                    break;
                                }
                                passed.Add(node);
                            }
                        }
                        if (stopped)
                            continue;
                        foreach (var (alongZ, wi, wj, from, to) in allWalls)
                            if (SegmentGap(daisMiddle, spot, from, to) < 0.27f)
                            {
                                if (!canGlaze.Contains((alongZ, wi, wj)))
                                {
                                    stopped = true;
                                    break;
                                }
                                crossed.Add((alongZ, wi, wj));
                            }
                        if (!stopped)
                            lines.Add((crossed, passed));
                    }
                    cellLines[(i, j)] = lines;
                }
            bool CellLit((int, int) cell) => cellLines.TryGetValue(cell, out var ls) && ls.Any(l => l.walls.All(glass.Contains) && l.posts.All(clearNodes.Contains));
            while (glass.Count < wantGlass)
            {
                // The dark stretches, walking from cell to cell.
                var stretch = new Dictionary<(int, int), int>();
                foreach (var start in cellLines.Keys)
                {
                    if (stretch.ContainsKey(start) || CellLit(start))
                        continue;
                    var group = new List<(int, int)> { start };
                    stretch[start] = 0;
                    for (int n = 0; n < group.Count; n++)
                        for (int way = 0; way < 4; way++)
                        {
                            var (ci, cj) = group[n];
                            if (!Way(ci, cj, way))
                                continue;
                            var next = (ci + (way == 0 ? 1 : way == 2 ? -1 : 0), cj + (way == 1 ? 1 : way == 3 ? -1 : 0));
                            if (!cellLines.ContainsKey(next) || stretch.ContainsKey(next) || CellLit(next))
                                continue;
                            stretch[next] = 0;
                            group.Add(next);
                        }
                    foreach (var cell in group)
                        stretch[cell] = group.Count;
                }
                var score = new Dictionary<(bool, int, int), float>();
                void Credit((bool, int, int) wall, float by)
                {
                    if (canGlaze.Contains(wall) && !glass.Contains(wall))
                        score[wall] = (score.TryGetValue(wall, out var had) ? had : 0f) + by;
                }
                foreach (var (cell, size) in stretch)
                    foreach (var line in cellLines[cell])
                    {
                        var wallsLeft = line.walls.Where(w => !glass.Contains(w)).ToList();
                        var postsLeft = line.posts.Where(n => !clearNodes.Contains(n) && !wallsLeft.Any(w => Ends(w).Item1 == n || Ends(w).Item2 == n)).ToList();
                        int left = wallsLeft.Count + postsLeft.Count;
                        if (left == 0)
                            continue;
                        float worth = size / (float)(left * left);
                        foreach (var wall in wallsLeft)
                            Credit(wall, worth);
                        foreach (var node in postsLeft)
                            foreach (var wall in nodeWalls[node])
                                Credit(wall, worth * 0.5f);
                    }
                if (score.Count == 0)
                    break;
                var pick = score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Item1).ThenBy(kv => kv.Key.Item2).ThenBy(kv => kv.Key.Item3).First().Key;
                glass.Add(pick);
                clearNodes.Add(Ends(pick).Item1);
                clearNodes.Add(Ends(pick).Item2);
            }
            // If her lines are all served before the third is reached, the rest even across what is left, away from the panes already there.
            var glassRandom = new System.Random(1900 + 276);
            foreach (var w in inner.OrderBy(_ => glassRandom.Next()).ToList())
            {
                if (glass.Count >= wantGlass)
                    break;
                bool MiddleFar((bool, int, int) g) =>
                    (new Vector2(g.Item1 ? g.Item2 * 2f : (g.Item2 + 0.5f) * 2f, g.Item1 ? (g.Item3 + 0.5f) * 2f : g.Item3 * 2f)
                     - new Vector2(w.Item1 ? w.Item2 * 2f : (w.Item2 + 0.5f) * 2f, w.Item1 ? (w.Item3 + 0.5f) * 2f : w.Item3 * 2f)).magnitude >= 2f;
                if (glass.All(MiddleFar))
                    glass.Add(w);
            }
            int planLit = cellLines.Keys.Count(CellLit);
            Debug.Log($"[YBR] Chapter 7 maze: by plan her eye reaches {planLit} of {cellLines.Count} cells outside the dais's room");
            Debug.Log($"[YBR] Chapter 7 maze: {glass.Count} of {inner.Count} inner walls glass");
            var glassMaterial = MazeGlassMaterial();
            var stoneMaterial = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/SM_MazeWall_2m.fbx")?.GetComponentInChildren<Renderer>()?.sharedMaterial ?? Mat("Ch7_Stone", DefaultColor("Ch7_Stone"));
            // A pane of yellow glass in a stone sill and coping, the length of a wall. Solid (one BoxCollider over the whole of it); the Ignore Raycast layer so
            // WitchBoss's beam and bolt (k_NotFigures) pass it and the camera doesn't stop at it. No shadow from the pane.
            GameObject GlassPane(Vector3 at, float yaw)
            {
                var pane = new GameObject("MazeGlass");
                pane.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                var solid = pane.AddComponent<BoxCollider>();
                solid.center = Vector3.up * k_MazeWallHigh * 0.5f;
                solid.size = new Vector3(0.36f, k_MazeWallHigh, k_MazeCell);
                void Part(string name, float bottom, float high, float thick, Material material, bool shadow)
                {
                    var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    part.name = name;
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                    part.transform.SetParent(pane.transform, false);
                    part.transform.localPosition = Vector3.up * (bottom + high * 0.5f);
                    part.transform.localScale = new Vector3(thick, high, k_MazeCell - 0.02f);
                    var renderer = part.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    if (!shadow)
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var iron = Mat("Ch7_Iron", DefaultColor("Ch7_Iron"));
                Part("Sill", 0f, 0.28f, 0.42f, stoneMaterial, true);
                Part("Pane", 0.28f, k_MazeWallHigh - 0.4f, 0.12f, glassMaterial, false);
                Part("RailLow", 0.28f, 0.07f, 0.17f, iron, true);
                Part("RailHigh", k_MazeWallHigh - 0.19f, 0.07f, 0.17f, iron, true);
                Part("Cap", k_MazeWallHigh - 0.12f, 0.12f, 0.4f, glassMaterial, false);
                // The frame's sides, against the posts.
                foreach (float end in new[] { -1f, 1f })
                {
                    var stile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stile.name = "Stile";
                    Object.DestroyImmediate(stile.GetComponent<Collider>());
                    stile.transform.SetParent(pane.transform, false);
                    stile.transform.localPosition = new Vector3(0f, k_MazeWallHigh * 0.5f, end * (k_MazeCell * 0.5f - 0.24f));
                    stile.transform.localScale = new Vector3(0.17f, k_MazeWallHigh - 0.3f, 0.08f);
                    stile.GetComponent<MeshRenderer>().sharedMaterial = iron;
                }
                // Two iron mullions split it into three lights: it reads as a window-wall at a glance, not as an opening.
                foreach (float along in new[] { -k_MazeCell / 6f, k_MazeCell / 6f })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = "Mullion";
                    Object.DestroyImmediate(bar.GetComponent<Collider>());
                    bar.transform.SetParent(pane.transform, false);
                    bar.transform.localPosition = new Vector3(0f, k_MazeWallHigh * 0.5f, along);
                    bar.transform.localScale = new Vector3(0.15f, k_MazeWallHigh - 0.4f, 0.05f);
                    bar.GetComponent<MeshRenderer>().sharedMaterial = iron;
                }
                foreach (var t in pane.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = k_IgnoreRaycastLayer;
                return pane;
            }
            // N-276: a square of glass between a stone foot and a stone cap, iron at its four corners, where a post meets a pane. As solid as a stone post (one box the same size);
            // the Ignore Raycast layer, like the panes, so her beam and bolt pass and the camera doesn't stop at it.
            GameObject GlassPost(Vector3 at)
            {
                var post = new GameObject("MazeGlassPost");
                post.transform.position = at;
                var solid = post.AddComponent<BoxCollider>();
                solid.center = Vector3.up * (k_MazeWallHigh + 0.3f) * 0.5f;
                solid.size = new Vector3(0.6f, k_MazeWallHigh + 0.3f, 0.6f);
                void Block(string name, Vector3 middle, Vector3 size, Material material, bool shadow)
                {
                    var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    part.name = name;
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                    part.transform.SetParent(post.transform, false);
                    part.transform.localPosition = middle;
                    part.transform.localScale = size;
                    var renderer = part.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    if (!shadow)
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var iron = Mat("Ch7_Iron", DefaultColor("Ch7_Iron"));
                float glassHigh = k_MazeWallHigh - 0.28f;
                Block("Foot", Vector3.up * 0.14f, new Vector3(0.6f, 0.28f, 0.6f), stoneMaterial, true);
                Block("Pane", Vector3.up * (0.28f + glassHigh * 0.5f), new Vector3(0.42f, glassHigh, 0.42f), glassMaterial, false);
                Block("Cap", Vector3.up * (k_MazeWallHigh + 0.15f), new Vector3(0.6f, 0.3f, 0.6f), stoneMaterial, true);
                foreach (var (x, z) in new[] { (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f) })
                    Block("Corner", new Vector3(x * 0.23f, 0.28f + glassHigh * 0.5f, z * 0.23f), new Vector3(0.05f, glassHigh, 0.05f), iron, true);
                foreach (var t in post.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = k_IgnoreRaycastLayer;
                return post;
            }
            // 建模's two walls, the same stone laid two ways, by turns so a run of wall doesn't repeat every 2 m (N-213).
            static string WallModel(int n) => n % 2 == 0 ? "SM_MazeWall_2m" : "SM_MazeWall_2m_B";
            var postAt = new HashSet<(int, int)>();
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j < nz; j++)
                    if (east[i, j])
                    {
                        if (glass.Contains((true, i, j)))
                            Add(GlassPane(new Vector3(k_CastleWestEnd + i * k_MazeCell, floor, -14f + (j + 0.5f) * k_MazeCell), 0f));
                        else
                            Add(Piece("MazeWall", WallModel(i + j), new Vector3(k_CastleWestEnd + i * k_MazeCell, floor, -14f + (j + 0.5f) * k_MazeCell), new Vector3(k_MazeWallThick, k_MazeWallHigh, k_MazeCell), 0f));
                        postAt.Add((i, j));
                        postAt.Add((i, j + 1));
                    }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j <= nz; j++)
                    if (north[i, j])
                    {
                        if (glass.Contains((false, i, j)))
                            Add(GlassPane(new Vector3(k_CastleWestEnd + (i + 0.5f) * k_MazeCell, floor, -14f + j * k_MazeCell), 90f));
                        else
                            Add(Piece("MazeWall", WallModel(i + j + 1), new Vector3(k_CastleWestEnd + (i + 0.5f) * k_MazeCell, floor, -14f + j * k_MazeCell), new Vector3(k_MazeWallThick, k_MazeWallHigh, k_MazeCell), 90f));
                        postAt.Add((i, j));
                        postAt.Add((i + 1, j));
                    }
            // N-276: a post a glass wall touches is a glass post, or the posts would stop her light where the panes let it by.
            var glassPostAt = new HashSet<(int, int)>();
            foreach (var w in glass)
            {
                glassPostAt.Add(Ends(w).Item1);
                glassPostAt.Add(Ends(w).Item2);
            }
            int glassPosts = 0;
            foreach (var (i, j) in postAt)
            {
                var postPlace = new Vector3(k_CastleWestEnd + i * k_MazeCell, floor, -14f + j * k_MazeCell);
                if (glassPostAt.Contains((i, j)))
                {
                    Add(GlassPost(postPlace));
                    glassPosts++;
                }
                else
                    Add(Piece("MazePost", "SM_MazeWall_Post", postPlace, new Vector3(0.6f, k_MazeWallHigh + 0.3f, 0.6f), 0f));
            }
            Debug.Log($"[YBR] Chapter 7 maze: {glassPosts} glass posts of {postAt.Count}");
            // The dais and the barrel stand all chapter (hers, in her back yard): only the walls rise.
            var daisPiece = Piece("WitchDais", "SM_WitchDais", dais, new Vector3(3f, 0.6f, 3f), 0f);     // 建模 v2: sandstone, three 0.2 m steps a side
            daisPiece.transform.SetParent(root, true);
            // The rain barrel, in the far west cell of the entrance's row.
            var barrelAt = new Vector3(k_CastleWestEnd + 0.5f * k_MazeCell, floor, -14f + 7.5f * k_MazeCell);
            var barrel = Piece("RainBarrel", "SM_RainBarrel", barrelAt, new Vector3(0.9f, 1.1f, 0.9f), 0f);
            if (barrel.GetComponent<BoxCollider>() is { } box && AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/SM_RainBarrel.fbx") != null)
            {
                Object.DestroyImmediate(box);
                var capsule = barrel.AddComponent<CapsuleCollider>();
                capsule.center = Vector3.up * 0.55f;
                capsule.radius = 0.34f;     // 建模's barrel: 0.67 across at its widest
                capsule.height = 1.1f;
            }
            barrel.transform.SetParent(root, true);
            var entrance = new GameObject("MazeEntrance").transform;
            entrance.SetParent(root, true);
            entrance.SetPositionAndRotation(new Vector3(k_MazeEast + 1.6f, 0f, -14f + 7.5f * k_MazeCell), Quaternion.Euler(0f, 270f, 0f));
            // N-264: the deepest dead end, a little back from its blind wall, facing its one way out.
            var deep = new GameObject("MazeDeep").transform;
            deep.SetParent(root, true);
            float deepYaw = deepWay switch { 0 => 90f, 1 => 0f, 2 => 270f, _ => 180f };
            deep.SetPositionAndRotation(new Vector3(k_CastleWestEnd + (deepI + 0.5f) * k_MazeCell, 0f, -14f + (deepJ + 0.5f) * k_MazeCell), Quaternion.Euler(0f, deepYaw, 0f));
            var maze = root.gameObject.AddComponent<Ch7Maze>();
            maze.Configure(pieces.ToArray(), delay.ToArray(), daisPiece.transform, barrel.transform, entrance, deep);
            maze.Pose(0f);
            Set(director, "m_Maze", maze);
            Debug.Log($"[YBR] Chapter 7 maze: {pieces.Count} pieces, {glass.Count} of them glass, the dais at {dais}, the barrel at {barrelAt}");
        }

        const string k_MazeGlass = "Assets/_Project/Art/Graybox/Materials/Ch7_MazeGlass.mat";

        /// <summary>N-217: pale yellow glass (the Winkies' colour), clear enough to see her through, glossy enough to read as a wall.</summary>
        static Material MazeGlassMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(k_MazeGlass);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, k_MazeGlass);
            }
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            const string picture = "Assets/_Project/Art/Graybox/Ch7_MazeGlass.png";
            if (AssetImporter.GetAtPath(picture) is TextureImporter importer && (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp))
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var painted = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
            material.SetTexture("_BaseMap", painted);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_EmissionMap", painted);
            material.SetColor("_EmissionColor", new Color(0.2f, 0.13f, 0.04f));
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetFloat("_Smoothness", 0.92f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
