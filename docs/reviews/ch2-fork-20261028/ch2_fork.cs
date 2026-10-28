// Three fixed cameras for the Chapter 2 look comparison (REFERENCE_SAC.md section C) against ART-137:
// 1 wide, oblique from above the road south of the cornfield toward the fork; 2 story, the Scarecrow on his
// pole from the road; 3 close, the well and fence low by the road. Output Temp/claude_shots/ch2_fork_*.png.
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
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch2_fork_" + name + ".png", tex.EncodeToPNG());
}
Shot("above", new UnityEngine.Vector3(1f, G(1f, 7f) + 9f, 7f), new UnityEngine.Vector3(-1f, G(-1f, 15f), 15f));
Shot("approach", new UnityEngine.Vector3(0.8f, G(0.8f, 6f) + 1.4f, 6f), new UnityEngine.Vector3(-1.5f, G(-1.5f, 18f) + 0.3f, 18f));
Shot("oldroad", new UnityEngine.Vector3(-2.5f, G(-2.5f, 16.5f) + 1.6f, 16.5f), new UnityEngine.Vector3(-14f, G(-14f, 28f), 28f));
Shot("oldroad_far", new UnityEngine.Vector3(-10f, G(-10f, 21f) + 6f, 21f), new UnityEngine.Vector3(-18f, G(-18f, 38f), 38f));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "ch2 shots; back to " + active;
