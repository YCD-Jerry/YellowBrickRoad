// Round 14 probe: the yard model's parts near the pillars, the table top, the bread models' sizes. Read-only.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var b = r.bounds;
    // Anything tall and narrow standing in the yard, or whose bounds take in a pillar spot.
    bool spot = false;
    foreach (var (x, z) in new[] { (-213f, -6f), (-207.5f, -1.5f), (-201f, 1f), (-210f, -11f), (-193f, -8f) })
        if (b.Contains(new UnityEngine.Vector3(x, 2f, z))) spot = true;
    if (spot || r.name.ToLower().Contains("pillar") || r.name.ToLower().Contains("column"))
        sb.Append($"{UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null)} c{b.center:F2} s{b.size:F2} mesh {r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh?.name} subs {r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh?.subMeshCount}\n");
}
foreach (var n in new[] { "Table", "BreadForLion", "LoafToKeep" })
{
    var g = UnityEngine.GameObject.Find(n);
    if (g == null) { foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name == n) { g = t.gameObject; break; } }
    if (g == null) { sb.Append($"{n}: none\n"); continue; }
    var col = g.GetComponent<UnityEngine.Collider>();
    sb.Append($"{n}: pos {g.transform.position:F3} scale {g.transform.lossyScale:F3} collider {(col ? col.bounds.ToString() : "none")}\n");
    foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>(true)) sb.Append($"   r {r.name} {r.bounds.center:F3} {r.bounds.size:F3}\n");
}
foreach (var p in new[] { "Assets/_Project/Art/Props/SM_Bread.fbx", "Assets/_Project/Art/Environment/Ch7/Castle/SM_Loaf.fbx" })
{
    var a = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    var g = UnityEngine.Object.Instantiate(a);
    var bb = new UnityEngine.Bounds(); bool first = true;
    foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>()) { if (first) { bb = r.bounds; first = false; } else bb.Encapsulate(r.bounds); }
    sb.Append($"{p}: {bb.center:F3} {bb.size:F3} root scale {g.transform.localScale}\n");
    UnityEngine.Object.DestroyImmediate(g);
}
// The yard model's own pieces.
var yard = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/Castle/SM_CastleYard.fbx");
if (yard) foreach (var t in yard.GetComponentsInChildren<UnityEngine.Transform>(true)) sb.Append($"yard part {t.name}\n");
return sb.ToString();
