// Round 14 (N-263..266): the bread on the table, the yard without the pillar at the Winkies' talk, the maze from above with its glass, and Dorothy in its deepest dead end.
// Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/round14/ch7/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)ser.FindProperty("m_Witch").objectReferenceValue;
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
var tin = (UnityEngine.Transform)ser.FindProperty("m_TinMan").objectReferenceValue;
var bread = (UnityEngine.GameObject)ser.FindProperty("m_BreadForLion").objectReferenceValue;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;

// Data.
int pillars = 0;
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (t.name == "Pillar") { pillars++; sb.Append($"pillar box at {t.position:F1}\n"); }
sb.Append($"pillar boxes {pillars}\n");
foreach (var f in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (f.name == "Pillars") sb.Append($"yard pillars mesh {f.sharedMesh.name}, {f.sharedMesh.triangles.Length / 3} triangles, bounds {f.GetComponent<UnityEngine.Renderer>().bounds.min:F1}..{f.GetComponent<UnityEngine.Renderer>().bounds.max:F1}\n");
foreach (var n in new[] { "BreadForLion", "LoafToKeep" })
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
        if (t.name == n)
            foreach (var r in t.GetComponentsInChildren<UnityEngine.Renderer>(true))
                sb.Append($"{n}: {r.name} mat {r.sharedMaterial?.name} bounds {r.bounds.min:F3}..{r.bounds.max:F3} colliders {t.GetComponentsInChildren<UnityEngine.Collider>(true).Length}\n");
int glass = 0, stone = 0;
foreach (UnityEngine.Transform t in maze.transform) { if (t.name == "MazeGlass") glass++; else if (t.name == "MazeWall") stone++; }
sb.Append($"maze: {glass} glass, {stone} stone walls ({glass * 100f / (glass + stone):F0}% glass, the castle's own walls not counted); deep {maze.Deep.position:F1} facing {maze.Deep.eulerAngles.y:F0}, mouth {maze.Entrance.position:F1}, barrel {maze.Water.position:F1}\n");
// Glass panes with a clear line from the Witch's eye (stone, posts and the dais in the way count; other panes do not).
var eye = maze.Dais.position + UnityEngine.Vector3.up * 2.2f;
maze.Pose(1f);
UnityEngine.Physics.SyncTransforms();
int seen = 0;
foreach (UnityEngine.Transform t in maze.transform)
    if (t.name == "MazeGlass")
    {
        var at = t.position + UnityEngine.Vector3.up * 1.2f;
        if (!UnityEngine.Physics.Linecast(eye, at, ~(1 << 2), UnityEngine.QueryTriggerInteraction.Ignore)) seen++;
    }
sb.Append($"glass panes in her plain sight: {seen} of {glass}\n");

var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24); var picture = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look, float fov)
{
    cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
// The maze up, the Witch on the dais, Dorothy in the deep corner.
witch.gameObject.SetActive(true);
witch.position = maze.Dais.position + UnityEngine.Vector3.up * 0.6f;
player.position = maze.Deep.position; player.rotation = maze.Deep.rotation;
var mid = new UnityEngine.Vector3(-236f, 0f, 0f);
Shot("maze_above", mid + new UnityEngine.Vector3(0f, 40f, -6f), mid, 50f);
var deep = maze.Deep;
Shot("maze_deep_behind", deep.position - deep.forward * 3.2f + UnityEngine.Vector3.up * 3.6f, deep.position + deep.forward * 2f + UnityEngine.Vector3.up * 0.8f, 58f);
Shot("maze_deep_high", deep.position + new UnityEngine.Vector3(5f, 11f, -5f), deep.position, 50f);
Shot("maze_mouth", maze.Entrance.position + new UnityEngine.Vector3(5.4f, 6.5f, 0f), maze.Entrance.position + new UnityEngine.Vector3(-3f, 1f, 0f), 58f);
maze.Pose(0f);
// The Winkies' talk (Ch7DirectorCastle): Dorothy at the gate - 6 facing west, the Tin Woodman at gate - 8 + 1.6 z; the camera behind her as in the user's shot.
var gate = YBR.Narrative.Ch7Director.k_CastleGate;
player.position = gate + new UnityEngine.Vector3(-6f, 0.05f, 0f); player.rotation = UnityEngine.Quaternion.Euler(0f, 270f, 0f);
tin.position = gate + new UnityEngine.Vector3(-8f, 0.05f, 1.6f); tin.rotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f);
witch.gameObject.SetActive(false);
Shot("yard_winkie_talk", gate + new UnityEngine.Vector3(-2.6f, 1.9f, 0.4f), gate + new UnityEngine.Vector3(-9f, 1.2f, 0.6f), 55f);
// The bread on the table, taken and not.
if (bread != null) bread.SetActive(true);
Shot("bread_table", new UnityEngine.Vector3(-205f, 1.55f, 9.2f), new UnityEngine.Vector3(-205f, 0.82f, 10.7f), 45f);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
