// N-195: the castle 30 m longer and the Witch's maze risen: from above, from its mouth, from the dais; and the castle from outside. Edit mode, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round8/maze/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
if (maze == null) return "no maze";
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1600, 900, 24); var picture = new UnityEngine.Texture2D(1600, 900, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name)
{
    cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1600, 900), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
maze.Pose(0.5f);
cam.transform.position = new UnityEngine.Vector3(-214f, 9f, 0f); cam.transform.rotation = UnityEngine.Quaternion.Euler(30f, 270f, 0f);
Shot("02_maze_rising_half");
maze.Pose(1f);
Shot("03_maze_risen_from_yard");
cam.orthographic = true; cam.orthographicSize = 16f;
cam.transform.position = new UnityEngine.Vector3(-236f, 22f, 0f); cam.transform.rotation = UnityEngine.Quaternion.Euler(90f, 270f, 0f);
Shot("01_maze_from_above");
cam.orthographic = false;
var mouth = maze.Entrance;
cam.transform.position = mouth.position + UnityEngine.Vector3.up * 1.6f - mouth.forward * 2.5f; cam.transform.rotation = UnityEngine.Quaternion.LookRotation(mouth.forward) * UnityEngine.Quaternion.Euler(8f, 0f, 0f);
Shot("04_maze_mouth");
cam.transform.position = maze.Dais.position + new UnityEngine.Vector3(0f, 2.4f, 0f); cam.transform.rotation = UnityEngine.Quaternion.Euler(12f, 90f, 0f);
Shot("05_from_the_dais");
cam.transform.position = maze.Water.position + new UnityEngine.Vector3(3.5f, 1.7f, 0.3f); cam.transform.rotation = UnityEngine.Quaternion.LookRotation(maze.Water.position + UnityEngine.Vector3.up * 0.6f - cam.transform.position);
Shot("06_the_barrel");
maze.Pose(0f);
cam.transform.position = new UnityEngine.Vector3(-170f, 12f, -40f); cam.transform.LookAt(new UnityEngine.Vector3(-222f, 4f, 0f));
Shot("07_castle_outside_longer");
cam.transform.position = new UnityEngine.Vector3(-200f, 1.7f, 0f); cam.transform.rotation = UnityEngine.Quaternion.Euler(-2f, 270f, 0f);
Shot("08_yard_west_maze_down");
// Every piece solid, and none under the flagstones' top when risen.
maze.Pose(1f);
int solid = 0, all = 0; float lowest = 9f;
foreach (var c in maze.GetComponentsInChildren<UnityEngine.Collider>(true)) { all++; if (!c.isTrigger) solid++; lowest = UnityEngine.Mathf.Min(lowest, c.bounds.min.y); }
sb.Append($"maze colliders {solid}/{all} solid, lowest {lowest:F3}\n");
maze.Pose(0f);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
System.IO.File.WriteAllText(folder + "maze.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
