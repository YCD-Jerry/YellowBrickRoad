// Whole-scene version of forest_scan.cs (2026-11-02, Chapter 4's gulfs and far land are outside the Forest root): same eye grid and
// headings; adds every other visible renderer in the scene: LOD groups by the same rule, plain renderers whole if their
// bounds touch the 16:9, 60 deg frustum out to the main camera's far plane (a merged far mesh counts whole, so this errs high).
// Forest budget scan (the commander, 2026-10-29: "from any viewpoint, no more than 1 M forest triangles in view").
// For the open chapter scene: every LODGroup under a "Forest" root (the shared ForestPlanting) and, as "old", every
// tree prefab outside it; a grid of eye points 8 m apart over the forest's extent, eye 1.3 m above the ground,
// 8 headings each; for each, which LOD each group shows (its screen height at 60 deg vertical field of view against
// its thresholds; within +-46 deg horizontally, i.e. 16:9) and the triangles and renderers drawn. Reports the
// three worst views and the median.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var groups = new System.Collections.Generic.List<UnityEngine.LODGroup>();
var plain = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
  if (t.name == "Forest" && t.Find("Trees") != null) {
    groups.AddRange(t.GetComponentsInChildren<UnityEngine.LODGroup>());
    foreach (var r in t.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.GetComponentInParent<UnityEngine.LODGroup>() == null) plain.Add(r);
  }
