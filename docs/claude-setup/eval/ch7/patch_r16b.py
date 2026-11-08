d = 'D:/GameDev/_wip/ch7/'
p = d + 'Ch7BuilderMaze.cs'
s = open(p, encoding='utf8').read()

# The plan: a line is stopped by the walls it crosses and the posts it passes; a post lets light by once a glass wall touches it (it is built as a glass post).
a = s.index('            var posts = new HashSet<Vector2>();')
b = s.index('            // If her lines are all served before the third is reached')
s = s[:a] + '''            // A wall's two ends, as grid nodes; a post stands on each.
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
''' + s[b:]

# The posts as built.
old = '''            foreach (var (i, j) in postAt)
                Add(Piece("MazePost", "SM_MazeWall_Post", new Vector3(k_CastleWestEnd + i * k_MazeCell, floor, -14f + j * k_MazeCell), new Vector3(0.6f, k_MazeWallHigh + 0.3f, 0.6f), 0f));'''
assert s.count(old) == 1
s = s.replace(old, '''            // N-276: a post a glass wall touches is a glass post, or the posts would stop her light where the panes let it by.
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
            Debug.Log($"[YBR] Chapter 7 maze: {glassPosts} glass posts of {postAt.Count}");''')

old = '''            // 建模's two walls, the same stone laid two ways'''
assert s.count(old) == 1
s = s.replace(old, '''            // N-276: a square of glass between a stone foot and a stone cap, iron at its four corners, where a post meets a pane. As solid as a stone post (one box the same size);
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
            // 建模's two walls, the same stone laid two ways''')
open(p, 'w', encoding='utf8').write(s)

p = d + 'Ch7Builder3.cs'
s = open(p, encoding='utf8').read()
for a, b in [('sparksMain.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.17f);', 'sparksMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);'),
             ('sparksMain.startColor = new Color(0.7f, 1f, 0.82f, 0.9f);', 'sparksMain.startColor = new Color(0.8f, 1f, 0.88f, 1f);'),
             ('sparksRate.rateOverTime = 4f;', 'sparksRate.rateOverTime = 9f;')]:
    assert s.count(a) == 1
    s = s.replace(a, b)
open(p, 'w', encoding='utf8').write(s)
print('ok')
