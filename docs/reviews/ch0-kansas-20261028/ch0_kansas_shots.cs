// Kansas Dorothy (SK_DorothyKansas, ART-189) in the prologue: front and three-quarter back, Idle pose.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var dorothy = UnityEngine.GameObject.Find("Dorothy").transform;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main != null) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor; cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/claude_shots");
void Shot(string name, UnityEngine.Vector3 offset)
{
    var at = dorothy.position + UnityEngine.Vector3.up * 0.8f;
    cam.transform.position = at + dorothy.TransformDirection(offset); cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_kansas_" + name + ".png", tex.EncodeToPNG());
}
Shot("front", new UnityEngine.Vector3(0.3f, 0.2f, 3.0f));
Shot("back", new UnityEngine.Vector3(-1.8f, 0.4f, -2.4f));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "ok";
