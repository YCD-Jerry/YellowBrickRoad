// N-213: the maze risen in 建模's stone, from above and from the mouth at a child's eye, and the long castle walls from outside. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-maze/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
maze.Pose(1f);
var witch = ((UnityEngine.Component)ser.FindProperty("m_Witch").objectReferenceValue).transform;
witch.gameObject.SetActive(true);
witch.position = maze.Dais.position + UnityEngine.Vector3.up * 0.45f;
int models = 0, boxes = 0;
foreach (var r in maze.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Ch7_Stone")) boxes++; else models++; }
sb.Append($"maze renderers: models {models}, grey boxes {boxes}; dais {maze.Dais.position}, barrel {maze.Water.position}, mouth {maze.Entrance.position}\n");
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
    if (t.name is "PavingWest" or "Walls") sb.Append($"{t.name} bounds {t.GetComponent<UnityEngine.Renderer>().bounds.min} .. {t.GetComponent<UnityEngine.Renderer>().bounds.max}\n");
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24); var picture = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look, float fov)
{
    cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var mid = new UnityEngine.Vector3(-236f, 0f, 0f);
Shot("10_maze_above", mid + new UnityEngine.Vector3(0f, 34f, -14f), mid, 55f);
var mouth = maze.Entrance.position;
Shot("11_maze_mouth", mouth + new UnityEngine.Vector3(2.5f, 1.3f, 0f), mouth + new UnityEngine.Vector3(-6f, 1f, 0f), 60f);
// The maze camera (N-212): radius 9, looking down about 45 degrees, FOV wider.
Shot("12_maze_camera", mouth + new UnityEngine.Vector3(-1f, 7.5f, 0f) + new UnityEngine.Vector3(6.4f, 0f, 0f), mouth + new UnityEngine.Vector3(-1f, 1.2f, 0f), 58f);
Shot("13_dais_clearing", maze.Dais.position + new UnityEngine.Vector3(5f, 6f, -5f), maze.Dais.position, 50f);
Shot("14_castle_outside", new UnityEngine.Vector3(-220f, 12f, -55f), new UnityEngine.Vector3(-220f, 3f, 0f), 50f);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
