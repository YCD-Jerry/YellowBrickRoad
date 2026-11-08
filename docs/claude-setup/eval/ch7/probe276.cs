// Round 16 "before" numbers and the fallen crown. Read-only.
// Light: from her eye on the dais, cells of the maze a sight line reaches at Dorothy's chest (stone stops it, glass doesn't) within the beam's reach; dark regions by walking neighbours; way lengths by walking neighbours (glass blocks walking).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)ser.FindProperty("m_Witch").objectReferenceValue;
witch.gameObject.SetActive(true);
witch.position = maze.Dais.position + UnityEngine.Vector3.up * 0.6f;
maze.Pose(1f); UnityEngine.Physics.SyncTransforms();
var boss = witch.GetComponentInChildren<YBR.Gameplay.WitchBoss>(true) ?? UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WitchBoss>(UnityEngine.FindObjectsInactive.Include);
sb.Append($"eye {boss.Eye:F2}\n");
var eyeAt = maze.Dais.position + UnityEngine.Vector3.up * 1.6f;
int nx = 14, nz = 14; const int all = ~0, sight = ~(1 << 2);
UnityEngine.Vector3 C(int i, int j, float y) => new UnityEngine.Vector3(-250f + (i + 0.5f) * 2f, y, -14f + (j + 0.5f) * 2f);
var others = new System.Collections.Generic.Dictionary<string, int>();
bool Wall(int i, int j, int ni, int nj)
{
    var from = C(i, j, 1f); var to = C(ni, nj, 1f);
    bool wall = false;
    foreach (var h in UnityEngine.Physics.RaycastAll(from, (to - from).normalized, 2f, all, UnityEngine.QueryTriggerInteraction.Ignore))
    {
        if (h.collider.name.StartsWith("Maze")) wall = true;
        else { var n = h.collider.name; others[n] = (others.TryGetValue(n, out var c) ? c : 0) + 1; }
    }
    return wall;
}
foreach (float reach in new[] { 16f, 99f })
{
    var lit = new bool[nx, nz]; int cells = 0, litN = 0;
    var dist = new int[nx, nz];
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) dist[i, j] = -1;
    var q = new System.Collections.Generic.Queue<(int, int)>(); dist[nx - 1, 7] = 0; q.Enqueue((nx - 1, 7));
    while (q.Count > 0) { var (a, b) = q.Dequeue(); foreach (var (na, nb) in new[] { (a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1) }) { if (na < 0 || nb < 0 || na >= nx || nb >= nz || dist[na, nb] >= 0 || Wall(a, b, na, nb)) continue; dist[na, nb] = dist[a, b] + 1; q.Enqueue((na, nb)); } }
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
    {
        if (dist[i, j] < 0) continue; cells++;
        // Any of five spots in the cell.
        foreach (var off in new[] { UnityEngine.Vector3.zero, new UnityEngine.Vector3(0.55f, 0, 0.55f), new UnityEngine.Vector3(-0.55f, 0, 0.55f), new UnityEngine.Vector3(0.55f, 0, -0.55f), new UnityEngine.Vector3(-0.55f, 0, -0.55f) })
        {
            var p = C(i, j, 0.9f) + off;
            if (UnityEngine.Vector3.Distance(p, eyeAt) <= reach && !UnityEngine.Physics.Linecast(eyeAt, p, sight, UnityEngine.QueryTriggerInteraction.Ignore)) { lit[i, j] = true; break; }
        }
        if (lit[i, j]) litN++;
    }
    int biggest = 0; var seen = new bool[nx, nz];
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
    {
        if (dist[i, j] < 0 || lit[i, j] || seen[i, j]) continue; int size = 0; var s = new System.Collections.Generic.Stack<(int, int)>(); s.Push((i, j)); seen[i, j] = true;
        while (s.Count > 0) { var (a, b) = s.Pop(); size++; foreach (var (na, nb) in new[] { (a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1) }) { if (na < 0 || nb < 0 || na >= nx || nb >= nz || dist[na, nb] < 0 || lit[na, nb] || seen[na, nb] || Wall(a, b, na, nb)) continue; seen[na, nb] = true; s.Push((na, nb)); } }
        if (size > biggest) biggest = size;
    }
    sb.Append($"reach {reach}: lit {litN} of {cells} cells ({litN * 100f / cells:F0}%), biggest dark region {biggest} cells; mouth to dais {dist[7, 7]}, to barrel {dist[0, 7]}\n");
}
foreach (var kv in others) sb.Append($"other things between cells: {kv.Key} x{kv.Value}\n");
int g = 0, st = 0; foreach (UnityEngine.Transform t in maze.transform) { if (t.name == "MazeGlass") g++; else if (t.name == "MazeWall") st++; }
sb.Append($"glass {g}, stone {st}\n");
maze.Pose(0f);
// The crown: leaf triangles in the fallen pose, on a 1 m grid near the ground.
var tree = (UnityEngine.Transform)ser.FindProperty("m_Tree").objectReferenceValue;
tree.localRotation = UnityEngine.Quaternion.Euler(0f, 0f, 88f);
sb.Append($"tree pivot {tree.position:F2}\n");
foreach (UnityEngine.Renderer rr in tree.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) sb.Append($"{rr.name} fallen {rr.bounds.min:F1}..{rr.bounds.max:F1}\n");
var leaves = tree.GetComponentsInChildren<UnityEngine.MeshFilter>(true); 
foreach (var f in leaves) if (f.name == "Leaves")
{
    var v = f.sharedMesh.vertices; var count = new System.Collections.Generic.Dictionary<(int, int), int>(); var low = new System.Collections.Generic.Dictionary<(int, int), int>();
    foreach (var p in v) { var w = f.transform.TransformPoint(p); if (w.y < -0.05f || w.y > 1.6f) continue; var k = (UnityEngine.Mathf.FloorToInt(w.x), UnityEngine.Mathf.FloorToInt(w.z)); count[k] = (count.TryGetValue(k, out var c) ? c : 0) + 1; }
    var line = new System.Text.StringBuilder("leaf verts 0-1.6 m high (x then z:count):\n");
    foreach (var kv in System.Linq.Enumerable.OrderBy(count, e => e.Key.Item1 * 100 + e.Key.Item2)) if (kv.Value > 60) line.Append($"{kv.Key.Item1},{kv.Key.Item2}:{kv.Value} ");
    sb.Append(line).Append('\n');
}
tree.localRotation = UnityEngine.Quaternion.identity;
// Run line from the mouth toward the well.
var mouth = maze.Entrance.position; var well = YBR.Narrative.Ch7Director.k_Well;
maze.Pose(1f); UnityEngine.Physics.SyncTransforms();
var dir = (well - mouth); dir.y = 0f; float len = dir.magnitude; dir /= len;
sb.Append($"mouth {mouth:F1} well {well:F1} {len:F1} m; sweep 6 m clear: {!UnityEngine.Physics.CapsuleCast(mouth + UnityEngine.Vector3.up * 0.4f, mouth + UnityEngine.Vector3.up * 1.2f, 0.3f, dir, 6f, ~(1<<2), UnityEngine.QueryTriggerInteraction.Ignore)}; line of sight to the well's top: {!UnityEngine.Physics.Linecast(mouth + UnityEngine.Vector3.up * 1.2f, well + UnityEngine.Vector3.up * 1.2f, ~(1<<2), UnityEngine.QueryTriggerInteraction.Ignore)}\n");
maze.Pose(0f);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
