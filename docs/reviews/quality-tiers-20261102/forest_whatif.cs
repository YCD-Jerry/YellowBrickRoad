// Read-only what-if over forest_scan.cs's views (2026-11-02, the commander's list of what the 1M budget cut): the same eye grid,
// the tree LODGroups' model switch at other screen heights, with lodBias 1 and 2 (Mobile and PC quality). Understorey as built.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var groups = new System.Collections.Generic.List<UnityEngine.LODGroup>();
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
  if (t.name == "Forest" && t.Find("Trees") != null) groups.AddRange(t.GetComponentsInChildren<UnityEngine.LODGroup>());
if (groups.Count == 0) return "no shared Forest in " + scene.name;
int TrisAll(UnityEngine.Renderer r) { if (r == null || !r.enabled || !r.TryGetComponent<UnityEngine.MeshFilter>(out var f) || f.sharedMesh == null) return 0; long n = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) n += f.sharedMesh.GetIndexCount(i); return (int)(n / 3); }
// Variants: (label, others' model switch, tall's model switch, bias); negative = as built.
var V = new (string label, float other, float tall, float bias)[] {
  ("now bias1", -1f, -1f, 1f), ("now bias2", -1f, -1f, 2f),
  ("all .35 b1", .35f, .35f, 1f), ("all .35 b2", .35f, .35f, 2f),
  (".30/.40 b1", .30f, .40f, 1f), (".30/.40 b2", .30f, .40f, 2f),
  ("all .30 b1", .30f, .30f, 1f), ("all .30 b2", .30f, .30f, 2f),
  ("all .20 b1", .20f, .20f, 1f), ("all .20 b2", .20f, .20f, 2f),
  ("all .12 b1", .121f, .121f, 1f), ("all .12 b2", .121f, .121f, 2f) };
int G = groups.Count; var pos = new UnityEngine.Vector3[G]; var size = new float[G]; var th = new float[G][]; var lt = new int[G][]; var tree = new bool[G]; var tall = new bool[G];
float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
for (int i = 0; i < G; i++) { var g = groups[i];
  pos[i] = g.transform.TransformPoint(g.localReferencePoint); var ls = g.transform.lossyScale; size[i] = g.size * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(ls.x), UnityEngine.Mathf.Abs(ls.y), UnityEngine.Mathf.Abs(ls.z));
  var lods = g.GetLODs(); th[i] = new float[lods.Length]; lt[i] = new int[lods.Length];
  for (int l = 0; l < lods.Length; l++) { th[i][l] = lods[l].screenRelativeTransitionHeight; foreach (var r in lods[l].renderers) lt[i][l] += TrisAll(r); }
  tree[i] = lods.Length == 3; tall[i] = g.name.Contains("Tall");
  minX = UnityEngine.Mathf.Min(minX, pos[i].x); maxX = UnityEngine.Mathf.Max(maxX, pos[i].x); minZ = UnityEngine.Mathf.Min(minZ, pos[i].z); maxZ = UnityEngine.Mathf.Max(maxZ, pos[i].z); }
float tanHalf = UnityEngine.Mathf.Tan(30f * UnityEngine.Mathf.Deg2Rad);
var res = new System.Collections.Generic.List<long>[V.Length]; for (int v = 0; v < V.Length; v++) res[v] = new System.Collections.Generic.List<long>();
long[] cur = new long[V.Length]; long lod0AtWorst = 0, under = 0, worstNow = -1;
for (float z = minZ; z <= maxZ; z += 8f) for (float x = minX; x <= maxX; x += 8f) {
  if (!UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 400f, z), UnityEngine.Vector3.down, out var hit, 800f, ~(1 << 2))) continue;
  if (hit.collider is UnityEngine.CapsuleCollider) continue;
  var eye = new UnityEngine.Vector3(x, hit.point.y + 1.3f, z);
  for (int h = 0; h < 8; h++) { var fwd = UnityEngine.Quaternion.Euler(0f, h * 45f, 0f) * UnityEngine.Vector3.forward;
    System.Array.Clear(cur, 0, cur.Length); long l0 = 0, un = 0;
    for (int i = 0; i < G; i++) { var d3 = pos[i] - eye; var flat = new UnityEngine.Vector3(d3.x, 0f, d3.z); float d = UnityEngine.Mathf.Max(d3.magnitude, 0.5f);
      if (d > 3f && UnityEngine.Vector3.Angle(fwd, flat) > 46f + UnityEngine.Mathf.Rad2Deg * UnityEngine.Mathf.Atan2(size[i] * 0.5f, d)) continue;
      float rel = size[i] / (2f * d * tanHalf);
      for (int v = 0; v < V.Length; v++) { float rb = rel * V[v].bias; var t = th[i];
        for (int l = 0; l < t.Length; l++) { float limit = t[l]; if (tree[i] && l == 0 && V[v].other > 0f) limit = tall[i] ? V[v].tall : V[v].other; if (rb < limit) continue; cur[v] += lt[i][l]; if (v == 0) { if (tree[i] && l == 0) l0 += lt[i][l]; if (!tree[i]) un += lt[i][l]; } break; } } }
    for (int v = 0; v < V.Length; v++) res[v].Add(cur[v]);
    if (cur[0] > worstNow) { worstNow = cur[0]; lod0AtWorst = l0; under = un; } } }
var s = new System.Text.StringBuilder($"{scene.name}: {G} groups, {res[0].Count} views; at the worst now view: tree models {lod0AtWorst:N0}, understorey {under:N0}, shells {worstNow - lod0AtWorst - under:N0} | ");
for (int v = 0; v < V.Length; v++) { res[v].Sort(); s.Append($"{V[v].label}: max {res[v][^1] / 1000}k med {res[v][res[v].Count / 2] / 1000}k | "); }
return s.ToString();