if (groups.Count == 0) return "no shared Forest in " + scene.name;
int forestG = groups.Count; var inForest = new System.Collections.Generic.HashSet<UnityEngine.LODGroup>(groups);
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsSortMode.None)) if (!inForest.Contains(g)) groups.Add(g);
var other = new System.Collections.Generic.List<(UnityEngine.Bounds b, int t)>(); var forestPlain = new System.Collections.Generic.HashSet<UnityEngine.Renderer>(plain);
int Any(UnityEngine.Renderer r) { UnityEngine.Mesh m = r is UnityEngine.SkinnedMeshRenderer sk ? sk.sharedMesh : r.TryGetComponent<UnityEngine.MeshFilter>(out var mf) ? mf.sharedMesh : null; if (m == null || !r.enabled) return 0; long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i); return (int)(n / 3); }
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) if (!forestPlain.Contains(r) && r.GetComponentInParent<UnityEngine.LODGroup>() == null) { int n = Any(r); if (n > 0) other.Add((r.bounds, n)); }
var mainCam = UnityEngine.Camera.main; float far = mainCam != null ? mainCam.farClipPlane : 1000f;
var probe = new UnityEngine.GameObject("ScanProbe").AddComponent<UnityEngine.Camera>(); probe.enabled = false; probe.fieldOfView = 60f; probe.aspect = 16f / 9f; probe.nearClipPlane = 0.1f; probe.farClipPlane = far;
var planes = new UnityEngine.Plane[6];
int Tris(UnityEngine.Renderer r) => r != null && r.enabled && r.TryGetComponent<UnityEngine.MeshFilter>(out var f) && f.sharedMesh != null ? (int)(f.sharedMesh.GetIndexCount(0) / 3) * 1 + 0 : 0;
int TrisAll(UnityEngine.Renderer r) { if (r == null || !r.enabled || !r.TryGetComponent<UnityEngine.MeshFilter>(out var f) || f.sharedMesh == null) return 0; long n = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) n += f.sharedMesh.GetIndexCount(i); return (int)(n / 3); }
// Precompute per group: position, world size, per-LOD triangles and renderers.
int G = groups.Count;
var pos = new UnityEngine.Vector3[G]; var size = new float[G];
var th = new float[G][]; var lt = new int[G][]; var lr = new int[G][];
float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
for (int i = 0; i < G; i++) {
  var g = groups[i]; if (i >= forestG) { pos[i] = g.transform.TransformPoint(g.localReferencePoint); var ols = g.transform.lossyScale; size[i] = g.size * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(ols.x), UnityEngine.Mathf.Abs(ols.y), UnityEngine.Mathf.Abs(ols.z)); var ol = g.GetLODs(); th[i] = new float[ol.Length]; lt[i] = new int[ol.Length]; lr[i] = new int[ol.Length]; for (int l = 0; l < ol.Length; l++) { th[i][l] = ol[l].screenRelativeTransitionHeight; foreach (var r in ol[l].renderers) { int n = r == null ? 0 : Any(r); if (n > 0) { lt[i][l] += n; lr[i][l]++; } } } continue; }
  pos[i] = g.transform.TransformPoint(g.localReferencePoint);
  var ls = g.transform.lossyScale; size[i] = g.size * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(ls.x), UnityEngine.Mathf.Abs(ls.y), UnityEngine.Mathf.Abs(ls.z));
  var lods = g.GetLODs(); th[i] = new float[lods.Length]; lt[i] = new int[lods.Length]; lr[i] = new int[lods.Length];
  for (int l = 0; l < lods.Length; l++) { th[i][l] = lods[l].screenRelativeTransitionHeight; foreach (var r in lods[l].renderers) { int n = TrisAll(r); if (n > 0) { lt[i][l] += n; lr[i][l]++; } } }
  minX = UnityEngine.Mathf.Min(minX, pos[i].x); maxX = UnityEngine.Mathf.Max(maxX, pos[i].x); minZ = UnityEngine.Mathf.Min(minZ, pos[i].z); maxZ = UnityEngine.Mathf.Max(maxZ, pos[i].z);
}
long plainTris = 0; foreach (var r in plain) plainTris += TrisAll(r);
float tanHalf = UnityEngine.Mathf.Tan(30f * UnityEngine.Mathf.Deg2Rad);
var results = new System.Collections.Generic.List<(long tris, int renderers, float x, float z, float yaw, long forest)>();
for (float z = minZ; z <= maxZ; z += 8f)
  for (float x = minX; x <= maxX; x += 8f) {
    var top = new UnityEngine.Vector3(x, 400f, z);
    if (!UnityEngine.Physics.Raycast(top, UnityEngine.Vector3.down, out var hit, 800f, ~(1 << 2))) continue;
    if (hit.collider is UnityEngine.CapsuleCollider) continue;      // inside a trunk
    var eye = new UnityEngine.Vector3(x, hit.point.y + 1.3f, z);
    for (int h = 0; h < 8; h++) {
      float yaw = h * 45f;
      var fwd = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward;
      long tris = 0; int rend = 0; long forestTris = 0;
      probe.transform.SetPositionAndRotation(eye, UnityEngine.Quaternion.Euler(0f, yaw, 0f)); UnityEngine.GeometryUtility.CalculateFrustumPlanes(probe, planes);
      foreach (var o in other) if (UnityEngine.GeometryUtility.TestPlanesAABB(planes, o.b)) { tris += o.t; rend++; }
      for (int i = 0; i < G; i++) {
        var d3 = pos[i] - eye; var flat = new UnityEngine.Vector3(d3.x, 0f, d3.z);
        float d = UnityEngine.Mathf.Max(d3.magnitude, 0.5f);
        if (d > 3f && UnityEngine.Vector3.Angle(fwd, flat) > 46f + UnityEngine.Mathf.Rad2Deg * UnityEngine.Mathf.Atan2(size[i] * 0.5f, d)) continue;
        float rel = size[i] / (2f * d * tanHalf) * UnityEngine.QualitySettings.lodBias;
        for (int l = 0; l < th[i].Length; l++) { if (rel < th[i][l]) continue; tris += lt[i][l]; rend += lr[i][l]; if (i < forestG) forestTris += lt[i][l]; break; }
      }
      results.Add((tris, rend, x, z, yaw, forestTris));
    }
  }
results.Sort((a, b) => b.tris.CompareTo(a.tris));
UnityEngine.Object.DestroyImmediate(probe.gameObject);
var s = new System.Text.StringBuilder($"lodBias {UnityEngine.QualitySettings.lodBias}, {scene.name} ALL: {forestG} forest + {G - forestG} other LOD groups, {other.Count} plain renderers, far {far:0}; {results.Count} views; ");
for (int i = 0; i < 3 && i < results.Count; i++) s.Append($"worst {i + 1}: {results[i].tris:N0} tris (forest {results[i].forest:N0}) {results[i].renderers} renderers at ({results[i].x:0},{results[i].z:0}) heading {results[i].yaw:0} | ");
if (results.Count > 0) s.Append($"median {results[results.Count / 2].tris:N0}");
return s.ToString();
