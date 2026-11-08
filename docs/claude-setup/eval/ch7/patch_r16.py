d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


# ---- N-276: a third of the inner walls glass, chosen so that her eye reaches the most of the maze.
p = d + 'Ch7BuilderMaze.cs'
s = open(p, encoding='utf8').read()
i = s.index('            // N-265: more glass, all through the maze')
j = s.index('            bool Corner(int i, int j) =>')
s = s[:i] + '''            // N-276 (replaces N-265's spaced-out panes): a third of the inner walls glass, so that lost anywhere she may be lit. Picked one at a time for what her eye gains: sight
            // lines from the dais to five spots in each cell, a line being open when every wall it crosses is glass and it misses every post. Each pick favours the cells in the
            // biggest connected stretch still dark, and lines needing few more panes. Still solid to walk into, so the maze's ways are unchanged. None round a tower's corner cell or
            // the deep dead end.
''' + s[j:]
a = s.index('            var glassRandom = new System.Random(1900 + 265);')
b = s.index('            Debug.Log($"[YBR] Chapter 7 maze: {glass.Count} of {inner.Count} inner walls glass");')
s = s[:a] + '''            int wantGlass = Mathf.CeilToInt(inner.Count / 3f);
            var canGlaze = new HashSet<(bool, int, int)>(inner);
            var allWalls = segments.Select(w => (w.Item3, w.Item4, w.Item5, w.Item1, w.Item2)).ToList();
            var posts = new HashSet<Vector2>();
            foreach (var (_, _, _, from, to) in allWalls)
            {
                posts.Add(from);
                posts.Add(to);
            }
            // For each spot: the walls its line crosses; null when a post or a wall that stays stone stops it for good. The eye is not at the dais's very middle in the fight, but near.
            var cellLines = new Dictionary<(int, int), List<List<(bool, int, int)>>>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (fromMouth[i, j] < 0 || (i >= di && i < di + room && j >= dj && j < dj + room))
                        continue;
                    var lines = new List<List<(bool, int, int)>>();
                    var middle = new Vector2(k_CastleWestEnd + (i + 0.5f) * k_MazeCell, -14f + (j + 0.5f) * k_MazeCell);
                    foreach (var off in new[] { Vector2.zero, new Vector2(0.55f, 0.55f), new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f), new Vector2(-0.55f, -0.55f) })
                    {
                        var spot = middle + off;
                        var line = new List<(bool, int, int)>();
                        var along = spot - daisMiddle;
                        foreach (var post in posts)
                        {
                            float t = Mathf.Clamp01(Vector2.Dot(post - daisMiddle, along) / along.sqrMagnitude);
                            if ((daisMiddle + along * t - post).magnitude < 0.36f)
                            {
                                line = null;
                                break;
                            }
                        }
                        if (line == null)
                            continue;
                        foreach (var (alongZ, wi, wj, from, to) in allWalls)
                            if (SegmentGap(daisMiddle, spot, from, to) < 0.27f)
                            {
                                if (!canGlaze.Contains((alongZ, wi, wj)))
                                {
                                    line = null;
                                    break;
                                }
                                line.Add((alongZ, wi, wj));
                            }
                        if (line != null)
                            lines.Add(line);
                    }
                    cellLines[(i, j)] = lines;
                }
            bool CellLit((int, int) cell) => cellLines.TryGetValue(cell, out var ls) && ls.Any(l => l.All(glass.Contains));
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
                foreach (var (cell, size) in stretch)
                    foreach (var line in cellLines[cell])
                    {
                        int left = line.Count(w => !glass.Contains(w));
                        if (left == 0)
                            continue;
                        foreach (var wall in line)
                            if (!glass.Contains(wall))
                                score[wall] = (score.TryGetValue(wall, out var had) ? had : 0f) + size / (float)(left * left);
                    }
                if (score.Count == 0)
                    break;
                var pick = score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Item1).ThenBy(kv => kv.Key.Item2).ThenBy(kv => kv.Key.Item3).First().Key;
                glass.Add(pick);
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
''' + s[b:]
open(p, 'w', encoding='utf8').write(s)

patch('WitchBoss.cs', [
    # N-276: the far corners of the maze are about 18 m from her: the beam has to get there.
    ('k_EyeWide = 6f, k_EyeReach = 16f;', 'k_EyeWide = 6f, k_EyeReach = 21f;'),
])

