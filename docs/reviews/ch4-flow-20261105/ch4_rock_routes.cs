// Does the shared forest's solid mossy boulder stand in anyone's way in Chapter 4? The two NavMeshes baked as play bakes them, from the colliders; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var o = new System.Text.StringBuilder();
var surface = UnityEngine.Object.FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>();
var walkers = YBR.Gameplay.WalkerMesh.AddSurface(surface);
surface.BuildNavMesh(); if (walkers != null) walkers.BuildNavMesh();
var dog = surface.agentTypeID; var walker = walkers != null ? walkers.agentTypeID : dog;
var dFilter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = dog, areaMask = UnityEngine.AI.NavMesh.AllAreas }; var wFilter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = walker, areaMask = UnityEngine.AI.NavMesh.AllAreas };
// The two ends of the cut, measured where the bark is whole: the rims themselves are an axe's notch now, not a flat ring.
{
    UnityEngine.MeshFilter logF = null, stumpF = null; foreach (var f in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsSortMode.None)) { if (f.sharedMesh == null) continue; if (f.sharedMesh.name.Contains("DeadTreeStump")) stumpF = f; else if (f.sharedMesh.name.Contains("DeadTree")) logF = f; }
    UnityEngine.Bounds Band(UnityEngine.MeshFilter f, float from, float to) { var b = new UnityEngine.Bounds(); bool any = false; foreach (var v in f.sharedMesh.vertices) { var w = f.transform.TransformPoint(v); if (w.y < from || w.y > to) continue; if (!any) { b = new UnityEngine.Bounds(w, UnityEngine.Vector3.zero); any = true; } else b.Encapsulate(w); } return b; }
    if (logF != null && stumpF != null) { float cut = logF.transform.position.y; var up = Band(logF, cut + 0.35f, cut + 0.5f); var down = Band(stumpF, cut - 0.3f, cut - 0.2f); o.Append("Trunk above the cut: centre " + up.center.ToString("F3") + " size " + up.size.ToString("F2") + "; stump below it: centre " + down.center.ToString("F3") + " size " + down.size.ToString("F2") + "; centres apart " + new UnityEngine.Vector2(up.center.x - down.center.x, up.center.z - down.center.z).magnitude.ToString("F3") + " m"+((char)10)+""); }
}
// The boulders.
var rocks = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var f in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsSortMode.None)) if (f.sharedMesh != null && f.sharedMesh.name.Contains("Rock_Mossy")) rocks.Add(f.transform);
var roads = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None);
o.Append("Mossy boulders in the scene: " + rocks.Count + "\n");
float closest = 1e9f; int solid = 0;
foreach (var r in rocks)
{
    var c = r.GetComponentInParent<UnityEngine.Collider>(); if (c == null) c = r.GetComponentInChildren<UnityEngine.Collider>();
    if (c != null) solid++;
    var b = r.GetComponent<UnityEngine.Renderer>().bounds; float reach = UnityEngine.Mathf.Max(b.extents.x, b.extents.z);
    float off = 1e9f; foreach (var w in roads) { w.Locate(b.center, out float dist); if (dist < off) off = dist; }
    float edge = off - reach; if (edge < closest) closest = edge;
}
o.Append("  with a collider: " + solid + "; nearest boulder edge to a road's middle: " + closest.ToString("F2") + " m (the bricks' half width is 1.6)\n");
int Near(UnityEngine.Vector3 at, float within) { int n = 0; foreach (var r in rocks) { var b = r.GetComponent<UnityEngine.Renderer>().bounds; var dd = new UnityEngine.Vector2(b.center.x - at.x, b.center.z - at.z); if (dd.magnitude - UnityEngine.Mathf.Max(b.extents.x, b.extents.z) < within) n++; } return n; }
// Along the road, in steps, on both meshes.
int steps = 0, failW = 0, failD = 0; var path = new UnityEngine.AI.NavMeshPath(); var bad = new System.Text.StringBuilder();
bool Snap(UnityEngine.Vector3 p, UnityEngine.AI.NavMeshQueryFilter f, out UnityEngine.Vector3 s, float radius = 2f) { var ok = UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, radius, f); s = ok ? hit.position : p; return ok; }
foreach (var w in roads)
{
    float length = w.Length;
    o.Append("road " + w.name + " length ~" + length.ToString("F0") + " from " + w.PointAt(0f).ToString("F0") + " to " + w.PointAt(length).ToString("F0") + "\n");
    for (float l = 0f; l + 3f <= length; l += 3f)
    {
        steps++; var a = w.PointAt(l); var b = w.PointAt(l + 3f);
        foreach (var (f, name) in new[] { (wFilter, "walker"), (dFilter, "Toto") })
        {
            bool ok = Snap(a, f, out var sa) && Snap(b, f, out var sb) && UnityEngine.AI.NavMesh.CalculatePath(sa, sb, f, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
            float len = 0f; if (ok) for (int i = 1; i < path.corners.Length; i++) len += (path.corners[i] - path.corners[i - 1]).magnitude;
            if (!ok || len > 7f) { if (name == "walker") failW++; else failD++; bad.Append("  " + name + " " + a.ToString("F1") + " to " + b.ToString("F1") + (ok ? " detour " + len.ToString("F1") + " m" : " NO WAY") + " boulders within 3 m: " + Near(a, 3f) + "\n"); }
        }
    }
}
o.Append("Road steps " + steps + ", walker failed or detoured " + failW + ", Toto " + failD + "\n" + bad);
// The marks: the gulfs' two ends, everyone's stands.
var marks = new System.Collections.Generic.List<UnityEngine.Transform>(); var pathsRoot = UnityEngine.GameObject.Find("Paths"); if (pathsRoot != null) foreach (UnityEngine.Transform t in pathsRoot.transform) marks.Add(t);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
UnityEngine.Transform F(string f) { var v = ser.FindProperty(f).objectReferenceValue; return v is UnityEngine.Component c ? c.transform : v as UnityEngine.Transform; }
var south = F("m_BridgeSouth"); var north = F("m_BridgeNorth"); if (!marks.Contains(south)) marks.Add(south); if (!marks.Contains(north)) marks.Add(north);
for (int i = 0; i < ser.FindProperty("m_Kalidahs").arraySize; i++) marks.Add((UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(i).objectReferenceValue);
foreach (var who in new[] { "m_Scarecrow", "m_TinMan", "m_Lion" }) marks.Add(F(who));
o.Append("Marks: name, position, off the walkers' mesh (m), boulders within 3 m\n");
foreach (var m in marks)
{
    bool on = UnityEngine.AI.NavMesh.SamplePosition(m.position, out var hit, 4f, wFilter);
    o.Append("  " + m.name.PadRight(22) + m.position.ToString("F1").PadRight(24) + (on ? (hit.position - m.position).magnitude.ToString("F2") : "NONE within 4") + "  " + Near(m.position, 3f) + "\n");
}
// The Kalidahs walk to the bridge's south end; the party reach it, then on from the north end to the river.
void Route(string name, UnityEngine.Vector3 a, UnityEngine.Vector3 b) { foreach (var (f, who) in new[] { (wFilter, "walker"), (dFilter, "Toto") }) { bool ok = Snap(a, f, out var sa, 4f) && Snap(b, f, out var sb, 4f) && UnityEngine.AI.NavMesh.CalculatePath(sa, sb, f, path); float len = 0f; if (ok) for (int i = 1; i < path.corners.Length; i++) len += (path.corners[i] - path.corners[i - 1]).magnitude; o.Append("  " + name + " (" + who + "): " + (ok ? path.status + " " + len.ToString("F1") + " m, straight " + (b - a).magnitude.ToString("F1") : "NO WAY") + "\n"); } }
UnityEngine.Vector3 GameObjectAt(string name) => UnityEngine.GameObject.Find(name).transform.position;
o.Append("Routes:\n");
var k0 = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue; var k1 = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(1).objectReferenceValue;
Route("first Kalidah to the south end", k0.position, south.position); Route("second Kalidah to the south end", k1.position, south.position);
Route("start to first gulf", F("m_Player").position, F("m_DitchEdge1").position); Route("after first gulf to second gulf", F("m_GrowlSpot").position, F("m_DitchEdge2").position); Route("north end to the forest's exit", north.position, F("m_ForestExit").position); Route("Scarecrow, start to his wait at the first gulf", F("m_Scarecrow").position, GameObjectAt("WaitScarecrow1")); Route("Tin Woodman, start to his wait at the first gulf", F("m_TinMan").position, GameObjectAt("WaitTin1")); Route("Scarecrow, dismount to the second gulf", GameObjectAt("DismountScarecrow"), F("m_BridgeSouth").position); Route("Tin Woodman, dismount to the second gulf", GameObjectAt("DismountTin"), F("m_BridgeSouth").position);
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-flow-20261105/rock_routes.txt", o.ToString());
surface.RemoveData(); if (walkers != null) walkers.RemoveData();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "boulders " + rocks.Count + " walker " + failW + " toto " + failD;
