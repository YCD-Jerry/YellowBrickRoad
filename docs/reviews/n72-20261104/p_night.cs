// N-72 and N-75 looked at in the built Chapter 1, edit mode: the bread on the cupboard, its size in the room, and the door open with the light waiting for her, then on its way to white. Pictures beside this script. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/n72-20261104";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var log = new System.Text.StringBuilder();
var bread = (UnityEngine.GameObject)F("m_Bread");
log.AppendLine("m_Bread: " + (bread != null ? bread.name : "NULL"));
var house = (UnityEngine.Transform)F("m_House");
if (bread != null) { var r = bread.GetComponentInChildren<UnityEngine.Renderer>(); log.AppendLine($"bread bounds {r.bounds.min:F3} {r.bounds.max:F3}, material {r.sharedMaterial?.name}, colliders {bread.GetComponentsInChildren<UnityEngine.Collider>().Length}"); }
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
player.position = new UnityEngine.Vector3(30f, -5f, 30f);
var door = (UnityEngine.Transform)F("m_Door");
var light = (YBR.Narrative.Ch1DoorLight)F("m_DoorLight");
var volume = ((UnityEngine.Component)F("m_Grade")).GetComponent<UnityEngine.Rendering.Volume>();
var swap = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.HouseShellSwap>(UnityEngine.FindObjectsInactive.Include);
if (swap != null) typeof(YBR.Gameplay.HouseShellSwap).GetMethod("Apply", flags).Invoke(swap, new object[] { true });
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f;
const int W = 1100, H = 720;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = house.TransformPoint(from); go.transform.LookAt(house.TransformPoint(at));
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", tex.EncodeToJPG(90));
}
Shot("bread_room", new UnityEngine.Vector3(0.1f, 1.45f, 0.2f), new UnityEngine.Vector3(0.3f, 1.1f, 2.6f), 50f);
Shot("bread_close", new UnityEngine.Vector3(0.45f, 1.5f, 1.45f), new UnityEngine.Vector3(0.45f, 1.1f, 2.6f), 45f);
light.Dim(volume);
var apply = typeof(YBR.Narrative.Ch1DoorLight).GetMethod("Apply", flags);
door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f, 0f);
foreach (var (name, over) in new[] { ("door_waiting", YBR.Narrative.Ch1DoorLight.k_Waiting), ("door_climbing", 0.6f), ("door_white", 1f) })
{
    apply.Invoke(light, new object[] { over, 0f, 0f });
    Shot(name, new UnityEngine.Vector3(0.1f, 1.5f, -0.3f), new UnityEngine.Vector3(0f, 1.2f, -3f), 55f);
}
apply.Invoke(light, new object[] { YBR.Narrative.Ch1DoorLight.k_Waiting, 0f, 0f });
Shot("door_waiting_far", new UnityEngine.Vector3(0.5f, 1.5f, 1.5f), new UnityEngine.Vector3(0f, 1.2f, -3f), 55f);
light.Finish();
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
System.IO.File.WriteAllText(folder + "/result.txt", log.ToString());
return log.ToString();
