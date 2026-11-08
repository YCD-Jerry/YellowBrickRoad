// Hidden emerald ch7: candidates round the tree. For each, from how much of the yard (eye 1.6 m and camera 2.6 m, 4 to 30 m off) it can be seen past the solids; the ground; room to stand. Read-only.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
maze.Pose(0f);
UnityEngine.Physics.SyncTransforms();
var tree = YBR.Narrative.Ch7Director.k_TreeAt;
var trunkSolid = (UnityEngine.CapsuleCollider)ser.FindProperty("m_TreeSolid").objectReferenceValue;
sb.Append($"trunk radius {trunkSolid.radius:F2} scale {trunkSolid.transform.lossyScale} parent scale {trunkSolid.transform.parent.parent.lossyScale} name {trunkSolid.transform.parent.parent.name}\n");
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (r.name is "Trunk" or "Leaves" or "Stump" or "WoodPile" or "SM_TreePit" or "Walls") sb.Append($"{r.name} {r.bounds.min:F2}..{r.bounds.max:F2}\n");
int mask = ~(1 << 2);
bool Clear(UnityEngine.Vector3 at) { var a = at + UnityEngine.Vector3.up * 0.4f; var b = at + UnityEngine.Vector3.up * 1.4f; return !UnityEngine.Physics.CheckCapsule(a, b, 0.3f, mask, UnityEngine.QueryTriggerInteraction.Ignore); }
for (int deg = 0; deg < 360; deg += 20)
    foreach (float radius in new[] { 1.9f, 2.3f })
    {
        var at = tree + new UnityEngine.Vector3(UnityEngine.Mathf.Sin(deg * UnityEngine.Mathf.Deg2Rad), 0f, UnityEngine.Mathf.Cos(deg * UnityEngine.Mathf.Deg2Rad)) * radius;
        var stone = at + UnityEngine.Vector3.up * 0.3f;
        int eyeAll = 0, eyeSeen = 0, camSeen = 0;
        for (float x = -221f; x <= -191f; x += 1f)
            for (float z = -14f; z <= 14f; z += 1f)
            {
                var v = new UnityEngine.Vector3(x, 0f, z);
                float off = UnityEngine.Vector3.Distance(v, at);
                if (off < 4f || !Clear(v)) continue;
                eyeAll++;
                if (!UnityEngine.Physics.Linecast(v + UnityEngine.Vector3.up * 1.6f, stone, mask, UnityEngine.QueryTriggerInteraction.Ignore)) eyeSeen++;
                if (!UnityEngine.Physics.Linecast(v + UnityEngine.Vector3.up * 2.6f, stone, mask, UnityEngine.QueryTriggerInteraction.Ignore)) camSeen++;
            }
        UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 1f, UnityEngine.Vector3.down, out var hit, 2f, mask, UnityEngine.QueryTriggerInteraction.Ignore);
        sb.Append($"deg {deg} r {radius:F1} at ({at.x:F2},{at.z:F2}) seen eye {eyeSeen}/{eyeAll} cam {camSeen} ground {hit.point.y:F3} {hit.collider?.name} room {Clear(at)}\n");
    }
return sb.ToString();
