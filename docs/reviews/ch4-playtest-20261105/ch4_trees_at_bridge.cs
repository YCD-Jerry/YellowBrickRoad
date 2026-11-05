// N-130: what stands by the bridge and in the gulfs on the joined map. Chapter 4's tile with its neighbours open, every tall renderer whose bounds reach the bridge's lanes or the chop, and every planted tree whose root is in a gulf. Reads only; hand_back drops it.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
foreach (var other in new[] { "Ch3_Tile", "Ch5_Tile" }) { var p = "Assets/_Project/Scenes/World/" + other + ".unity"; if (System.IO.File.Exists(p)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(p, UnityEditor.SceneManagement.OpenSceneMode.Additive); }
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in a.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
var sb = new System.Text.StringBuilder("Ch4 tile at " + off.ToString("F1") + "\n");
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
System.Reflection.MethodInfo inGulf = null;
foreach (var t in typeof(YBR.Narrative.Ch4Director).Assembly.GetTypes()) { }
foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { if (!asm.GetName().Name.Contains("Editor") && !asm.GetName().Name.Contains("YBR")) continue; System.Type[] types; try { types = asm.GetTypes(); } catch { continue; } foreach (var t in types) { var m = t.GetMethod("InGulf", flags); if (m != null) inGulf = m; } }
bool Gulf(float x, float z, float margin) => inGulf != null && (bool)inGulf.Invoke(null, new object[] { x, z, margin });
sb.Append("InGulf found: " + (inGulf != null) + "\n");
string Path(UnityEngine.Transform t) { var s = t.name; int n = 0; while (t.parent != null && n++ < 5) { t = t.parent; s = t.name + "/" + s; } return s; }
// Whole objects: the highest parent still below a named group, so a tree is one line.
var seen = new System.Collections.Generic.HashSet<int>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var b = r.bounds; if (b.size.y < 2f) continue;
    float cx = b.center.x - off.x, cz = b.center.z - off.z, ex = b.extents.x, ez = b.extents.z;
    bool box = cx + ex > -3f && cx - ex < 13f && cz + ez > 3f && cz - ez < 32f;
    if (!box) continue;
    if (!seen.Add(r.transform.parent != null ? r.transform.parent.GetInstanceID() : r.GetInstanceID())) continue;
    sb.Append("  " + r.gameObject.scene.name + " | " + Path(r.transform) + " | root (" + (r.transform.position.x - off.x).ToString("F2") + ", " + (r.transform.position.y - off.y).ToString("F2") + ", " + (r.transform.position.z - off.z).ToString("F2") + ") | bounds x " + (cx - ex).ToString("F1") + ".." + (cx + ex).ToString("F1") + " z " + (cz - ez).ToString("F1") + ".." + (cz + ez).ToString("F1") + " h " + b.size.y.ToString("F1") + " active " + r.gameObject.activeInHierarchy + "\n");
}
// Anywhere along the gulfs: planted things with a trunk collider or an LOD group, root inside the gulf.
sb.Append("In a gulf (margin 0), by root:\n"); int inside = 0;
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    float x = g.transform.position.x - off.x, z = g.transform.position.z - off.z;
    if (g.gameObject.scene != a && (z < 0f || z > 30f)) continue;
    if (!Gulf(x, z, 0f)) continue;
    inside++; sb.Append("  " + g.gameObject.scene.name + " | " + Path(g.transform) + " (" + x.ToString("F1") + ", " + z.ToString("F1") + ")\n");
}
sb.Append(inside + " in all\n");
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/trees_at_bridge.txt", sb.ToString());
return sb.ToString().Length + " chars";
