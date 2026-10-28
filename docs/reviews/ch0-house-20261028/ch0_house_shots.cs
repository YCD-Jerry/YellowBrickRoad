// Prologue farmhouse with the Tripo shell (ART-187 v2): 1 front from the yard, 2 three-quarter with the
// window gable, 3 inside the room (HouseShellSwap should show the HS_ walls there). Output Temp/claude_shots/ch0_house_*.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen)
{
    UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
}
var main = UnityEngine.Camera.main;
var swaps = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.HouseShellSwap>(UnityEngine.FindObjectsSortMode.None);
var sb = new System.Text.StringBuilder("swaps=" + swaps.Length);
foreach (var s in swaps) {
  var shell = s.transform.Find("HouseExterior");
  var rs = shell ? shell.GetComponentsInChildren<UnityEngine.Renderer>() : new UnityEngine.Renderer[0];
  sb.Append($" | {s.name} shellRenderers={rs.Length} bounds={(rs.Length > 0 ? rs[0].bounds.size.ToString("F2") : "-")} mat={(rs.Length > 0 ? rs[0].sharedMaterial.name : "-")}");
}
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main != null) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor;
cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/claude_shots");
var kansasSwap = System.Array.Find(swaps, s => s.name == "House");
// The swap watches Camera.main; park the real main camera where the shot is taken so the right skin shows.
var mainPos = main ? main.transform.position : UnityEngine.Vector3.zero; var mainRot = main ? main.transform.rotation : UnityEngine.Quaternion.identity;
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at)
{
    if (main) { main.transform.position = from; }
    foreach (var s in swaps) s.SendMessage("LateUpdate");
    cam.transform.position = from; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_house_" + name + ".png", tex.EncodeToPNG());
}
Shot("1_front", new UnityEngine.Vector3(0.5f, 1.6f, -11f), new UnityEngine.Vector3(0f, 1.8f, 0f));
Shot("2_gable", new UnityEngine.Vector3(-9f, 2.2f, -7f), new UnityEngine.Vector3(0f, 1.8f, 0f));
Shot("3_room", new UnityEngine.Vector3(-0.5f, 1.9f, -2.3f), new UnityEngine.Vector3(1.5f, 1.0f, 2.5f));
if (main) { main.transform.SetPositionAndRotation(mainPos, mainRot); foreach (var s in swaps) s.SendMessage("LateUpdate"); }
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
if (reopen && !string.IsNullOrEmpty(active))
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString() + (reopen ? " (back to " + active + ")" : "");
