// Prologue prairie look against ART-025: 1 story, Dorothy's eye over the yard toward house and barn;
// 2 horizon, out across the plain; 3 wide, oblique from above. Output Temp/claude_shots/ch0_prairie_*.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
if (active != "Assets/_Project/Scenes/Ch0_Prologue.unity")
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var field = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PrairieGrass>();
string info = field == null ? "no PrairieGrass" : "tufts=" + field.TuftCount + " chunks=" + field.transform.childCount;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor;   // as WindController does in play
cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/claude_shots");
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at)
{
    cam.transform.position = from; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_prairie_" + name + ".png", tex.EncodeToPNG());
}
Shot("1_story", new UnityEngine.Vector3(2f, 1.7f, -16f), new UnityEngine.Vector3(5f, 1.2f, 2f));
Shot("2_horizon", new UnityEngine.Vector3(-6f, 1.8f, -8f), new UnityEngine.Vector3(-70f, 2f, -60f));
Shot("3_wide", new UnityEngine.Vector3(-26f, 11f, -30f), new UnityEngine.Vector3(4f, 0f, 3f));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
return info;
