d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Maze.cs', [
    ('''        [SerializeField] Transform m_Entrance;
''', '''        [SerializeField] Transform m_Entrance;
        [Tooltip("N-264: the dead end farthest (by the way through) from both the mouth and the barrel, facing its one way out.")]
        [SerializeField] Transform m_Deep;
'''),
    ('''        public Transform Entrance => m_Entrance;''', '''        public Transform Entrance => m_Entrance;
        /// <summary>N-264: where she wakes in the maze if she gave the Witch the shoes: its deepest dead end, facing the way out of it.</summary>
        public Transform Deep => m_Deep != null ? m_Deep : m_Entrance;'''),
    ('''        public void Configure(Transform[] pieces, float[] delay, Transform dais, Transform water, Transform entrance)
        {''', '''        public void Configure(Transform[] pieces, float[] delay, Transform dais, Transform water, Transform entrance, Transform deep)
        {
            m_Deep = deep;'''),
])

patch('Ch7BuilderMaze.cs', [
    # N-264: the deepest dead end.
    ('''            Debug.Log($"[YBR] Chapter 7 maze: mouth to barrel {steps[0, 7]} cells, mouth to dais {steps[di + 1, dj + 1]} cells, barrel to dais {Mathf.Abs(steps[0, 7] - steps[di + 1, dj + 1])}+ cells");
''', '''            Debug.Log($"[YBR] Chapter 7 maze: mouth to barrel {steps[0, 7]} cells, mouth to dais {steps[di + 1, dj + 1]} cells, barrel to dais {Mathf.Abs(steps[0, 7] - steps[di + 1, dj + 1])}+ cells");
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
'''),
    # N-265: glass all through the maze, about a fifth of the inner walls, no two panes near each other.
    ('''            foreach (var chosen in bestGlass)
                if (chosen != null)
                    glass.Add(chosen.Value);
''', '''            foreach (var chosen in bestGlass)
                if (chosen != null)
                    glass.Add(chosen.Value);
            // N-265: more glass, all through the maze (not only round her), so her eye finds Dorothy through many places: a fifth of the inner walls. No pane within
            // 3 m of another (2.6 m if that leaves too few), so two never line up into a window through which the way can be read at a glance; none on a wall of a
            // tower's corner cell. Still solid to walk into.
            Vector2 MiddleOf((bool, int, int) w) => w.Item1
                ? new Vector2(k_CastleWestEnd + w.Item2 * k_MazeCell, -14f + (w.Item3 + 0.5f) * k_MazeCell)
                : new Vector2(k_CastleWestEnd + (w.Item2 + 0.5f) * k_MazeCell, -14f + w.Item3 * k_MazeCell);
            bool Corner(int i, int j) => (i == 0 || i == nx - 1) && (j == 0 || j == nz - 1);
            var inner = new List<(bool, int, int)>();
            for (int i = 1; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (east[i, j] && !Corner(i - 1, j) && !Corner(i, j))
                        inner.Add((true, i, j));
            for (int i = 0; i < nx; i++)
                for (int j = 1; j < nz; j++)
                    if (north[i, j] && !Corner(i, j - 1) && !Corner(i, j))
                        inner.Add((false, i, j));
            var glassRandom = new System.Random(1900 + 265);
            for (int n = inner.Count - 1; n > 0; n--)
            {
                int k = glassRandom.Next(n + 1);
                (inner[n], inner[k]) = (inner[k], inner[n]);
            }
            int wantGlass = Mathf.CeilToInt(inner.Count / 5f);
            foreach (float apart in new[] { 3f, 2.6f })
                foreach (var w in inner)
                {
                    if (glass.Count >= wantGlass)
                        break;
                    if (glass.Contains(w))
                        continue;
                    var at = MiddleOf(w);
                    if (glass.All(g => Vector2.Distance(MiddleOf(g), at) >= apart))
                        glass.Add(w);
                }
            Debug.Log($"[YBR] Chapter 7 maze: {glass.Count} of {inner.Count} inner walls glass");
'''),
    ('''            var maze = root.gameObject.AddComponent<Ch7Maze>();
            maze.Configure(pieces.ToArray(), delay.ToArray(), daisPiece.transform, barrel.transform, entrance);''',
     '''            // N-264: the deepest dead end, a little back from its blind wall, facing its one way out.
            var deep = new GameObject("MazeDeep").transform;
            deep.SetParent(root, true);
            float deepYaw = deepWay switch { 0 => 90f, 1 => 0f, 2 => 270f, _ => 180f };
            deep.SetPositionAndRotation(new Vector3(k_CastleWestEnd + (deepI + 0.5f) * k_MazeCell, 0f, -14f + (deepJ + 0.5f) * k_MazeCell), Quaternion.Euler(0f, deepYaw, 0f));
            var maze = root.gameObject.AddComponent<Ch7Maze>();
            maze.Configure(pieces.ToArray(), delay.ToArray(), daisPiece.transform, barrel.transform, entrance, deep);'''),
])

patch('Ch7DirectorWitch.cs', [
    ('''        /// <summary>Dorothy and Toto at the maze's mouth facing in, the Witch on her dais facing them.</summary>
        void PutAtTheMaze()
        {
            var mouth = m_Maze.Entrance;
            Put(m_Player.transform, mouth.position, mouth.eulerAngles.y);
            Put(m_Toto.transform, mouth.position + mouth.right * 1.1f + mouth.forward * -0.6f, mouth.eulerAngles.y);
            m_Toto.Stay();
            m_Witch.position = OnGround(m_Maze.Dais.position + Vector3.up * 1.2f);
            m_Witch.rotation = Quaternion.LookRotation((mouth.position - m_Witch.position).WithoutY());
        }''', '''        /// <summary>
        /// Dorothy and Toto at the maze's mouth facing in, the Witch on her dais facing them. N-264: if she gave the Witch the shoes, she was tricked and is put in the
        /// maze's deepest dead end instead (farthest from the mouth and the barrel), facing its way out: she has to find her way out to the well and back in to the middle.
        /// </summary>
        void PutAtTheMaze()
        {
            var start = m_ShoesGiven ? m_Maze.Deep : m_Maze.Entrance;
            Put(m_Player.transform, start.position, start.eulerAngles.y);
            Put(m_Toto.transform, m_ShoesGiven ? start.position - start.forward * 0.55f + start.right * 0.35f : start.position + start.right * 1.1f + start.forward * -0.6f, start.eulerAngles.y);
            m_Toto.Stay();
            m_Witch.position = OnGround(m_Maze.Dais.position + Vector3.up * 1.2f);
            m_Witch.rotation = Quaternion.LookRotation((start.position - m_Witch.position).WithoutY());
        }'''),
    # Both ways the well is the water to aim for (the barrel still works for whoever finds it); the line says which way.
    ('''            FightMark(water ? m_Witch : !m_ShoesGiven && m_DrawSpot != null ? m_DrawSpot.transform : null);
        }''', '''            FightMark(water ? m_Witch : m_DrawSpot != null && PlanarDistance(her, m_Maze.Water.position) > k_BarrelInSight ? m_DrawSpot.transform : null);
        }'''),
    ('''                : !m_ShoesGiven && toBarrel > k_BarrelInSight ? "ch7_obj_well_first"''',
     '''                : toBarrel > k_BarrelInSight ? (m_ShoesGiven ? "ch7_obj_out_first" : "ch7_obj_well_first")'''),
])
print('ok')
