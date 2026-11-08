// The hidden emerald ch7: from the yard (hidden), from behind the tree (found), and whether she can walk to it with the maze down and up (a 0.5 m grid walked by a 0.3 m capsule that the kerb stops). Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/round14/ch7/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
YBR.Gameplay.WorldEmerald gem = null;
foreach (var e in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) { sb.Append($"emerald {e.Id} at {e.transform.position:F2} active {e.gameObject.activeInHierarchy} parent {e.transform.parent.name} scale {e.transform.lossyScale} colliders {e.GetComponents<UnityEngine.Collider>().Length} layer {e.gameObject.layer}\n"); gem = e; }
var so = new UnityEditor.SerializedObject(gem.GetComponent<YBR.Gameplay.Interactable>());
sb.Append($"Hidden has ch7: {System.Array.IndexOf(YBR.Core.Emeralds.Hidden, gem.Id)}\n");
int mask = ~(1 << 2);
foreach (float pose in new[] { 0f, 1f })
{
    maze.Pose(pose); UnityEngine.Physics.SyncTransforms();
    bool Clear(UnityEngine.Vector3 v) => !UnityEngine.Physics.CheckCapsule(v + UnityEngine.Vector3.up * 0.35f, v + UnityEngine.Vector3.up * 1.4f, 0.3f, mask, UnityEngine.QueryTriggerInteraction.Ignore);
    var seen = new System.Collections.Generic.HashSet<(int, int)>(); var q = new System.Collections.Generic.Queue<(int, int)>();
    UnityEngine.Vector3 At((int, int) c) => new UnityEngine.Vector3(c.Item1 * 0.5f, 0.05f, c.Item2 * 0.5f);
    var start = (-410, 4); // the yard, (-205, 2)
    sb.Append($"maze {pose}: start clear {Clear(At(start))}; ");
    seen.Add(start); q.Enqueue(start); float best = 99f;
    while (q.Count > 0) { var c = q.Dequeue(); var p = At(c); float off = UnityEngine.Vector2.Distance(new UnityEngine.Vector2(p.x, p.z), new UnityEngine.Vector2(gem.transform.position.x, gem.transform.position.z)); if (off < best) best = off;
        foreach (var n in new[] { (c.Item1 + 1, c.Item2), (c.Item1 - 1, c.Item2), (c.Item1, c.Item2 + 1), (c.Item1, c.Item2 - 1) }) { var v = At(n); if (v.x < -222.5f || v.x > -190f || v.z < -16f || v.z > 16f || seen.Contains(n) || !Clear(v)) continue; seen.Add(n); q.Enqueue(n); } }
    sb.Append($"nearest she can stand to it {best:F2} m (F reach 1.3), {seen.Count} cells\n");
}
maze.Pose(0f); UnityEngine.Physics.SyncTransforms();
// A stand-in for the stone (its mesh is made at run time); no real one in edit mode.
var stone = gem.GetComponent<UnityEngine.MeshFilter>();
var look = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(look.GetComponent<UnityEngine.Collider>());
var m = typeof(YBR.Gameplay.WorldEmerald).GetMethod("StoneMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
UnityEngine.Object.DestroyImmediate(look);
stone.sharedMesh = (UnityEngine.Mesh)m.Invoke(null, null);
var at = gem.transform.position;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24); var picture = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 lookAt, float fov)
{
    cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(lookAt); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var tree = YBR.Narrative.Ch7Director.k_TreeAt;
player.position = tree + new UnityEngine.Vector3(-0.5f, 0.05f, -6f); player.rotation = UnityEngine.Quaternion.identity;
Shot("gem_from_the_yard", tree + new UnityEngine.Vector3(-0.5f, 2.6f, -10f), tree + UnityEngine.Vector3.up * 1.2f, 55f);
player.position = tree + new UnityEngine.Vector3(1.5f, 0.05f, 2.7f); player.rotation = UnityEngine.Quaternion.Euler(0f, 215f, 0f);
Shot("gem_behind_the_tree", tree + new UnityEngine.Vector3(3.6f, 2.6f, 3.1f), at + UnityEngine.Vector3.left * 0.3f, 52f);
Shot("gem_close", at + new UnityEngine.Vector3(0.9f, 0.7f, 1.3f), at, 40f);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
