// Three fixed cameras for the Chapter 2 look comparison (REFERENCE_SAC.md section C) against ART-137:
// 1 wide, oblique from above the road south of the cornfield toward the fork; 2 story, the Scarecrow on his
// pole from the road; 3 close, the well and fence low by the road. Output Temp/claude_shots/ch2_clouds_*.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch2_Scarecrow.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/claude_shots");
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at)
{
    cam.transform.position = from; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch2_clouds_" + name + ".png", tex.EncodeToPNG());
}
cam.fieldOfView = 60f;
Shot("up", new UnityEngine.Vector3(1.5f, G(1.5f, -20f) + 1.6f, -20f), new UnityEngine.Vector3(-30f, G(1.5f, -20f) + 80f, 40f));
Shot("road", new UnityEngine.Vector3(1.2f, G(1.2f, -40f) + 1.6f, -40f), new UnityEngine.Vector3(0f, G(0f, 0f) + 9f, 20f));
Shot("sunward", new UnityEngine.Vector3(1.5f, G(1.5f, -20f) + 1.6f, -20f), new UnityEngine.Vector3(1.5f, G(1.5f, -20f) + 30f, -20f) + (UnityEngine.Quaternion.Euler(0f, 180f, 0f) * new UnityEngine.Vector3(0f, 0f, 1f)) * 0f + UnityEngine.Vector3.ProjectOnPlane(-UnityEngine.RenderSettings.sun.transform.forward, UnityEngine.Vector3.up).normalized * 80f);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "ch2 shots; back to " + active;