# ---- N-275
patch('Ch7DirectorWitch.cs', [
    ('''            yield return m_Maze.Rise(true);
''', '''            yield return m_Maze.Rise(true);
            if (!m_ShoesGiven)
                yield return RunForTheWell();
'''),
    ('''        /// <summary>
        /// N-212: in the maze the orbit camera''', '''        // N-275: her run is three times her walk (the player's 4.2 and 1.4 m/s), about 2 s at most, about 5 m.
        const float k_RunOverWalk = 3f, k_RunToWellMetres = 5f, k_RunToWellSeconds = 2f;

        /// <summary>
        /// N-275 (the user asked for this one exception to never taking the camera): she kept the shoes, the walls are up: she and the camera turn to the well, and the story runs her
        /// a little way toward it on her own legs and collider (her ordinary run, by speed), then the player has her. From the maze's mouth the well is across the open yard, in plain
        /// sight. If something does stop her she stops too.
        /// </summary>
        IEnumerator RunForTheWell()
        {
            var her = m_Player.transform;
            var to = (k_Well - her.position).WithoutY();
            if (to.sqrMagnitude < 1f)
                yield break;
            var way = to.normalized;
            if (m_Look != null)
            {
                var eye = her.position + Vector3.up * 1.2f;
                StartCoroutine(m_Look.LookToward(eye, eye + way * 3f + Vector3.down * 1.2f, 0.7f));
            }
            yield return Face(her, k_Well, 0.35f);
            var start = her.position;
            float was = m_Player.SpeedMultiplier, farthest = 0f, stuck = 0f;
            m_Player.SpeedMultiplier = k_RunOverWalk;
            for (float t = 0f; t < k_RunToWellSeconds; t += Time.deltaTime)
            {
                float gone = (her.position - start).WithoutY().magnitude;
                if (gone >= k_RunToWellMetres)
                    break;
                if (gone > farthest + 0.01f)
                {
                    farthest = gone;
                    stuck = 0f;
                }
                else if (t > 0.3f && (stuck += Time.deltaTime) > 0.4f)
                    break;
                m_Player.StoryDirection = way;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
            m_Player.SpeedMultiplier = was;
        }

        /// <summary>
        /// N-212: in the maze the orbit camera'''),
])

# ---- N-277
patch('Ch7DirectorCastle.cs', [
    ('''        [SerializeField] Interactable m_ChopDeadTree;
''', '''        [SerializeField] Interactable m_ChopDeadTree;
        [Tooltip("N-277: the hidden emerald in the tree's crown and its glint: it can only be taken once the tree is down (the F test is flat, so standing it would answer from the ground under it).")]
        [SerializeField] Interactable m_TreeEmerald;
        [SerializeField] GameObject m_TreeEmeraldGlint;
'''),
    ('''            TreeStill(fallen);
            ClothesDown(false);''', '''            TreeStill(fallen);
            TreeEmeraldDown(fallen);
            ClothesDown(false);'''),
    ('''            yield return RotateLocal(m_Tree, Quaternion.Euler(0f, 0f, 88f), 1.3f);
            TreeStill(true);''', '''            yield return RotateLocal(m_Tree, Quaternion.Euler(0f, 0f, 88f), 1.3f);
            TreeStill(true);
            TreeEmeraldDown(true);'''),
    ('''        /// <summary>A fallen tree lying still:''', '''        /// <summary>N-277: up in the crown it can't be taken and doesn't glint; down in the leaves it does and can.</summary>
        void TreeEmeraldDown(bool down)
        {
            if (m_TreeEmerald != null)
                m_TreeEmerald.enabled = down;
            if (m_TreeEmeraldGlint != null)
                m_TreeEmeraldGlint.SetActive(down);
        }

        /// <summary>A fallen tree lying still:'''),
])

s = open(d + 'Ch7Builder3.cs', encoding='utf8').read()
i = s.index("            // The hidden emerald (the user: behind the tree the Scarecrow hung in)")
j = s.index("HideEmerald(far, Ch7Director.k_TreeAt + new Vector3(0f, 0.3f, 1.9f), 7, order: 9);")
end = j + len("HideEmerald(far, Ch7Director.k_TreeAt + new Vector3(0f, 0.3f, 1.9f), 7, order: 9);")
s = s[:i] + '''// N-277: the hidden emerald is in the tree's crown, a child of what falls, and comes down with it into the thick of the leaves: (-226.5, 0.7, 13.2) once fallen, a place on the paving she
            // can walk to (the fallen tree isn't solid, the maze is down by then). Worked back through the fall so it lands there. Not solid (HideEmerald). The director lets it be taken and
            // starts its glint only when the tree is down; both start off here.
            var emeraldFallen = new Vector3(-226.5f, 0.7f, 13.2f);
            var emerald = HideEmerald(tree, tree.position + Quaternion.Inverse(Quaternion.Euler(0f, 0f, 88f)) * (emeraldFallen - tree.position), 7, order: 9);
            var emeraldSpot = emerald.GetComponent<Interactable>();
            emeraldSpot.enabled = false;
            Set(director, "m_TreeEmerald", emeraldSpot);
            var glint = new GameObject("Glint") { layer = k_IgnoreRaycastLayer };
            glint.transform.SetParent(emerald.transform, false);
            var sparks = glint.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sparksMain = sparks.main;
            sparksMain.loop = true;
            sparksMain.playOnAwake = true;
            sparksMain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            sparksMain.startSpeed = 0.05f;
            sparksMain.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.17f);
            sparksMain.startColor = new Color(0.7f, 1f, 0.82f, 0.9f);
            sparksMain.maxParticles = 12;
            var sparksRate = sparks.emission;
            sparksRate.rateOverTime = 4f;
            var sparksShape = sparks.shape;
            sparksShape.shapeType = ParticleSystemShapeType.Sphere;
            sparksShape.radius = 0.2f;
            var sparksFade = sparks.colorOverLifetime;
            sparksFade.enabled = true;
            var sparksCurve = new Gradient();
            sparksCurve.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            sparksFade.color = sparksCurve;
            var sparksLook = glint.GetComponent<ParticleSystemRenderer>();
            sparksLook.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_BeamDir}/Materials/Ch7_EyeBeamDust.mat");
            sparksLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glint.SetActive(false);
            Set(director, "m_TreeEmeraldGlint", glint);''' + s[end:]
open(d + 'Ch7Builder3.cs', 'w', encoding='utf8').write(s)
print('ok')
