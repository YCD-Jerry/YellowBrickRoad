// The Witch's dais v2 (建模, plan B) in the built scene: rising with the maze, the Witch on it, close. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/witch-dais-v2/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
UnityEngine.Vector3 Flat(UnityEngine.Vector3 v) => new UnityEngine.Vector3(v.x, 0f, v.z);
var map = new System.Collections.Generic.Dictionary<string, string>();
foreach (var l in System.IO.File.ReadAllLines("Assets/_Project/Localization/Source/Ch7.tsv")) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = c[1]; }
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var maze = (YBR.Narrative.Ch7Maze)so.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)so.FindProperty("m_Witch").objectReferenceValue;
var player = ((UnityEngine.Component)so.FindProperty("m_Player").objectReferenceValue).transform;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false; cam.fieldOfView = 50f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Render(string name)
{
    UnityEngine.Canvas.ForceUpdateCanvases(); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look) { cam.transform.position = from; cam.transform.LookAt(look); Render(name); }
// ---- N-236: the maze rising far first (seen from the mouth, high), sinking from the dais out ----
var dais = maze.Dais;
var db = dais.GetComponentInChildren<UnityEngine.Renderer>().bounds;
foreach (var rr in dais.GetComponentsInChildren<UnityEngine.Renderer>()) db.Encapsulate(rr.bounds);
var top = new UnityEngine.Vector3(db.center.x, db.max.y, db.center.z);
var mouth = maze.Entrance.position;
var high = mouth + Flat(mouth - top).normalized * 4f + UnityEngine.Vector3.up * 9f;
foreach (var (k, name) in new[] { (0.25f, "maze_rise_25"), (0.5f, "maze_rise_50"), (0.75f, "maze_rise_75") }) { maze.Pose(k); Shot(name, high, top); }
// Sinking runs the same pose backwards: at 0.75 of the way down the walls round her are already gone.
foreach (var (k, name) in new[] { (0.7f, "maze_sink_30"), (0.4f, "maze_sink_60") }) { maze.Pose(k); Shot(name, high, top); }
maze.Pose(1f);
maze.Pose(0f);
var boss = witch.GetComponent<YBR.Gameplay.WitchBoss>();
witch.position = top;
sb.Append($"dais top {top.y:F3}, size {db.size.ToString("F2")}\n");
var col = dais.GetComponent<UnityEngine.BoxCollider>(); sb.Append($"dais box {col.size.ToString("F2")} centre {col.center.ToString("F2")}\n");
Shot("dais_close", top + new UnityEngine.Vector3(3.2f, 1.6f, -3.2f), top + UnityEngine.Vector3.up * 0.4f);
Shot("dais_low", top + new UnityEngine.Vector3(-4.5f, 0.6f, 1.5f), top + UnityEngine.Vector3.up * 0.6f);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
