d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7BuilderMaze.cs', [
    ('''            bool Corner(int i, int j) => (i == 0 || i == nx - 1) && (j == 0 || j == nz - 1);''',
     '''            bool Corner(int i, int j) => (i == 0 || i == nx - 1) && (j == 0 || j == nz - 1);
            // Nor round the deep dead end (N-264): a glass end there reads as a way on.
            bool Deep(int i, int j) => i == deepI && j == deepJ;
            glass.RemoveWhere(w => w.Item1 ? Deep(w.Item2 - 1, w.Item3) || Deep(w.Item2, w.Item3) : Deep(w.Item2, w.Item3 - 1) || Deep(w.Item2, w.Item3));'''),
    ('''                    if (east[i, j] && !Corner(i - 1, j) && !Corner(i, j))''',
     '''                    if (east[i, j] && !Corner(i - 1, j) && !Corner(i, j) && !Deep(i - 1, j) && !Deep(i, j))'''),
    ('''                    if (north[i, j] && !Corner(i, j - 1) && !Corner(i, j))''',
     '''                    if (north[i, j] && !Corner(i, j - 1) && !Corner(i, j) && !Deep(i, j - 1) && !Deep(i, j))'''),
])

patch('Ch7Builder3.cs', [
    ('''                var holder = new GameObject("SM_Bread").transform;''',
     '''                // On whatever is on the table there (the kitchen model's chopping board): a ray down onto any model under the spot, through a collider made for it.
                float top = at.y;
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (f.sharedMesh == null || !f.TryGetComponent<MeshRenderer>(out var shown) || f.transform.IsChildOf(grey.transform))
                        continue;
                    var b = shown.bounds;
                    if (at.x < b.min.x || at.x > b.max.x || at.z < b.min.z || at.z > b.max.z || b.min.y > at.y + 0.3f || b.max.y < at.y)
                        continue;
                    var probe = f.gameObject.AddComponent<MeshCollider>();
                    probe.sharedMesh = f.sharedMesh;
                    if (probe.Raycast(new Ray(new Vector3(at.x, at.y + 0.3f, at.z), Vector3.down), out var hit, 0.35f))
                        top = Mathf.Max(top, hit.point.y);
                    Object.DestroyImmediate(probe);
                }
                at.y = top;
                var holder = new GameObject("SM_Bread").transform;'''),
])
print('ok')
