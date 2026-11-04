// The new solid mossy rocks and signpost against everywhere Chapter 2 needs to walk: the road and the old road (solid things on them, each rock's distance from them), and on
// the baked NavMesh the road end to end, the Scarecrow's 6 m up the right road, his first walk in the clearing and the hand-over spots. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
YBR.EditorTools.NavAgents.Walker();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = new System.Text.StringBuilder();
foreach (var surface in UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(UnityEngine.FindObjectsSortMode.None))
{
    surface.BuildNavMesh();
    YBR.Gameplay.WalkerMesh.AddSurface(surface)?.BuildNavMesh();
}
UnityEngine.Physics.SyncTransforms();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch2Director>();
var so = new UnityEditor.SerializedObject(director);
var right = (YBR.Gameplay.RoadPath)so.FindProperty("m_RightRoad").objectReferenceValue;
var fork = ((UnityEngine.Transform)so.FindProperty("m_Fork").objectReferenceValue).position;
var edge = ((UnityEngine.Transform)so.FindProperty("m_ForestEdge").objectReferenceValue).position;
var man = (UnityEngine.AI.NavMeshAgent)so.FindProperty("m_ScarecrowAgent").objectReferenceValue;
var wrongProp = so.FindProperty("m_WrongRoadLine");
var wrong = new UnityEngine.Vector2[wrongProp.arraySize];
for (int i = 0; i < wrong.Length; i++) wrong[i] = wrongProp.GetArrayElementAtIndex(i).vector2Value;
var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = man.agentTypeID, areaMask = UnityEngine.AI.NavMesh.AllAreas };
said.AppendLine("his agent type " + man.agentTypeID + " radius " + man.radius.ToString("F2") + "; navmesh verts " + UnityEngine.AI.NavMesh.CalculateTriangulation().vertices.Length);
float G(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
bool Solid(UnityEngine.Collider c)
{
    if (c.isTrigger) return false;
    if (c is UnityEngine.TerrainCollider) return false;
    var n = c.transform.root.name + "/" + c.name;
    return !(c is UnityEngine.MeshCollider);      // the ground and road are mesh colliders
}
// 1 Solid things standing on the walking line of each road, 1 m apart, centre and both sides.
var hits = new System.Collections.Generic.Dictionary<string, int>();
int samples = 0;
void Probe(UnityEngine.Vector3 p, string road)
{
    samples++;
    var y = G(p.x, p.z);
    foreach (var c in UnityEngine.Physics.OverlapCapsule(new UnityEngine.Vector3(p.x, y + 0.45f, p.z), new UnityEngine.Vector3(p.x, y + 1.3f, p.z), 0.35f))
        if (Solid(c)) { var k = road + ": " + c.transform.parent?.name + "/" + c.name + " at " + c.transform.position.ToString("F1"); hits[k] = hits.TryGetValue(k, out var v) ? v + 1 : 1; }
}
for (float a = 0f; a < right.Length; a += 1f)
{
    var p = right.PointAt(a); var q = right.PointAt(UnityEngine.Mathf.Min(a + 0.5f, right.Length)) - p; q.y = 0f;
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, q.sqrMagnitude > 0f ? q.normalized : UnityEngine.Vector3.forward);
    foreach (var off in new[] { -0.9f, 0f, 0.9f }) Probe(p + side * off, "road");
}
for (int i = 1; i < wrong.Length; i++)
{
    float len = UnityEngine.Vector2.Distance(wrong[i - 1], wrong[i]);
    for (float a = 0f; a < len; a += 1f)
    {
        var f = UnityEngine.Vector2.Lerp(wrong[i - 1], wrong[i], a / len);
        Probe(new UnityEngine.Vector3(f.x, 0f, f.y), "old road");
    }
}
said.AppendLine("road probes " + samples + ", solid things met " + hits.Count);
foreach (var kv in hits) said.AppendLine("  " + kv.Key + " x" + kv.Value);
// 2 Every mossy rock's nearest edge to each road's centre line.
int rocks = 0; float nearest = 999f; string where = "";
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
{
    if (t.name != "MossyRock") continue;
    rocks++;
    var rs = t.GetComponentsInChildren<UnityEngine.Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var flat = new UnityEngine.Vector2(b.center.x, b.center.z); float reach = UnityEngine.Mathf.Max(b.extents.x, b.extents.z);
    float toRight = YBR.Gameplay.OzLand.DistanceToPolyline(flat, right.Points, out _) - reach;
    float toWrong = wrong.Length > 1 ? YBR.Gameplay.OzLand.DistanceToPolyline(flat, wrong, out _) - reach : 999f;
    float d = UnityEngine.Mathf.Min(toRight, toWrong);
    if (d < nearest) { nearest = d; where = t.position.ToString("F1") + " size " + b.size.ToString("F2"); }
    if (d < 1.6f + 0.5f) said.AppendLine("  rock within 0.5 m of a road's edge: " + t.position.ToString("F1") + " edge to centre line " + d.ToString("F2") + " (road half width 1.6)");
}
said.AppendLine("mossy rocks " + rocks + ", nearest edge to a centre line " + nearest.ToString("F2") + " m at " + where);
// 3 NavMesh paths.
var path = new UnityEngine.AI.NavMeshPath();
string Route(UnityEngine.Vector3 a, UnityEngine.Vector3 b, string name)
{
    if (!UnityEngine.AI.NavMesh.SamplePosition(a, out var ha, 2.5f, filter) || !UnityEngine.AI.NavMesh.SamplePosition(b, out var hb, 2.5f, filter)) return name + ": NOT ON MESH";
    bool ok = UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, filter, path);
    float len = 0f; for (int i = 1; i < path.corners.Length; i++) len += UnityEngine.Vector3.Distance(path.corners[i - 1], path.corners[i]);
    return name + ": " + path.status + (ok ? "" : " (no path)") + ", " + len.ToString("F1") + " m, straight " + UnityEngine.Vector3.Distance(ha.position, hb.position).ToString("F1") + " m";
}
float forkAlong = right.Locate(fork, out _);
said.AppendLine(Route(right.PointAt(0f), edge, "road start to forest edge"));
said.AppendLine(Route(right.PointAt(0f), fork, "road start to fork"));
said.AppendLine(Route(fork, right.PointAt(forkAlong + 6f), "fork to 6 m up the right road"));
if (wrong.Length > 1) { var e = wrong[wrong.Length - 1]; said.AppendLine(Route(fork, new UnityEngine.Vector3(e.x, G(e.x, e.y), e.y), "fork to the old road's end")); }
// 4 The clearing: his first walk and the hand-over, wherever she stands in reach of the pole.
var pole = UnityEngine.GameObject.Find("Pole").transform.position;
int spots = 0, offMesh = 0, noRoute = 0, tooFar = 0; float worst = 0f;
for (int i = 0; i < 16; i++)
    foreach (var r in new[] { 1.4f, 2.1f, 2.8f })
    {
        var her = pole + UnityEngine.Quaternion.Euler(0f, i * 22.5f, 0f) * UnityEngine.Vector3.forward * r;
        her.y = G(her.x, her.z);
        if (!UnityEngine.AI.NavMesh.SamplePosition(her, out var herOn, 1f, filter)) continue;     // somewhere she can't stand
        foreach (var turn in new[] { 0f, 90f, 180f, 270f })
        {
            spots++;
            var his = herOn.position + UnityEngine.Quaternion.Euler(0f, turn, 0f) * UnityEngine.Vector3.forward * 0.85f;
            if (!UnityEngine.AI.NavMesh.SamplePosition(his, out var hisOn, 0.6f, filter)) { offMesh++; continue; }
            float off = UnityEngine.Vector3.ProjectOnPlane(hisOn.position - his, UnityEngine.Vector3.up).magnitude;
            worst = UnityEngine.Mathf.Max(worst, off); if (off > 0.15f) tooFar++;
            var start = pole + UnityEngine.Vector3.ProjectOnPlane(his - pole, UnityEngine.Vector3.up).normalized * 1.7f;
            if (!UnityEngine.AI.NavMesh.SamplePosition(start, out var startOn, 2f, filter) || !UnityEngine.AI.NavMesh.CalculatePath(startOn.position, hisOn.position, filter, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) noRoute++;
        }
    }
said.AppendLine("hand-over in the clearing: " + spots + " tries, spot off the mesh " + offMesh + ", more than 0.15 m off " + tooFar + " (worst " + worst.ToString("F2") + " m), no route from beside the pole " + noRoute);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
